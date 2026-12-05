using Inventory.Application.Abstractions;
using Inventory.Application.Common;
using Inventory.Application.DTOs;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Services;

public class CategoryService(IInventoryDbContext db) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryResponse>> ListAsync(CancellationToken ct) =>
        await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse { Id = c.Id, Name = c.Name })
            .ToListAsync(ct);

    public async Task<CategoryResponse> GetAsync(int id, CancellationToken ct) =>
        (await FindAsync(id, ct)).ToResponse();

    public async Task<CategoryResponse> CreateAsync(CategoryRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        await EnsureNameIsFreeAsync(name, excludeId: null, ct);

        var category = new Category(name);
        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);

        return category.ToResponse();
    }

    public async Task<CategoryResponse> UpdateAsync(int id, CategoryRequest request, CancellationToken ct)
    {
        var category = await FindAsync(id, ct);
        var name = request.Name.Trim();
        await EnsureNameIsFreeAsync(name, excludeId: id, ct);

        category.Rename(name);
        await db.SaveChangesAsync(ct);

        return category.ToResponse();
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var category = await FindAsync(id, ct);

        if (await db.Products.AnyAsync(p => p.CategoryId == id, ct))
            throw new ConflictException("Category is used by products and cannot be deleted.");

        db.Categories.Remove(category);
        await db.SaveChangesAsync(ct);
    }

    private async Task<Category> FindAsync(int id, CancellationToken ct) =>
        await db.Categories.FirstOrDefaultAsync(c => c.Id == id, ct)
        ?? throw new NotFoundException("Category", id);

    private async Task EnsureNameIsFreeAsync(string name, int? excludeId, CancellationToken ct)
    {
        if (await db.Categories.AnyAsync(c => c.Name == name && c.Id != excludeId, ct))
            throw new ConflictException($"A category named '{name}' already exists.");
    }
}
