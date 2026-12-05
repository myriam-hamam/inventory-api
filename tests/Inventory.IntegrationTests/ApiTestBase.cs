using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventory.Application.DTOs;
using Inventory.Domain.Enums;

namespace Inventory.IntegrationTests;

public abstract class ApiTestBase(ApiFactory factory)
{
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected HttpClient Anonymous() => factory.CreateClient();

    protected Task<HttpClient> AdminAsync() => LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

    protected Task<HttpClient> StaffAsync() => CreateUserAsync(UserRole.Staff);

    protected Task<HttpClient> ViewerAsync() => CreateUserAsync(UserRole.Viewer);

    /// <summary>Registers a fresh user, lets the seeded admin set the role, and logs the user in.</summary>
    private async Task<HttpClient> CreateUserAsync(UserRole role)
    {
        var email = $"{role}-{Guid.NewGuid():N}@test.local".ToLowerInvariant();
        const string password = "Passw0rd-Test";

        var register = await Anonymous().PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest { Email = email, Password = password }, Json);
        register.EnsureSuccessStatusCode();
        var user = await ReadAsync<UserResponse>(register);

        if (role != UserRole.Viewer)
        {
            var admin = await AdminAsync();
            var promote = await admin.PutAsJsonAsync(
                $"/api/users/{user.Id}/role", new UpdateUserRoleRequest { Role = role }, Json);
            promote.EnsureSuccessStatusCode();
        }

        return await LoginAsync(email, password);
    }

    protected async Task<HttpClient> LoginAsync(string email, string password)
    {
        var auth = await LoginRawAsync(email, password);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return client;
    }

    protected async Task<AuthResponse> LoginRawAsync(string email, string password)
    {
        var response = await Anonymous().PostAsJsonAsync(
            "/api/auth/login", new LoginRequest { Email = email, Password = password }, Json);
        response.EnsureSuccessStatusCode();
        return await ReadAsync<AuthResponse>(response);
    }

    protected async Task<ProductResponse> CreateProductAsync(HttpClient admin, int reorderLevel = 5, string? sku = null)
    {
        var category = await ReadAsync<CategoryResponse>(await admin.PostAsJsonAsync(
            "/api/categories", new CategoryRequest { Name = $"Category-{Guid.NewGuid():N}" }, Json));
        var supplier = await ReadAsync<SupplierResponse>(await admin.PostAsJsonAsync(
            "/api/suppliers", new SupplierRequest { Name = $"Supplier-{Guid.NewGuid():N}" }, Json));

        var response = await admin.PostAsJsonAsync("/api/products", new ProductRequest
        {
            Sku = sku ?? $"SKU-{Guid.NewGuid():N}",
            Name = "Test product",
            Price = 9.99m,
            ReorderLevel = reorderLevel,
            CategoryId = category.Id,
            SupplierId = supplier.Id
        }, Json);
        response.EnsureSuccessStatusCode();

        return await ReadAsync<ProductResponse>(response);
    }

    protected static Task<HttpResponseMessage> MoveAsync(
        HttpClient client, int productId, MovementType type, int quantity, string reason = "test") =>
        client.PostAsJsonAsync("/api/stock/movements",
            new CreateMovementRequest { ProductId = productId, Type = type, Quantity = quantity, Reason = reason }, Json);

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    protected static async Task<JsonElement> ReadProblemAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();
}
