using System.Net;
using System.Net.Http.Json;
using Inventory.Application.DTOs;
using Inventory.Domain.Enums;

namespace Inventory.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AuthTests(ApiFactory factory) : ApiTestBase(factory)
{
    private static string NewEmail() => $"user-{Guid.NewGuid():N}@test.local";

    [Fact]
    public async Task Register_creates_a_viewer_and_login_returns_tokens()
    {
        var email = NewEmail();

        var register = await Anonymous().PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest { Email = email, Password = "Passw0rd-Test" }, Json);

        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        Assert.Equal(UserRole.Viewer, (await ReadAsync<UserResponse>(register)).Role);

        var login = await LoginRawAsync(email, "Passw0rd-Test");
        Assert.False(string.IsNullOrEmpty(login.AccessToken));
        Assert.False(string.IsNullOrEmpty(login.RefreshToken));
    }

    [Fact]
    public async Task Register_ignores_a_role_sent_by_the_client()
    {
        var response = await Anonymous().PostAsJsonAsync("/api/auth/register",
            new { email = NewEmail(), password = "Passw0rd-Test", role = "Admin" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(UserRole.Viewer, (await ReadAsync<UserResponse>(response)).Role);
    }

    [Fact]
    public async Task Register_with_an_existing_email_returns_409()
    {
        var email = NewEmail();
        var request = new RegisterRequest { Email = email, Password = "Passw0rd-Test" };
        await Anonymous().PostAsJsonAsync("/api/auth/register", request, Json);

        var duplicate = await Anonymous().PostAsJsonAsync("/api/auth/register", request, Json);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task Register_with_a_weak_password_returns_400_problem_details()
    {
        var response = await Anonymous().PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest { Email = NewEmail(), Password = "short" }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await ReadProblemAsync(response);
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        Assert.True(problem.TryGetProperty("errors", out _));
        Assert.True(problem.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task Login_with_a_wrong_password_returns_401()
    {
        var email = NewEmail();
        await Anonymous().PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest { Email = email, Password = "Passw0rd-Test" }, Json);

        var response = await Anonymous().PostAsJsonAsync(
            "/api/auth/login", new LoginRequest { Email = email, Password = "Wrong-Passw0rd" }, Json);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_rotates_the_token_and_the_old_one_stops_working()
    {
        var email = NewEmail();
        await Anonymous().PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest { Email = email, Password = "Passw0rd-Test" }, Json);
        var first = await LoginRawAsync(email, "Passw0rd-Test");

        var refreshed = await Anonymous().PostAsJsonAsync(
            "/api/auth/refresh", new RefreshRequest { RefreshToken = first.RefreshToken }, Json);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var second = await ReadAsync<AuthResponse>(refreshed);
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);

        var reuse = await Anonymous().PostAsJsonAsync(
            "/api/auth/refresh", new RefreshRequest { RefreshToken = first.RefreshToken }, Json);
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
    }

    [Fact]
    public async Task Reusing_a_rotated_token_revokes_the_whole_chain()
    {
        var email = NewEmail();
        await Anonymous().PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest { Email = email, Password = "Passw0rd-Test" }, Json);
        var first = await LoginRawAsync(email, "Passw0rd-Test");
        var second = await ReadAsync<AuthResponse>(await Anonymous().PostAsJsonAsync(
            "/api/auth/refresh", new RefreshRequest { RefreshToken = first.RefreshToken }, Json));

        // Replaying the first token is treated as theft...
        await Anonymous().PostAsJsonAsync(
            "/api/auth/refresh", new RefreshRequest { RefreshToken = first.RefreshToken }, Json);

        // ...so the legitimate newest token is dead too.
        var afterTheft = await Anonymous().PostAsJsonAsync(
            "/api/auth/refresh", new RefreshRequest { RefreshToken = second.RefreshToken }, Json);
        Assert.Equal(HttpStatusCode.Unauthorized, afterTheft.StatusCode);
    }

    [Fact]
    public async Task Refresh_with_an_unknown_token_returns_401()
    {
        var response = await Anonymous().PostAsJsonAsync(
            "/api/auth/refresh", new RefreshRequest { RefreshToken = "not-a-real-token" }, Json);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Admin_cannot_change_their_own_role()
    {
        var adminAuth = await LoginRawAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);
        var admin = await AdminAsync();

        var response = await admin.PutAsJsonAsync(
            $"/api/users/{adminAuth.User.Id}/role", new UpdateUserRoleRequest { Role = UserRole.Viewer }, Json);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Health_endpoint_is_public_and_reports_healthy()
    {
        var response = await Anonymous().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
