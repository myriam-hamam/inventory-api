using Inventory.Domain.Enums;

namespace Inventory.Application.DTOs;

public class RegisterRequest
{
    /// <example>jane.doe@example.com</example>
    public string Email { get; set; } = string.Empty;

    /// <example>Str0ngPassw0rd</example>
    public string Password { get; set; } = string.Empty;
}

public class LoginRequest
{
    /// <example>jane.doe@example.com</example>
    public string Email { get; set; } = string.Empty;

    /// <example>Str0ngPassw0rd</example>
    public string Password { get; set; } = string.Empty;
}

public class RefreshRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}

public class UpdateUserRoleRequest
{
    /// <example>Staff</example>
    public UserRole Role { get; set; }
}

public class UserResponse
{
    public int Id { get; init; }
    public string Email { get; init; } = string.Empty;
    public UserRole Role { get; init; }
    public DateTime CreatedAt { get; init; }
}

public class AuthResponse
{
    public string AccessToken { get; init; } = string.Empty;
    public DateTime AccessTokenExpiresAt { get; init; }
    public string RefreshToken { get; init; } = string.Empty;
    public UserResponse User { get; init; } = null!;
}
