using Arah.Domain.Deliveries;
using Arah.Domain.Users;
using Arah.Infrastructure.Shared.Postgres;
using Arah.Infrastructure.Shared.Postgres.Entities;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>Onde o entregador está (AC-F21-11) num Postgres de verdade: fica só a última posição, e o fim da corrida a apaga.</summary>
[Collection(PostgresDatabase.Collection)]
public sealed class PostgresCourierLocationTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly Guid _courier = Guid.NewGuid();

    private async Task<Guid> RunAsync()
    {
        PostgresDatabase.SkipIfMissing();
        var (now, requester) = (DateTime.UtcNow, Guid.NewGuid());
        await using var context = PostgresDatabase.CreateSharedContext();
        context.Users.Add(new UserRecord
        {
            Id = requester,
            DisplayName = "Pessoa Teste",
            AuthProvider = "teste",
            ExternalId = requester.ToString(),
            IdentityVerificationStatus = UserIdentityVerificationStatus.Unverified,
            CreatedAtUtc = now
        });
        var run = new DeliveryRequest(Guid.NewGuid(), Guid.NewGuid(), requester, "Padaria", "Casa 4", "Pão", DeliverySize.Small, null,
            DeliveryStatus.Accepted, _courier, now, now, now);
        await new PostgresDeliveryRepository(context).AddRequestAsync(run, Ct);
        await context.SaveChangesAsync();
        return run.Id;
    }

    private static async Task<T> WithRepositoryAsync<T>(Func<PostgresDeliveryRepository, Task<T>> action)
    {
        await using var context = PostgresDatabase.CreateSharedContext();
        return await action(new PostgresDeliveryRepository(context));
    }

    private Task<bool> ShareAsync(Guid id, Guid courier, double latitude) =>
        WithRepositoryAsync(r => r.TrySetCourierLocationAsync(id, courier, new CourierLocation(latitude, -45.6, DateTime.UtcNow), Ct));

    private static Task<CourierLocation?> LastAsync(Guid id) => WithRepositoryAsync(r => r.GetCourierLocationAsync(id, Ct));

    [SkippableFact]
    public async Task OnlyTheLastOneIsKept_AndOnlyFromTheCourier()
    {
        var id = await RunAsync();

        Assert.Null(await LastAsync(id));
        Assert.True(await ShareAsync(id, _courier, -23.1));
        Assert.True(await ShareAsync(id, _courier, -23.2));
        Assert.False(await ShareAsync(id, Guid.NewGuid(), -23.3));
        Assert.Equal(-23.2, (await LastAsync(id))!.Latitude);

        Assert.True(await WithRepositoryAsync(r => r.TrySetCourierLocationAsync(id, _courier, null, Ct)));
        Assert.Null(await LastAsync(id));
    }

    [SkippableTheory]
    [InlineData(DeliveryStatus.Open)]
    [InlineData(DeliveryStatus.Delivered)]
    [InlineData(DeliveryStatus.Cancelled)]
    public async Task TheEndOfTheRun_ErasesIt_AndNoOtherEnters(DeliveryStatus end)
    {
        var id = await RunAsync();
        Assert.True(await ShareAsync(id, _courier, -23.1));

        Assert.True(await WithRepositoryAsync(r => r.TryMoveAsync(id, new[] { DeliveryStatus.Accepted }, end, null, DateTime.UtcNow, Ct)));

        Assert.Null(await LastAsync(id));
        Assert.False(await ShareAsync(id, _courier, -23.2));
    }

    [SkippableFact]
    public async Task RemovingTheAccount_ErasesIt()
    {
        var id = await RunAsync();
        Assert.True(await ShareAsync(id, _courier, -23.1));

        await using (var context = PostgresDatabase.CreateSharedContext())
        {
            await new PostgresDeliveryRepository(context).ClearCourierLocationsAsync(_courier, Ct);
        }

        Assert.Null(await LastAsync(id));
    }
}
