using Inventory.Domain.Rules;

namespace Inventory.Application.DTOs;

public class ProductRequest
{
    /// <example>BEV-COLA-330</example>
    public string Sku { get; set; } = string.Empty;

    /// <example>Cola 330ml can</example>
    public string Name { get; set; } = string.Empty;

    /// <example>12.50</example>
    public decimal Price { get; set; }

    /// <example>20</example>
    public int ReorderLevel { get; set; }

    /// <example>1</example>
    public int CategoryId { get; set; }

    /// <example>1</example>
    public int SupplierId { get; set; }
}

public class ProductResponse
{
    public int Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int ReorderLevel { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;

    /// <summary>Calculated from the stock movement ledger.</summary>
    public int CurrentStock { get; set; }

    public bool IsLowStock => StockRules.IsLowStock(CurrentStock, ReorderLevel);
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class PagingQuery
{
    /// <summary>1-based page number.</summary>
    public int Page { get; set; } = 1;

    /// <summary>Items per page (1-100).</summary>
    public int PageSize { get; set; } = 20;
}

public class ProductQuery : PagingQuery
{
    /// <summary>Case-insensitive match on name or SKU.</summary>
    public string? Search { get; set; }

    public int? CategoryId { get; set; }
    public int? SupplierId { get; set; }

    /// <summary>One of: name, sku, price, stock, created. Defaults to name.</summary>
    public string? SortBy { get; set; }

    public bool Descending { get; set; }
}
