namespace Inventory.Application.DTOs;

public class CategoryRequest
{
    /// <example>Beverages</example>
    public string Name { get; set; } = string.Empty;
}

public class CategoryResponse
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
}

public class SupplierRequest
{
    /// <example>Nile Trading Co.</example>
    public string Name { get; set; } = string.Empty;

    /// <example>+20 100 123 4567</example>
    public string? Phone { get; set; }

    /// <example>sales@niletrading.example</example>
    public string? Email { get; set; }
}

public class SupplierResponse
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Phone { get; init; }
    public string? Email { get; init; }
}
