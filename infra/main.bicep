// Rascio-API auf Azure Container Apps. Einrichtung Schritt für Schritt: infra/README.md
// Eingespielt vom Workflow .github/workflows/infra.yml; neue Images bringt der Job deploy in ci.yml.

@description('Container-Image, z. B. ghcr.io/ratioai/rascio-api:<commit-sha>')
param image string

@description('Eigene Domain wie rascio.fink-alexander.de. Leer lassen, bis CNAME und TXT beim DNS-Anbieter stehen.')
param customDomain string = ''

@description('Region, Standard ist die der Ressourcengruppe (Germany West Central)')
param location string = resourceGroup().location

resource logs 'Microsoft.OperationalInsights/workspaces@2025-02-01' = {
  name: 'log-rascio'
  location: location
  properties: {
    sku: { name: 'PerGB2018' }
    retentionInDays: 30
    // Deckel gegen Kosten: 0,15 GB pro Tag bleiben unter dem Gratiskontingent von 5 GB im Monat.
    workspaceCapping: { dailyQuotaGb: json('0.15') }
  }
}

resource environment 'Microsoft.App/managedEnvironments@2025-07-01' = {
  name: 'cae-rascio'
  location: location
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logs.properties.customerId
        sharedKey: logs.listKeys().primarySharedKey
      }
    }
  }
}

// 1. App mit eigener Domain, aber noch ohne Zertifikat:
//    Azure stellt das Zertifikat erst aus, wenn der Hostname an der App hängt.
module app 'app.bicep' = {
  name: 'app'
  params: {
    location: location
    environmentId: environment.id
    image: image
    customDomain: customDomain
    certificateId: ''
  }
}

// 2. Kostenloses, von Azure verwaltetes Zertifikat, geprüft über den CNAME-Eintrag.
resource certificate 'Microsoft.App/managedEnvironments/managedCertificates@2025-07-01' = if (!empty(customDomain)) {
  parent: environment
  name: 'cert-rascio'
  location: location
  properties: {
    subjectName: customDomain
    domainControlValidation: 'CNAME'
  }
  dependsOn: [app]
}

// 3. Dieselbe App noch einmal, jetzt mit Zertifikat.
module appBound 'app.bicep' = if (!empty(customDomain)) {
  name: 'app-bound'
  params: {
    location: location
    environmentId: environment.id
    image: image
    customDomain: customDomain
    certificateId: certificate.id
  }
}

@description('Azure-Adresse der App, Ziel für den CNAME-Eintrag')
output fqdn string = app.outputs.fqdn

@description('Wert für den TXT-Eintrag asuid.<Subdomain>')
output customDomainVerificationId string = app.outputs.customDomainVerificationId
