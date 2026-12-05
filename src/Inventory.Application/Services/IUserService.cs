using Inventory.Application.DTOs;

namespace Inventory.Application.Services;

public interface IUserService
{
    Task<UserResponse> ChangeRoleAsync(int userId, UpdateUserRoleRequest request, int actingUserId, CancellationToken ct);
}
