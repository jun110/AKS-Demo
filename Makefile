# Kubernetes Demo Application Makefile

# Variables
DOCKER_API_IMAGE = product-catalog-api:latest
DOCKER_FRONTEND_IMAGE = product-catalog-frontend:latest
NAMESPACE = product-catalog
ACR_NAME ?= jk0acr0aks0demo
ACR_API_IMAGE = $(ACR_NAME).azurecr.io/product-catalog-api:latest
ACR_FRONTEND_IMAGE = $(ACR_NAME).azurecr.io/product-catalog-frontend:latest

.PHONY: help build build-api build-frontend docker-up docker-down k8s-deploy k8s-delete k8s-status azure-login azure-deploy azure-build-push azure-acr-login clean

help: ## Show this help message
	@echo "Kubernetes Demo Application - Make Commands"
	@echo "=========================================="
	@grep -E '^[a-zA-Z_-]+:.*?## .*$$' $(MAKEFILE_LIST) | sort | awk 'BEGIN {FS = ":.*?## "}; {printf "\033[36m%-20s\033[0m %s\n", $$1, $$2}'

build: build-api build-frontend ## Build all Docker images

build-api: ## Build API Docker image
	@echo "🔨 Building API Docker image..."
	docker build -t $(DOCKER_API_IMAGE) ./src/backend/ProductCatalogApi

build-frontend: ## Build Frontend Docker image
	@echo "🔨 Building Frontend Docker image..."
	docker build -t $(DOCKER_FRONTEND_IMAGE) ./src/frontend/product-catalog-ui

docker-up: build ## Start application with Docker Compose
	@echo "🚀 Starting application with Docker Compose..."
	docker-compose up -d
	@echo "✅ Application started!"
	@echo "Frontend: http://localhost:3000"
	@echo "API: http://localhost:5001"

docker-down: ## Stop Docker Compose application
	@echo "🛑 Stopping Docker Compose application..."
	docker-compose down

docker-logs: ## Show Docker Compose logs
	docker-compose logs -f

k8s-deploy: build ## Deploy to Kubernetes
	@echo "🚀 Deploying to Kubernetes..."
	kubectl apply -f k8s/
	@echo "✅ Deployed to Kubernetes!"
	@echo "Run 'make k8s-port-forward' to access the application"

k8s-deploy-aks: azure-build-push ## Deploy to Azure AKS
	@echo "🚀 Deploying to Azure AKS..."
	@echo "📝 Note: Using ACR images: $(ACR_API_IMAGE) and $(ACR_FRONTEND_IMAGE)"
	kubectl apply -f k8s-aks/
	@echo "✅ Deployed to Azure AKS!"
	@echo "Run 'kubectl get services -n $(NAMESPACE)' to check external IP"

k8s-delete: ## Delete from Kubernetes
	@echo "🗑️  Deleting from Kubernetes..."
	kubectl delete -f k8s/ --ignore-not-found=true

k8s-delete-aks: ## Delete from Azure AKS
	@echo "🗑️  Deleting from Azure AKS..."
	kubectl delete -f k8s-aks/ --ignore-not-found=true

k8s-status: ## Show Kubernetes status
	@echo "📊 Kubernetes Status:"
	@echo "===================="
	kubectl get all -n $(NAMESPACE)
	@echo ""
	@echo "📊 Pod Status:"
	@echo "=============="
	kubectl get pods -n $(NAMESPACE) -o wide

k8s-port-forward: ## Set up port forwarding for local access
	@echo "🔌 Setting up port forwarding..."
	@echo "Frontend will be available at http://localhost:3000"
	@echo "API will be available at http://localhost:5001"
	@echo "Press Ctrl+C to stop port forwarding"
	kubectl port-forward -n $(NAMESPACE) service/product-catalog-frontend 3000:3000 &
	kubectl port-forward -n $(NAMESPACE) service/product-catalog-api 5001:8080

k8s-logs-api: ## Show API logs
	kubectl logs -n $(NAMESPACE) -l app.kubernetes.io/name=product-catalog-api -f

k8s-logs-frontend: ## Show Frontend logs
	kubectl logs -n $(NAMESPACE) -l app.kubernetes.io/name=product-catalog-frontend -f

k8s-restart-api: ## Restart API deployment
	kubectl rollout restart deployment/product-catalog-api -n $(NAMESPACE)

k8s-restart-frontend: ## Restart Frontend deployment
	kubectl rollout restart deployment/product-catalog-frontend -n $(NAMESPACE)

azure-login: ## Login to Azure
	@echo "🔐 Logging into Azure..."
	az login

azure-acr-login: azure-login ## Login to Azure Container Registry
	@echo "🔐 Logging into Azure Container Registry..."
	az acr login --name $(ACR_NAME)

azure-build-push: build azure-acr-login ## Build and push images to ACR
	@echo "🏗️  Building and pushing images to ACR..."
	@echo "Tagging API image for ACR..."
	docker tag $(DOCKER_API_IMAGE) $(ACR_API_IMAGE)
	@echo "Tagging Frontend image for ACR..."
	docker tag $(DOCKER_FRONTEND_IMAGE) $(ACR_FRONTEND_IMAGE)
	@echo "Pushing API image to ACR..."
	docker push $(ACR_API_IMAGE)
	@echo "Pushing Frontend image to ACR..."
	docker push $(ACR_FRONTEND_IMAGE)
	@echo "✅ Images pushed to ACR!"

azure-deploy: azure-build-push ## Deploy to Azure AKS (requires ACR images)
	@echo "☁️  Deploying to Azure AKS..."
	@echo "📝 Note: Make sure your Kubernetes manifests reference $(ACR_NAME).azurecr.io images"
	kubectl apply -f k8s/
	@echo "✅ Deployed to Azure AKS!"

azure-status: ## Show Azure deployment status
	@echo "☁️  Azure Deployment Status:"
	kubectl get all -n $(NAMESPACE)

azure-create-acr: azure-login ## Create Azure Container Registry
	@echo "🏗️  Creating Azure Container Registry..."
	@read -p "Enter resource group name: " rg && \
	read -p "Enter ACR name: " acr && \
	az acr create --resource-group $$rg --name $$acr --sku Basic --admin-enabled true
	@echo "✅ ACR created! Update ACR_NAME variable in Makefile"

azure-attach-acr: azure-login ## Attach ACR to AKS cluster
	@echo "🔗 Attaching ACR to AKS cluster..."
	@read -p "Enter AKS cluster name: " cluster && \
	read -p "Enter resource group name: " rg && \
	az aks update -n $$cluster -g $$rg --attach-acr $(ACR_NAME)
	@echo "✅ ACR attached to AKS cluster!"

dev-api: ## Run API in development mode
	@echo "🛠️  Starting API in development mode..."
	cd src/backend/ProductCatalogApi && dotnet run

dev-frontend: ## Run Frontend in development mode
	@echo "🛠️  Starting Frontend in development mode..."
	cd src/frontend/product-catalog-ui && npm start

test-api: ## Test API endpoints
	@echo "🧪 Testing API endpoints..."
	@echo "Health check:"
	@curl -s http://localhost:5001/health | jq .
	@echo ""
	@echo "Products:"
	@curl -s http://localhost:5001/api/products | jq .

clean: ## Clean up Docker images and containers
	@echo "🧹 Cleaning up..."
	docker-compose down --rmi all --volumes --remove-orphans
	docker rmi $(DOCKER_API_IMAGE) $(DOCKER_FRONTEND_IMAGE) --force 2>/dev/null || true
	docker system prune -f

install-tools: ## Install required tools (macOS)
	@echo "🔧 Installing required tools..."
	@echo "Installing Azure CLI..."
	brew install azure-cli
	@echo "Installing Azure Developer CLI..."
	brew install azd
	@echo "Installing kubectl..."
	brew install kubectl
	@echo "Installing jq..."
	brew install jq
	@echo "✅ Tools installed!"

setup: install-tools build docker-up ## Complete setup (install tools, build, and run)
	@echo "🎉 Setup complete! Application is running on http://localhost:3000"
