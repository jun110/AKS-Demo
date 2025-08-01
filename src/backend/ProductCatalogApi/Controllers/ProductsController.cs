using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using ProductCatalogApi.Models;
using ProductCatalogApi.Repositories;
using System.Text.Json;
using System.Diagnostics;

namespace ProductCatalogApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductRepository _productRepository;
    private readonly IDistributedCache _cache;
    private readonly ILogger<ProductsController> _logger;
    private readonly ActivitySource _activitySource;
    private const int CacheExpirationMinutes = 30;

    public ProductsController(
        IProductRepository productRepository,
        IDistributedCache cache,
        ILogger<ProductsController> logger,
        ActivitySource activitySource)
    {
        _productRepository = productRepository;
        _cache = cache;
        _logger = logger;
        _activitySource = activitySource;
    }

    /// <summary>
    /// 全ての商品を取得
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Product>>> GetProducts()
    {
        using var activity = _activitySource.StartActivity("GetProducts");
        activity?.SetTag("operation", "get_all_products");

        const string cacheKey = "all_products";

        try
        {
            // キャッシュから取得を試行
            var cachedProducts = await _cache.GetStringAsync(cacheKey);
            if (!string.IsNullOrEmpty(cachedProducts))
            {
                _logger.LogInformation("Products retrieved from cache");
                activity?.SetTag("cache_hit", "true");
                var products = JsonSerializer.Deserialize<List<Product>>(cachedProducts);
                activity?.SetTag("product_count", products?.Count ?? 0);
                return Ok(products);
            }

            // Repositoryから取得
            activity?.SetTag("cache_hit", "false");
            var dbProducts = await _productRepository.GetAllAsync();
            var productList = dbProducts.ToList();
            activity?.SetTag("product_count", productList.Count);

            // キャッシュに保存
            var serializedProducts = JsonSerializer.Serialize(productList);
            var cacheOptions = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(CacheExpirationMinutes)
            };
            await _cache.SetStringAsync(cacheKey, serializedProducts, cacheOptions);

            _logger.LogInformation("Products retrieved from repository and cached");
            return Ok(productList);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving products");
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// IDで商品を取得
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<Product>> GetProduct(int id)
    {
        var cacheKey = $"product_{id}";

        try
        {
            // キャッシュから取得を試行
            var cachedProduct = await _cache.GetStringAsync(cacheKey);
            if (!string.IsNullOrEmpty(cachedProduct))
            {
                _logger.LogInformation("Product {ProductId} retrieved from cache", id);
                var product = JsonSerializer.Deserialize<Product>(cachedProduct);
                return Ok(product);
            }

            // Repositoryから取得
            var dbProduct = await _productRepository.GetByIdAsync(id);
            if (dbProduct == null)
            {
                return NotFound();
            }

            // キャッシュに保存
            var serializedProduct = JsonSerializer.Serialize(dbProduct);
            var cacheOptions = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(CacheExpirationMinutes)
            };
            await _cache.SetStringAsync(cacheKey, serializedProduct, cacheOptions);

            _logger.LogInformation("Product {ProductId} retrieved from repository and cached", id);
            return Ok(dbProduct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving product {ProductId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// カテゴリ別に商品を取得
    /// </summary>
    [HttpGet("category/{category}")]
    public async Task<ActionResult<IEnumerable<Product>>> GetProductsByCategory(string category)
    {
        var cacheKey = $"products_category_{category.ToLower()}";

        try
        {
            // キャッシュから取得を試行
            var cachedProducts = await _cache.GetStringAsync(cacheKey);
            if (!string.IsNullOrEmpty(cachedProducts))
            {
                _logger.LogInformation("Products for category {Category} retrieved from cache", category);
                var products = JsonSerializer.Deserialize<List<Product>>(cachedProducts);
                return Ok(products);
            }

            // Repositoryから取得
            var dbProducts = await _productRepository.GetByCategoryAsync(category);
            var productList = dbProducts.ToList();

            // キャッシュに保存
            var serializedProducts = JsonSerializer.Serialize(productList);
            var cacheOptions = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(CacheExpirationMinutes)
            };
            await _cache.SetStringAsync(cacheKey, serializedProducts, cacheOptions);

            _logger.LogInformation("Products for category {Category} retrieved from repository and cached", category);
            return Ok(productList);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving products for category {Category}", category);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// 商品を作成
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<Product>> CreateProduct(Product product)
    {
        try
        {
            var createdProduct = await _productRepository.CreateAsync(product);

            // 関連するキャッシュを削除
            await InvalidateRelatedCaches(createdProduct);

            _logger.LogInformation("Product {ProductId} created successfully", createdProduct.Id);
            return CreatedAtAction(nameof(GetProduct), new { id = createdProduct.Id }, createdProduct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while creating product");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// 商品を更新
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProduct(int id, Product product)
    {
        if (id != product.Id)
        {
            return BadRequest("ID mismatch");
        }

        try
        {
            var updatedProduct = await _productRepository.UpdateAsync(id, product);
            if (updatedProduct == null)
            {
                return NotFound();
            }

            // 関連するキャッシュを削除
            await InvalidateRelatedCaches(updatedProduct);

            _logger.LogInformation("Product {ProductId} updated successfully", id);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while updating product {ProductId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// 商品を削除
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        try
        {
            var success = await _productRepository.DeleteAsync(id);
            if (!success)
            {
                return NotFound();
            }

            // 全てのキャッシュを削除（カテゴリ不明のため）
            await InvalidateAllCaches();

            _logger.LogInformation("Product {ProductId} deleted successfully", id);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting product {ProductId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// 関連するキャッシュを無効化
    /// </summary>
    private async Task InvalidateRelatedCaches(Product product)
    {
        var keysToRemove = new[]
        {
            "all_products",
            $"product_{product.Id}",
            $"products_category_{product.Category.ToLower()}"
        };

        foreach (var key in keysToRemove)
        {
            await _cache.RemoveAsync(key);
        }
    }

    /// <summary>
    /// 全てのキャッシュを無効化
    /// </summary>
    private async Task InvalidateAllCaches()
    {
        // 簡単な実装として、よく使われるキーを削除
        var commonKeys = new[]
        {
            "all_products",
            "products_category_electronics",
            "products_category_books",
            "products_category_clothing"
        };

        foreach (var key in commonKeys)
        {
            await _cache.RemoveAsync(key);
        }
    }
}
