using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;

namespace Inventory.Domain.Rules;

/// <summary>
/// The stock ledger rules. Current stock is always the sum of every movement's Delta.
///   In     -> Delta = +Quantity
///   Out    -> Delta = -Quantity (rejected when Quantity exceeds current stock)
///   Adjust -> Quantity is the TARGET balance, Delta = Quantity - current stock
/// </summary>
public static class StockRules
{
    public static int CalculateDelta(MovementType type, int quantity, int currentStock)
    {
        if (currentStock < 0)
            throw new InvalidOperationException("Current stock can never be negative.");

        return type switch
        {
            MovementType.In => Receive(quantity),
            MovementType.Out => -Issue(quantity, currentStock),
            MovementType.Adjust => AdjustTo(quantity, currentStock),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown movement type.")
        };
    }

    public static bool IsLowStock(int currentStock, int reorderLevel) => currentStock <= reorderLevel;

    private static int Receive(int quantity)
    {
        RequirePositive(quantity);
        return quantity;
    }

    private static int Issue(int quantity, int currentStock)
    {
        RequirePositive(quantity);
        if (quantity > currentStock)
            throw new InsufficientStockException(quantity, currentStock);
        return quantity;
    }

    private static int AdjustTo(int targetBalance, int currentStock)
    {
        if (targetBalance < 0)
            throw new InvalidQuantityException("The target balance of an adjustment cannot be negative.");
        return targetBalance - currentStock;
    }

    private static void RequirePositive(int quantity)
    {
        if (quantity <= 0)
            throw new InvalidQuantityException("Quantity must be greater than zero.");
    }
}
