using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;

namespace Inventory.UnitTests;

public class StockMovementTests
{
    [Fact]
    public void Ledger_sum_equals_current_stock_after_a_mix_of_movements()
    {
        var ledger = new List<StockMovement>();
        int Stock() => ledger.Sum(m => m.Delta);

        void Record(MovementType type, int quantity) =>
            ledger.Add(StockMovement.Create(1, type, quantity, "test", userId: 1, currentStock: Stock()));

        Record(MovementType.In, 100);
        Record(MovementType.Out, 30);
        Record(MovementType.Adjust, 50);   // balance was 70, now exactly 50
        Record(MovementType.In, 5);

        Assert.Equal(55, Stock());
    }

    [Fact]
    public void Create_keeps_the_requested_quantity_and_records_the_signed_delta()
    {
        var movement = StockMovement.Create(7, MovementType.Out, 3, "Damaged", userId: 2, currentStock: 10);

        Assert.Equal(3, movement.Quantity);
        Assert.Equal(-3, movement.Delta);
        Assert.Equal(7, movement.ProductId);
        Assert.Equal(2, movement.UserId);
    }

    [Fact]
    public void Create_throws_instead_of_producing_negative_stock()
    {
        Assert.Throws<InsufficientStockException>(
            () => StockMovement.Create(1, MovementType.Out, 5, "Sale", userId: 1, currentStock: 4));
    }
}
