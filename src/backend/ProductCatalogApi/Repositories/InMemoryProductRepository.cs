using ProductCatalogApi.Models;

namespace ProductCatalogApi.Repositories;

public class InMemoryProductRepository : IProductRepository
{
    private readonly List<Product> _products;
    private int _nextId = 4;

    public InMemoryProductRepository()
    {
        _products = new List<Product>
        {
            new Product
            {
                Id = 1,
                Name = "ノートパソコン",
                Description = "高性能なノートパソコン（デバッグ用データ）",
                Price = 89999,
                Category = "Electronics",
                IsAvailable = true,
                CreatedAt = DateTime.UtcNow.AddDays(-10),
                UpdatedAt = DateTime.UtcNow.AddDays(-5)
            },
            new Product
            {
                Id = 2,
                Name = "ワイヤレスマウス",
                Description = "エルゴノミクスデザインのワイヤレスマウス（デバッグ用データ）",
                Price = 2999,
                Category = "Electronics",
                IsAvailable = true,
                CreatedAt = DateTime.UtcNow.AddDays(-8),
                UpdatedAt = DateTime.UtcNow.AddDays(-3)
            },
            new Product
            {
                Id = 3,
                Name = "プログラミング書籍",
                Description = "Kubernetesの入門書（デバッグ用データ）",
                Price = 3500,
                Category = "Books",
                IsAvailable = true,
                CreatedAt = DateTime.UtcNow.AddDays(-6),
                UpdatedAt = DateTime.UtcNow.AddDays(-2)
            }
        };
    }

    public async Task<IEnumerable<Product>> GetAllAsync()
    {
        await Task.Delay(100); // データベースアクセスの遅延をシミュレート
        return _products.Where(p => p.IsAvailable).OrderBy(p => p.Name);
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        await Task.Delay(50); // データベースアクセスの遅延をシミュレート
        return _products.FirstOrDefault(p => p.Id == id && p.IsAvailable);
    }

    public async Task<IEnumerable<Product>> GetByCategoryAsync(string category)
    {
        await Task.Delay(80); // データベースアクセスの遅延をシミュレート
        return _products
            .Where(p => p.Category == category && p.IsAvailable)
            .OrderBy(p => p.Name);
    }

    public async Task<Product> CreateAsync(Product product)
    {
        await Task.Delay(100); // データベースアクセスの遅延をシミュレート

        product.Id = _nextId++;
        product.CreatedAt = DateTime.UtcNow;
        product.UpdatedAt = DateTime.UtcNow;

        _products.Add(product);
        return product;
    }

    public async Task<Product?> UpdateAsync(int id, Product product)
    {
        await Task.Delay(100); // データベースアクセスの遅延をシミュレート

        var existingProduct = _products.FirstOrDefault(p => p.Id == id);
        if (existingProduct == null)
            return null;

        existingProduct.Name = product.Name;
        existingProduct.Description = product.Description;
        existingProduct.Price = product.Price;
        existingProduct.Category = product.Category;
        existingProduct.IsAvailable = product.IsAvailable;
        existingProduct.UpdatedAt = DateTime.UtcNow;

        return existingProduct;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await Task.Delay(80); // データベースアクセスの遅延をシミュレート

        var product = _products.FirstOrDefault(p => p.Id == id);
        if (product == null)
            return false;

        _products.Remove(product);
        return true;
    }
}
