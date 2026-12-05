using Arah.Application.Services.Wellness;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Arah.Infrastructure.Background;

/// <summary>
/// Bem-estar (FASE51): tenta de novo os estornos que o provedor de pagamento recusou na hora (fora do
/// ar, limite de requisições). Roda a cada <see cref="WellnessOptions.RefundRetryMinutes"/>.
/// </summary>
public sealed class WellnessRefundWorker : BackgroundService
{
    private const int BatchSize = 50;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly WellnessOptions _options;
    private readonly ILogger<WellnessRefundWorker> _logger;

    public WellnessRefundWorker(IServiceScopeFactory scopeFactory, WellnessOptions options, ILogger<WellnessRefundWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromMinutes(_options.RefundRetryMinutes);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<WellnessService>();
                var done = await service.RetryPendingRefundsAsync(BatchSize, stoppingToken);
                if (done > 0)
                {
                    _logger.LogInformation("Wellness refunds completed on retry: {Count}", done);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error retrying wellness refunds");
            }

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
