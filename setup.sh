#!/bin/bash

# Kubernetes サンプルアプリケーション セットアップスクリプト

set -e

echo "🚀 Kubernetes サンプルアプリケーションのセットアップを開始します..."

# 色付きの出力用関数
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
RED='\033[0;31m'
NC='\033[0m' # No Color

function echo_info() {
    echo -e "${GREEN}ℹ️  $1${NC}"
}

function echo_warning() {
    echo -e "${YELLOW}⚠️  $1${NC}"
}

function echo_error() {
    echo -e "${RED}❌ $1${NC}"
}

function check_command() {
    if ! command -v $1 &> /dev/null; then
        echo_error "$1 がインストールされていません。"
        echo "必要なツール: Docker, kubectl, Azure CLI"
        exit 1
    fi
}

# 必要なツールの確認
echo_info "必要なツールの確認中..."
check_command docker
check_command kubectl
check_command az

# Docker イメージをビルド
echo_info "Docker イメージをビルド中..."
docker build -t product-catalog-api:latest ./src/backend/ProductCatalogApi
docker build -t product-catalog-frontend:latest ./src/frontend/product-catalog-ui

echo_info "ローカル開発環境のオプション:"
echo "1. Docker Compose で起動"
echo "2. Kubernetes (minikube/Docker Desktop) にデプロイ"
echo "3. Azure AKS にデプロイ"

read -p "選択してください (1-3): " choice

case $choice in
    1)
        echo_info "Docker Compose で起動中..."
        docker-compose up -d
        echo_info "✅ アプリケーションが起動しました!"
        echo "フロントエンド: http://localhost:3000"
        echo "API: http://localhost:5000"
        echo "停止するには: docker-compose down"
        ;;
    2)
        echo_info "Kubernetes にデプロイ中..."
        kubectl apply -f k8s/
        echo_info "✅ Kubernetes にデプロイしました!"
        echo "ポートフォワードを設定しています..."
        kubectl port-forward -n product-catalog service/product-catalog-frontend 3000:3000 &
        kubectl port-forward -n product-catalog service/product-catalog-api 5000:8080 &
        echo "フロントエンド: http://localhost:3000"
        echo "API: http://localhost:5000"
        ;;
    3)
        echo_info "Azure AKS デプロイの準備中..."
        if ! command -v azd &> /dev/null; then
            echo_error "Azure Developer CLI (azd) がインストールされていません。"
            echo "インストール方法: https://docs.microsoft.com/azure/developer/azure-developer-cli/install-azd"
            exit 1
        fi
        
        echo_info "Azure にログインしてください..."
        az login
        
        echo_info "azd でプロビジョニング中..."
        azd up
        
        echo_info "✅ Azure AKS にデプロイしました!"
        ;;
    *)
        echo_error "無効な選択です。"
        exit 1
        ;;
esac

echo_info "🎉 セットアップが完了しました!"
