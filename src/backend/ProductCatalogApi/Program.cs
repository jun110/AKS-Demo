using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using ProductCatalogApi.Data;
using ProductCatalogApi.Repositories;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

// ActivitySource for custom telemetry
var activitySource = new ActivitySource("ProductCatalogApi");

// Add services to the container.
builder.Services.AddControllers();

// Azure Monitor OpenTelemetry
var appInsightsConnectionString = builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"];
Console.WriteLine($"Application Insights Connection String: {(string.IsNullOrEmpty(appInsightsConnectionString) ? "NOT FOUND" : "FOUND")}");

if (!string.IsNullOrEmpty(appInsightsConnectionString))
{
    Console.WriteLine("Configuring Azure Monitor OpenTelemetry...");
    builder.Services.AddOpenTelemetry().UseAzureMonitor(options =>
    {
        options.ConnectionString = appInsightsConnectionString;
    })
    .WithTracing(tracingBuilder =>
    {
        tracingBuilder.AddSource("ProductCatalogApi");
    });
    Console.WriteLine("Azure Monitor OpenTelemetry configured successfully");
}
else
{
    Console.WriteLine("WARNING: Application Insights connection string not found. Telemetry will not be sent.");
}

// ActivitySourceをサービスに登録
builder.Services.AddSingleton(activitySource);

// 環境変数によるデバッグモード判定
var useInMemoryData = builder.Configuration.GetValue<bool>("USE_INMEMORY_DATA", false) ||
                     Environment.GetEnvironmentVariable("USE_INMEMORY_DATA") == "true" ||
                     builder.Environment.IsDevelopment();

Console.WriteLine($"Debug Mode (In-Memory Data): {useInMemoryData}");

if (useInMemoryData)
{
    // デバッグ用: インメモリリポジトリを使用
    Console.WriteLine("Using In-Memory Product Repository for debugging");
    builder.Services.AddSingleton<IProductRepository, InMemoryProductRepository>();
}
else
{
    // 本番用: データベースを使用
    Console.WriteLine("Using Database Product Repository");

    // Entity Framework Core
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Host=localhost;Database=productcatalog;Username=postgres;Password=postgres";
    builder.Services.AddDbContext<ProductContext>(options =>
        options.UseNpgsql(connectionString));

    builder.Services.AddScoped<IProductRepository, ProductRepository>();
}

// キャッシュ設定
if (useInMemoryData)
{
    // デバッグ用: インメモリキャッシュを使用
    Console.WriteLine("Using In-Memory Distributed Cache for debugging");
    builder.Services.AddSingleton<IDistributedCache, ProductCatalogApi.Services.InMemoryDistributedCache>();
}
else
{
    // 本番用: Redis キャッシュを使用
    Console.WriteLine("Using Redis Distributed Cache");
    var redisConnectionString = builder.Configuration.GetConnectionString("Redis")
        ?? "localhost:6379";
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnectionString;
    });
}

// CORS設定 (フロントエンドからのアクセスを許可)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// ヘルスチェック（インメモリモードでは簡略化）
if (useInMemoryData)
{
    // デバッグ用: 基本的なヘルスチェックのみ
    builder.Services.AddHealthChecks();
}
else
{
    // 本番用: データベースとRedisのヘルスチェック
    var redisConnectionString = builder.Configuration.GetConnectionString("Redis")
        ?? "localhost:6379";

    builder.Services.AddHealthChecks()
        .AddDbContextCheck<ProductContext>()
        .AddRedis(redisConnectionString);
}

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// CORS有効化
app.UseCors("AllowAll");

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

// ヘルスチェックエンドポイント
app.MapHealthChecks("/health");

// データベース自動マイグレーション（インメモリモードでは不要）
if (!useInMemoryData)
{
    using (var scope = app.Services.CreateScope())
    {
        var context = scope.ServiceProvider.GetRequiredService<ProductContext>();
        context.Database.EnsureCreated();
    }
}

Console.WriteLine($"Application started. Debug Mode: {useInMemoryData}");
app.Run();
