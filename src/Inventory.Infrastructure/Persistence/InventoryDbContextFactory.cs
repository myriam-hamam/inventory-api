using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Inventory.Infrastructure.Persistence;

/// <summary>
/// Used only by the EF Core tools (dotnet ef migrations ...) so that design-time commands
/// do not need to start the API host or provide runtime secrets such as Jwt__Secret.
/// Generating a migration does not open a connection; set ConnectionStrings__Default to
/// target a real database for commands like "dotnet ef database update".
/// </summary>
public class InventoryDbContextFactory : IDesignTimeDbContextFactory<InventoryDbContext>
{
    public InventoryDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? "Host=localhost;Port=5432;Database=inventory;Username=inventory;Password=inventory";

        var options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new InventoryDbContext(options);
    }
}
