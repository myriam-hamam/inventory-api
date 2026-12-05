using Inventory.Domain.Entities;

namespace Inventory.Application.Abstractions;

public record AccessToken(string Value, DateTime ExpiresAt);

public interface ITokenService
{
    AccessToken CreateAccessToken(User user);

    /// <summary>Returns the raw token (sent to the client) and the entity holding only its hash.</summary>
    (string RawToken, RefreshToken Entity) CreateRefreshToken(int userId);

    string HashRefreshToken(string rawToken);
}
