using Arah.Application.Configuration;
using Arah.Application.Services;
using Arah.Domain.Users;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Microsoft.Extensions.Options;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Recuperação de senha: link assinado, com validade, de uso único, que troca a senha e derruba as sessões.
/// </summary>
public sealed class PasswordResetServiceTests
{
    private const string Email = "ana@example.com";
    private readonly InMemoryUserRepository _users = new(new InMemorySharedStore());
    private readonly InMemoryRefreshTokenStore _refreshTokens = new();
    private DateTime _now = new(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);

    private readonly Arah.Infrastructure.Locks.InMemoryResourceLock _locks = new();

    private PasswordResetService Service(string key = "test-signing-key-with-enough-length-0123") =>
        new(_users, new InMemoryUnitOfWork(),
            Options.Create(new PasswordResetOptions { SigningKey = key, TokenTtlMinutes = 60, MinPasswordLength = 6 }),
            _refreshTokens, () => _now, _locks);

    private async Task<User> UserAsync(string? passwordHash = "start")
    {
        var hash = passwordHash is null ? null : BCrypt.Net.BCrypt.HashPassword(passwordHash, 4);
        var user = new User(Guid.NewGuid(), "Ana", Email, "123.456.789-00", null, null, null, "password", Email,
            false, null, null, null, UserIdentityVerificationStatus.Unverified, null, null, null, hash, _now);
        await _users.AddAsync(user, CancellationToken.None);
        return user;
    }

    [Fact]
    public async Task ResetAsync_WithTheLink_ChangesThePasswordOnceAndEndsSessions()
    {
        var user = await UserAsync();
        var (refresh, _) = _refreshTokens.Issue(user.Id);
        var service = Service();
        var issued = await service.IssueAsync(Email, CancellationToken.None);
        Assert.NotNull(issued);

        var reset = await service.ResetAsync(Email, issued!.Value.Token, "nova-senha", CancellationToken.None);

        Assert.True(reset.IsSuccess, reset.Error);
        var stored = (await _users.GetByEmailAsync(Email, CancellationToken.None))!;
        Assert.True(BCrypt.Net.BCrypt.Verify("nova-senha", stored.PasswordHash));
        Assert.False(BCrypt.Net.BCrypt.Verify("start", stored.PasswordHash));
        Assert.Null(await _refreshTokens.ConsumeAsync(refresh));

        // O mesmo link não troca de novo.
        var again = await service.ResetAsync(Email, issued.Value.Token, "outra-senha", CancellationToken.None);
        Assert.Equal(PasswordResetService.InvalidOrExpired, again.Error);
    }

    [Fact]
    public async Task ResetAsync_AfterTheLinkExpires_IsRefused()
    {
        await UserAsync();
        var service = Service();
        var issued = await service.IssueAsync(Email, CancellationToken.None);

        _now = _now.AddMinutes(61);
        var reset = await service.ResetAsync(Email, issued!.Value.Token, "nova-senha", CancellationToken.None);

        Assert.Equal(PasswordResetService.InvalidOrExpired, reset.Error);
    }

    [Theory]
    [InlineData("tampered")]
    [InlineData("other-email")]
    [InlineData("other-key")]
    [InlineData("garbage")]
    public async Task ResetAsync_WithAnAlteredLink_IsRefused(string change)
    {
        await UserAsync();
        var issued = await Service().IssueAsync(Email, CancellationToken.None);
        var token = issued!.Value.Token;
        var email = Email;
        var service = Service();
        switch (change)
        {
            case "tampered":
                var parts = token.Split('.');
                token = $"{parts[0]}.{long.Parse(parts[1]) + 3600}.{parts[2]}"; // estica a validade
                break;
            case "other-email":
                email = "bia@example.com";
                break;
            case "other-key":
                service = Service("another-signing-key-with-enough-length-99");
                break;
            default:
                token = "not.a.token";
                break;
        }

        var reset = await service.ResetAsync(email, token, "nova-senha", CancellationToken.None);

        Assert.Equal(PasswordResetService.InvalidOrExpired, reset.Error);
    }

    [Fact]
    public async Task ResetAsync_WithAShortPassword_IsRefused()
    {
        await UserAsync();
        var service = Service();
        var issued = await service.IssueAsync(Email, CancellationToken.None);

        var reset = await service.ResetAsync(Email, issued!.Value.Token, "123", CancellationToken.None);
        var blank = await service.ResetAsync(Email, issued.Value.Token, "        ", CancellationToken.None);

        Assert.True(reset.IsFailure);
        Assert.NotEqual(PasswordResetService.InvalidOrExpired, reset.Error);
        Assert.True(blank.IsFailure);
    }

    [Fact]
    public async Task IssueAsync_GivesNoLinkForUnknownSocialOrDeletedAccounts()
    {
        Assert.Null(await Service().IssueAsync("ninguem@example.com", CancellationToken.None));
        Assert.Null(await Service().IssueAsync("", CancellationToken.None));

        await UserAsync(passwordHash: null); // entra com Google: recupera pelo Google
        Assert.Null(await Service().IssueAsync(Email, CancellationToken.None));
    }

    [Fact]
    public async Task ResetAsync_TwoSubmissionsOfTheSameLinkAtOnce_ChangeThePasswordOnce()
    {
        await UserAsync();
        var service = Service();
        var token = (await service.IssueAsync(Email, CancellationToken.None))!.Value.Token;

        var both = await Task.WhenAll(
            Task.Run(() => service.ResetAsync(Email, token, "primeira-senha", CancellationToken.None)),
            Task.Run(() => service.ResetAsync(Email, token, "segunda-senha", CancellationToken.None)));

        Assert.Single(both, r => r.IsSuccess);
        Assert.Single(both, r => r.Error == PasswordResetService.InvalidOrExpired);
    }
}
