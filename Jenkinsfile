pipeline {
    agent any

    options {
        timestamps()
        timeout(time: 60, unit: 'MINUTES')
        disableConcurrentBuilds()
    }

    environment {
        REGISTRY = 'chatappacr1.azurecr.io'
        ACR_NAME = 'chatappacr1'
        AZURE_SUBSCRIPTION_ID = '836e3081-476f-4692-ad1f-4dac219dbc8f'
        RESOURCE_GROUP = 'rg-chatapp-aks'
        AKS_CLUSTER = 'aks-chatapp'
        K8S_NAMESPACE = 'chatapp-jenkins'
        HELM_RELEASE = 'chatapp-jenkins'
        CHART_PATH = 'helm/chatapp'
        API_SERVICE = 'chatapp-jenkins-backend'
        POSTGRES_SERVICE = 'chatapp-jenkins-postgres'
    }

    stages {
        stage('Checkout') {
            steps {
                checkout scm
            }
        }

        stage('Set Image Tag') {
            steps {
                script {
                    env.IMAGE_TAG = bat(
                        script: '@git rev-parse --short=12 HEAD',
                        returnStdout: true
                    ).trim()
                    env.API_IMAGE = "${env.REGISTRY}/chatapp-api:${env.IMAGE_TAG}"
                    env.FRONTEND_IMAGE = "${env.REGISTRY}/chatapp-frontend:${env.IMAGE_TAG}"
                    echo "Building ChatApp images with tag ${env.IMAGE_TAG}"
                }
            }
        }

        stage('Validate Project Files') {
            steps {
                bat '''
                    @echo off
                    if not exist ChatApp.slnx exit /b 1
                    if not exist ChatApp.Api\\Dockerfile exit /b 1
                    if not exist ChatApp.Api.Tests\\ChatApp.Api.Tests.csproj exit /b 1
                    if not exist frontend\\Dockerfile exit /b 1
                    if not exist frontend\\nginx.conf exit /b 1
                    if not exist helm\\chatapp\\Chart.yaml exit /b 1
                    if not exist helm\\chatapp\\files\\01-schema.sql exit /b 1
                    echo Required ChatApp files found.
                '''
            }
        }

        
stage('Build and Test API') {
    steps {
        bat '''
            @echo off
            docker run --rm ^
                -v "%WORKSPACE%:/workspace:ro" ^
                mcr.microsoft.com/dotnet/sdk:10.0 ^
                sh -c "mkdir -p /tmp/src && cp -a /workspace/. /tmp/src/ && find /tmp/src -type d \\( -name bin -o -name obj \\) -prune -exec rm -rf {} + && cd /tmp/src && dotnet test ChatApp.slnx --configuration Release"

            if errorlevel 1 exit /b 1
        '''
    }
}


        stage('Prepare Frontend for AKS Service') {
            steps {
                powershell '''
                    $ErrorActionPreference = 'Stop'
                    $path = Join-Path $env:WORKSPACE 'frontend\\nginx.conf'
                    $content = [System.IO.File]::ReadAllText($path)
                    $content = $content.Replace('http://chatapp-api:8080', 'http://chatapp-jenkins-backend:8080')
                    [System.IO.File]::WriteAllText($path, $content, (New-Object System.Text.UTF8Encoding($false)))
                    if (-not $content.Contains('http://chatapp-jenkins-backend:8080')) {
                        throw 'Frontend proxy target was not updated.'
                    }
                '''
            }
        }

        stage('Build Docker Images') {
            steps {
                bat '''
                    @echo off
                    docker build -f ChatApp.Api\\Dockerfile -t "%API_IMAGE%" .
                    if errorlevel 1 exit /b 1
                    docker build -f frontend\\Dockerfile -t "%FRONTEND_IMAGE%" .
                    if errorlevel 1 exit /b 1
                    docker run --rm --entrypoint sh "%FRONTEND_IMAGE%" -c "sed 's|chatapp-jenkins-backend:8080|127.0.0.1:8080|g' /etc/nginx/conf.d/default.conf > /tmp/default.conf && cp /tmp/default.conf /etc/nginx/conf.d/default.conf && nginx -t"
                    if errorlevel 1 exit /b 1
                '''
            }
        }

        stage('Login to Azure and Push Images') {
            steps {
                withCredentials([
                    usernamePassword(credentialsId: 'azure-service-principal', usernameVariable: 'AZURE_CLIENT_ID', passwordVariable: 'AZURE_CLIENT_SECRET'),
                    string(credentialsId: 'azure-tenant-id', variable: 'AZURE_TENANT_ID')
                ]) {
                    bat '''
                        @echo off
                        call az login --service-principal --username "%AZURE_CLIENT_ID%" --password "%AZURE_CLIENT_SECRET%" --tenant "%AZURE_TENANT_ID%" --output none
                        if errorlevel 1 exit /b 1
                        call az account set --subscription "%AZURE_SUBSCRIPTION_ID%"
                        if errorlevel 1 exit /b 1
                        call az acr login --name "%ACR_NAME%"
                        if errorlevel 1 exit /b 1
                        echo Pushing API image: %API_IMAGE%
                        set "PUSH_ATTEMPT=0"
                        :push_api
                        set /a PUSH_ATTEMPT+=1
                        echo API image push attempt %PUSH_ATTEMPT% of 4
                        docker push "%API_IMAGE%"
                        if not errorlevel 1 goto push_api_done
                        if %PUSH_ATTEMPT% GEQ 4 (
                            echo ERROR: API image push failed after 4 attempts.
                            exit /b 1
                        )
                        echo API push failed. Waiting 20 seconds before retry...
                        timeout /t 20 /nobreak >NUL
                        goto push_api
                        :push_api_done

                        echo Pushing frontend image: %FRONTEND_IMAGE%
                        set "PUSH_ATTEMPT=0"
                        :push_frontend
                        set /a PUSH_ATTEMPT+=1
                        echo Frontend image push attempt %PUSH_ATTEMPT% of 4
                        docker push "%FRONTEND_IMAGE%"
                        if not errorlevel 1 goto push_frontend_done
                        if %PUSH_ATTEMPT% GEQ 4 (
                            echo ERROR: Frontend image push failed after 4 attempts.
                            exit /b 1
                        )
                        echo Frontend push failed. Waiting 20 seconds before retry...
                        timeout /t 20 /nobreak >NUL
                        goto push_frontend
                        :push_frontend_done
                        echo Both ChatApp images were pushed successfully.
                    '''
                }
            }
        }

        stage('Validate Helm Chart') {
            steps {
                bat '''
                    @echo off
                    helm lint "%CHART_PATH%" --set externalDatabase.enabled=false --set postgres.enabled=true --set ingress.enabled=false --set backend.image.tag="%IMAGE_TAG%" --set frontend.image.tag="%IMAGE_TAG%"
                    if errorlevel 1 exit /b 1
                    helm template "%HELM_RELEASE%" "%CHART_PATH%" --namespace "%K8S_NAMESPACE%" --set externalDatabase.enabled=false --set postgres.enabled=true --set ingress.enabled=false --set backend.image.tag="%IMAGE_TAG%" --set frontend.image.tag="%IMAGE_TAG%" > NUL
                    if errorlevel 1 exit /b 1
                '''
            }
        }

        stage('Deploy to Dedicated AKS Namespace') {
            steps {
                script {
    env.KUBECONFIG = "${env.WORKSPACE}\\.kube\\config"
    env.PATH = "C:/Tools/Kubelogin;${env.PATH}"
}
                withCredentials([
                    usernamePassword(credentialsId: 'azure-service-principal', usernameVariable: 'AZURE_CLIENT_ID', passwordVariable: 'AZURE_CLIENT_SECRET'),
                    string(credentialsId: 'azure-tenant-id', variable: 'AZURE_TENANT_ID'),
                    string(credentialsId: 'chatapp-db-username', variable: 'DB_USERNAME'),
                    string(credentialsId: 'chatapp-db-password', variable: 'DB_PASSWORD')
                ]) {
                    powershell '''
                        $ErrorActionPreference = 'Stop'

                        $env:PATH = "C:/Tools/Kubelogin;$env:PATH"

if (-not (Test-Path 'C:/Tools/Kubelogin/kubelogin.exe')) {
    throw 'kubelogin.exe is missing from C:/Tools/Kubelogin.'
}

                        # Create and use the same kubeconfig in this process.
                        $kubeDir = Join-Path $env:WORKSPACE '.kube'
                        New-Item -ItemType Directory -Path $kubeDir -Force | Out-Null
                        $env:KUBECONFIG = Join-Path $kubeDir 'config'

                        az login --service-principal --username $env:AZURE_CLIENT_ID --password $env:AZURE_CLIENT_SECRET --tenant $env:AZURE_TENANT_ID --output none
                        if ($LASTEXITCODE -ne 0) { throw 'Azure service-principal login failed.' }

                        az account set --subscription $env:AZURE_SUBSCRIPTION_ID
                        if ($LASTEXITCODE -ne 0) { throw 'Could not select the Azure subscription.' }

                        az aks get-credentials --resource-group $env:RESOURCE_GROUP --name $env:AKS_CLUSTER --file $env:KUBECONFIG --overwrite-existing
                        if ($LASTEXITCODE -ne 0) { throw 'Could not retrieve AKS credentials.' }
                        if (-not (Test-Path -LiteralPath $env:KUBECONFIG -PathType Leaf)) {
                            throw 'Azure CLI did not create the expected AKS kubeconfig.'
                        }

                        & "C:/Tools/Kubelogin/kubelogin.exe" convert-kubeconfig -l azurecli --kubeconfig $env:KUBECONFIG
                        if ($LASTEXITCODE -ne 0) { throw 'Could not configure kubelogin for the AKS kubeconfig.' }

                        kubectl config current-context
                        if ($LASTEXITCODE -ne 0) { throw 'Could not read the AKS Kubernetes context.' }
                        kubectl get namespace $env:K8S_NAMESPACE
                        if ($LASTEXITCODE -ne 0) { throw 'Could not access the dedicated AKS namespace.' }

                        $ns = $env:K8S_NAMESPACE
                        $pgData = @{
                            apiVersion = 'v1'
                            kind = 'Secret'
                            metadata = @{ name = 'postgres-secret'; namespace = $ns }
                            type = 'Opaque'
                            data = @{
                                POSTGRES_USER = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($env:DB_USERNAME))
                                POSTGRES_PASSWORD = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($env:DB_PASSWORD))
                                POSTGRES_DB = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes('chatapp'))
                            }
                        } | ConvertTo-Json -Depth 8
                        $pgData | kubectl apply -f -
                        if ($LASTEXITCODE -ne 0) { throw 'Could not apply the namespace-local PostgreSQL secret.' }

                        $connectionString = "Host=$($env:POSTGRES_SERVICE);Port=5432;Database=chatapp;Username=$($env:DB_USERNAME);Password=$($env:DB_PASSWORD)"
                        $apiData = @{
                            apiVersion = 'v1'
                            kind = 'Secret'
                            metadata = @{ name = 'chatapp-api-secret'; namespace = $ns }
                            type = 'Opaque'
                            data = @{
                                ConnectionStrings__ChatApp = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($connectionString))
                            }
                        } | ConvertTo-Json -Depth 8
                        $apiData | kubectl apply -f -
                        if ($LASTEXITCODE -ne 0) { throw 'Could not apply the namespace-local API database secret.' }
                    '''

                    bat '''
                        @echo off
                        helm upgrade --install "%HELM_RELEASE%" "%CHART_PATH%" --namespace "%K8S_NAMESPACE%" --set externalDatabase.enabled=false --set postgres.enabled=true --set postgres.persistence.enabled=true --set ingress.enabled=false --set backend.image.tag="%IMAGE_TAG%" --set frontend.image.tag="%IMAGE_TAG%" --wait --timeout 10m
                        if errorlevel 1 exit /b 1
                        kubectl rollout status deployment/%HELM_RELEASE%-backend --namespace "%K8S_NAMESPACE%" --timeout=300s
                        if errorlevel 1 exit /b 1
                        kubectl rollout status deployment/%HELM_RELEASE%-frontend --namespace "%K8S_NAMESPACE%" --timeout=300s
                        if errorlevel 1 exit /b 1
                        kubectl rollout status deployment/%HELM_RELEASE%-postgres --namespace "%K8S_NAMESPACE%" --timeout=300s
                        if errorlevel 1 exit /b 1
                    '''
                }
            }
        }

        stage('Verify Deployment and Database') {
            steps {
                bat '''
                    @echo off
                    kubectl get pods,services,pvc --namespace "%K8S_NAMESPACE%"
                    if errorlevel 1 exit /b 1
                    kubectl run chatapp-jenkins-healthcheck --namespace "%K8S_NAMESPACE%" --rm -i --restart=Never --image=curlimages/curl:8.12.1 -- curl --fail --retry 12 --retry-connrefused --retry-delay 5 http://%API_SERVICE%:8080/health/database
                    if errorlevel 1 exit /b 1
                    echo ChatApp deployment and database health check succeeded.
                '''
            }
        }
    }

    post {
        success {
            echo 'ChatApp CI/CD pipeline completed successfully in the chatapp-jenkins namespace.'
        }
        failure {
            echo 'ChatApp CI/CD pipeline failed. Review the stage logs; production namespace was not targeted.'
        }
        always {
            bat 'call az logout 2>NUL || exit /b 0'
        }
    }
}
