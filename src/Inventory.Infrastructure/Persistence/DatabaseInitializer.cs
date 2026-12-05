using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Inventory.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    private const int MinAdminPasswordLength = 12;

    public static async Task InitializeAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();

        if (!db.Database.GetMigrations().Any())
        {
            throw new InvalidOperationException(
                "No EF Core migrations were found. Create the initial one with: " +
                "dotnet ef migrations add InitialCreate --project src/Inventory.Infrastructure " +
                "--startup-project src/Inventory.Api --output-dir Persistence/Migrations");
        }

        await db.Database.MigrateAsync(ct);
        await SeedAdminAsync(scope.ServiceProvider, db, ct);
    }

    // The first admin comes from configuration (Admin:Email / Admin:Password), never from source code.
    private static async Task SeedAdminAsync(IServiceProvider services, InventoryDbContext db, CancellationToken ct)
    {
        if (await db.Users.AnyAsync(u => u.Role == UserRole.Admin, ct))
            return;

        var logger = services.GetRequiredService<ILogger<InventoryDbContext>>();
        var config = services.GetRequiredService<IConfiguration>();
        var email = config["Admin:Email"]?.Trim().ToLowerInvariant();
        var password = config["Admin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            logger.LogWarning("No admin user exists and Admin:Email / Admin:Password are not configured.");
            return;
        }

        if (password.Length < MinAdminPasswordLength)
            throw new InvalidOperationException($"Admin:Password must be at least {MinAdminPasswordLength} characters.");

        // Never promote an existing account: whoever registered that email first would become admin.
        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            throw new InvalidOperationException("The configured admin email is already registered as a regular user.");

        var hasher = services.GetRequiredService<IPasswordHasher>();
        db.Users.Add(new User(email, hasher.Hash(password), UserRole.Admin));
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Initial admin user created.");
    }
}
