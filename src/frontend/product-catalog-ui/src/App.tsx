import React, { useState, useEffect, useCallback } from 'react';
import './App.css';
import appInsights from './services/AppInsights';

// Application Insightsを初期化
appInsights.initialize();

// ページビューを追跡
appInsights.trackPageView('Product Catalog', window.location.href, {
  timestamp: new Date().toISOString(),
  userAgent: navigator.userAgent
});

interface Product {
  id: number;
  name: string;
  description: string;
  price: number;
  category: string;
  isAvailable: boolean;
  createdAt: string;
  updatedAt: string;
}

function App() {
  const [products, setProducts] = useState<Product[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [selectedCategory, setSelectedCategory] = useState<string>('all');

  // APIのベースURL（環境変数から取得、フォールバックあり）
  const API_BASE_URL = process.env.REACT_APP_API_URL || 'http://localhost:5000/api';

  const fetchProducts = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);

      const url = selectedCategory === 'all'
        ? `${API_BASE_URL}/products`
        : `${API_BASE_URL}/products/category/${selectedCategory}`;

      // Application Insights: API呼び出し開始を記録
      appInsights.trackEvent('ProductFetch_Started', {
        category: selectedCategory,
        url: url
      });

      const response = await fetch(url);

      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }

      const data = await response.json();
      setProducts(data);

      // Application Insights: 成功を記録
      appInsights.trackEvent('ProductFetch_Success', {
        category: selectedCategory,
        productCount: data.length
      });
      appInsights.trackMetric('ProductCount', data.length, { category: selectedCategory });

    } catch (err) {
      setError(err instanceof Error ? err.message : '商品の取得に失敗しました');
      console.error('Error fetching products:', err);

      // Application Insights: エラーを記録
      appInsights.trackException(err instanceof Error ? err : new Error('商品の取得に失敗しました'), {
        category: selectedCategory,
        url: `${API_BASE_URL}/products`
      });
      appInsights.trackEvent('ProductFetch_Error', {
        category: selectedCategory,
        error: err instanceof Error ? err.message : '商品の取得に失敗しました'
      });
    } finally {
      setLoading(false);
    }
  }, [selectedCategory, API_BASE_URL]);

  useEffect(() => {
    fetchProducts();
  }, [fetchProducts]);

  const categories = ['all', 'Electronics', 'Books'];

  if (loading) {
    return (
      <div className="App">
        <div className="loading">
          <div className="spinner"></div>
          <p>商品を読み込み中...</p>
        </div>
      </div>
    );
  }

  if (error) {
    return (
      <div className="App">
        <div className="error">
          <h2>エラーが発生しました</h2>
          <p>{error}</p>
          <button onClick={fetchProducts} className="retry-button">
            再試行
          </button>
        </div>
      </div>
    );
  }

  return (
    <div className="App">
      <header className="App-header">
        <h1>🛍️ 商品カタログ</h1>
        <p>Kubernetes デモアプリケーション</p>
        <button
          onClick={() => {
            console.log('Testing Application Insights...');
            console.log('Environment check:');
            console.log('REACT_APP_APPLICATIONINSIGHTS_CONNECTION_STRING:', process.env.REACT_APP_APPLICATIONINSIGHTS_CONNECTION_STRING);
            console.log('AppInsights initialized:', appInsights.getInitializationStatus());

            appInsights.trackEvent('ManualTest', {
              timestamp: new Date().toISOString(),
              testType: 'manual'
            });
            alert('テストイベントを送信しました。ブラウザのコンソールを確認してください。');
          }}
          style={{
            marginTop: '10px',
            padding: '5px 10px',
            backgroundColor: '#007acc',
            color: 'white',
            border: 'none',
            borderRadius: '4px',
            cursor: 'pointer'
          }}
        >
          📊 Application Insights テスト
        </button>
      </header>

      <main className="main-content">
        <div className="filter-section">
          <h2>カテゴリで絞り込み</h2>
          <div className="category-buttons">
            {categories.map(category => (
              <button
                key={category}
                className={`category-button ${selectedCategory === category ? 'active' : ''}`}
                onClick={() => {
                  // Application Insights: カテゴリ変更を記録
                  appInsights.trackEvent('CategorySelected', {
                    selectedCategory: category,
                    previousCategory: selectedCategory
                  });
                  setSelectedCategory(category);
                }}
              >
                {category === 'all' ? '全て' : category}
              </button>
            ))}
          </div>
        </div>

        <div className="products-section">
          <h2>商品一覧 ({products.length}件)</h2>
          {products.length === 0 ? (
            <div className="no-products">
              <p>商品が見つかりませんでした</p>
            </div>
          ) : (
            <div className="products-grid">
              {products.map(product => (
                <div key={product.id} className="product-card">
                  <div className="product-header">
                    <h3>{product.name}</h3>
                    <span className={`availability ${product.isAvailable ? 'available' : 'unavailable'}`}>
                      {product.isAvailable ? '在庫あり' : '在庫なし'}
                    </span>
                  </div>
                  <p className="product-description">{product.description}</p>
                  <div className="product-details">
                    <span className="price">¥{product.price.toLocaleString()}</span>
                    <span className="category">{product.category}</span>
                  </div>
                  <div className="product-meta">
                    <small>ID: {product.id}</small>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>

        <div className="api-info">
          <h3>📡 API情報</h3>
          <p>接続先: {API_BASE_URL}</p>
          <div className="health-check">
            <button
              onClick={() => window.open(`${API_BASE_URL}/products/health`, '_blank')}
              className="health-button"
            >
              ヘルスチェック
            </button>
          </div>
        </div>
      </main>

      <footer className="footer">
        <p>Kubernetes学習用サンプルアプリケーション</p>
        <p>フロントエンド: React + TypeScript | バックエンド: .NET Core Web API</p>
      </footer>
    </div>
  );
}

export default App;
