# Kubernetes サンプルアプリケーション

このプロジェクトは、Kubernetesの学習を目的としたマイクロサービス構成のサンプルアプリケーションです。Azure AKS (Azure Kubernetes Service) へのデプロイを想定しており、Kubernetesの主要な概念を実際に体験できるよう設計されています。

## 📋 アーキテクチャ

- **フロントエンド**: React + TypeScript（商品一覧表示）
- **バックエンドAPI**: .NET Core 8 Web API（商品管理）
- **データベース**: PostgreSQL
- **キャッシュ**: Redis
- **コンテナ化**: Docker
- **オーケストレーション**: Kubernetes
- **クラウド**: Azure AKS

## 🎯 学習できるKubernetesの概念

### 基本概念
- **Pod**: 最小のデプロイ単位
- **Deployment**: Pod の宣言的管理
- **Service**: Pod への安定したネットワークアクセス
- **ConfigMap**: 設定データの管理
- **Secret**: 機密データの管理
- **PersistentVolume/PersistentVolumeClaim**: データの永続化

### 高度な概念
- **Horizontal Pod Autoscaler (HPA)**: 自動スケーリング
- **Ingress**: 外部からのアクセス制御
- **Namespace**: リソースの分離
- **Resource Limits**: リソース制限
- **Health Checks**: ヘルスチェック (Liveness/Readiness Probe)
- **LoadBalancer**: クラウドプロバイダーの外部ロードバランサー
- **Multi-architecture**: 異なるCPUアーキテクチャ対応
- **Rolling Updates**: ゼロダウンタイムデプロイメント

### アプリケーション設計パターン
- **Repository Pattern**: データアクセス層の抽象化
- **Dependency Injection**: 依存性の注入とテスタビリティ
- **Environment-based Configuration**: 環境別設定管理
- **Distributed Caching**: 分散キャッシュ戦略
- **Debugging vs Production**: 開発・本番環境の分離

## � セキュリティベストプラクティス

### 機密情報の管理
```bash
# ❌ 絶対にしてはいけないこと
- .envファイルに実際の認証情報を記載してGitにコミット
- Kubernetesのシークレットファイルに実際の認証情報を記載してコミット
- Azure Application Insights、データベース、Redisの実際の接続文字列をハードコード

# ✅ 正しい方法
1. .env.templateを使用して設定例を提供
2. 実際の.envファイルは.gitignoreで除外
3. Kubernetesシークレットもテンプレートファイルとして管理
4. CI/CDパイプラインでAzure Key Vaultから機密情報を注入
```

### 環境設定ファイルの使用方法
```bash
# 開発環境の設定
cp .env.template .env
# .envファイルを編集して実際の認証情報を設定

# Kubernetesシークレットの設定
cp k8s-aks/app-insights-secret.yaml.template k8s-aks/app-insights-secret.yaml
# Base64エンコードした実際の接続文字列を設定
echo -n "YOUR_CONNECTION_STRING" | base64
```

### セキュリティチェックリスト
- [ ] .envファイルが.gitignoreに含まれている
- [ ] 実際の認証情報がソースコードにハードコードされていない
- [ ] Kubernetesシークレットファイルが実際の値でコミットされていない
- [ ] Azure Key Vaultが本番環境で使用されている
- [ ] Application Insightsキーがテンプレート化されている

## �🛠️ 前提条件

以下のツールがインストールされている必要があります：

### 必須ツール
```bash
# Docker Desktop (macOS/Windows)
# https://www.docker.com/products/docker-desktop

# Docker Buildx (マルチアーキテクチャ対応)
docker buildx create --use

# kubectl (Kubernetes CLI)
brew install kubectl

# Azure CLI
brew install azure-cli

# Azure Developer CLI (azd)
brew install azd
```

### 推奨ツール
```bash
# jq (JSON processor)
brew install jq

# k9s (Kubernetes CLI)
brew install k9s
```

## 🚀 クイックスタート

### Option 1: 自動セットアップ (推奨)

```bash
# makeを使用した自動セットアップ
make setup
```

または

```bash
# シェルスクリプトを使用
./setup.sh
```

### Option 2: Docker Compose (ローカル開発)

```bash
# Docker イメージをビルド
make build

# アプリケーションを起動
make docker-up

# アクセス
open http://localhost:3000
```

### Option 3: Kubernetes (ローカル)

```bash
# Kubernetes にデプロイ
make k8s-deploy

# ポートフォワードでアクセス
make k8s-port-forward

# ブラウザでアクセス
open http://localhost:3000
```

### Option 4: Azure AKS

```bash
# Azure にデプロイ
make azure-deploy

# Azure Portal でリソースを確認
az aks browse --resource-group <リソースグループ名> --name <AKSクラスター名>
```

## 📁 プロジェクト構造

```
k8s/
├── src/
│   ├── backend/               # .NET Core Web API
│   │   └── ProductCatalogApi/
│   │       ├── Controllers/   # API Controllers
│   │       ├── Models/        # Data Models
│   │       ├── Data/          # Entity Framework DbContext
│   │       └── Dockerfile     # API用Dockerfile
│   └── frontend/              # React フロントエンド
│       └── product-catalog-ui/
│           ├── src/           # React ソースコード
│           ├── public/        # 静的ファイル
│           ├── Dockerfile     # Frontend用Dockerfile
│           └── nginx.conf     # Nginx設定
├── k8s/                       # Kubernetes マニフェスト (ローカル)
│   ├── 01-namespace-configmap.yaml
│   ├── 02-secrets.yaml
│   ├── 03-persistent-volumes.yaml
│   ├── 04-postgres.yaml
│   ├── 05-redis.yaml
│   ├── 06-api.yaml
│   ├── 07-frontend.yaml
│   ├── 08-ingress.yaml
│   └── 09-hpa.yaml
├── k8s-aks/                   # Azure AKS用 Kubernetes マニフェスト
│   ├── postgres-deployment.yaml
│   ├── redis-deployment.yaml
│   ├── api-deployment.yaml
│   └── frontend-deployment.yaml
├── infra/                     # Azure インフラ (Bicep)
│   ├── main.bicep            # メインテンプレート
│   ├── main-resources.bicep  # リソース定義
│   └── main.parameters.json  # パラメータ
├── .github/workflows/         # CI/CD パイプライン (今後追加)
├── docker-compose.yml         # ローカル開発用
├── azure.yaml                 # Azure Developer CLI設定
├── Makefile                   # よく使うコマンド集
├── setup.sh                   # セットアップスクリプト
└── README.md                  # このファイル
```

## 🔧 よく使うコマンド

### 環境変数

#### Backend API デバッグ設定
```bash
# デバッグモード（データベース不要・インメモリデータ使用）
export USE_INMEMORY_DATA=true

# 本番モード（PostgreSQL・Redis使用）
export USE_INMEMORY_DATA=false
```

#### Application Insights 設定
```bash
# Application Insights 無効化（デバッグ時）
export APPLICATIONINSIGHTS_CONNECTION_STRING=""

# Application Insights 有効化（本番時）
export APPLICATIONINSIGHTS_CONNECTION_STRING="InstrumentationKey=your-key;IngestionEndpoint=https://..."
```

### Backend API ローカル実行

#### デバッグモード（推奨）
```bash
# データベース・Redis不要でデバッグ実行
cd src/backend/ProductCatalogApi
export USE_INMEMORY_DATA=true
dotnet run

# または Watch モード（ホットリロード）
export USE_INMEMORY_DATA=true
dotnet watch run

# VS Code デバッガー使用
# F5 → ".NET Core Launch (web) - Debug Mode" を選択
```

#### 本番モード
```bash
# PostgreSQL・Redis接続でフル機能実行
cd src/backend/ProductCatalogApi
export USE_INMEMORY_DATA=false
dotnet run
```

### Make コマンド

```bash
# ヘルプを表示
make help

# Docker イメージをビルド
make build

# Docker Compose で起動
make docker-up

# Docker Compose を停止
make docker-down

# Kubernetes にデプロイ
make k8s-deploy

# Kubernetes の状態を確認
make k8s-status

# Azure AKS にデプロイ
make azure-deploy

# クリーンアップ
make clean
```

### Azure AKS 専用コマンド

```bash
# マルチアーキテクチャ対応ビルド
docker buildx build --platform linux/amd64 -t <acr-name>.azurecr.io/<image-name>:<tag> .

# ACR にプッシュ
docker push <acr-name>.azurecr.io/<image-name>:<tag>

# AKS用マニフェストのデプロイ
kubectl apply -f k8s-aks/

# 外部IPの確認
kubectl get services -n product-catalog

# デプロイメントの再起動（新しいイメージを反映）
kubectl rollout restart deployment <deployment-name> -n product-catalog
```

### kubectl コマンド

```bash
# 全リソースの状態確認
kubectl get all -n product-catalog

# Pod の詳細確認
kubectl describe pod <pod-name> -n product-catalog

# ログを確認
kubectl logs -f deployment/product-catalog-api -n product-catalog

# Pod内でコマンド実行
kubectl exec -it <pod-name> -n product-catalog -- /bin/bash

# ポートフォワード
kubectl port-forward service/product-catalog-frontend 3000:3000 -n product-catalog
```

## 🌐 エンドポイント

### ローカル開発 (Docker Compose)
- **フロントエンド**: http://localhost:3000
- **API**: http://localhost:5000
- **API ドキュメント**: http://localhost:5000/swagger

### Kubernetes (ポートフォワード)
- **フロントエンド**: http://localhost:3000
- **API**: http://localhost:5000

### Azure AKS
- **フロントエンド**: LoadBalancer サービス経由でアクセス（例: http://[EXTERNAL-IP]/）
- **API**: LoadBalancer サービス経由でアクセス（例: http://[EXTERNAL-IP]:8080/api）
- **API ドキュメント**: http://[EXTERNAL-IP]:8080/swagger

> **注意**: EXTERNAL-IPは `kubectl get services -n product-catalog` で確認できます

## 🧪 API エンドポイント

```bash
# ヘルスチェック
GET /health

# 全商品取得
GET /api/products

# 商品詳細取得
GET /api/products/{id}

# カテゴリ別商品取得
GET /api/products/category/{category}

# 商品作成
POST /api/products

# 商品更新
PUT /api/products/{id}

# 商品削除
DELETE /api/products/{id}
```

## 🔍 トラブルシューティング

### よくある問題と解決方法

#### 1. Docker イメージがビルドできない
```bash
# Docker Desktop が起動しているか確認
docker info

# ディスク容量を確認
docker system df

# 不要なイメージ・コンテナを削除
docker system prune -af
```

#### 2. Kubernetes Pod が起動しない
```bash
# Pod の状態確認
kubectl get pods -n product-catalog

# Pod の詳細確認
kubectl describe pod <pod-name> -n product-catalog

# イベント確認
kubectl get events -n product-catalog --sort-by=.metadata.creationTimestamp
```

#### 3. データベースに接続できない
```bash
# PostgreSQL Pod の状態確認
kubectl get pod -l app.kubernetes.io/name=postgres -n product-catalog

# PostgreSQL ログ確認
kubectl logs -l app.kubernetes.io/name=postgres -n product-catalog

# デバッグモードでデータベース不要実行
export USE_INMEMORY_DATA=true
dotnet run
```

#### 4. Backend API の接続エラー
```bash
# Redis接続エラーの場合：デバッグモードを使用
export USE_INMEMORY_DATA=true
dotnet run

# 環境変数が正しく設定されているか確認
echo $USE_INMEMORY_DATA

# アプリケーション起動ログで設定確認
# 出力例：
# Debug Mode (In-Memory Data): True
# Using In-Memory Product Repository for debugging
# Using In-Memory Distributed Cache for debugging
```

#### 4. Azure デプロイでエラーが発生する
```bash
# Azure CLI でログイン状態確認
az account show

# サブスクリプション確認
az account list --output table

# リソースグループ確認
az group list --output table
```

#### 5. ImagePullBackOff エラー (AKS)
```bash
# Pod の詳細を確認
kubectl describe pod <pod-name> -n product-catalog

# アーキテクチャ不整合の解決: マルチアーキテクチャビルド
docker buildx build --platform linux/amd64 -t <image-name> .

# ACR認証の確認
az acr login --name <acr-name>
```

#### 6. React アプリの API 通信エラー
```bash
# 環境変数を確認
kubectl get configmap -n product-catalog

# フロントエンドの環境変数でAPI URLを設定
# ビルド時に外部IPを指定
docker buildx build --platform linux/amd64 \
  --build-arg REACT_APP_API_URL=http://[API-EXTERNAL-IP]:8080/api \
  -t <image-name> .
```

#### 7. PostgreSQL データディレクトリエラー
```bash
# PGDATA環境変数の設定確認
kubectl get deployment postgres -n product-catalog -o yaml | grep PGDATA

# PostgreSQL Podのログ確認
kubectl logs -l app.kubernetes.io/name=postgres -n product-catalog
```

## 📚 学習リソース

### Kubernetes 公式ドキュメント
- [Kubernetes Documentation](https://kubernetes.io/docs/)
- [Kubernetes Concepts](https://kubernetes.io/docs/concepts/)

### Azure AKS ドキュメント
- [Azure Kubernetes Service (AKS)](https://docs.microsoft.com/azure/aks/)
- [AKS Tutorial](https://docs.microsoft.com/azure/aks/tutorial-kubernetes-prepare-app)

### .NET Core & React
- [.NET Documentation](https://docs.microsoft.com/dotnet/)
- [React Documentation](https://reactjs.org/docs/)

## 🤝 コントリビューション

1. このリポジトリをフォーク
2. フィーチャーブランチを作成 (`git checkout -b feature/amazing-feature`)
3. 変更をコミット (`git commit -m 'Add some amazing feature'`)
4. ブランチにプッシュ (`git push origin feature/amazing-feature`)
5. プルリクエストを作成

## 📄 ライセンス

このプロジェクトは MIT ライセンスの下で公開されています。詳細は [LICENSE](LICENSE) ファイルを参照してください。

## 🆘 サポート

質問や問題がある場合は、以下の方法でサポートを受けることができます：

1. [Issues](https://github.com/yourusername/k8s-demo/issues) でバグレポートや機能リクエストを作成
2. [Discussions](https://github.com/yourusername/k8s-demo/discussions) で質問や議論
3. [Wiki](https://github.com/yourusername/k8s-demo/wiki) でドキュメントを確認

---

**Happy Learning! 🎉**

このサンプルアプリケーションで、Kubernetesの基本から高度な概念まで学習し、実際のプロダクション環境で活用できるスキルを身につけましょう！
