using Inventory.Domain.Enums;

namespace Inventory.Application.DTOs;

public class CreateMovementRequest
{
    /// <example>1</example>
    public int ProductId { get; set; }

    /// <summary>In adds stock, Out removes stock, Adjust sets the balance to Quantity.</summary>
    /// <example>In</example>
    public MovementType Type { get; set; }

    /// <summary>Units moved. For Adjust this is the new target balance (0 or more).</summary>
    /// <example>50</example>
    public int Quantity { get; set; }

    /// <example>Purchase order PO-1042</example>
    public string Reason { get; set; } = string.Empty;
}

public class MovementResponse
{
    public int Id { get; init; }
    public int ProductId { get; init; }
    public MovementType Type { get; init; }
    public int Quantity { get; init; }

    /// <summary>Signed change applied to the balance.</summary>
    public int Delta { get; init; }

    public string Reason { get; init; } = string.Empty;
    public int UserId { get; init; }
    public DateTime CreatedAt { get; init; }
}

public class CreatedMovementResponse : MovementResponse
{
    /// <summary>Product stock right after this movement.</summary>
    public int CurrentStock { get; init; }
}
