using System.Net;
using System.Net.Http.Json;
using Arah.Api;
using Arah.Api.Contracts.Auth;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Domain.Users;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Arah.Tests.Api;

public sealed class AuthControllerForgotPasswordTests
{
    [Fact]
    public async Task ForgotPassword_ReturnsSuccess_WhenEmailIsProvided()
    {
        // Arrange
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var userRepository = factory.Services.GetRequiredService<IUserRepository>();

        // Criar usuário com email
        var user = new User(
            Guid.NewGuid(),
            "Test User",
            "test@example.com",
            "123.456.789-00",
            null,
            null,
            null,
            "google",
            "ext123",
            DateTime.UtcNow);
        await userRepository.AddAsync(user, CancellationToken.None);

        var request = new ForgotPasswordRequest("test@example.com");

        // Act
        var response = await client.PostAsJsonAsync("api/v1/auth/forgot-password", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("message", content);
    }

    [Fact]
    public async Task ForgotPassword_ReturnsBadRequest_WhenEmailIsEmpty()
    {
        // Arrange
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var request = new ForgotPasswordRequest("");

        // Act
        var response = await client.PostAsJsonAsync("api/v1/auth/forgot-password", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ForgotPassword_ReturnsSuccess_EvenWhenEmailDoesNotExist()
    {
        // Arrange
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var request = new ForgotPasswordRequest("nonexistent@example.com");

        // Act
        var response = await client.PostAsJsonAsync("api/v1/auth/forgot-password", request);

        // Assert - Security best practice: sempre retornar sucesso
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ResetPassword_WithTheEmailedLink_LetsThePersonLogInWithTheNewPassword()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var signup = await client.PostAsJsonAsync("api/v1/auth/signup",
            new { email = "reset@example.com", displayName = "Reset", password = "senha-antiga" });
        Assert.Equal(HttpStatusCode.OK, signup.StatusCode);

        string token;
        using (var scope = factory.Services.CreateScope())
        {
            var issued = await scope.ServiceProvider.GetRequiredService<PasswordResetService>()
                .IssueAsync("reset@example.com", CancellationToken.None);
            token = issued!.Value.Token;
        }

        var wrong = await client.PostAsJsonAsync("api/v1/auth/reset-password",
            new ResetPasswordRequest("reset@example.com", token + "x", "senha-nova"));
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);

        var reset = await client.PostAsJsonAsync("api/v1/auth/reset-password",
            new ResetPasswordRequest("reset@example.com", token, "senha-nova"));
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

        var oldLogin = await client.PostAsJsonAsync("api/v1/auth/login", new { email = "reset@example.com", password = "senha-antiga" });
        Assert.Equal(HttpStatusCode.BadRequest, oldLogin.StatusCode);
        var newLogin = await client.PostAsJsonAsync("api/v1/auth/login", new { email = "reset@example.com", password = "senha-nova" });
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);

        var reused = await client.PostAsJsonAsync("api/v1/auth/reset-password",
            new ResetPasswordRequest("reset@example.com", token, "terceira-senha"));
        Assert.Equal(HttpStatusCode.BadRequest, reused.StatusCode);
    }
}
