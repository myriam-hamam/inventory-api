using System.Net;
using Inventory.Application.Common;
using Inventory.Application.DTOs;
using Inventory.Domain.Enums;

namespace Inventory.IntegrationTests;

[Collection(ApiCollection.Name)]
public class StockTests(ApiFactory factory) : ApiTestBase(factory)
{
    private async Task<int> StockOfAsync(HttpClient client, int productId) =>
        (await ReadAsync<ProductResponse>(await client.GetAsync($"/api/products/{productId}"))).CurrentStock;

    [Fact]
    public async Task In_and_Out_movements_change_the_calculated_stock()
    {
        var admin = await AdminAsync();
        var product = await CreateProductAsync(admin);

        var received = await MoveAsync(admin, product.Id, MovementType.In, 50, "PO-1");
        Assert.Equal(HttpStatusCode.Created, received.StatusCode);
        Assert.Equal(50, (await ReadAsync<CreatedMovementResponse>(received)).CurrentStock);

        var issued = await MoveAsync(admin, product.Id, MovementType.Out, 20, "Sale");
        var issuedBody = await ReadAsync<CreatedMovementResponse>(issued);
        Assert.Equal(-20, issuedBody.Delta);
        Assert.Equal(30, issuedBody.CurrentStock);

        Assert.Equal(30, await StockOfAsync(admin, product.Id));
    }

    [Fact]
    public async Task Out_beyond_available_stock_returns_409_and_records_nothing()
    {
        var admin = await AdminAsync();
        var product = await CreateProductAsync(admin);
        await MoveAsync(admin, product.Id, MovementType.In, 5);

        var response = await MoveAsync(admin, product.Id, MovementType.Out, 6);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(5, await StockOfAsync(admin, product.Id));

        var history = await ReadAsync<PagedResult<MovementResponse>>(
            await admin.GetAsync($"/api/products/{product.Id}/movements"));
        Assert.Single(history.Items);
    }

    [Fact]
    public async Task Adjust_sets_the_balance_to_the_given_quantity()
    {
        var admin = await AdminAsync();
        var product = await CreateProductAsync(admin);
        await MoveAsync(admin, product.Id, MovementType.In, 40);

        var adjusted = await ReadAsync<CreatedMovementResponse>(
            await MoveAsync(admin, product.Id, MovementType.Adjust, 12, "Stock count"));

        Assert.Equal(-28, adjusted.Delta);
        Assert.Equal(12, adjusted.Quantity);
        Assert.Equal(12, await StockOfAsync(admin, product.Id));
    }

    [Fact]
    public async Task Movement_for_unknown_product_returns_404()
    {
        var admin = await AdminAsync();

        var response = await MoveAsync(admin, 999_999, MovementType.In, 1);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_movement_returns_400()
    {
        var admin = await AdminAsync();
        var product = await CreateProductAsync(admin);

        Assert.Equal(HttpStatusCode.BadRequest, (await MoveAsync(admin, product.Id, MovementType.In, 0)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await MoveAsync(admin, product.Id, MovementType.Out, -4)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await MoveAsync(admin, product.Id, MovementType.In, 1, reason: "")).StatusCode);
    }

    [Fact]
    public async Task Movement_history_is_newest_first_and_records_the_acting_user()
    {
        var admin = await AdminAsync();
        var staff = await StaffAsync();
        var product = await CreateProductAsync(admin);
        await MoveAsync(admin, product.Id, MovementType.In, 10, "first");
        await MoveAsync(staff, product.Id, MovementType.Out, 2, "second");

        var history = await ReadAsync<PagedResult<MovementResponse>>(
            await admin.GetAsync($"/api/products/{product.Id}/movements"));

        Assert.Equal(new[] { "second", "first" }, history.Items.Select(m => m.Reason).ToArray());
        Assert.NotEqual(history.Items[0].UserId, history.Items[1].UserId);
    }

    [Fact]
    public async Task Low_stock_report_lists_products_at_or_below_the_reorder_level()
    {
        var admin = await AdminAsync();
        var low = await CreateProductAsync(admin, reorderLevel: 10);
        var healthy = await CreateProductAsync(admin, reorderLevel: 10);
        await MoveAsync(admin, low.Id, MovementType.In, 10);      // exactly at the level -> low
        await MoveAsync(admin, healthy.Id, MovementType.In, 11);  // above the level -> fine

        var report = await ReadAsync<PagedResult<ProductResponse>>(
            await admin.GetAsync("/api/products/low-stock?pageSize=100"));

        Assert.Contains(report.Items, p => p.Id == low.Id && p.IsLowStock);
        Assert.DoesNotContain(report.Items, p => p.Id == healthy.Id);
    }

    [Fact]
    public async Task Concurrent_out_movements_never_drive_stock_below_zero()
    {
        var admin = await AdminAsync();
        var staff = await StaffAsync();
        var product = await CreateProductAsync(admin);
        await MoveAsync(admin, product.Id, MovementType.In, 10);

        // 25 requests each try to take 1 unit from a stock of 10.
        var responses = await Task.WhenAll(
            Enumerable.Range(0, 25).Select(_ => MoveAsync(staff, product.Id, MovementType.Out, 1, "race")));

        Assert.Equal(10, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(15, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(0, await StockOfAsync(admin, product.Id));

        // The ledger matches: 1 receipt + 10 successful issues.
        var history = await ReadAsync<PagedResult<MovementResponse>>(
            await admin.GetAsync($"/api/products/{product.Id}/movements?pageSize=100"));
        Assert.Equal(11, history.TotalCount);
        Assert.Equal(0, history.Items.Sum(m => m.Delta));
    }
}
