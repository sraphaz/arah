using System.Text.Json;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Application.Services.Wellness;
using Arah.Domain.Financial;
using Arah.Domain.Membership;
using Arah.Domain.Wellness;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Payments;
using Arah.Infrastructure.Shared.InMemory;
using Arah.Modules.Moderation.Domain.Moderation;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>
/// Bem-estar (FASE51): quem publica espaço e serviço, público (moradores/visitantes), vagas, Pix com vaga
/// guardada, taxa configurável, recebimentos, cancelamento com e sem reembolso e o profissional cancelando.
/// </summary>
public sealed class WellnessServiceTests
{
    private const string Cpf = "52998224725";

    private sealed record Fixture(
        WellnessService Service,
        InMemoryWellnessRepository Repo,
        InMemoryTerritoryMembershipRepository Memberships,
        InMemoryReceivingAccountRepository Accounts,
        InMemoryUserBlockRepository Blocks,
        MockPaymentGateway Gateway,
        InMemoryDataStore Data,
        WellnessOptions Options,
        Guid TerritoryId)
    {
        public IReadOnlyList<NotificationDispatchPayload> Dispatched =>
            Data.OutboxMessages
                .Where(m => m.Type == "notification.dispatch")
                .Select(m => JsonSerializer.Deserialize<NotificationDispatchPayload>(m.PayloadJson, new JsonSerializerOptions(JsonSerializerDefaults.Web))!)
                .ToList();
    }

    /// <summary>Provedor de pagamento de mentira: só estorno e consulta (o Pix vem do gateway simulado).</summary>
    private sealed class FlakyRefundProvider : IPaymentProvider
    {
        public int RefundCalls { get; private set; }
        public int FailuresLeft { get; set; }
        public bool Refunded { get; private set; }
        public string Name => "fake";

        public Task<Arah.Application.Common.OperationResult<ProviderCharge>> CreateChargeAsync(ChargeRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Arah.Application.Common.OperationResult<ProviderCharge>> GetChargeAsync(string providerChargeId, CancellationToken cancellationToken) =>
            Task.FromResult(Arah.Application.Common.OperationResult<ProviderCharge>.Success(new ProviderCharge(
                providerChargeId, null, Refunded ? ChargeStatus.Refunded : ChargeStatus.Paid, 0, null, null, null, DateTime.UtcNow, null)));

        public Task<Arah.Application.Common.OperationResult<ProviderCharge>> RefundAsync(string providerChargeId, long? amountCents, string? reason, CancellationToken cancellationToken)
        {
            RefundCalls++;
            if (FailuresLeft > 0)
            {
                FailuresLeft--;
                return Task.FromResult(Arah.Application.Common.OperationResult<ProviderCharge>.Failure(PaymentProviderErrors.Unavailable));
            }

            Refunded = true;
            return GetChargeAsync(providerChargeId, cancellationToken);
        }

        public PaymentWebhookEvent ParseWebhook(IReadOnlyDictionary<string, string> headers, string body) => PaymentWebhookEvent.Rejected;
    }

    private static Fixture Create(WellnessOptions? options = null, IPaymentProvider? provider = null)
    {
        var shared = new InMemorySharedStore();
        var data = new InMemoryDataStore();
        var memberships = new InMemoryTerritoryMembershipRepository(shared);
        var users = new InMemoryUserRepository(shared);
        var access = new AccessEvaluator(
            memberships,
            new InMemoryMembershipCapabilityRepository(shared),
            new InMemorySystemPermissionRepository(shared),
            new MembershipAccessRules(memberships, new InMemoryMembershipSettingsRepository(shared), users, new InMemoryFeatureFlagService()),
            CacheTestHelper.CreateDistributedCacheService());
        var blocks = new InMemoryUserBlockRepository(data);
        var repo = new InMemoryWellnessRepository(data);
        var accounts = new InMemoryReceivingAccountRepository(shared);
        var gateway = new MockPaymentGateway();
        var opts = (options ?? new WellnessOptions()).Validate();
        var service = new WellnessService(repo, memberships, access, users, blocks, new InMemoryUnitOfWork(), gateway, accounts, provider, opts,
            new InMemoryOutbox(data));
        return new Fixture(service, repo, memberships, accounts, blocks, gateway, data, opts, Guid.NewGuid());
    }

    private static async Task<Guid> MemberAsync(Fixture f, MembershipRole role)
    {
        var userId = Guid.NewGuid();
        await f.Memberships.AddAsync(
            new TerritoryMembership(
                Guid.NewGuid(), userId, f.TerritoryId, role,
                role == MembershipRole.Resident ? ResidencyVerification.GeoVerified : ResidencyVerification.None,
                null, null, DateTime.UtcNow),
            CancellationToken.None);
        return userId;
    }

    private static async Task ReceivingAccountAsync(Fixture f, Guid userId)
    {
        var now = DateTime.UtcNow;
        await f.Accounts.AddAsync(new ReceivingAccount(Guid.NewGuid(), userId, "Clara Ventos", ReceivingDocumentType.Cpf, Cpf,
            PixKeyType.Cpf, Cpf, ReceivingAccountStatus.Active, "acc_clara", null, now, now), CancellationToken.None);
    }

    private static WellnessOfferingInput Offering(
        WellnessPaymentMode payment = WellnessPaymentMode.Free,
        long price = 0,
        int capacity = 8,
        WellnessAudience audience = WellnessAudience.ResidentsAndVisitors,
        int? cancellationHours = 24,
        Guid? spaceId = null,
        WellnessFormat format = WellnessFormat.Group) =>
        new(spaceId, "Yoga ao nascer do sol", "Yoga", "Hatha suave para todos os níveis.", format, 60, capacity, price, payment,
            audience, cancellationHours, WellnessListingStatus.Active);

    private static async Task<WellnessOffering> OfferAsync(Fixture f, Guid provider, WellnessOfferingInput input)
    {
        var result = await f.Service.CreateOfferingAsync(provider, f.TerritoryId, input, CancellationToken.None);
        Assert.True(result.IsSuccess, result.Message);
        return result.Value!.Offering;
    }

    private static async Task<WellnessSession> SessionAsync(Fixture f, Guid provider, Guid offeringId, double hoursAhead = 72)
    {
        var result = await f.Service.AddSessionAsync(provider, offeringId, DateTime.UtcNow.AddHours(hoursAhead), CancellationToken.None);
        Assert.True(result.IsSuccess, result.Message);
        return result.Value!.Session;
    }

    [Fact]
    public async Task OnlyResidents_Publish_AndConfiguredLimitsApply()
    {
        var f = Create(new WellnessOptions { MaxCapacity = 10, MaxPriceCents = 15_000 });
        var resident = await MemberAsync(f, MembershipRole.Resident);
        var visitor = await MemberAsync(f, MembershipRole.Visitor);

        Assert.Equal(CommunityError.Forbidden, (await f.Service.CreateOfferingAsync(visitor, f.TerritoryId, Offering(), CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Forbidden, (await f.Service.CreateSpaceAsync(visitor, f.TerritoryId,
            new WellnessSpaceInput("Espaço Maré", null, null, null, false, WellnessListingStatus.Active), CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.CreateOfferingAsync(resident, f.TerritoryId, Offering(capacity: 11), CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.CreateOfferingAsync(resident, f.TerritoryId,
            Offering(WellnessPaymentMode.Direct, 20_000), CancellationToken.None)).Error);
        // Gratuito não tem preço; pago precisa de preço; individual tem uma vaga.
        Assert.Equal(CommunityError.Invalid, (await f.Service.CreateOfferingAsync(resident, f.TerritoryId, Offering(WellnessPaymentMode.Free, 1_000), CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.CreateOfferingAsync(resident, f.TerritoryId, Offering(WellnessPaymentMode.Direct, 0), CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.CreateOfferingAsync(resident, f.TerritoryId,
            Offering(capacity: 3, format: WellnessFormat.Individual), CancellationToken.None)).Error);

        var ok = await OfferAsync(f, resident, Offering(cancellationHours: null));
        Assert.Equal(f.Options.DefaultCancellationHours, ok.CancellationHours);
    }

    [Fact]
    public async Task VisitorAudience_CanBeTurnedOff_ByConfiguration()
    {
        var f = Create(new WellnessOptions { AllowVisitorAudience = false });
        var resident = await MemberAsync(f, MembershipRole.Resident);
        var result = await f.Service.CreateOfferingAsync(resident, f.TerritoryId, Offering(audience: WellnessAudience.ResidentsAndVisitors), CancellationToken.None);
        Assert.Equal(CommunityError.Invalid, result.Error);
    }

    [Fact]
    public async Task ChargingInApp_NeedsReceivingAccount()
    {
        var f = Create();
        var provider = await MemberAsync(f, MembershipRole.Resident);
        var without = await f.Service.CreateOfferingAsync(provider, f.TerritoryId, Offering(WellnessPaymentMode.InApp, 6_000), CancellationToken.None);
        Assert.Equal(CommunityError.Conflict, without.Error);

        await ReceivingAccountAsync(f, provider);
        await OfferAsync(f, provider, Offering(WellnessPaymentMode.InApp, 6_000));
    }

    [Fact]
    public async Task Space_TakesOtherProviders_OnlyWhenOpen_AndShowsTheirTimesInItsAgenda()
    {
        var f = Create();
        var owner = await MemberAsync(f, MembershipRole.Resident);
        var other = await MemberAsync(f, MembershipRole.Resident);
        var visitor = await MemberAsync(f, MembershipRole.Visitor);
        var closed = (await f.Service.CreateSpaceAsync(owner, f.TerritoryId,
            new WellnessSpaceInput("Casa Holística da Vila", "Sala ampla", "Rua das Flores, 10", new[] { "Reiki", "reiki", "Massagem" }, false,
                WellnessListingStatus.Active), CancellationToken.None)).Value!.Space;
        Assert.Equal(new[] { "Reiki", "Massagem" }, closed.Categories);

        Assert.Equal(CommunityError.Forbidden, (await f.Service.CreateOfferingAsync(other, f.TerritoryId, Offering(spaceId: closed.Id), CancellationToken.None)).Error);
        await OfferAsync(f, owner, Offering(spaceId: closed.Id));

        var open = (await f.Service.CreateSpaceAsync(owner, f.TerritoryId,
            new WellnessSpaceInput("Espaço Maré Yoga", null, null, null, true, WellnessListingStatus.Active), CancellationToken.None)).Value!.Space;
        var offering = await OfferAsync(f, other, Offering(spaceId: open.Id));
        Assert.Equal(WellnessSpaceApproval.Pending, offering.SpaceApproval);
        Assert.Equal(CommunityError.Conflict, (await f.Service.AddSessionAsync(other, offering.Id, DateTime.UtcNow.AddHours(72), CancellationToken.None)).Error);
        Assert.True((await f.Service.DecideSpaceRequestAsync(owner, offering.Id, true, CancellationToken.None)).IsSuccess);
        var session = await SessionAsync(f, other, offering.Id);

        var detail = await f.Service.GetSpaceAsync(visitor, open.Id, CancellationToken.None);
        Assert.True(detail.IsSuccess);
        var slot = Assert.Single(detail.Value!.Agenda);
        Assert.Equal(session.Id, slot.Session.Id);
        Assert.Equal("Espaço Maré Yoga", slot.SpaceName);
        Assert.True(slot.CanBook);
    }

    [Fact]
    public async Task Audience_ResidentsOnly_BlocksVisitors_AndBlockedPeopleCannotBook()
    {
        var f = Create();
        var provider = await MemberAsync(f, MembershipRole.Resident);
        var visitor = await MemberAsync(f, MembershipRole.Visitor);
        var resident = await MemberAsync(f, MembershipRole.Resident);
        var outsider = Guid.NewGuid();
        var offering = await OfferAsync(f, provider, Offering(audience: WellnessAudience.ResidentsOnly));
        var session = await SessionAsync(f, provider, offering.Id);

        Assert.Equal(CommunityError.Forbidden, (await f.Service.BookAsync(visitor, session.Id, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.NotFound, (await f.Service.BookAsync(outsider, session.Id, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.BookAsync(provider, session.Id, CancellationToken.None)).Error);

        await f.Blocks.AddAsync(new UserBlock(provider, resident, DateTime.UtcNow), CancellationToken.None);
        Assert.Equal(CommunityError.Forbidden, (await f.Service.BookAsync(resident, session.Id, CancellationToken.None)).Error);
    }

    [Fact]
    public async Task FreeBooking_ConfirmsAtOnce_RespectsCapacity_AndOneSpotPerPerson()
    {
        var f = Create();
        var provider = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Visitor);
        var bia = await MemberAsync(f, MembershipRole.Resident);
        var offering = await OfferAsync(f, provider, Offering(capacity: 1));
        var session = await SessionAsync(f, provider, offering.Id);

        var booked = await f.Service.BookAsync(ana, session.Id, CancellationToken.None);
        Assert.True(booked.IsSuccess, booked.Message);
        Assert.Equal(WellnessBookingStatus.Confirmed, booked.Value!.Booking.Status);
        Assert.Contains(f.Dispatched, d => d.Kind == "wellness.booked" && d.Recipients.Contains(provider));

        Assert.Equal(CommunityError.Conflict, (await f.Service.BookAsync(ana, session.Id, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Conflict, (await f.Service.BookAsync(bia, session.Id, CancellationToken.None)).Error);

        var view = await f.Service.GetOfferingAsync(bia, offering.Id, CancellationToken.None);
        var slot = Assert.Single(view.Value!.Sessions);
        Assert.Equal(0, slot.SpotsLeft);
        Assert.False(slot.CanBook);
    }

    [Fact]
    public async Task InAppPayment_HoldsSpot_ConfirmsWhenPixArrives_AndProviderSeesNetReceivable()
    {
        var f = Create(new WellnessOptions { PlatformFeePercent = 12.5m });
        var provider = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        await ReceivingAccountAsync(f, provider);
        var offering = await OfferAsync(f, provider, Offering(WellnessPaymentMode.InApp, 8_000));
        var session = await SessionAsync(f, provider, offering.Id);

        var booked = await f.Service.BookAsync(ana, session.Id, CancellationToken.None);
        Assert.True(booked.IsSuccess, booked.Message);
        var booking = booked.Value!.Booking;
        Assert.Equal(WellnessBookingStatus.AwaitingPayment, booking.Status);
        Assert.Equal(1_000, booking.PlatformFeeCents);
        Assert.Equal(7_000, booking.NetToProviderCents);
        Assert.False(string.IsNullOrEmpty(booked.Value.PixCopyPasteCode));
        // Ninguém é avisado antes do pagamento cair.
        Assert.DoesNotContain(f.Dispatched, d => d.Kind == "wellness.booked");

        var early = await f.Service.ConfirmPaymentAsync(ana, booking.Id, CancellationToken.None);
        Assert.Equal(CommunityError.Conflict, early.Error);

        var stored = await f.Repo.GetBookingAsync(booking.Id, CancellationToken.None);
        f.Gateway.SimulatePaymentApproved(stored!.GatewayPaymentId!);
        var confirmed = await f.Service.ConfirmPaymentAsync(ana, booking.Id, CancellationToken.None);
        Assert.True(confirmed.IsSuccess, confirmed.Message);
        Assert.Equal(WellnessBookingStatus.Confirmed, confirmed.Value!.Booking.Status);
        Assert.NotNull(confirmed.Value.Booking.PaidAtUtc);
        Assert.Contains(f.Dispatched, d => d.Kind == "wellness.booked" && d.Recipients.Contains(provider));

        // Idempotente: confirmar de novo não muda nada.
        Assert.True((await f.Service.ConfirmPaymentAsync(ana, booking.Id, CancellationToken.None)).IsSuccess);
        Assert.Single(f.Dispatched, d => d.Kind == "wellness.booked");

        var receivables = await f.Service.GetReceivablesAsync(provider, f.TerritoryId, 1, 20, CancellationToken.None);
        Assert.True(receivables.HasReceivingAccount);
        Assert.Equal(7_000, receivables.ScheduledCents);
        Assert.Equal(0, receivables.AvailableCents);
        Assert.Equal(1_000, receivables.FeesCents);
        Assert.False(Assert.Single(receivables.Items).Available);
    }

    [Fact]
    public async Task ExpiredHold_FreesTheSpot_AndLatePixAfterSoldOut_IsRefunded()
    {
        var f = Create();
        var provider = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var bia = await MemberAsync(f, MembershipRole.Resident);
        await ReceivingAccountAsync(f, provider);
        var offering = await OfferAsync(f, provider, Offering(WellnessPaymentMode.InApp, 5_000, capacity: 1));
        var session = await SessionAsync(f, provider, offering.Id);

        // Ana guardou a vaga, mas o prazo do Pix venceu.
        var now = DateTime.UtcNow;
        var late = new WellnessBooking(Guid.NewGuid(), session.Id, offering.Id, f.TerritoryId, provider, ana, 5_000, 500,
            WellnessPaymentMode.InApp, WellnessBookingStatus.AwaitingPayment, session.StartsAtUtc.AddHours(-24), now.AddMinutes(-1), now.AddMinutes(-20), now.AddMinutes(-20));
        Assert.Equal(WellnessSpotOutcome.Done, await f.Repo.TryReserveAsync(late, 1, now.AddMinutes(-20), null, CancellationToken.None));
        var anaIntent = await f.Gateway.CreatePaymentIntentAsync(late.Id, 5_000, "BRL", PaymentMethod.Pix, null, CancellationToken.None);
        await f.Repo.AttachPaymentAsync(late.Id, anaIntent.Value!.GatewayPaymentId, now, CancellationToken.None);

        // Bia pega a vaga e paga.
        var bias = await f.Service.BookAsync(bia, session.Id, CancellationToken.None);
        Assert.True(bias.IsSuccess, bias.Message);
        f.Gateway.SimulatePaymentApproved((await f.Repo.GetBookingAsync(bias.Value!.Booking.Id, CancellationToken.None))!.GatewayPaymentId!);
        Assert.True((await f.Service.ConfirmPaymentAsync(bia, bias.Value.Booking.Id, CancellationToken.None)).IsSuccess);

        // O Pix da Ana cai depois: sem vaga, cancela e devolve.
        f.Gateway.SimulatePaymentApproved(anaIntent.Value.GatewayPaymentId);
        var anas = await f.Service.ConfirmPaymentAsync(ana, late.Id, CancellationToken.None);
        Assert.Equal(CommunityError.Conflict, anas.Error);
        var stored = await f.Repo.GetBookingAsync(late.Id, CancellationToken.None);
        Assert.Equal(WellnessBookingStatus.Cancelled, stored!.Status);
        Assert.Equal(5_000, stored.RefundCents);
        Assert.Equal(WellnessRefundStatus.Refunded, stored.RefundStatus);
        Assert.Contains(f.Dispatched, d => d.Kind == "wellness.full" && d.Recipients.Contains(ana));
    }

    [Fact]
    public async Task ParticipantCancel_RefundsInsideTheWindow_ButNotAfterIt()
    {
        var f = Create();
        var provider = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var bia = await MemberAsync(f, MembershipRole.Resident);
        await ReceivingAccountAsync(f, provider);

        // Janela de 24 h, horário daqui a 3 dias: dá para cancelar com reembolso.
        var flexible = await OfferAsync(f, provider, Offering(WellnessPaymentMode.InApp, 6_000, cancellationHours: 24));
        var soon = await SessionAsync(f, provider, flexible.Id, 72);
        var anaBooking = await PaidBookingAsync(f, ana, soon.Id);
        var cancelled = await f.Service.CancelBookingAsync(ana, anaBooking, CancellationToken.None);
        Assert.True(cancelled.IsSuccess, cancelled.Message);
        Assert.Equal(6_000, cancelled.Value!.Booking.RefundCents);
        Assert.Equal(WellnessRefundStatus.Refunded, cancelled.Value.Booking.RefundStatus);
        Assert.Contains(f.Dispatched, d => d.Kind == "wellness.booking_cancelled" && d.Recipients.Contains(provider));

        // Janela de 100 h, horário daqui a 3 dias: o prazo já passou, cancela sem reembolso.
        var strict = await OfferAsync(f, provider, Offering(WellnessPaymentMode.InApp, 6_000, cancellationHours: 100));
        var strictSession = await SessionAsync(f, provider, strict.Id, 75);
        var biaBooking = await PaidBookingAsync(f, bia, strictSession.Id);
        var view = await f.Service.GetBookingAsync(bia, biaBooking, CancellationToken.None);
        Assert.True(view.Value!.CanCancel);
        Assert.False(view.Value.CancelRefunds);
        var noRefund = await f.Service.CancelBookingAsync(bia, biaBooking, CancellationToken.None);
        Assert.Equal(0, noRefund.Value!.Booking.RefundCents);

        // O profissional recebe o cancelamento fora do prazo, não o reembolsado.
        var receivables = await f.Service.GetReceivablesAsync(provider, f.TerritoryId, 1, 20, CancellationToken.None);
        var item = Assert.Single(receivables.Items);
        Assert.Equal(biaBooking, item.Booking.Id);
    }

    [Fact]
    public async Task ProviderCancelsSession_EveryoneIsRefundedAndNotified()
    {
        var f = Create();
        var provider = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var bia = await MemberAsync(f, MembershipRole.Visitor);
        await ReceivingAccountAsync(f, provider);
        var offering = await OfferAsync(f, provider, Offering(WellnessPaymentMode.InApp, 4_000, cancellationHours: 0));
        var session = await SessionAsync(f, provider, offering.Id);
        var anaBooking = await PaidBookingAsync(f, ana, session.Id);
        var pending = await f.Service.BookAsync(bia, session.Id, CancellationToken.None);
        Assert.True(pending.IsSuccess, pending.Message);

        Assert.Equal(CommunityError.Forbidden, (await f.Service.CancelSessionAsync(ana, session.Id, CancellationToken.None)).Error);
        var result = await f.Service.CancelSessionAsync(provider, session.Id, CancellationToken.None);
        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(WellnessSessionStatus.Cancelled, result.Value!.Session.Status);

        var paid = await f.Repo.GetBookingAsync(anaBooking, CancellationToken.None);
        Assert.Equal(WellnessBookingStatus.Cancelled, paid!.Status);
        Assert.Equal(WellnessRefundStatus.Refunded, paid.RefundStatus);
        var unpaid = await f.Repo.GetBookingAsync(pending.Value!.Booking.Id, CancellationToken.None);
        Assert.Equal(WellnessBookingStatus.Cancelled, unpaid!.Status);
        Assert.Equal(0, unpaid.RefundCents);
        Assert.Contains(f.Dispatched, d => d.Kind == "wellness.cancelled" && d.Recipients.Contains(ana));
        Assert.Equal(CommunityError.Conflict, (await f.Service.BookAsync(bia, session.Id, CancellationToken.None)).Error);
    }

    [Fact]
    public async Task Sessions_MustBeInTheWindow_AndNotOverlap()
    {
        var f = Create(new WellnessOptions { MaxDaysAhead = 30, MinLeadMinutes = 60 });
        var provider = await MemberAsync(f, MembershipRole.Resident);
        var offering = await OfferAsync(f, provider, Offering());

        Assert.Equal(CommunityError.Invalid, (await f.Service.AddSessionAsync(provider, offering.Id, DateTime.UtcNow.AddMinutes(30), CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.AddSessionAsync(provider, offering.Id, DateTime.UtcNow.AddDays(31), CancellationToken.None)).Error);
        var first = await SessionAsync(f, provider, offering.Id, 48);
        Assert.Equal(CommunityError.Conflict, (await f.Service.AddSessionAsync(provider, offering.Id, first.StartsAtUtc.AddMinutes(30), CancellationToken.None)).Error);
        await SessionAsync(f, provider, offering.Id, 50);
    }

    [Fact]
    public async Task PixArrivingAfterCancellation_IsRefunded()
    {
        var f = Create();
        var provider = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        await ReceivingAccountAsync(f, provider);
        var offering = await OfferAsync(f, provider, Offering(WellnessPaymentMode.InApp, 5_000));
        var session = await SessionAsync(f, provider, offering.Id);
        var booked = await f.Service.BookAsync(ana, session.Id, CancellationToken.None);
        Assert.True(booked.IsSuccess, booked.Message);

        // Ana desiste antes de pagar, mas o Pix já tinha sido feito e cai depois.
        Assert.True((await f.Service.CancelBookingAsync(ana, booked.Value!.Booking.Id, CancellationToken.None)).IsSuccess);
        var stored = await f.Repo.GetBookingAsync(booked.Value.Booking.Id, CancellationToken.None);
        f.Gateway.SimulatePaymentApproved(stored!.GatewayPaymentId!);
        var (found, error) = await f.Service.ConfirmFromProviderAsync(stored.Id, stored.GatewayPaymentId!, CancellationToken.None);

        Assert.True(found);
        Assert.StartsWith("This booking was cancelled", error);
        var refunded = await f.Repo.GetBookingAsync(stored.Id, CancellationToken.None);
        Assert.Equal(WellnessBookingStatus.Cancelled, refunded!.Status);
        Assert.Equal(5_000, refunded.RefundCents);
        Assert.Equal(WellnessRefundStatus.Refunded, refunded.RefundStatus);
        // O recebimento do profissional não conta o que foi devolvido.
        Assert.Empty((await f.Service.GetReceivablesAsync(provider, f.TerritoryId, 1, 20, CancellationToken.None)).Items);
    }

    [Fact]
    public async Task RefundThatFailsAtTheProvider_IsRetriedLater()
    {
        var refunds = new FlakyRefundProvider { FailuresLeft = 1 };
        var f = Create(provider: refunds);
        var provider = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        await ReceivingAccountAsync(f, provider);
        var offering = await OfferAsync(f, provider, Offering(WellnessPaymentMode.InApp, 4_000, cancellationHours: 24));
        var session = await SessionAsync(f, provider, offering.Id);
        var bookingId = await PaidBookingAsync(f, ana, session.Id);

        var cancelled = await f.Service.CancelBookingAsync(ana, bookingId, CancellationToken.None);
        Assert.True(cancelled.IsSuccess, cancelled.Message);
        Assert.Equal(WellnessRefundStatus.Pending, (await f.Repo.GetBookingAsync(bookingId, CancellationToken.None))!.RefundStatus);

        // Ainda dentro da espera, o worker não mexe; depois dela, tenta de novo e conclui.
        Assert.Equal(0, await f.Service.RetryPendingRefundsAsync(10, CancellationToken.None));
        Assert.Equal(1, await f.Service.RetryPendingRefundsAsync(10, CancellationToken.None, DateTime.UtcNow.AddHours(1)));
        Assert.Equal(WellnessRefundStatus.Refunded, (await f.Repo.GetBookingAsync(bookingId, CancellationToken.None))!.RefundStatus);
        Assert.Equal(2, refunds.RefundCalls);
    }

    [Fact]
    public async Task WithARealProvider_TheProfessionalNeedsAnAccountLinkedToIt()
    {
        var f = Create(provider: new FlakyRefundProvider());
        var provider = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var now = DateTime.UtcNow;
        // Conta ainda sem id no provedor (em análise): cadastrar o serviço pode, cobrar não.
        await f.Accounts.AddAsync(new ReceivingAccount(Guid.NewGuid(), provider, "Clara Ventos", ReceivingDocumentType.Cpf, Cpf,
            PixKeyType.Cpf, Cpf, ReceivingAccountStatus.Pending, null, null, now, now), CancellationToken.None);
        var offering = await OfferAsync(f, provider, Offering(WellnessPaymentMode.InApp, 4_000));
        var session = await SessionAsync(f, provider, offering.Id);

        var booked = await f.Service.BookAsync(ana, session.Id, CancellationToken.None);
        Assert.Equal(CommunityError.Conflict, booked.Error);
    }

    [Fact]
    public async Task ClosedSpace_StopsNewTimes_AndBlockedProvidersVanishFromItsAgenda()
    {
        var f = Create();
        var owner = await MemberAsync(f, MembershipRole.Resident);
        var other = await MemberAsync(f, MembershipRole.Resident);
        var viewer = await MemberAsync(f, MembershipRole.Visitor);
        var space = (await f.Service.CreateSpaceAsync(owner, f.TerritoryId,
            new WellnessSpaceInput("Espaço Maré Yoga", null, null, null, true, WellnessListingStatus.Active), CancellationToken.None)).Value!.Space;
        var offering = await OfferAsync(f, other, Offering(spaceId: space.Id));
        await f.Service.DecideSpaceRequestAsync(owner, offering.Id, true, CancellationToken.None);
        await SessionAsync(f, other, offering.Id, 48);

        // Quem bloqueou o profissional não vê os horários dele na agenda do espaço.
        await f.Blocks.AddAsync(new UserBlock(viewer, other, DateTime.UtcNow), CancellationToken.None);
        Assert.Empty((await f.Service.GetSpaceAsync(viewer, space.Id, CancellationToken.None)).Value!.Agenda);

        // O espaço fecha para outros profissionais: horários já abertos ficam, novos não.
        await f.Service.UpdateSpaceAsync(owner, space.Id,
            new WellnessSpaceInput("Espaço Maré Yoga", null, null, null, false, WellnessListingStatus.Active), CancellationToken.None);
        var again = await f.Service.AddSessionAsync(other, offering.Id, DateTime.UtcNow.AddHours(96), CancellationToken.None);
        Assert.Equal(CommunityError.Conflict, again.Error);
        Assert.Single((await f.Service.GetSpaceAsync(owner, space.Id, CancellationToken.None)).Value!.Agenda);
    }

    [Fact]
    public async Task CancelThatPromisedARefund_IsRefused_WhenTheWindowHasPassed()
    {
        var f = Create();
        var provider = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        await ReceivingAccountAsync(f, provider);
        var offering = await OfferAsync(f, provider, Offering(WellnessPaymentMode.InApp, 6_000, cancellationHours: 100));
        var session = await SessionAsync(f, provider, offering.Id, 75);
        var bookingId = await PaidBookingAsync(f, ana, session.Id);

        var refused = await f.Service.CancelBookingAsync(ana, bookingId, CancellationToken.None, requireRefund: true);
        Assert.Equal(CommunityError.Conflict, refused.Error);
        Assert.Equal(WellnessBookingStatus.Confirmed, (await f.Repo.GetBookingAsync(bookingId, CancellationToken.None))!.Status);
    }

    [Fact]
    public async Task SpaceOwner_ApprovesOrRejects_AndTheProviderIsNotified()
    {
        var f = Create();
        var owner = await MemberAsync(f, MembershipRole.Resident);
        var clara = await MemberAsync(f, MembershipRole.Resident);
        var tomas = await MemberAsync(f, MembershipRole.Resident);
        var space = (await f.Service.CreateSpaceAsync(owner, f.TerritoryId,
            new WellnessSpaceInput("Espaço Maré Yoga", null, null, null, true, WellnessListingStatus.Active), CancellationToken.None)).Value!.Space;
        var yoga = await OfferAsync(f, clara, Offering(spaceId: space.Id));
        var sound = await OfferAsync(f, tomas, Offering(spaceId: space.Id));
        Assert.Contains(f.Dispatched, d => d.Kind == "wellness.space_request" && d.Recipients.Contains(owner));

        // Só quem cuida do espaço vê e responde os pedidos; o próprio espaço não precisa de pedido.
        Assert.Equal(CommunityError.NotFound, (await f.Service.ListSpaceRequestsAsync(clara, space.Id, 1, 20, CancellationToken.None)).Error);
        Assert.Equal(2, (await f.Service.ListSpaceRequestsAsync(owner, space.Id, 1, 20, CancellationToken.None)).Value!.Items.Count);
        var firstPage = (await f.Service.ListSpaceRequestsAsync(owner, space.Id, 1, 1, CancellationToken.None)).Value!;
        Assert.Single(firstPage.Items);
        Assert.True(firstPage.HasMore);
        Assert.Equal(2, (await f.Service.GetSpaceAsync(owner, space.Id, CancellationToken.None)).Value!.PendingRequests);
        Assert.Equal(CommunityError.NotFound, (await f.Service.DecideSpaceRequestAsync(clara, sound.Id, true, CancellationToken.None)).Error);
        Assert.Equal(WellnessSpaceApproval.NotNeeded, (await OfferAsync(f, owner, Offering(spaceId: space.Id))).SpaceApproval);

        Assert.True((await f.Service.DecideSpaceRequestAsync(owner, yoga.Id, true, CancellationToken.None)).IsSuccess);
        Assert.True((await f.Service.DecideSpaceRequestAsync(owner, sound.Id, false, CancellationToken.None)).IsSuccess);
        Assert.Equal(CommunityError.Conflict, (await f.Service.DecideSpaceRequestAsync(owner, sound.Id, true, CancellationToken.None)).Error);
        Assert.Contains(f.Dispatched, d => d.Kind == "wellness.space_approved" && d.Recipients.Contains(clara));
        Assert.Contains(f.Dispatched, d => d.Kind == "wellness.space_rejected" && d.Recipients.Contains(tomas));

        // Recusado não abre horário ali; a lista do espaço só mostra o aceito e o do próprio espaço.
        Assert.Equal(CommunityError.Conflict, (await f.Service.AddSessionAsync(tomas, sound.Id, DateTime.UtcNow.AddHours(72), CancellationToken.None)).Error);
        var listed = await f.Service.ListOfferingsAsync(clara, f.TerritoryId, false, space.Id, null, 1, 20, CancellationToken.None);
        Assert.DoesNotContain(listed.Items, i => i.Offering.Id == sound.Id);
        Assert.Contains(listed.Items, i => i.Offering.Id == yoga.Id);

        // Mudar de espaço refaz o pedido.
        var other = (await f.Service.CreateSpaceAsync(owner, f.TerritoryId,
            new WellnessSpaceInput("Casa da Praia", null, null, null, true, WellnessListingStatus.Active), CancellationToken.None)).Value!.Space;
        var moved = await f.Service.UpdateOfferingAsync(tomas, sound.Id, Offering(spaceId: other.Id), CancellationToken.None);
        Assert.Equal(WellnessSpaceApproval.Pending, moved.Value!.Offering.SpaceApproval);

        // Uma resposta lida antes da troca (para o espaço antigo) não grava por cima do pedido novo.
        Assert.False(await f.Repo.TryDecideSpaceRequestAsync(sound.Id, space.Id, WellnessSpaceApproval.Approved, DateTime.UtcNow, CancellationToken.None));
        Assert.Equal(other.Id, (await f.Repo.GetOfferingAsync(sound.Id, CancellationToken.None))!.SpaceId);
        Assert.Equal(WellnessSpaceApproval.Pending, (await f.Repo.GetOfferingAsync(sound.Id, CancellationToken.None))!.SpaceApproval);
    }

    [Fact]
    public async Task SpaceApproval_CanBeTurnedOff_ByConfiguration()
    {
        var f = Create(new WellnessOptions { RequireSpaceApproval = false });
        var owner = await MemberAsync(f, MembershipRole.Resident);
        var clara = await MemberAsync(f, MembershipRole.Resident);
        var space = (await f.Service.CreateSpaceAsync(owner, f.TerritoryId,
            new WellnessSpaceInput("Espaço Maré Yoga", null, null, null, true, WellnessListingStatus.Active), CancellationToken.None)).Value!.Space;
        var yoga = await OfferAsync(f, clara, Offering(spaceId: space.Id));
        Assert.Equal(WellnessSpaceApproval.Approved, yoga.SpaceApproval);
        await SessionAsync(f, clara, yoga.Id);
    }

    [Fact]
    public async Task WeeklyRepeat_OpensEveryWeek_SkippingOverlapsAndTheLimit()
    {
        var f = Create(new WellnessOptions { MaxRecurringWeeks = 6, MaxDaysAhead = 30 });
        var provider = await MemberAsync(f, MembershipRole.Resident);
        var offering = await OfferAsync(f, provider, Offering());
        var first = DateTime.UtcNow.AddDays(3);
        // Já tem um horário na 2ª semana: essa fica de fora.
        await SessionAsync(f, provider, offering.Id, (first.AddDays(7) - DateTime.UtcNow).TotalHours);

        Assert.Equal(CommunityError.Invalid, (await f.Service.AddSessionsAsync(provider, offering.Id, first, 7, CancellationToken.None)).Error);
        var batch = await f.Service.AddSessionsAsync(provider, offering.Id, first, 6, CancellationToken.None);
        Assert.True(batch.IsSuccess, batch.Message);
        // Dias 3, 17 e 24 entram; o 10 cruza; 31 e 38 passam dos 30 dias.
        Assert.Equal(3, batch.Value!.Created.Count);
        Assert.Equal(3, batch.Value.Skipped);
        Assert.All(batch.Value.Created.Zip(batch.Value.Created.Skip(1)), pair =>
            Assert.True((pair.Second.Session.StartsAtUtc - pair.First.Session.StartsAtUtc).TotalDays >= 7));
    }

    [Fact]
    public async Task Reviews_OnlyAfterTheSession_OncePerBooking_AndFeedTheRating()
    {
        var f = Create();
        var provider = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var bia = await MemberAsync(f, MembershipRole.Resident);
        var offering = await OfferAsync(f, provider, Offering());
        var session = await SessionAsync(f, provider, offering.Id);
        var anaBooking = (await f.Service.BookAsync(ana, session.Id, CancellationToken.None)).Value!.Booking;

        // Antes do atendimento não dá.
        Assert.Equal(CommunityError.Conflict, (await f.Service.ReviewAsync(ana, anaBooking.Id, 5, null, CancellationToken.None)).Error);

        // Um atendimento que já aconteceu (gravado direto, no passado).
        var now = DateTime.UtcNow;
        var past = new WellnessSession(Guid.NewGuid(), offering.Id, f.TerritoryId, provider, null, now.AddHours(-3), 60, 8,
            WellnessSessionStatus.Scheduled, now.AddDays(-2));
        Assert.True(await f.Repo.TryAddSessionAsync(past, CancellationToken.None));
        var done = new WellnessBooking(Guid.NewGuid(), past.Id, offering.Id, f.TerritoryId, provider, bia, 0, 0, WellnessPaymentMode.Free,
            WellnessBookingStatus.Confirmed, past.StartsAtUtc, null, now.AddDays(-2), now.AddDays(-2));
        Assert.Equal(WellnessSpotOutcome.Done, await f.Repo.TryReserveAsync(done, 8, now.AddDays(-2), null, CancellationToken.None));

        Assert.Equal(CommunityError.NotFound, (await f.Service.ReviewAsync(ana, done.Id, 5, null, CancellationToken.None)).Error);
        Assert.Equal(CommunityError.Invalid, (await f.Service.ReviewAsync(bia, done.Id, 6, null, CancellationToken.None)).Error);
        var view = (await f.Service.ListMyBookingsAsync(bia, f.TerritoryId, true, 1, 20, CancellationToken.None)).Items.Single();
        Assert.True(view.CanReview);
        var review = await f.Service.ReviewAsync(bia, done.Id, 4, "  Aula ótima, chegue cedo.  ", CancellationToken.None);
        Assert.True(review.IsSuccess, review.Message);
        Assert.Equal("Aula ótima, chegue cedo.", review.Value!.Review.Comment);
        Assert.Equal(CommunityError.Conflict, (await f.Service.ReviewAsync(bia, done.Id, 5, null, CancellationToken.None)).Error);

        var detail = (await f.Service.GetOfferingAsync(ana, offering.Id, CancellationToken.None)).Value!;
        Assert.Equal(4.0, detail.RatingAverage);
        Assert.Equal(1, detail.RatingCount);
        Assert.Single((await f.Service.ListReviewsAsync(ana, offering.Id, 1, 20, CancellationToken.None)).Value!.Items);

        // Quem bloqueou a autora não vê a avaliação.
        await f.Blocks.AddAsync(new UserBlock(ana, bia, DateTime.UtcNow), CancellationToken.None);
        Assert.Empty((await f.Service.ListReviewsAsync(ana, offering.Id, 1, 20, CancellationToken.None)).Value!.Items);
        // E a média dela também não conta para quem bloqueou (lista e detalhe), só para os outros.
        Assert.Equal(0, (await f.Service.GetOfferingAsync(ana, offering.Id, CancellationToken.None)).Value!.RatingCount);
        var listed = await f.Service.ListOfferingsAsync(ana, f.TerritoryId, false, null, null, 1, 20, CancellationToken.None);
        Assert.Equal(0, listed.Items.Single(i => i.Offering.Id == offering.Id).RatingCount);
        Assert.Equal(1, (await f.Service.GetOfferingAsync(provider, offering.Id, CancellationToken.None)).Value!.RatingCount);
    }

    [Fact] // AC-F51-15
    public async Task Export_HasEveryWellnessCollection_AndDeletingTheAccountErasesTheReviews()
    {
        var f = Create();
        var bia = await MemberAsync(f, MembershipRole.Resident);
        var clara = await MemberAsync(f, MembershipRole.Resident);
        await f.Service.CreateSpaceAsync(bia, f.TerritoryId,
            new WellnessSpaceInput("Quintal da Lua", null, null, null, false, WellnessListingStatus.Active), CancellationToken.None);
        await OfferAsync(f, bia, Offering());
        var yoga = await OfferAsync(f, clara, Offering());
        var now = DateTime.UtcNow;
        var past = new WellnessSession(Guid.NewGuid(), yoga.Id, f.TerritoryId, clara, null, now.AddHours(-3), 60, 8,
            WellnessSessionStatus.Scheduled, now.AddDays(-2));
        Assert.True(await f.Repo.TryAddSessionAsync(past, CancellationToken.None));
        var done = new WellnessBooking(Guid.NewGuid(), past.Id, yoga.Id, f.TerritoryId, clara, bia, 0, 0, WellnessPaymentMode.Free,
            WellnessBookingStatus.Confirmed, past.StartsAtUtc, null, now.AddDays(-2), now.AddDays(-2));
        Assert.Equal(WellnessSpotOutcome.Done, await f.Repo.TryReserveAsync(done, 8, now.AddDays(-2), null, CancellationToken.None));
        Assert.True((await f.Service.ReviewAsync(bia, done.Id, 5, "Saí leve.", CancellationToken.None)).IsSuccess);

        var shared = new InMemorySharedStore();
        var exporter = new CommunityDataExporter(f.Memberships, f.Accounts, new InMemoryDemandRepository(shared),
            new InMemoryGroupBuyRepository(shared), new InMemoryStayRepository(shared), new InMemoryDeliveryRepository(shared),
            wellness: f.Repo);
        var export = await exporter.ExportAsync(bia, CancellationToken.None);
        Assert.Equal("Quintal da Lua", Assert.Single(export.WellnessSpaces).Name);
        Assert.Single(export.WellnessOfferings);
        Assert.Equal(done.Id, Assert.Single(export.WellnessBookings).Id);
        Assert.Equal("Saí leve.", Assert.Single(export.WellnessReviews).Comment);

        var summary = await f.Service.RetireUserAsync(bia, new[] { f.TerritoryId }, CancellationToken.None);
        Assert.Equal(1, summary.ReviewsDeleted);
        Assert.Equal(0, summary.Unfinished);
        Assert.Empty(await f.Repo.ListReviewsByUserAsync(bia, 0, 10, CancellationToken.None));
        Assert.Equal(0, (await f.Service.GetOfferingAsync(clara, yoga.Id, CancellationToken.None)).Value!.RatingCount);
    }

    [Fact]
    public async Task DeletingTheAccount_ClosesWellness_ForBothSides()
    {
        var f = Create();
        var provider = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var other = await MemberAsync(f, MembershipRole.Resident);
        await ReceivingAccountAsync(f, provider);
        var space = (await f.Service.CreateSpaceAsync(provider, f.TerritoryId,
            new WellnessSpaceInput("Espaço Maré Yoga", null, null, null, false, WellnessListingStatus.Active), CancellationToken.None)).Value!.Space;
        var offering = await OfferAsync(f, provider, Offering(WellnessPaymentMode.InApp, 5_000, spaceId: space.Id));
        var session = await SessionAsync(f, provider, offering.Id);
        var paid = await PaidBookingAsync(f, ana, session.Id);
        var otherOffering = await OfferAsync(f, other, Offering());
        var otherSession = await SessionAsync(f, other, otherOffering.Id);
        var mine = (await f.Service.BookAsync(provider, otherSession.Id, CancellationToken.None)).Value!.Booking;

        var summary = await f.Service.RetireUserAsync(provider, new[] { f.TerritoryId }, CancellationToken.None);

        Assert.Equal(1, summary.SpacesPaused);
        Assert.Equal(1, summary.OfferingsPaused);
        Assert.Equal(1, summary.SessionsCancelled);
        Assert.Equal(1, summary.BookingsCancelled);
        var anas = await f.Repo.GetBookingAsync(paid, CancellationToken.None);
        Assert.Equal(WellnessBookingStatus.Cancelled, anas!.Status);
        Assert.Equal(WellnessRefundStatus.Refunded, anas.RefundStatus);
        Assert.Equal(WellnessBookingStatus.Cancelled, (await f.Repo.GetBookingAsync(mine.Id, CancellationToken.None))!.Status);
        Assert.Equal(WellnessListingStatus.Paused, (await f.Repo.GetSpaceAsync(space.Id, CancellationToken.None))!.Status);
    }

    [Fact]
    public async Task MovingAnOffering_KeepsItsOpenTimes_InTheSpaceWhereTheyWereOpened()
    {
        var f = Create();
        var owner = await MemberAsync(f, MembershipRole.Resident);
        var clara = await MemberAsync(f, MembershipRole.Resident);
        var ana = await MemberAsync(f, MembershipRole.Resident);
        var mare = (await f.Service.CreateSpaceAsync(owner, f.TerritoryId,
            new WellnessSpaceInput("Espaço Maré Yoga", null, null, null, true, WellnessListingStatus.Active), CancellationToken.None)).Value!.Space;
        var praia = (await f.Service.CreateSpaceAsync(owner, f.TerritoryId,
            new WellnessSpaceInput("Casa da Praia", null, null, null, true, WellnessListingStatus.Active), CancellationToken.None)).Value!.Space;
        var yoga = await OfferAsync(f, clara, Offering(spaceId: mare.Id));
        Assert.True((await f.Service.DecideSpaceRequestAsync(owner, yoga.Id, true, CancellationToken.None)).IsSuccess);
        var session = await SessionAsync(f, clara, yoga.Id);

        // O serviço vai para outro espaço (pedido pendente lá); o horário já aberto continua acontecendo no Maré.
        Assert.True((await f.Service.UpdateOfferingAsync(clara, yoga.Id, Offering(spaceId: praia.Id), CancellationToken.None)).IsSuccess);

        foreach (var viewer in new[] { owner, ana })
        {
            var agenda = (await f.Service.GetSpaceAsync(viewer, mare.Id, CancellationToken.None)).Value!.Agenda;
            Assert.Equal(session.Id, Assert.Single(agenda).Session.Id);
        }

        Assert.Empty((await f.Service.GetSpaceAsync(ana, praia.Id, CancellationToken.None)).Value!.Agenda);
    }

    [Fact]
    public async Task DeletingTheAccount_CancelsEveryFutureTime_EvenBeyondTheCurrentPublishingWindow()
    {
        var f = Create();
        var clara = await MemberAsync(f, MembershipRole.Resident);
        var yoga = await OfferAsync(f, clara, Offering());
        await SessionAsync(f, clara, yoga.Id);
        // Aberto quando a janela de publicação era maior que a de hoje.
        var far = new WellnessSession(Guid.NewGuid(), yoga.Id, f.TerritoryId, clara, null,
            DateTime.UtcNow.AddDays(f.Options.MaxDaysAhead + 60), 60, 8, WellnessSessionStatus.Scheduled, DateTime.UtcNow);
        Assert.True(await f.Repo.TryAddSessionAsync(far, CancellationToken.None));
        // Mais horários que um lote da exclusão, para a leitura precisar avançar.
        var start = DateTime.UtcNow.AddDays(10);
        for (var i = 0; i < 520; i++)
        {
            Assert.True(await f.Repo.TryAddSessionAsync(new WellnessSession(Guid.NewGuid(), yoga.Id, f.TerritoryId, clara, null,
                start.AddHours(2 * i), 60, 8, WellnessSessionStatus.Scheduled, DateTime.UtcNow), CancellationToken.None));
        }

        var summary = await f.Service.RetireUserAsync(clara, new[] { f.TerritoryId }, CancellationToken.None);

        Assert.Equal(522, summary.SessionsCancelled);
        Assert.Equal(0, summary.Unfinished);
        // Depois da exclusão o serviço está pausado: um horário que chegasse atrasado não entra mais.
        Assert.False(await f.Repo.TryAddSessionAsync(new WellnessSession(Guid.NewGuid(), yoga.Id, f.TerritoryId, clara, null,
            DateTime.UtcNow.AddDays(5), 60, 8, WellnessSessionStatus.Scheduled, DateTime.UtcNow), CancellationToken.None));
        Assert.Equal(WellnessSessionStatus.Cancelled, (await f.Repo.GetSessionAsync(far.Id, CancellationToken.None))!.Status);
    }

    [Fact]
    public void ChargeSplit_SendsTheNetToTheProfessionalAccount()
    {
        var split = Assert.Single(ProviderPaymentGateway.SplitsFrom(new Dictionary<string, string>
        {
            [PaymentMetadata.SplitRecipientAccountId] = "acc_clara",
            [PaymentMetadata.SplitFixedCents] = "5400"
        }));
        Assert.Equal("acc_clara", split.RecipientAccountId);
        Assert.Equal(5_400, split.FixedCents);
        Assert.Empty(ProviderPaymentGateway.SplitsFrom(new Dictionary<string, string>()));
        Assert.Empty(ProviderPaymentGateway.SplitsFrom(new Dictionary<string, string> { [PaymentMetadata.SplitRecipientAccountId] = "acc", [PaymentMetadata.SplitFixedCents] = "0" }));
    }

    [Fact]
    public void Options_RejectOutOfRangeValues_AtStartup()
    {
        Assert.Throws<InvalidOperationException>(() => new WellnessOptions { PlatformFeePercent = 80 }.Validate());
        Assert.Throws<InvalidOperationException>(() => new WellnessOptions { DefaultCancellationHours = 500, MaxCancellationHours = 48 }.Validate());
        Assert.Throws<InvalidOperationException>(() => new WellnessOptions { Categories = new[] { " " } }.Validate());
        Assert.Equal(1_250, new WellnessOptions { PlatformFeePercent = 12.5m }.FeeFor(10_000));
        Assert.Equal(WellnessOptions.DefaultCategories, new WellnessOptions().EffectiveCategories);
    }

    private static async Task<Guid> PaidBookingAsync(Fixture f, Guid userId, Guid sessionId)
    {
        var booked = await f.Service.BookAsync(userId, sessionId, CancellationToken.None);
        Assert.True(booked.IsSuccess, booked.Message);
        var stored = await f.Repo.GetBookingAsync(booked.Value!.Booking.Id, CancellationToken.None);
        f.Gateway.SimulatePaymentApproved(stored!.GatewayPaymentId!);
        var confirmed = await f.Service.ConfirmPaymentAsync(userId, stored.Id, CancellationToken.None);
        Assert.True(confirmed.IsSuccess, confirmed.Message);
        return stored.Id;
    }
}
