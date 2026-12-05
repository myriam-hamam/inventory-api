using Inventory.Application.DTOs;

namespace Inventory.Application.Services;

public interface ISupplierService
{
    Task<IReadOnlyList<SupplierResponse>> ListAsync(CancellationToken ct);
    Task<SupplierResponse> GetAsync(int id, CancellationToken ct);
    Task<SupplierResponse> CreateAsync(SupplierRequest request, CancellationToken ct);
    Task<SupplierResponse> UpdateAsync(int id, SupplierRequest request, CancellationToken ct);
    Task DeleteAsync(int id, CancellationToken ct);
}
