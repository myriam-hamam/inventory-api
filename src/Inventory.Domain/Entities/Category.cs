namespace Inventory.Domain.Entities;

public class Category
{
    private Category() { }

    public Category(string name) => Name = name;

    public int Id { get; private set; }
    public string Name { get; private set; } = null!;

    public void Rename(string name) => Name = name;
}
