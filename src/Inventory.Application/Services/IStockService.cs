using Inventory.Application.Common;
using Inventory.Application.DTOs;

namespace Inventory.Application.Services;

public interface IStockService
{
    Task<CreatedMovementResponse> RecordMovementAsync(CreateMovementRequest request, int userId, CancellationToken ct);
    Task<PagedResult<MovementResponse>> GetMovementsAsync(int productId, PagingQuery paging, CancellationToken ct);
}
