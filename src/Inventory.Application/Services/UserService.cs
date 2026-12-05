using Inventory.Application.Abstractions;
using Inventory.Application.Common;
using Inventory.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Services;

public class UserService(IInventoryDbContext db) : IUserService
{
    public async Task<UserResponse> ChangeRoleAsync(
        int userId, UpdateUserRoleRequest request, int actingUserId, CancellationToken ct)
    {
        // Prevents the last admin from locking everyone out by demoting themselves.
        if (userId == actingUserId)
            throw new ConflictException("You cannot change your own role.");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
                   ?? throw new NotFoundException("User", userId);

        user.ChangeRole(request.Role);
        await db.SaveChangesAsync(ct);

        return user.ToResponse();
    }
}
