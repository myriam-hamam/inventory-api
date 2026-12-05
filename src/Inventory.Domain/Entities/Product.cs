namespace Inventory.Domain.Entities;

public class Product
{
    private Product() { }

    public Product(string sku, string name, decimal price, int reorderLevel, int categoryId, int supplierId)
    {
        Sku = sku;
        Name = name;
        Price = price;
        ReorderLevel = reorderLevel;
        CategoryId = categoryId;
        SupplierId = supplierId;
        CreatedAt = UpdatedAt = DateTime.UtcNow;
    }

    public int Id { get; private set; }
    public string Sku { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public decimal Price { get; private set; }
    public int ReorderLevel { get; private set; }
    public int CategoryId { get; private set; }
    public Category Category { get; private set; } = null!;
    public int SupplierId { get; private set; }
    public Supplier Supplier { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public void Update(string sku, string name, decimal price, int reorderLevel, int categoryId, int supplierId)
    {
        Sku = sku;
        Name = name;
        Price = price;
        ReorderLevel = reorderLevel;
        CategoryId = categoryId;
        SupplierId = supplierId;
        UpdatedAt = DateTime.UtcNow;
    }
}
