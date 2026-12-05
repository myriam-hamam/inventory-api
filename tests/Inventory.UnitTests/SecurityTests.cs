using System.IdentityModel.Tokens.Jwt;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Infrastructure.Security;
using Microsoft.Extensions.Options;

namespace Inventory.UnitTests;

public class SecurityTests
{
    private static JwtTokenService CreateTokenService() => new(Options.Create(new JwtOptions
    {
        Secret = "unit-test-secret-that-is-long-enough-0123456789"
    }));

    [Fact]
    public void Password_hash_verifies_only_the_original_password()
    {
        var hasher = new Pbkdf2PasswordHasher();

        var hash = hasher.Hash("Correct-Horse-1");

        Assert.True(hasher.Verify("Correct-Horse-1", hash));
        Assert.False(hasher.Verify("correct-horse-1", hash));
    }

    [Fact]
    public void Hashing_the_same_password_twice_gives_different_hashes()
    {
        var hasher = new Pbkdf2PasswordHasher();

        Assert.NotEqual(hasher.Hash("Same-Password-1"), hasher.Hash("Same-Password-1"));
    }

    [Fact]
    public void Verify_returns_false_for_a_malformed_hash()
    {
        Assert.False(new Pbkdf2PasswordHasher().Verify("anything", "not-a-valid-hash"));
    }

    [Fact]
    public void Access_token_carries_subject_email_and_role()
    {
        var user = new User("staff@example.com", "hash", UserRole.Staff);

        var token = CreateTokenService().CreateAccessToken(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token.Value);

        Assert.Equal("staff@example.com", jwt.Claims.First(c => c.Type == "email").Value);
        Assert.Equal("Staff", jwt.Claims.First(c => c.Type == "role").Value);
        Assert.True(token.ExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public void Refresh_token_entity_stores_only_the_hash_of_the_raw_token()
    {
        var service = CreateTokenService();

        var (raw, entity) = service.CreateRefreshToken(userId: 5);

        Assert.NotEqual(raw, entity.TokenHash);
        Assert.Equal(service.HashRefreshToken(raw), entity.TokenHash);
        Assert.True(entity.IsActive(DateTime.UtcNow));
    }

    [Fact]
    public void Refresh_token_is_inactive_once_revoked_or_expired()
    {
        var now = DateTime.UtcNow;
        var token = new RefreshToken(1, "hash", now.AddDays(1));

        Assert.True(token.IsActive(now));
        Assert.False(token.IsActive(now.AddDays(2)));

        token.Revoke(now);
        Assert.False(token.IsActive(now));
    }
}
