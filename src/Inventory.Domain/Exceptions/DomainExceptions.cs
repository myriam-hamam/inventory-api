namespace Inventory.Domain.Exceptions;

public class DomainException(string message) : Exception(message);

public class InvalidQuantityException(string message) : DomainException(message);

public class InsufficientStockException(int requested, int available)
    : DomainException($"Requested {requested} units but only {available} are available.")
{
    public int Requested { get; } = requested;
    public int Available { get; } = available;
}
