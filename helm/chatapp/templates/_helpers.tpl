{{- define "chatapp.name" -}}
{{- default .Chart.Name .Values.nameOverride | trunc 63 | trimSuffix "-" -}}
{{- end }}


{{- define "chatapp.fullname" -}}
{{- if .Values.fullnameOverride -}}
{{- .Values.fullnameOverride | trunc 63 | trimSuffix "-" -}}
{{- else -}}
{{- $name := default .Chart.Name .Values.nameOverride -}}
{{- if contains $name .Release.Name -}}
{{- .Release.Name | trunc 63 | trimSuffix "-" -}}
{{- else -}}
{{- printf "%s-%s" .Release.Name $name | trunc 63 | trimSuffix "-" -}}
{{- end -}}
{{- end -}}
{{- end }}


{{- define "chatapp.chart" -}}
{{- printf "%s-%s" .Chart.Name .Chart.Version | replace "+" "_" | trunc 63 | trimSuffix "-" -}}
{{- end }}


{{- define "chatapp.labels" -}}
helm.sh/chart: {{ include "chatapp.chart" . }}
{{ include "chatapp.selectorLabels" . }}
app.kubernetes.io/version: {{ .Chart.AppVersion | quote }}
app.kubernetes.io/managed-by: {{ .Release.Service }}
{{- end }}


{{- define "chatapp.selectorLabels" -}}
app.kubernetes.io/name: {{ include "chatapp.name" . }}
app.kubernetes.io/instance: {{ .Release.Name }}
{{- end }}


{{- define "chatapp.backend.fullname" -}}
{{- printf "%s-backend" (include "chatapp.fullname" .) | trunc 63 | trimSuffix "-" -}}
{{- end }}


{{- define "chatapp.frontend.fullname" -}}
{{- printf "%s-frontend" (include "chatapp.fullname" .) | trunc 63 | trimSuffix "-" -}}
{{- end }}


{{- define "chatapp.postgres.fullname" -}}
{{- printf "%s-postgres" (include "chatapp.fullname" .) | trunc 63 | trimSuffix "-" -}}
{{- end }}


{{- define "chatapp.serviceAccountName" -}}
{{- if .Values.serviceAccount.create -}}
{{- default (include "chatapp.fullname" .) .Values.serviceAccount.name -}}
{{- else -}}
{{- default "default" .Values.serviceAccount.name -}}
{{- end -}}
{{- end }}