
pipeline {
    agent any

    options {
        timestamps()
        timeout(time: 30, unit: 'MINUTES')
    }

    environment {
        REGISTRY = "dockercontainerpractice-gdfvepeggefmdwes.azurecr.io"
        ACR_NAME = "dockercontainerpractice"
        AZURE_SUBSCRIPTION_ID = "06bd843a-1daf-42de-8098-16a83d65f23a"
        RESOURCE_GROUP = "docker-practice"
        DEPLOY_HOST = "20.2.91.198"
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
                    env.IMAGE_TAG = sh(
                        script: 'git rev-parse --short=12 HEAD',
                        returnStdout: true
                    ).trim()

                    env.API_IMAGE =
                        "${env.REGISTRY}/chatapp-api:${env.IMAGE_TAG}"

                    env.FRONTEND_IMAGE =
                        "${env.REGISTRY}/chatapp-frontend:${env.IMAGE_TAG}"

                    echo "Image tag: ${env.IMAGE_TAG}"
                }
            }
        }

        stage('Validate Project Files') {
            steps {
                sh '''
                    set -e
                    test -f ChatApp.Api/Dockerfile
                    test -f frontend/Dockerfile
                    test -f frontend/nginx.conf
                    test -f deploy/compose.yaml
                    test -f database/init/01-schema.sql
                    echo "Required ChatApp files found."
                '''
            }
        }

        stage('Build and Test API') {
            steps {
                sh '''
                    docker run --rm \
                      -v "$WORKSPACE:/src" \
                      -w /src \
                      mcr.microsoft.com/dotnet/sdk:10.0 \
                      dotnet test ChatApp.slnx
                '''
            }
        }

        stage('Build Docker Images') {
            steps {
                sh '''
                    set -e

                    docker build \
                      -f ChatApp.Api/Dockerfile \
                      -t "$API_IMAGE" .

                    docker build \
                      -f frontend/Dockerfile \
                      -t "$FRONTEND_IMAGE" .
                '''
            }
        }

        stage('Validate Frontend Nginx') {
            steps {
                sh '''
                    docker run --rm \
                      --add-host chatapp-api:127.0.0.1 \
                      --entrypoint nginx \
                      "$FRONTEND_IMAGE" -t
                '''
            }
        }

        stage('Login to Azure and Push Images') {
            steps {
                sh '''
                    set -e

                    az login --identity --allow-no-subscriptions

                    az account set \
                      --subscription "$AZURE_SUBSCRIPTION_ID"

                    az acr login \
                      --name "$ACR_NAME" \
                      --resource-group "$RESOURCE_GROUP"

                    docker push "$API_IMAGE"
                    docker push "$FRONTEND_IMAGE"

                    echo "Both ChatApp images pushed successfully."
                '''
            }
        }

        stage('Transfer Deployment Files') {
            steps {
                withCredentials([
                    sshUserPrivateKey(
                        credentialsId: 'chatapp-deploy-ssh',
                        keyFileVariable: 'SSH_KEY',
                        usernameVariable: 'SSH_USER'
                    )
                ]) {
                    sh '''
                        set -e

                        SSH_OPTIONS="-i $SSH_KEY -o BatchMode=yes -o StrictHostKeyChecking=yes"

                        ssh $SSH_OPTIONS \
                          "$SSH_USER@$DEPLOY_HOST" \
                          "mkdir -p /opt/chatapp/database/init"

                        scp $SSH_OPTIONS \
                          deploy/compose.yaml \
                          "$SSH_USER@$DEPLOY_HOST:/opt/chatapp/compose.yaml"

                        scp $SSH_OPTIONS \
                          database/init/01-schema.sql \
                          "$SSH_USER@$DEPLOY_HOST:/opt/chatapp/database/init/01-schema.sql"

                        echo "Deployment files transferred."
                    '''
                }
            }
        }

        stage('Deploy to Azure VM') {
            steps {
                withCredentials([
                    sshUserPrivateKey(
                        credentialsId: 'chatapp-deploy-ssh',
                        keyFileVariable: 'SSH_KEY',
                        usernameVariable: 'SSH_USER'
                    )
                ]) {
                    
sh(
    script: '''#!/bin/bash
set -e

ssh -i "$SSH_KEY" \\
  -o BatchMode=yes \\
  -o StrictHostKeyChecking=yes \\
  "$SSH_USER@$DEPLOY_HOST" \\
  "REGISTRY='$REGISTRY' IMAGE_TAG='$IMAGE_TAG' AZURE_SUBSCRIPTION_ID='$AZURE_SUBSCRIPTION_ID' ACR_NAME='$ACR_NAME' RESOURCE_GROUP='$RESOURCE_GROUP' bash -s" <<'REMOTE'
set -euo pipefail

az login --identity --allow-no-subscriptions
az account set --subscription "$AZURE_SUBSCRIPTION_ID"
az acr login --name "$ACR_NAME" --resource-group "$RESOURCE_GROUP"

cd /opt/chatapp
export REGISTRY IMAGE_TAG

docker compose -f compose.yaml pull
docker compose -f compose.yaml up -d --remove-orphans
docker compose -f compose.yaml ps
REMOTE
'''
)

                }
            }
        }

        stage('Verify Deployment') {
            steps {
                withCredentials([
                    sshUserPrivateKey(
                        credentialsId: 'chatapp-deploy-ssh',
                        keyFileVariable: 'SSH_KEY',
                        usernameVariable: 'SSH_USER'
                    )
                ]) {
                    sh '''
                        set -e

                        ssh -i "$SSH_KEY" \
                          -o BatchMode=yes \
                          -o StrictHostKeyChecking=yes \
                          "$SSH_USER@$DEPLOY_HOST" \
                          'set -e
                           echo "Checking frontend..."
                           curl -fsS --retry 12 --retry-connrefused \
                             --retry-delay 5 http://localhost/ > /dev/null

                           echo "Checking database health endpoint..."
                           curl -fsS --retry 12 --retry-connrefused \
                             --retry-delay 5 \
                             http://localhost/health/database

                           echo
                           echo "Deployment verification successful."'
                    '''
                }
            }
        }
    }

    post {
        success {
            echo 'ChatApp CI/CD pipeline completed successfully!'
            echo 'Images published and deployment verified.'
        }

        failure {
            echo 'ChatApp CI/CD pipeline failed. Check the stage logs.'
        }
    }
}
