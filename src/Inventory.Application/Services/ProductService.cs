using Inventory.Application.Abstractions;
using Inventory.Application.Common;
using Inventory.Application.DTOs;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Services;

public class ProductService(IInventoryDbContext db) : IProductService
{
    public Task<PagedResult<ProductResponse>> ListAsync(ProductQuery query, CancellationToken ct) =>
        SearchAsync(query, lowStockOnly: false, ct);

    public Task<PagedResult<ProductResponse>> ListLowStockAsync(ProductQuery query, CancellationToken ct) =>
        SearchAsync(query, lowStockOnly: true, ct);

    public async Task<ProductResponse> GetAsync(int id, CancellationToken ct) =>
        await ProductsWithStock().FirstOrDefaultAsync(p => p.Id == id, ct)
        ?? throw new NotFoundException("Product", id);

    public async Task<ProductResponse> CreateAsync(ProductRequest request, CancellationToken ct)
    {
        var sku = NormalizeSku(request.Sku);
        await EnsureReferencesExistAsync(request, ct);
        await EnsureSkuIsFreeAsync(sku, excludeId: null, ct);

        var product = new Product(
            sku, request.Name.Trim(), request.Price, request.ReorderLevel, request.CategoryId, request.SupplierId);
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);

        return await GetAsync(product.Id, ct);
    }

    public async Task<ProductResponse> UpdateAsync(int id, ProductRequest request, CancellationToken ct)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, ct)
                      ?? throw new NotFoundException("Product", id);

        var sku = NormalizeSku(request.Sku);
        await EnsureReferencesExistAsync(request, ct);
        await EnsureSkuIsFreeAsync(sku, excludeId: id, ct);

        product.Update(
            sku, request.Name.Trim(), request.Price, request.ReorderLevel, request.CategoryId, request.SupplierId);
        await db.SaveChangesAsync(ct);

        return await GetAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, ct)
                      ?? throw new NotFoundException("Product", id);

        // The ledger is the audit trail, so a product that has movements is never deleted.
        if (await db.StockMovements.AnyAsync(m => m.ProductId == id, ct))
            throw new ConflictException("Product has stock history and cannot be deleted.");

        db.Products.Remove(product);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Products joined with their stock, computed in SQL as SUM(Delta) over the ledger.</summary>
    private IQueryable<ProductResponse> ProductsWithStock() =>
        db.Products.AsNoTracking().Select(p => new ProductResponse
        {
            Id = p.Id,
            Sku = p.Sku,
            Name = p.Name,
            Price = p.Price,
            ReorderLevel = p.ReorderLevel,
            CategoryId = p.CategoryId,
            CategoryName = p.Category.Name,
            SupplierId = p.SupplierId,
            SupplierName = p.Supplier.Name,
            CurrentStock = db.StockMovements
                .Where(m => m.ProductId == p.Id)
                .Sum(m => (int?)m.Delta) ?? 0,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        });

    private async Task<PagedResult<ProductResponse>> SearchAsync(
        ProductQuery query, bool lowStockOnly, CancellationToken ct)
    {
        var products = ProductsWithStock();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            products = products.Where(p => p.Name.ToLower().Contains(term) || p.Sku.ToLower().Contains(term));
        }

        if (query.CategoryId is { } categoryId)
            products = products.Where(p => p.CategoryId == categoryId);

        if (query.SupplierId is { } supplierId)
            products = products.Where(p => p.SupplierId == supplierId);

        // Same rule as StockRules.IsLowStock; written inline because it has to be translated to SQL.
        if (lowStockOnly)
            products = products.Where(p => p.CurrentStock <= p.ReorderLevel);

        // Low-stock reports default to the most urgent products first.
        var sortBy = query.SortBy ?? (lowStockOnly ? "stock" : "name");
        var sorted = ApplySort(products, sortBy, query.Descending);

        var total = await sorted.CountAsync(ct);
        var items = await sorted
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return new PagedResult<ProductResponse>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    private static IOrderedQueryable<ProductResponse> ApplySort(
        IQueryable<ProductResponse> products, string sortBy, bool descending)
    {
        var sorted = sortBy.ToLowerInvariant() switch
        {
            "sku" => descending ? products.OrderByDescending(p => p.Sku) : products.OrderBy(p => p.Sku),
            "price" => descending ? products.OrderByDescending(p => p.Price) : products.OrderBy(p => p.Price),
            "stock" => descending ? products.OrderByDescending(p => p.CurrentStock) : products.OrderBy(p => p.CurrentStock),
            "created" => descending ? products.OrderByDescending(p => p.CreatedAt) : products.OrderBy(p => p.CreatedAt),
            _ => descending ? products.OrderByDescending(p => p.Name) : products.OrderBy(p => p.Name)
        };

        // Id as a tie-breaker keeps pages stable.
        return sorted.ThenBy(p => p.Id);
    }

    private async Task EnsureReferencesExistAsync(ProductRequest request, CancellationToken ct)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId, ct))
            throw new BadRequestException($"Category {request.CategoryId} does not exist.");

        if (!await db.Suppliers.AnyAsync(s => s.Id == request.SupplierId, ct))
            throw new BadRequestException($"Supplier {request.SupplierId} does not exist.");
    }

    private async Task EnsureSkuIsFreeAsync(string sku, int? excludeId, CancellationToken ct)
    {
        if (await db.Products.AnyAsync(p => p.Sku == sku && p.Id != excludeId, ct))
            throw new ConflictException($"SKU '{sku}' is already in use.");
    }

    private static string NormalizeSku(string sku) => sku.Trim().ToUpperInvariant();
}
