using Inventory.Application.Common;
using Inventory.Application.DTOs;

namespace Inventory.Application.Services;

public interface IProductService
{
    Task<PagedResult<ProductResponse>> ListAsync(ProductQuery query, CancellationToken ct);
    Task<PagedResult<ProductResponse>> ListLowStockAsync(ProductQuery query, CancellationToken ct);
    Task<ProductResponse> GetAsync(int id, CancellationToken ct);
    Task<ProductResponse> CreateAsync(ProductRequest request, CancellationToken ct);
    Task<ProductResponse> UpdateAsync(int id, ProductRequest request, CancellationToken ct);
    Task DeleteAsync(int id, CancellationToken ct);
}
