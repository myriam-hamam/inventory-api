using Inventory.Application.DTOs;

namespace Inventory.Application.Services;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryResponse>> ListAsync(CancellationToken ct);
    Task<CategoryResponse> GetAsync(int id, CancellationToken ct);
    Task<CategoryResponse> CreateAsync(CategoryRequest request, CancellationToken ct);
    Task<CategoryResponse> UpdateAsync(int id, CategoryRequest request, CancellationToken ct);
    Task DeleteAsync(int id, CancellationToken ct);
}
