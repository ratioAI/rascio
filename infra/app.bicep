// Die Container App der Rascio-API.
// main.bicep ruft dieses Modul zweimal auf: erst bindet es die eigene Domain ohne Zertifikat,
// danach, sobald Azure das verwaltete Zertifikat ausgestellt hat, mit Zertifikat (SNI).

@description('Region, aus main.bicep')
param location string

@description('Id der Container-App-Umgebung')
param environmentId string

@description('Container-Image, z. B. ghcr.io/ratioai/rascio-api:<commit-sha>')
param image string

@description('Eigene Domain wie rascio.fink-alexander.de, leer für keine')
param customDomain string

@description('Id des verwalteten Zertifikats, leer bindet die Domain zunächst ohne Zertifikat')
param certificateId string

resource app 'Microsoft.App/containerApps@2025-07-01' = {
  name: 'ca-rascio-api'
  location: location
  properties: {
    environmentId: environmentId
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: true
        targetPort: 8080
        transport: 'auto'
        allowInsecure: false
        customDomains: empty(customDomain) ? [] : [
          {
            name: customDomain
            bindingType: empty(certificateId) ? 'Disabled' : 'SniEnabled'
            certificateId: empty(certificateId) ? null : certificateId
          }
        ]
      }
    }
    template: {
      containers: [
        {
          name: 'api'
          image: image
          resources: {
            cpu: json('0.25')
            memory: '0.5Gi'
          }
          env: [
            { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
            // Envoy vor dem Container setzt X-Forwarded-For, siehe Program.cs
            { name: 'ForwardedHeaders__Enabled', value: 'true' }
          ]
          probes: [
            {
              type: 'Liveness'
              httpGet: { path: '/health', port: 8080 }
              periodSeconds: 30
            }
            {
              // Kurzer Takt, damit ein Kaltstart nicht auf die nächste Prüfung wartet
              type: 'Readiness'
              httpGet: { path: '/health', port: 8080 }
              initialDelaySeconds: 1
              periodSeconds: 2
            }
          ]
        }
      ]
      // Skalierung auf null: ohne Anfragen läuft nichts und es entstehen keine Kosten.
      // Höchstens eine Instanz, weil der Cache im Arbeitsspeicher liegt (ADR 0004).
      // Dauerhaft laufen lassen: minReplicas auf 1 setzen.
      scale: {
        minReplicas: 0
        maxReplicas: 1
        rules: [
          {
            name: 'http'
            http: { metadata: { concurrentRequests: '20' } }
          }
        ]
      }
    }
  }
}

output fqdn string = app.properties.configuration.ingress.fqdn
output customDomainVerificationId string = app.properties.customDomainVerificationId
