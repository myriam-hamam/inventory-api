namespace Inventory.Domain.Entities;

public class Supplier
{
    private Supplier() { }

    public Supplier(string name, string? phone, string? email)
    {
        Name = name;
        Phone = phone;
        Email = email;
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string? Phone { get; private set; }
    public string? Email { get; private set; }

    public void Update(string name, string? phone, string? email)
    {
        Name = name;
        Phone = phone;
        Email = email;
    }
}
