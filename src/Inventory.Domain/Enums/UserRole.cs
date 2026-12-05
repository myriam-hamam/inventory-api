namespace Inventory.Domain.Enums;

// Values start at 1 so an omitted value (0) is never mistaken for a valid role.
public enum UserRole
{
    Admin = 1,
    Staff = 2,
    Viewer = 3
}
