using System.Net;
using System.Net.Http.Json;
using Inventory.Application.DTOs;
using Inventory.Domain.Enums;

namespace Inventory.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AuthorizationTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Requests_without_a_token_are_rejected_with_401()
    {
        var response = await Anonymous().GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Viewer_can_read_but_not_write()
    {
        var admin = await AdminAsync();
        var product = await CreateProductAsync(admin);
        var viewer = await ViewerAsync();

        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/api/products")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync($"/api/products/{product.Id}/movements")).StatusCode);

        var create = await viewer.PostAsJsonAsync("/api/categories", new CategoryRequest { Name = "Nope" }, Json);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.DeleteAsync($"/api/products/{product.Id}")).StatusCode);
    }

    [Fact]
    public async Task Viewer_cannot_record_stock_movements()
    {
        var admin = await AdminAsync();
        var product = await CreateProductAsync(admin);
        var viewer = await ViewerAsync();

        var response = await MoveAsync(viewer, product.Id, MovementType.In, 5);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Staff_can_record_movements_but_cannot_manage_products()
    {
        var admin = await AdminAsync();
        var product = await CreateProductAsync(admin);
        var staff = await StaffAsync();

        Assert.Equal(HttpStatusCode.Created, (await MoveAsync(staff, product.Id, MovementType.In, 5)).StatusCode);

        var update = await staff.PutAsJsonAsync($"/api/products/{product.Id}", new ProductRequest
        {
            Sku = product.Sku, Name = "Renamed", Price = 1, ReorderLevel = 1,
            CategoryId = product.CategoryId, SupplierId = product.SupplierId
        }, Json);
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.DeleteAsync($"/api/products/{product.Id}")).StatusCode);
    }

    [Fact]
    public async Task Only_admin_can_change_user_roles()
    {
        var staff = await StaffAsync();

        var response = await staff.PutAsJsonAsync("/api/users/1/role", new UpdateUserRoleRequest { Role = UserRole.Admin }, Json);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
