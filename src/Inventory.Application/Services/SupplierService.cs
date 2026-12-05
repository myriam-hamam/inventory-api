using Inventory.Application.Abstractions;
using Inventory.Application.Common;
using Inventory.Application.DTOs;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Services;

public class SupplierService(IInventoryDbContext db) : ISupplierService
{
    public async Task<IReadOnlyList<SupplierResponse>> ListAsync(CancellationToken ct) =>
        await db.Suppliers
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new SupplierResponse { Id = s.Id, Name = s.Name, Phone = s.Phone, Email = s.Email })
            .ToListAsync(ct);

    public async Task<SupplierResponse> GetAsync(int id, CancellationToken ct) =>
        (await FindAsync(id, ct)).ToResponse();

    public async Task<SupplierResponse> CreateAsync(SupplierRequest request, CancellationToken ct)
    {
        var supplier = new Supplier(request.Name.Trim(), Clean(request.Phone), Clean(request.Email));
        db.Suppliers.Add(supplier);
        await db.SaveChangesAsync(ct);

        return supplier.ToResponse();
    }

    public async Task<SupplierResponse> UpdateAsync(int id, SupplierRequest request, CancellationToken ct)
    {
        var supplier = await FindAsync(id, ct);
        supplier.Update(request.Name.Trim(), Clean(request.Phone), Clean(request.Email));
        await db.SaveChangesAsync(ct);

        return supplier.ToResponse();
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var supplier = await FindAsync(id, ct);

        if (await db.Products.AnyAsync(p => p.SupplierId == id, ct))
            throw new ConflictException("Supplier is used by products and cannot be deleted.");

        db.Suppliers.Remove(supplier);
        await db.SaveChangesAsync(ct);
    }

    private async Task<Supplier> FindAsync(int id, CancellationToken ct) =>
        await db.Suppliers.FirstOrDefaultAsync(s => s.Id == id, ct)
        ?? throw new NotFoundException("Supplier", id);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
