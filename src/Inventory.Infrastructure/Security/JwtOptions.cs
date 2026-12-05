namespace Inventory.Infrastructure.Security;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "inventory-api";
    public string Audience { get; set; } = "inventory-clients";

    /// <summary>Signing key, at least 32 characters. Supplied via environment/secret store only.</summary>
    public string Secret { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
}
