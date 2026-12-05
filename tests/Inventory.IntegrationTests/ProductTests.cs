using System.Net;
using System.Net.Http.Json;
using Inventory.Application.Common;
using Inventory.Application.DTOs;
using Inventory.Domain.Enums;

namespace Inventory.IntegrationTests;

[Collection(ApiCollection.Name)]
public class ProductTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Created_product_is_persisted_with_zero_stock()
    {
        var admin = await AdminAsync();

        var created = await CreateProductAsync(admin, sku: "persist-me-001");

        Assert.Equal("PERSIST-ME-001", created.Sku);
        Assert.Equal(0, created.CurrentStock);

        var fetched = await ReadAsync<ProductResponse>(await admin.GetAsync($"/api/products/{created.Id}"));
        Assert.Equal(created.Id, fetched.Id);
        Assert.False(string.IsNullOrEmpty(fetched.CategoryName));
    }

    [Fact]
    public async Task Duplicate_sku_returns_409()
    {
        var admin = await AdminAsync();
        var first = await CreateProductAsync(admin);

        var duplicate = await admin.PostAsJsonAsync("/api/products", new ProductRequest
        {
            Sku = first.Sku.ToLowerInvariant(), Name = "Other", Price = 5, ReorderLevel = 1,
            CategoryId = first.CategoryId, SupplierId = first.SupplierId
        }, Json);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task Invalid_product_returns_400_with_field_errors()
    {
        var admin = await AdminAsync();

        var response = await admin.PostAsJsonAsync("/api/products", new ProductRequest
        {
            Sku = "OK-1", Name = "Bad price", Price = -1, ReorderLevel = -2, CategoryId = 1, SupplierId = 1
        }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await ReadProblemAsync(response)).GetProperty("errors");
        Assert.True(errors.TryGetProperty("Price", out _));
        Assert.True(errors.TryGetProperty("ReorderLevel", out _));
    }

    [Fact]
    public async Task Product_with_unknown_category_returns_400()
    {
        var admin = await AdminAsync();
        var existing = await CreateProductAsync(admin);

        var response = await admin.PostAsJsonAsync("/api/products", new ProductRequest
        {
            Sku = $"X-{Guid.NewGuid():N}", Name = "Orphan", Price = 5, ReorderLevel = 1,
            CategoryId = 999_999, SupplierId = existing.SupplierId
        }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_changes_fields_and_unknown_id_returns_404()
    {
        var admin = await AdminAsync();
        var product = await CreateProductAsync(admin);

        var update = await admin.PutAsJsonAsync($"/api/products/{product.Id}", new ProductRequest
        {
            Sku = product.Sku, Name = "Renamed", Price = 20m, ReorderLevel = 3,
            CategoryId = product.CategoryId, SupplierId = product.SupplierId
        }, Json);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Equal("Renamed", (await ReadAsync<ProductResponse>(update)).Name);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/products/999999")).StatusCode);
    }

    [Fact]
    public async Task List_supports_filtering_sorting_and_paging()
    {
        var admin = await AdminAsync();
        var tag = Guid.NewGuid().ToString("N")[..8];
        var category = await ReadAsync<CategoryResponse>(await admin.PostAsJsonAsync(
            "/api/categories", new CategoryRequest { Name = $"List-{tag}" }, Json));
        var supplier = await ReadAsync<SupplierResponse>(await admin.PostAsJsonAsync(
            "/api/suppliers", new SupplierRequest { Name = $"List-{tag}" }, Json));

        foreach (var (name, price) in new[] { ("Alpha", 30m), ("Bravo", 10m), ("Charlie", 20m) })
        {
            var created = await admin.PostAsJsonAsync("/api/products", new ProductRequest
            {
                Sku = $"{tag}-{name}", Name = $"{name} {tag}", Price = price, ReorderLevel = 1,
                CategoryId = category.Id, SupplierId = supplier.Id
            }, Json);
            created.EnsureSuccessStatusCode();
        }

        var byPrice = await ReadAsync<PagedResult<ProductResponse>>(await admin.GetAsync(
            $"/api/products?categoryId={category.Id}&sortBy=price&pageSize=2"));
        Assert.Equal(3, byPrice.TotalCount);
        Assert.Equal(2, byPrice.TotalPages);
        Assert.Equal(new[] { "Bravo " + tag, "Charlie " + tag }, byPrice.Items.Select(p => p.Name).ToArray());

        var secondPage = await ReadAsync<PagedResult<ProductResponse>>(await admin.GetAsync(
            $"/api/products?categoryId={category.Id}&sortBy=price&pageSize=2&page=2"));
        Assert.Equal(new[] { "Alpha " + tag }, secondPage.Items.Select(p => p.Name).ToArray());

        var searched = await ReadAsync<PagedResult<ProductResponse>>(await admin.GetAsync(
            $"/api/products?search={tag.ToUpperInvariant()}-charlie"));
        Assert.Single(searched.Items);

        var descending = await ReadAsync<PagedResult<ProductResponse>>(await admin.GetAsync(
            $"/api/products?categoryId={category.Id}&sortBy=name&descending=true"));
        Assert.Equal("Charlie " + tag, descending.Items[0].Name);
    }

    [Fact]
    public async Task Invalid_paging_or_sort_returns_400()
    {
        var admin = await AdminAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/products?pageSize=0")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/products?sortBy=color")).StatusCode);
    }

    [Fact]
    public async Task Product_with_stock_history_cannot_be_deleted()
    {
        var admin = await AdminAsync();
        var product = await CreateProductAsync(admin);
        await MoveAsync(admin, product.Id, MovementType.In, 3);

        var response = await admin.DeleteAsync($"/api/products/{product.Id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Product_without_history_can_be_deleted()
    {
        var admin = await AdminAsync();
        var product = await CreateProductAsync(admin);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/products/{product.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/products/{product.Id}")).StatusCode);
    }

    [Fact]
    public async Task Category_and_supplier_in_use_cannot_be_deleted()
    {
        var admin = await AdminAsync();
        var product = await CreateProductAsync(admin);

        Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync($"/api/categories/{product.CategoryId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync($"/api/suppliers/{product.SupplierId}")).StatusCode);
    }

    [Fact]
    public async Task Category_crud_round_trip_and_duplicate_name_conflict()
    {
        var admin = await AdminAsync();
        var name = $"Crud-{Guid.NewGuid():N}";

        var created = await admin.PostAsJsonAsync("/api/categories", new CategoryRequest { Name = name }, Json);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var category = await ReadAsync<CategoryResponse>(created);

        Assert.Equal(HttpStatusCode.Conflict,
            (await admin.PostAsJsonAsync("/api/categories", new CategoryRequest { Name = name }, Json)).StatusCode);

        var renamed = await admin.PutAsJsonAsync($"/api/categories/{category.Id}",
            new CategoryRequest { Name = name + "-renamed" }, Json);
        Assert.Equal(name + "-renamed", (await ReadAsync<CategoryResponse>(renamed)).Name);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/categories/{category.Id}")).StatusCode);
    }

    [Fact]
    public async Task Supplier_crud_round_trip_and_invalid_email_is_rejected()
    {
        var admin = await AdminAsync();

        var invalid = await admin.PostAsJsonAsync("/api/suppliers",
            new SupplierRequest { Name = "Bad", Email = "not-an-email" }, Json);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        var created = await ReadAsync<SupplierResponse>(await admin.PostAsJsonAsync("/api/suppliers",
            new SupplierRequest { Name = "Good Co", Phone = "+20 100 123 4567", Email = "sales@good.example" }, Json));
        var updated = await ReadAsync<SupplierResponse>(await admin.PutAsJsonAsync($"/api/suppliers/{created.Id}",
            new SupplierRequest { Name = "Good Co Ltd" }, Json));

        Assert.Equal("Good Co Ltd", updated.Name);
        Assert.Null(updated.Phone);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/suppliers/{created.Id}")).StatusCode);
    }
}
