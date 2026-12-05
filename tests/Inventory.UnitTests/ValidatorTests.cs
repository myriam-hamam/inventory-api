using Inventory.Application.DTOs;
using Inventory.Application.Validators;
using Inventory.Domain.Enums;

namespace Inventory.UnitTests;

public class ValidatorTests
{
    private static ProductRequest ValidProduct() => new()
    {
        Sku = "BEV-COLA-330",
        Name = "Cola 330ml",
        Price = 12.50m,
        ReorderLevel = 10,
        CategoryId = 1,
        SupplierId = 1
    };

    [Fact]
    public void A_complete_product_is_valid()
    {
        Assert.True(new ProductRequestValidator().Validate(ValidProduct()).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Product_price_must_be_positive(int price)
    {
        var request = ValidProduct();
        request.Price = price;

        var result = new ProductRequestValidator().Validate(request);

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ProductRequest.Price));
    }

    [Fact]
    public void Product_price_allows_at_most_two_decimals()
    {
        var request = ValidProduct();
        request.Price = 1.999m;

        Assert.False(new ProductRequestValidator().Validate(request).IsValid);
    }

    [Fact]
    public void Product_reorder_level_cannot_be_negative()
    {
        var request = ValidProduct();
        request.ReorderLevel = -1;

        Assert.False(new ProductRequestValidator().Validate(request).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("has space")]
    [InlineData("bad/sku")]
    public void Product_sku_must_be_a_simple_code(string sku)
    {
        var request = ValidProduct();
        request.Sku = sku;

        Assert.False(new ProductRequestValidator().Validate(request).IsValid);
    }

    [Theory]
    [InlineData(MovementType.In, 0, false)]
    [InlineData(MovementType.In, 5, true)]
    [InlineData(MovementType.Out, -1, false)]
    [InlineData(MovementType.Out, 5, true)]
    [InlineData(MovementType.Adjust, 0, true)]
    [InlineData(MovementType.Adjust, -1, false)]
    public void Movement_quantity_rules_depend_on_the_type(MovementType type, int quantity, bool expectedValid)
    {
        var request = new CreateMovementRequest { ProductId = 1, Type = type, Quantity = quantity, Reason = "test" };

        Assert.Equal(expectedValid, new CreateMovementRequestValidator().Validate(request).IsValid);
    }

    [Fact]
    public void Movement_requires_a_reason_and_a_known_type()
    {
        var request = new CreateMovementRequest { ProductId = 1, Type = 0, Quantity = 1, Reason = "" };

        var result = new CreateMovementRequestValidator().Validate(request);

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateMovementRequest.Type));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateMovementRequest.Reason));
    }

    [Theory]
    [InlineData("short1", false)]
    [InlineData("longenoughbutnodigit", false)]
    [InlineData("12345678", false)]
    [InlineData("Passw0rdOk", true)]
    public void Registration_password_needs_length_a_letter_and_a_digit(string password, bool expectedValid)
    {
        var request = new RegisterRequest { Email = "user@example.com", Password = password };

        Assert.Equal(expectedValid, new RegisterRequestValidator().Validate(request).IsValid);
    }

    [Fact]
    public void Product_query_rejects_unknown_sort_field_and_oversized_pages()
    {
        var query = new ProductQuery { SortBy = "color", PageSize = 500 };

        var result = new ProductQueryValidator().Validate(query);

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ProductQuery.SortBy));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ProductQuery.PageSize));
    }
}
