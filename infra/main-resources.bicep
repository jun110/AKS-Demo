// Main resources for the AKS deployment

@description('The location where resources will be deployed')
param location string

@description('The name of the environment')
param environmentName string

@description('The name of the AKS cluster')
param aksClusterName string

@description('The Kubernetes version for the AKS cluster')
param kubernetesVersion string

@description('The number of nodes in the default node pool')
param nodeCount int

@description('The VM size for the default node pool')
param nodeVMSize string

@description('The name of the Azure Container Registry')
param acrName string

@description('SKU for the Azure Container Registry')
param acrSku string

// Log Analytics Workspace for monitoring
resource logAnalytics 'Microsoft.OperationalInsights/workspaces@2022-10-01' = {
  name: 'log-k8s-demo-${environmentName}'
  location: location
  properties: {
    sku: {
      name: 'PerGB2018'
    }
    retentionInDays: 30
  }
  tags: {
    environment: environmentName
    project: 'k8s-demo'
  }
}

// Azure Container Registry
resource acr 'Microsoft.ContainerRegistry/registries@2023-07-01' = {
  name: acrName
  location: location
  sku: {
    name: acrSku
  }
  properties: {
    adminUserEnabled: false
    publicNetworkAccess: 'Enabled'
    networkRuleBypassOptions: 'AzureServices'
  }
  tags: {
    environment: environmentName
    project: 'k8s-demo'
  }
}

// Managed Identity for AKS
resource aksIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: 'id-aks-${environmentName}'
  location: location
  tags: {
    environment: environmentName
    project: 'k8s-demo'
  }
}

// Role assignment for AKS to pull from ACR
resource acrPullRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: acr
  name: guid(acr.id, aksIdentity.id, 'acrpull')
  properties: {
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      '7f951dda-4ed3-4680-a7ca-43fe172d538d'
    ) // AcrPull
    principalId: aksIdentity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

// Virtual Network for AKS
resource vnet 'Microsoft.Network/virtualNetworks@2023-05-01' = {
  name: 'vnet-k8s-demo-${environmentName}'
  location: location
  properties: {
    addressSpace: {
      addressPrefixes: [
        '10.0.0.0/16'
      ]
    }
    subnets: [
      {
        name: 'aks-subnet'
        properties: {
          addressPrefix: '10.0.1.0/24'
        }
      }
    ]
  }
  tags: {
    environment: environmentName
    project: 'k8s-demo'
  }
}

// AKS Cluster
resource aks 'Microsoft.ContainerService/managedClusters@2023-10-01' = {
  name: aksClusterName
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${aksIdentity.id}': {}
    }
  }
  properties: {
    kubernetesVersion: kubernetesVersion
    dnsPrefix: '${aksClusterName}-dns'
    agentPoolProfiles: [
      {
        name: 'nodepool1'
        count: nodeCount
        vmSize: nodeVMSize
        osType: 'Linux'
        mode: 'System'
        enableAutoScaling: true
        minCount: 1
        maxCount: 5
        vnetSubnetID: vnet.properties.subnets[0].id
      }
    ]
    networkProfile: {
      networkPlugin: 'azure'
      serviceCidr: '10.1.0.0/16'
      dnsServiceIP: '10.1.0.10'
    }
    addonProfiles: {
      omsagent: {
        enabled: true
        config: {
          logAnalyticsWorkspaceResourceID: logAnalytics.id
        }
      }
      ingressApplicationGateway: {
        enabled: false
      }
      azureKeyvaultSecretsProvider: {
        enabled: true
      }
    }
    autoUpgradeProfile: {
      upgradeChannel: 'stable'
    }
    disableLocalAccounts: false
    enableRBAC: true
    aadProfile: {
      managed: true
      enableAzureRBAC: true
    }
  }
  tags: {
    environment: environmentName
    project: 'k8s-demo'
  }
  dependsOn: [
    acrPullRoleAssignment
  ]
}

// Outputs
output aksClusterName string = aks.name
output acrName string = acr.name
output acrLoginServer string = acr.properties.loginServer
output logAnalyticsWorkspaceId string = logAnalytics.id
output vnetId string = vnet.id
