using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Domain.Email;
using Arah.Domain.Events;
using Arah.Domain.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Arah.Infrastructure.Background;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Arah.Infrastructure.Email;

/// <summary>
/// Background worker que verifica eventos que começam em 24 horas e envia lembretes por email.
/// </summary>
public sealed class EventReminderWorker : BackgroundService, IRecurringJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EventReminderWorker> _logger;
    private readonly TimeSpan _processingInterval = TimeSpan.FromHours(1); // Verifica a cada hora

    // Fim (exclusivo) da janela já tratada nesta execução do processo: a próxima janela começa
    // exatamente aí, sem sobrepor (lembrete duplicado) nem deixar buraco.
    private DateTime? _lastWindowEndUtc;

    // Quem já recebeu o lembrete de cada evento (até o evento começar). Quando uma falha faz a janela
    // ser reprocessada, só quem ficou sem lembrete recebe de novo.
    private readonly Dictionary<(Guid EventId, Guid UserId), DateTime> _remindersSent = new();

    public EventReminderWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<EventReminderWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => "event-reminders";

    /// <inheritdoc />
    public TimeSpan Interval => _processingInterval;

    /// <inheritdoc />
    public Task RunOnceAsync(CancellationToken cancellationToken) => ProcessEventRemindersAsync(cancellationToken);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("EventReminderWorker started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessEventRemindersAsync(stoppingToken);
                await Task.Delay(_processingInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in EventReminderWorker main loop");
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }

        _logger.LogInformation("EventReminderWorker stopped");
    }

    private async Task ProcessEventRemindersAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var eventRepository = scope.ServiceProvider.GetRequiredService<ITerritoryEventRepository>();
        var participationRepository = scope.ServiceProvider.GetRequiredService<IEventParticipationRepository>();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var userPreferencesRepository = scope.ServiceProvider.GetRequiredService<IUserPreferencesRepository>();
        var emailQueueService = scope.ServiceProvider.GetRequiredService<EmailQueueService>();
        var configuration = scope.ServiceProvider.GetService<IConfiguration>();
        var baseUrl = scope.ServiceProvider.GetService<Arah.Application.Common.PublicLinks>()?.BaseUrl
            ?? configuration?[Arah.Application.Common.PublicLinks.ConfigurationKey] ?? string.Empty;

        // Eventos que começam por volta de 24 h a partir de agora; janelas consecutivas não se sobrepõem.
        var now = DateTime.UtcNow;
        var (reminderWindowStart, reminderWindowEnd) = ReminderWindow(now, _lastWindowEndUtc);

        // Buscar eventos agendados que começam na janela de 24 horas usando bounding box global
        // (latitude -90 a 90, longitude -180 a 180 cobre todo o globo)
        var events = await eventRepository.ListByBoundingBoxAsync(
            -90, 90, -180, 180,
            reminderWindowStart,
            reminderWindowEnd,
            null, // Todos os territórios
            cancellationToken);

        // Filtrar apenas eventos agendados; o fim da janela é exclusivo (o repositório inclui o limite)
        events = events
            .Where(e => e.Status == EventStatus.Scheduled)
            .Where(e => e.StartsAtUtc >= reminderWindowStart && e.StartsAtUtc < reminderWindowEnd)
            .ToList();

        if (events.Count == 0)
        {
            _lastWindowEndUtc = reminderWindowEnd;
            return;
        }

        _logger.LogInformation("Found {Count} events starting in 24 hours", events.Count);

        var emailsSent = 0;
        DateTime? earliestFailedStartUtc = null;
        void MarkFailed(DateTime startsAtUtc)
        {
            if (earliestFailedStartUtc is null || startsAtUtc < earliestFailedStartUtc)
            {
                earliestFailedStartUtc = startsAtUtc;
            }
        }

        foreach (var evt in events)
        {
            try
            {
                // Buscar participantes interessados ou confirmados
                var interestedParticipants = await participationRepository.ListByEventIdAsync(
                    evt.Id,
                    EventParticipationStatus.Interested,
                    cancellationToken);
                var confirmedParticipants = await participationRepository.ListByEventIdAsync(
                    evt.Id,
                    EventParticipationStatus.Confirmed,
                    cancellationToken);

                var allParticipantIds = interestedParticipants
                    .Select(p => p.UserId)
                    .Concat(confirmedParticipants.Select(p => p.UserId))
                    .Distinct()
                    .ToList();

                if (allParticipantIds.Count == 0)
                {
                    continue;
                }

                // Buscar usuários e suas preferências
                var users = await userRepository.ListByIdsAsync(allParticipantIds, cancellationToken);
                var preferencesLookup = new Dictionary<Guid, UserPreferences>();

                // Buscar preferências uma por uma (não há método batch)
                foreach (var userId in users.Select(u => u.Id))
                {
                    var prefs = await userPreferencesRepository.GetByUserIdAsync(userId, cancellationToken);
                    if (prefs is not null)
                    {
                        preferencesLookup[userId] = prefs;
                    }
                }

                foreach (var user in users)
                {
                    if (string.IsNullOrWhiteSpace(user.Email) || _remindersSent.ContainsKey((evt.Id, user.Id)))
                    {
                        continue;
                    }

                    // Verificar preferências de email
                    if (!preferencesLookup.TryGetValue(user.Id, out var userPrefs))
                    {
                        continue;
                    }

                    var emailPrefs = userPrefs.EmailPreferences;
                    if (!emailPrefs.ReceiveEmails)
                    {
                        continue;
                    }

                    if (!emailPrefs.EmailTypes.HasFlag(EmailTypes.Events))
                    {
                        continue;
                    }

                    // Criar template data
                    var templateData = new EventReminderEmailTemplateData
                    {
                        UserName = user.DisplayName,
                        BaseUrl = baseUrl,
                        EventName = evt.Title,
                        EventDate = evt.StartsAtUtc,
                        Location = evt.LocationLabel ?? $"{evt.Latitude:F6}, {evt.Longitude:F6}",
                        EventLink = $"{baseUrl}/events/{evt.Id}"
                    };

                    var emailMessage = new EmailMessage
                    {
                        To = user.Email,
                        Subject = $"Lembrete: {evt.Title} em 24 horas",
                        TemplateName = "event-reminder",
                        TemplateData = templateData,
                        Body = string.Empty
                    };

                    var enqueued = await emailQueueService.EnqueueEmailAsync(
                        emailMessage,
                        EmailQueuePriority.Normal,
                        cancellationToken: cancellationToken);

                    if (enqueued.IsFailure)
                    {
                        _logger.LogWarning("Reminder for event {EventId} not enqueued; will retry", evt.Id);
                        MarkFailed(evt.StartsAtUtc);
                        continue;
                    }

                    _remindersSent[(evt.Id, user.Id)] = evt.StartsAtUtc;
                    emailsSent++;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error processing reminder for event {EventId}", evt.Id);
                MarkFailed(evt.StartsAtUtc);
            }
        }

        // Com falha, a próxima janela recomeça no primeiro evento que falhou (quem já recebeu é pulado).
        _lastWindowEndUtc = NextWindowStart(reminderWindowEnd, earliestFailedStartUtc);
        foreach (var key in _remindersSent.Where(entry => entry.Value < now).Select(entry => entry.Key).ToList())
        {
            _remindersSent.Remove(key);
        }
    }

    /// <summary>Onde a próxima janela começa: no fim da atual, ou no primeiro evento cujo lembrete falhou.</summary>
    public static DateTime NextWindowStart(DateTime windowEndUtc, DateTime? earliestFailedStartUtc) =>
        earliestFailedStartUtc is { } failed && failed < windowEndUtc ? failed : windowEndUtc;

    /// <summary>
    /// Janela de eventos a lembrar: <c>[início, fim)</c> com fim = agora + 24 h. Na primeira execução o
    /// início é agora + 23 h; depois, o fim da janela anterior (nunca antes de agora). Antes a janela tinha
    /// 2 h e rodava a cada 1 h, então cada evento recebia o lembrete duas vezes.
    /// </summary>
    public static (DateTime StartUtc, DateTime EndUtc) ReminderWindow(DateTime nowUtc, DateTime? previousEndUtc)
    {
        var end = nowUtc.AddHours(24);
        var start = previousEndUtc ?? nowUtc.AddHours(23);
        if (start < nowUtc)
        {
            start = nowUtc;
        }

        if (start > end)
        {
            start = end;
        }

        return (start, end);
    }
}
