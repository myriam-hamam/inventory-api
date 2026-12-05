using System.Linq.Expressions;
using Inventory.Application.DTOs;
using Inventory.Domain.Entities;

namespace Inventory.Application.Services;

internal static class Mappings
{
    public static UserResponse ToResponse(this User user) => new()
    {
        Id = user.Id,
        Email = user.Email,
        Role = user.Role,
        CreatedAt = user.CreatedAt
    };

    public static CategoryResponse ToResponse(this Category category) => new()
    {
        Id = category.Id,
        Name = category.Name
    };

    public static SupplierResponse ToResponse(this Supplier supplier) => new()
    {
        Id = supplier.Id,
        Name = supplier.Name,
        Phone = supplier.Phone,
        Email = supplier.Email
    };

    public static Expression<Func<StockMovement, MovementResponse>> MovementProjection => m => new MovementResponse
    {
        Id = m.Id,
        ProductId = m.ProductId,
        Type = m.Type,
        Quantity = m.Quantity,
        Delta = m.Delta,
        Reason = m.Reason,
        UserId = m.UserId,
        CreatedAt = m.CreatedAt
    };
}
