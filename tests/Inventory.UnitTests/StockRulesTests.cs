using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;
using Inventory.Domain.Rules;

namespace Inventory.UnitTests;

public class StockRulesTests
{
    [Fact]
    public void In_increases_stock_by_quantity()
    {
        var delta = StockRules.CalculateDelta(MovementType.In, 25, currentStock: 10);

        Assert.Equal(25, delta);
    }

    [Fact]
    public void Out_decreases_stock_by_quantity()
    {
        var delta = StockRules.CalculateDelta(MovementType.Out, 4, currentStock: 10);

        Assert.Equal(-4, delta);
    }

    [Fact]
    public void Out_of_exactly_the_available_stock_is_allowed()
    {
        var delta = StockRules.CalculateDelta(MovementType.Out, 10, currentStock: 10);

        Assert.Equal(-10, delta);
    }

    [Fact]
    public void Out_beyond_available_stock_is_rejected()
    {
        var ex = Assert.Throws<InsufficientStockException>(
            () => StockRules.CalculateDelta(MovementType.Out, 11, currentStock: 10));

        Assert.Equal(11, ex.Requested);
        Assert.Equal(10, ex.Available);
    }

    [Fact]
    public void Out_on_empty_stock_is_rejected()
    {
        Assert.Throws<InsufficientStockException>(
            () => StockRules.CalculateDelta(MovementType.Out, 1, currentStock: 0));
    }

    [Theory]
    [InlineData(MovementType.In)]
    [InlineData(MovementType.Out)]
    public void In_and_Out_require_a_positive_quantity(MovementType type)
    {
        Assert.Throws<InvalidQuantityException>(() => StockRules.CalculateDelta(type, 0, currentStock: 5));
        Assert.Throws<InvalidQuantityException>(() => StockRules.CalculateDelta(type, -3, currentStock: 5));
    }

    [Theory]
    [InlineData(30, 10, 20)]   // raise the balance
    [InlineData(4, 10, -6)]    // lower the balance
    [InlineData(10, 10, 0)]    // no change
    [InlineData(0, 10, -10)]   // empty the shelf
    public void Adjust_sets_the_balance_to_the_target_quantity(int target, int current, int expectedDelta)
    {
        var delta = StockRules.CalculateDelta(MovementType.Adjust, target, current);

        Assert.Equal(expectedDelta, delta);
        Assert.Equal(target, current + delta);
    }

    [Fact]
    public void Adjust_to_a_negative_balance_is_rejected()
    {
        Assert.Throws<InvalidQuantityException>(
            () => StockRules.CalculateDelta(MovementType.Adjust, -1, currentStock: 10));
    }

    [Theory]
    [InlineData(5, 10, true)]
    [InlineData(10, 10, true)]
    [InlineData(11, 10, false)]
    [InlineData(0, 0, true)]
    public void Low_stock_means_stock_at_or_below_the_reorder_level(int stock, int reorderLevel, bool expected)
    {
        Assert.Equal(expected, StockRules.IsLowStock(stock, reorderLevel));
    }
}
