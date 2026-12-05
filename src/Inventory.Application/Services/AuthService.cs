using Inventory.Application.Abstractions;
using Inventory.Application.Common;
using Inventory.Application.DTOs;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Services;

public class AuthService(IInventoryDbContext db, IPasswordHasher hasher, ITokenService tokens) : IAuthService
{
    public async Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        var email = NormalizeEmail(request.Email);

        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("Email is already registered.");

        // Self-registration always creates a Viewer. Admins promote users afterwards.
        var user = new User(email, hasher.Hash(request.Password), UserRole.Viewer);
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        return user.ToResponse();
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var email = NormalizeEmail(request.Email);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

        // Same message for unknown email and wrong password so the API doesn't reveal which emails exist.
        if (user is null || !hasher.Verify(request.Password, user.PasswordHash))
            throw new AuthenticationFailedException("Invalid email or password.");

        return await IssueTokensAsync(user, ct);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var hash = tokens.HashRefreshToken(request.RefreshToken);

        var stored = await db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (stored is null)
            throw new AuthenticationFailedException("Invalid refresh token.");

        if (stored.RevokedAt is not null)
        {
            // A rotated/revoked token was presented again: assume it leaked and kill every session of this user.
            await RevokeAllAsync(stored.UserId, now, ct);
            throw new AuthenticationFailedException("Refresh token has been revoked.");
        }

        if (!stored.IsActive(now))
            throw new AuthenticationFailedException("Refresh token has expired.");

        var (rawToken, replacement) = tokens.CreateRefreshToken(stored.UserId);
        stored.Revoke(now, replacement.TokenHash);
        db.RefreshTokens.Add(replacement);
        await db.SaveChangesAsync(ct);

        return BuildResponse(stored.User, rawToken);
    }

    private async Task<AuthResponse> IssueTokensAsync(User user, CancellationToken ct)
    {
        var (rawToken, entity) = tokens.CreateRefreshToken(user.Id);
        db.RefreshTokens.Add(entity);
        await db.SaveChangesAsync(ct);

        return BuildResponse(user, rawToken);
    }

    private AuthResponse BuildResponse(User user, string rawRefreshToken)
    {
        var access = tokens.CreateAccessToken(user);

        return new AuthResponse
        {
            AccessToken = access.Value,
            AccessTokenExpiresAt = access.ExpiresAt,
            RefreshToken = rawRefreshToken,
            User = user.ToResponse()
        };
    }

    private Task RevokeAllAsync(int userId, DateTime now, CancellationToken ct) =>
        db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, (DateTime?)now), ct);

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
