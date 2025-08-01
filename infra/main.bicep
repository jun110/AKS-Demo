// Main Bicep template for Azure AKS deployment
targetScope = 'subscription'

@description('The name of the environment (e.g., dev, staging, prod)')
param environmentName string = 'dev'

@description('The location where resources will be deployed')
param location string = 'japaneast'

@description('The name of the resource group')
param resourceGroupName string = 'rg-k8s-demo-${environmentName}'

@description('The name of the AKS cluster')
param aksClusterName string = 'aks-k8s-demo-${environmentName}'

@description('The Kubernetes version for the AKS cluster')
param kubernetesVersion string = '1.28'

@description('The number of nodes in the default node pool')
@minValue(1)
@maxValue(100)
param nodeCount int = 3

@description('The VM size for the default node pool')
param nodeVMSize string = 'Standard_B2s'

@description('The name of the Azure Container Registry')
param acrName string = 'acrk8sdemo${environmentName}${uniqueString(subscription().subscriptionId)}'

@description('SKU for the Azure Container Registry')
@allowed(['Basic', 'Standard', 'Premium'])
param acrSku string = 'Basic'

// Create resource group
resource rg 'Microsoft.Resources/resourceGroups@2021-04-01' = {
  name: resourceGroupName
  location: location
  tags: {
    environment: environmentName
    project: 'k8s-demo'
    'azd-env-name': environmentName
  }
}

// Deploy main resources
module mainResources 'main-resources.bicep' = {
  scope: rg
  name: 'main-resources'
  params: {
    location: location
    environmentName: environmentName
    aksClusterName: aksClusterName
    kubernetesVersion: kubernetesVersion
    nodeCount: nodeCount
    nodeVMSize: nodeVMSize
    acrName: acrName
    acrSku: acrSku
  }
}

// Outputs
output resourceGroupName string = rg.name
output aksClusterName string = mainResources.outputs.aksClusterName
output acrName string = mainResources.outputs.acrName
output acrLoginServer string = mainResources.outputs.acrLoginServer
