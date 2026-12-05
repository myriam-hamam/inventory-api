using Inventory.Application.Abstractions;
using Inventory.Application.Common;
using Inventory.Application.DTOs;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Services;

public class StockService(IInventoryDbContext db) : IStockService
{
    public async Task<CreatedMovementResponse> RecordMovementAsync(
        CreateMovementRequest request, int userId, CancellationToken ct)
    {
        await using var transaction = await db.BeginTransactionAsync(ct);

        // Concurrency strategy: lock the product row for the whole transaction. Two requests for the
        // same product queue up here, so the second one reads the stock only after the first committed
        // and can't both pass the "enough stock" check against the same balance.
        if (!await db.LockProductAsync(request.ProductId, ct))
            throw new NotFoundException("Product", request.ProductId);

        var currentStock = await db.StockMovements
            .Where(m => m.ProductId == request.ProductId)
            .SumAsync(m => (int?)m.Delta, ct) ?? 0;

        // Throws InsufficientStockException (409) when an Out would take the balance below zero.
        var movement = StockMovement.Create(
            request.ProductId, request.Type, request.Quantity, request.Reason.Trim(), userId, currentStock);

        db.StockMovements.Add(movement);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new CreatedMovementResponse
        {
            Id = movement.Id,
            ProductId = movement.ProductId,
            Type = movement.Type,
            Quantity = movement.Quantity,
            Delta = movement.Delta,
            Reason = movement.Reason,
            UserId = movement.UserId,
            CreatedAt = movement.CreatedAt,
            CurrentStock = currentStock + movement.Delta
        };
    }

    public async Task<PagedResult<MovementResponse>> GetMovementsAsync(
        int productId, PagingQuery paging, CancellationToken ct)
    {
        if (!await db.Products.AnyAsync(p => p.Id == productId, ct))
            throw new NotFoundException("Product", productId);

        var movements = db.StockMovements
            .AsNoTracking()
            .Where(m => m.ProductId == productId)
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.Id);

        var total = await movements.CountAsync(ct);
        var items = await movements
            .Skip((paging.Page - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .Select(Mappings.MovementProjection)
            .ToListAsync(ct);

        return new PagedResult<MovementResponse>
        {
            Items = items,
            Page = paging.Page,
            PageSize = paging.PageSize,
            TotalCount = total
        };
    }
}
