import { ApplicationInsights } from '@microsoft/applicationinsights-web';
import { ReactPlugin } from '@microsoft/applicationinsights-react-js';

class AppInsightsService {
    private appInsights: ApplicationInsights | null = null;
    private reactPlugin: ReactPlugin | null = null;
    private isInitialized: boolean = false;

    initialize(): void {
        if (this.isInitialized) {
            console.log('Application Insights already initialized');
            return;
        }

        const connectionString = process.env.REACT_APP_APPLICATIONINSIGHTS_CONNECTION_STRING;
        console.log('Application Insights connection string:', connectionString ? 'Found' : 'Not found');

        if (!connectionString) {
            console.warn('Application Insights connection string not found in environment variables');
            return;
        }

        this.reactPlugin = new ReactPlugin();
        console.log('ReactPlugin created');

        const appInsights = new ApplicationInsights({
            config: {
                connectionString: connectionString,
                enableAutoRouteTracking: true, // React Router の自動追跡
                enableCorsCorrelation: true, // CORS 相関を有効にする
                enableRequestHeaderTracking: true,
                enableResponseHeaderTracking: true,
                extensions: [this.reactPlugin],
                disableTelemetry: false, // テレメトリを有効にする
                enableDebug: true, // デバッグモードを有効にする
            }
        });

        appInsights.loadAppInsights();
        this.appInsights = appInsights;
        this.isInitialized = true;
        console.log('Application Insights initialized successfully');
    }

    // 初期化状態を確認するメソッド
    getInitializationStatus(): boolean {
        return this.isInitialized;
    }

    // カスタムイベントを記録
    trackEvent(name: string, properties?: { [key: string]: any }) {
        console.log('Tracking event:', name, properties);
        if (this.appInsights) {
            this.appInsights.trackEvent({ name, properties });
            console.log('Event tracked successfully');
        } else {
            console.warn('Application Insights not initialized, cannot track event');
        }
    }

    // カスタムメトリクスを記録
    trackMetric(name: string, average: number, properties?: { [key: string]: any }) {
        console.log('Tracking metric:', name, average, properties);
        if (this.appInsights) {
            this.appInsights.trackMetric({ name, average }, properties);
            console.log('Metric tracked successfully');
        } else {
            console.warn('Application Insights not initialized, cannot track metric');
        }
    }

    // ページビューを記録
    trackPageView(name?: string, url?: string, properties?: { [key: string]: any }) {
        console.log('Tracking page view:', name, url, properties);
        if (this.appInsights) {
            this.appInsights.trackPageView({ name, uri: url, properties });
            console.log('Page view tracked successfully');
        } else {
            console.warn('Application Insights not initialized, cannot track page view');
        }
    }

    // 例外を記録
    trackException(exception: Error, properties?: { [key: string]: any }) {
        console.log('Tracking exception:', exception.message, properties);
        if (this.appInsights) {
            this.appInsights.trackException({ exception, properties });
            console.log('Exception tracked successfully');
        } else {
            console.warn('Application Insights not initialized, cannot track exception');
        }
    }

    getAppInsights(): ApplicationInsights | null {
        return this.appInsights;
    }

    getReactPlugin(): ReactPlugin | null {
        return this.reactPlugin;
    }
}

export const appInsights = new AppInsightsService();
export default appInsights;
