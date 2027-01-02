using System.Text.Json;
using System.Text.Json.Serialization;
using Arah.Application.Interfaces;
using Arah.Application.Models;
using Arah.Application.Services;
using Arah.Domain.Users;
using Arah.Infrastructure.Postgres;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Arah.Infrastructure.Background;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Arah.Infrastructure.Outbox;

public sealed class OutboxDispatcherWorker : BackgroundService, IRecurringJob
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        MaxDepth = 64,
        ReferenceHandler = ReferenceHandler.IgnoreCycles
    };
    private static readonly TimeSpan[] RetrySchedule =
    {
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(30),
        TimeSpan.FromMinutes(2),
        TimeSpan.FromMinutes(10),
        TimeSpan.FromMinutes(30)
    };
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxDispatcherWorker> _logger;
    private readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(5);

    public OutboxDispatcherWorker(IServiceScopeFactory scopeFactory, ILogger<OutboxDispatcherWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => "outbox";

    /// <inheritdoc />
    public TimeSpan Interval => _pollInterval;

    /// <inheritdoc />
    public Task RunOnceAsync(CancellationToken cancellationToken) => ProcessBatchAsync(cancellationToken);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Banco fora do ar não pode derrubar o processo inteiro: registra e tenta no próximo ciclo.
                _logger.LogError(ex, "Outbox batch failed");
            }

            await Task.Delay(_pollInterval, stoppingToken);
        }
    }

    private async Task ProcessBatchAsync(CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ArahDbContext>();
        var now = DateTime.UtcNow;

        var messages = await dbContext.OutboxMessages
            .Where(message => message.ProcessedAtUtc == null &&
                              (message.ProcessAfterUtc == null || message.ProcessAfterUtc <= now))
            .OrderBy(message => message.OccurredAtUtc)
            .Take(20)
            .ToListAsync(stoppingToken);

        if (messages.Count == 0)
        {
            return;
        }

        var configuration = scope.ServiceProvider.GetService<Microsoft.Extensions.Configuration.IConfiguration>();
        var baseUrl = scope.ServiceProvider.GetService<Arah.Application.Common.PublicLinks>()?.BaseUrl
            ?? configuration?[Arah.Application.Common.PublicLinks.ConfigurationKey] ?? string.Empty;

        foreach (var message in messages)
        {
            var pushes = new List<PendingPush>();
            // Um escopo por mensagem: o aviso vai para o DbContext do módulo de notificações, que só o
            // IUnitOfWork grava. Antes só o ArahDbContext era salvo e o aviso se perdia (a mensagem ficava
            // como processada e a caixa de entrada vazia). Com escopo próprio, uma falha não contamina a próxima.
            using var messageScope = _scopeFactory.CreateScope();
            var services = messageScope.ServiceProvider;
            try
            {
                await HandleMessageAsync(
                    message,
                    pushes,
                    services.GetRequiredService<INotificationInboxRepository>(),
                    services.GetRequiredService<IUserPreferencesRepository>(),
                    services.GetService<EmailQueueService>(),
                    services.GetService<IUserRepository>(),
                    services.GetService<Arah.Application.Services.Notifications.NotificationConfigService>(),
                    baseUrl,
                    stoppingToken);
                await services.GetRequiredService<IUnitOfWork>().CommitAsync(stoppingToken);
                message.ProcessedAtUtc = DateTime.UtcNow;
                message.LastError = null;
                message.ProcessAfterUtc = null;
                await dbContext.SaveChangesAsync(stoppingToken);
                // Push só depois de gravar o aviso: uma nova tentativa da mensagem não manda push repetido.
                await SendPushesAsync(services.GetService<PushNotificationService>(), pushes, stoppingToken);
            }
            catch (DbUpdateException ex) when (IsUniqueViolation(ex))
            {
                // Aviso desta mensagem já gravado numa tentativa anterior.
                message.ProcessedAtUtc = DateTime.UtcNow;
                message.LastError = null;
                message.ProcessAfterUtc = null;
                await dbContext.SaveChangesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                message.Attempts++;
                message.LastError = ex.Message;
                message.ProcessAfterUtc = DateTime.UtcNow.Add(GetBackoffDelay(message.Attempts));
                await dbContext.SaveChangesAsync(stoppingToken);
                _logger.LogWarning(ex, "Outbox processing failed for message {MessageId}", message.Id);
            }
        }
    }

    /// <summary>Push a mandar depois que o aviso foi gravado.</summary>
    private sealed record PendingPush(Guid UserId, string Title, string Body, IReadOnlyDictionary<string, string> Data);

    private async Task SendPushesAsync(PushNotificationService? pushService, List<PendingPush> pushes, CancellationToken ct)
    {
        if (pushService is null || pushes.Count == 0) return;
        foreach (var push in pushes)
        {
            try
            {
                await pushService.SendToUserAsync(push.UserId, push.Title, push.Body, push.Data, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Push é melhor esforço: o aviso já está na caixa de entrada do app.
                _logger.LogWarning(ex, "Push failed for user {UserId}", push.UserId);
            }
        }
    }

    /// <summary>Dados do push: o tipo, o aviso e os dados do assunto (o app abre a tela certa).</summary>
    public static IReadOnlyDictionary<string, string> PushData(string kind, Guid notificationId, IReadOnlyDictionary<string, string>? data)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (data is not null)
        {
            foreach (var (key, value) in data)
            {
                if (!string.IsNullOrEmpty(key) && value is not null) result[key] = value;
            }
        }

        result["kind"] = kind;
        result["notificationId"] = notificationId.ToString();
        return result;
    }

    private static async Task HandleMessageAsync(
        Infrastructure.Postgres.Entities.OutboxMessageRecord message,
        List<PendingPush> pushes,
        INotificationInboxRepository inboxRepository,
        IUserPreferencesRepository preferencesRepository,
        EmailQueueService? emailQueueService,
        IUserRepository? userRepository,
        object? notificationConfigService,
        string baseUrl,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(message.Type, "notification.dispatch", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var payload = JsonSerializer.Deserialize<NotificationDispatchPayload>(message.PayloadJson, JsonOptions);
        if (payload is null)
        {
            throw new InvalidOperationException("Outbox payload is invalid.");
        }

        var dataJson = payload.Data is null
            ? null
            : JsonSerializer.Serialize(payload.Data, JsonOptions);

        // Obter configuração de notificações (territorial ou global)
        // Nota: Para obter territoryId, precisaríamos extrair do payload.Data se disponível
        // Por enquanto, usamos config global como fallback
        Arah.Application.Common.Result<Arah.Domain.Notifications.NotificationConfig>? notificationConfig = null;
        if (notificationConfigService is Arah.Application.Services.Notifications.NotificationConfigService service)
        {
            notificationConfig = await service.GetConfigAsync(null, cancellationToken); // Global por padrão
        }

        foreach (var recipient in payload.Recipients.Distinct())
        {
            // Verificar configuração avançada de notificações primeiro
            if (notificationConfig?.IsSuccess == true && notificationConfig.Value is not null)
            {
                var config = notificationConfig.Value;
                
                // Verificar se o tipo de notificação está habilitado na config
                if (config.NotificationTypes.TryGetValue(payload.Kind, out var typeConfig))
                {
                    if (!typeConfig.Enabled || !config.Enabled)
                    {
                        continue; // Tipo desabilitado na config
                    }
                }
            }

            // Verificar preferências do usuário antes de enviar notificação
            var preferences = await preferencesRepository.GetByUserIdAsync(recipient, cancellationToken);
            if (preferences is not null)
            {
                var shouldNotify = payload.Kind switch
                {
                    "post.created" => preferences.NotificationPreferences.PostsEnabled,
                    "comment.created" => preferences.NotificationPreferences.CommentsEnabled,
                    "event.created" => preferences.NotificationPreferences.EventsEnabled,
                    "alert.created" => preferences.NotificationPreferences.AlertsEnabled,
                    // Alerta da inteligência territorial (TI-3): mesma preferência dos alertas.
                    "intelligence.alert" => preferences.NotificationPreferences.AlertsEnabled,
                    // Pedido ou projeto que combina com uma oferta: convite, não resposta; dá para desligar.
                    Arah.Application.Events.MatchNotices.Demand or Arah.Application.Events.MatchNotices.Project => preferences.NotificationPreferences.MarketplaceEnabled,
                    "marketplace.inquiry" => preferences.NotificationPreferences.MarketplaceEnabled,
                    "report.created" => preferences.NotificationPreferences.ModerationEnabled,
                    "membership.request" => preferences.NotificationPreferences.MembershipRequestsEnabled,
                    _ => true // Notificações do sistema sempre habilitadas
                };

                if (!shouldNotify)
                {
                    continue; // Pular este destinatário
                }
            }

            // As mensagens saem uma de cada vez e cada aviso é gravado antes da próxima: a conta está em dia.
            if (Arah.Application.Events.MatchNotices.Includes(payload.Kind)
                && !Arah.Application.Events.MatchNotices.HasRoomFor(
                    payload.Kind, payload.Data, await inboxRepository.ListByUserAsync(recipient, 0, 100, cancellationToken), DateTime.UtcNow))
            {
                continue;
            }

            var notification = new UserNotification(
                Guid.NewGuid(),
                recipient,
                payload.Title,
                payload.Body,
                payload.Kind,
                dataJson,
                DateTime.UtcNow,
                null,
                message.Id);

            await inboxRepository.AddAsync(notification, cancellationToken);

            // Push só onde a configuração permite: tipo configurado sem "Push" fica só no app.
            var allowsPush = true;
            if (notificationConfig?.IsSuccess == true && notificationConfig.Value is not null &&
                notificationConfig.Value.NotificationTypes.TryGetValue(payload.Kind, out var pushTypeConfig))
            {
                allowsPush = pushTypeConfig.AllowedChannels.Contains("Push", StringComparer.OrdinalIgnoreCase);
            }

            if (allowsPush) pushes.Add(new PendingPush(recipient, payload.Title, payload.Body ?? string.Empty,
                PushData(payload.Kind, notification.Id, payload.Data)));

            // Enfileirar email se apropriado
            // Verificar configuração avançada para canais permitidos
            var shouldSendEmail = EmailNotificationMapper.ShouldSendEmail(payload.Kind);
            if (notificationConfig?.IsSuccess == true && notificationConfig.Value is not null)
            {
                var config = notificationConfig.Value;
                if (config.NotificationTypes.TryGetValue(payload.Kind, out var typeConfig))
                {
                    // Verificar se Email está nos canais permitidos
                    shouldSendEmail = shouldSendEmail && 
                        typeConfig.AllowedChannels.Contains("Email", StringComparer.OrdinalIgnoreCase);
                }
            }

            if (emailQueueService != null && shouldSendEmail)
            {
                // Verificar preferências de email do usuário
                var userPrefs = await preferencesRepository.GetByUserIdAsync(recipient, cancellationToken);
                if (userPrefs != null && userPrefs.EmailPreferences.ReceiveEmails)
                {
                    // Verificar se o tipo de email está habilitado
                    var emailType = GetEmailTypeForNotification(payload.Kind);
                    if (emailType != null && userPrefs.EmailPreferences.EmailTypes.HasFlag(emailType.Value))
                    {
                        // Usar template da config se disponível
                        string? templateName = null;
                        if (notificationConfig?.IsSuccess == true && notificationConfig.Value is not null)
                        {
                            notificationConfig.Value.Templates.TryGetValue(payload.Kind, out templateName);
                        }
                        templateName ??= EmailNotificationMapper.GetEmailTemplate(payload.Kind);

                        await EnqueueEmailForNotificationAsync(
                            emailQueueService,
                            userRepository,
                            recipient,
                            payload,
                            templateName,
                            baseUrl,
                            cancellationToken);
                    }
                }
            }
        }
    }

    private static EmailTypes? GetEmailTypeForNotification(string notificationKind)
    {
        return notificationKind switch
        {
            "event.created" or "event.reminder" => EmailTypes.Events,
            "marketplace.order.confirmed" => EmailTypes.Marketplace,
            "alert.critical" => EmailTypes.CriticalAlerts,
            _ => null
        };
    }

    private static async Task EnqueueEmailForNotificationAsync(
        EmailQueueService emailQueueService,
        IUserRepository? userRepository,
        Guid userId,
        NotificationDispatchPayload payload,
        string? templateName,
        string baseUrl,
        CancellationToken cancellationToken)
    {
        try
        {
            // Buscar usuário para obter email e nome
            var user = userRepository != null
                ? await userRepository.GetByIdAsync(userId, cancellationToken)
                : null;

            if (user == null || string.IsNullOrWhiteSpace(user.Email))
            {
                return; // Usuário não encontrado ou sem email
            }

            // Usar templateName passado como parâmetro (da config) ou fallback para padrão
            var finalTemplateName = templateName ?? EmailNotificationMapper.GetEmailTemplate(payload.Kind);
            if (finalTemplateName == null)
            {
                return; // Não há template para este tipo de notificação
            }

            var baseTemplateData = EmailNotificationMapper.CreateTemplateData(payload.Kind, payload, baseUrl);
            if (baseTemplateData == null)
            {
                return; // Não foi possível criar dados do template
            }

            // Criar nova instância com UserName atualizado
            object? templateData = baseTemplateData switch
            {
                EventReminderEmailTemplateData eventData => new EventReminderEmailTemplateData
                {
                    UserName = user.DisplayName,
                    BaseUrl = eventData.BaseUrl,
                    EventName = eventData.EventName,
                    EventDate = eventData.EventDate,
                    Location = eventData.Location,
                    EventLink = eventData.EventLink
                },
                MarketplaceOrderEmailTemplateData orderData => new MarketplaceOrderEmailTemplateData
                {
                    UserName = user.DisplayName,
                    BaseUrl = orderData.BaseUrl,
                    OrderId = orderData.OrderId,
                    Items = orderData.Items,
                    Total = orderData.Total,
                    SellerName = orderData.SellerName,
                    OrderLink = orderData.OrderLink
                },
                CriticalAlertEmailTemplateData alertData => new CriticalAlertEmailTemplateData
                {
                    UserName = user.DisplayName,
                    BaseUrl = alertData.BaseUrl,
                    AlertType = alertData.AlertType,
                    AlertTitle = alertData.AlertTitle,
                    AlertDescription = alertData.AlertDescription,
                    RecommendedActions = alertData.RecommendedActions,
                    MoreInfoLink = alertData.MoreInfoLink
                },
                _ => baseTemplateData
            };

            var priority = EmailNotificationMapper.GetEmailPriority(payload.Kind);

            var emailMessage = new EmailMessage
            {
                To = user.Email,
                Subject = payload.Title,
                Body = string.Empty, // Não usado quando TemplateName é fornecido
                TemplateName = finalTemplateName,
                TemplateData = templateData,
                IsHtml = true
            };

            await emailQueueService.EnqueueEmailAsync(emailMessage, priority, null, cancellationToken);
        }
        catch (Exception)
        {
            // Log mas não falha o processamento da notificação in-app
            // O email é opcional, a notificação in-app é essencial
            // Exceções são silenciadas para não quebrar o fluxo de notificações
        }
    }

    private static TimeSpan GetBackoffDelay(int attempts)
    {
        if (attempts <= 0)
        {
            return RetrySchedule[0];
        }

        return attempts <= RetrySchedule.Length
            ? RetrySchedule[attempts - 1]
            : RetrySchedule[^1];
    }

    private static bool IsUniqueViolation(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException postgresException &&
               postgresException.SqlState == PostgresErrorCodes.UniqueViolation;
    }
}
