using Inventory.Domain.Enums;
using Inventory.Domain.Rules;

namespace Inventory.Domain.Entities;

/// <summary>
/// One immutable row of the stock ledger. Quantity is what the user asked for;
/// Delta is the signed effect on the balance, so stock = SUM(Delta).
/// </summary>
public class StockMovement
{
    private StockMovement() { }

    public int Id { get; private set; }
    public int ProductId { get; private set; }
    public MovementType Type { get; private set; }
    public int Quantity { get; private set; }
    public int Delta { get; private set; }
    public string Reason { get; private set; } = null!;
    public int UserId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public static StockMovement Create(
        int productId, MovementType type, int quantity, string reason, int userId, int currentStock)
    {
        var delta = StockRules.CalculateDelta(type, quantity, currentStock);

        return new StockMovement
        {
            ProductId = productId,
            Type = type,
            Quantity = quantity,
            Delta = delta,
            Reason = reason,
            UserId = userId,
            CreatedAt = DateTime.UtcNow
        };
    }
}
