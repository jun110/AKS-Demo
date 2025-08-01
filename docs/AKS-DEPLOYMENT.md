# Azure Kubernetes Service (AKS) Deployment Guide

## Prerequisites

1. Azure CLI installed and logged in
2. kubectl configured for your AKS cluster
3. Azure Container Registry (ACR) created
4. AKS cluster with ACR integration

## Quick Setup Commands

```bash
# Set your ACR name in Makefile
# Edit Makefile and update ACR_NAME variable
export ACR_NAME=myacr  # Replace with your ACR name

# Create ACR (if not exists)
make azure-create-acr

# Attach ACR to AKS cluster (if not done)
make azure-attach-acr
```

## Deployment Steps

### 1. Build and Push Images to ACR

```bash
# Build Docker images and push to ACR
make azure-build-push
```

This command will:
- Build local Docker images
- Tag them for ACR
- Login to ACR
- Push images to ACR

### 2. Update Kubernetes Manifests

Update the image references in `k8s-aks/` directory:

```bash
# In api-deployment.yaml and frontend-deployment.yaml
# Replace 'myacr' with your actual ACR name
image: YOUR_ACR_NAME.azurecr.io/product-catalog-api:latest
image: YOUR_ACR_NAME.azurecr.io/product-catalog-frontend:latest
```

### 3. Deploy to AKS

```bash
# Deploy to AKS
make k8s-deploy-aks
```

### 4. Check Deployment Status

```bash
# Check deployment status
make k8s-status

# Get external IP for frontend service
kubectl get services -n product-catalog
```

## Application Insights Configuration

The Application Insights connection string is stored as a Kubernetes secret. To update it:

```bash
# Create base64 encoded connection string
echo -n "YOUR_CONNECTION_STRING" | base64

# Update k8s-aks/app-insights-secret.yaml with the encoded value
# Then apply the changes
kubectl apply -f k8s-aks/app-insights-secret.yaml
```

## Monitoring and Logs

```bash
# View API logs
make k8s-logs-api

# View Frontend logs
make k8s-logs-frontend

# Check pod status
kubectl get pods -n product-catalog -o wide
```

## Scaling

```bash
# Scale API deployment
kubectl scale deployment product-catalog-api --replicas=3 -n product-catalog

# Scale Frontend deployment
kubectl scale deployment product-catalog-frontend --replicas=3 -n product-catalog
```

## Clean Up

```bash
# Delete from AKS
make k8s-delete-aks

# Remove ACR images (optional)
az acr repository delete --name $ACR_NAME --repository product-catalog-api
az acr repository delete --name $ACR_NAME --repository product-catalog-frontend
```

## Troubleshooting

### Image Pull Errors

If you see `ImagePullBackOff` errors:

1. Check ACR integration:
   ```bash
   az aks check-acr --name YOUR_AKS_CLUSTER --resource-group YOUR_RG --acr YOUR_ACR_NAME
   ```

2. Verify images exist in ACR:
   ```bash
   az acr repository list --name YOUR_ACR_NAME
   ```

### Connection Issues

1. Check service endpoints:
   ```bash
   kubectl get endpoints -n product-catalog
   ```

2. Test internal connectivity:
   ```bash
   kubectl run test-pod --image=curlimages/curl --rm -it --restart=Never -- sh
   # Inside the pod:
   curl http://product-catalog-api:8080/health
   ```

### Application Insights

1. Verify secret is created:
   ```bash
   kubectl get secrets -n product-catalog
   kubectl describe secret app-insights-secret -n product-catalog
   ```

2. Check environment variables in pods:
   ```bash
   kubectl exec -n product-catalog deployment/product-catalog-api -- env | grep APPLICATIONINSIGHTS
   ```

## Performance Optimization

### Resource Limits

The deployments include resource requests and limits. Adjust based on your needs:

```yaml
resources:
  requests:
    memory: "256Mi"
    cpu: "250m"
  limits:
    memory: "512Mi"
    cpu: "500m"
```

### Persistent Storage

- PostgreSQL uses a 10Gi persistent volume
- Redis uses a 5Gi persistent volume
- Both use Azure managed disks (`managed-csi` storage class)

### Network Policies

Consider implementing network policies for enhanced security:

```bash
# Example: Allow only frontend to access API
kubectl apply -f - <<EOF
apiVersion: networking.k8s.io/v1
kind: NetworkPolicy
metadata:
  name: api-network-policy
  namespace: product-catalog
spec:
  podSelector:
    matchLabels:
      app.kubernetes.io/name: product-catalog-api
  policyTypes:
  - Ingress
  ingress:
  - from:
    - podSelector:
        matchLabels:
          app.kubernetes.io/name: product-catalog-frontend
    ports:
    - protocol: TCP
      port: 8080
EOF
```
