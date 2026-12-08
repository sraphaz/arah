using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Domain.Users;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Security;
using Microsoft.Extensions.Options;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Auditoria 08/12, M2: o desafio de 2FA fica num armazenamento compartilhado (não na memória de uma instância),
/// vale uma vez só e é descartado depois de poucas tentativas erradas.
/// </summary>
public sealed class TwoFactorChallengeTests
{
    private const string TotpSeed = "JBSWY3DPEHPK3PXP";

    private static async Task<(AuthService service, InMemoryUserRepository users, User user)> Setup(ITwoFactorChallengeStore store, InMemorySharedStore? shared = null)
    {
        var users = new InMemoryUserRepository(shared ?? new InMemorySharedStore());
        var tokens = new JwtTokenService(Options.Create(new JwtOptions
        {
            Issuer = "Arah",
            Audience = "Arah",
            SigningKey = "test-secret-key-32-chars-long!",
            ExpirationMinutes = 15
        }));
        var service = new AuthService(users, tokens, new InMemoryRefreshTokenStore(), new InMemoryUnitOfWork(), challenges: store);
        var user = new User(Guid.NewGuid(), "Duas Etapas", $"{Guid.NewGuid():N}@example.com", null, $"DOC-{Guid.NewGuid():N}", null, null, "google", Guid.NewGuid().ToString("N"), DateTime.UtcNow);
        user.EnableTwoFactor(TotpSeed, "hash", DateTime.UtcNow);
        await users.AddAsync(user, CancellationToken.None);
        return (service, users, user);
    }

    private static string ValidCode() => new OtpNet.Totp(OtpNet.Base32Encoding.ToBytes(TotpSeed)).ComputeTotp();

    private static string WrongCode()
    {
        var valid = ValidCode();
        return valid == "000000" ? "111111" : "000000";
    }

    [Fact]
    public async Task Challenge_CreatedOnOneInstance_IsAcceptedOnAnother_AndOnlyOnce()
    {
        var store = new TwoFactorChallengeMemory();
        var shared = new InMemorySharedStore();
        var (instanceA, _, user) = await Setup(store, shared);
        var (instanceB, _, _) = await Setup(store, shared);
        // Mesma pessoa vista pelas duas "instâncias".
        var challengeId = await store.CreateAsync(user.Id, DateTime.UtcNow.AddMinutes(5), CancellationToken.None);

        var first = await instanceB.Verify2FAAsync(challengeId, ValidCode(), CancellationToken.None);
        Assert.True(first.IsSuccess, first.Error);

        var replay = await instanceA.Verify2FAAsync(challengeId, ValidCode(), CancellationToken.None);
        Assert.False(replay.IsSuccess);
        Assert.Equal("Invalid or expired challenge.", replay.Error);
    }

    [Fact]
    public async Task WrongCodes_DiscardTheChallenge_AfterTheLimit()
    {
        var store = new TwoFactorChallengeMemory();
        var (service, _, user) = await Setup(store);
        var challengeId = await store.CreateAsync(user.Id, DateTime.UtcNow.AddMinutes(5), CancellationToken.None);

        for (var i = 1; i < AuthService.MaxTwoFactorAttempts; i++)
        {
            var wrong = await service.Verify2FAAsync(challengeId, WrongCode(), CancellationToken.None);
            Assert.Equal("Invalid TOTP code.", wrong.Error);
        }

        var last = await service.Verify2FAAsync(challengeId, WrongCode(), CancellationToken.None);
        Assert.Equal("Too many attempts. Sign in again.", last.Error);

        // Nem o código certo salva o desafio descartado: é preciso entrar de novo.
        var afterLimit = await service.Verify2FAAsync(challengeId, ValidCode(), CancellationToken.None);
        Assert.Equal("Invalid or expired challenge.", afterLimit.Error);
    }

    [Fact]
    public async Task ExpiredChallenge_IsRejected()
    {
        var store = new TwoFactorChallengeMemory();
        var (service, _, user) = await Setup(store);
        var challengeId = await store.CreateAsync(user.Id, DateTime.UtcNow.AddSeconds(-1), CancellationToken.None);

        var result = await service.Verify2FAAsync(challengeId, ValidCode(), CancellationToken.None);
        Assert.Equal("Invalid or expired challenge.", result.Error);
    }
}
