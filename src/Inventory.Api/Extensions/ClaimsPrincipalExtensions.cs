using System.Security.Claims;

namespace Inventory.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var sub = user.FindFirstValue("sub");
        return int.TryParse(sub, out var id)
            ? id
            : throw new InvalidOperationException("Authenticated user has no valid 'sub' claim.");
    }
}
