using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Threading.RateLimiting;

namespace Arah.Api.Extensions;

/// <summary>
/// Políticas de rate limiting: limitador global (por usuário/IP) e políticas nomeadas
/// (auth, feed, read, write) com respostas ProblemDetails 429.
/// </summary>
public static class RateLimitingExtensions
{
    public static IServiceCollection AddArahRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddRateLimiter(options =>
        {
            // Global: por pessoa (claim "sub") ou, sem login, por IP do cliente.
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: PartitionKey(context, configuration),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = configuration.GetValue<int>("RateLimiting:PermitLimit", 60),
                        Window = TimeSpan.FromSeconds(configuration.GetValue<int>("RateLimiting:WindowSeconds", 60)),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = configuration.GetValue<int>("RateLimiting:QueueLimit", 0)
                    }));

            // Políticas nomeadas, também por pessoa/IP: antes eram um balde único para o app inteiro
            // (ex.: 5 logins por minuto somando todo mundo). Valores ajustáveis em RateLimiting:Policies:<nome>.
            AddPartitionedPolicy(options, configuration, "auth", permitLimit: 5, queueLimit: 0);
            AddPartitionedPolicy(options, configuration, "feed", permitLimit: 100, queueLimit: 10);
            AddPartitionedPolicy(options, configuration, "read", permitLimit: 100, queueLimit: 10);
            AddPartitionedPolicy(options, configuration, "write", permitLimit: 30, queueLimit: 5);

            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

                // Add rate limit headers
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.Append("Retry-After", retryAfter.TotalSeconds.ToString());
                }

                await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Title = "Too Many Requests",
                    Status = StatusCodes.Status429TooManyRequests,
                    Detail = "Rate limit exceeded. Please try again later.",
                    Instance = context.HttpContext.Request.Path
                }, cancellationToken);
            };
        });

        return services;
    }

    private static void AddPartitionedPolicy(
        RateLimiterOptions options,
        IConfiguration configuration,
        string name,
        int permitLimit,
        int queueLimit)
    {
        var section = configuration.GetSection($"RateLimiting:Policies:{name}");
        var limit = section.GetValue("PermitLimit", permitLimit);
        var window = TimeSpan.FromSeconds(section.GetValue("WindowSeconds", 60));
        var queue = section.GetValue("QueueLimit", queueLimit);
        options.AddPolicy(name, context =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: $"{name}:{PartitionKey(context, configuration)}",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limit,
                    Window = window,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = queue
                }));
    }

    /// <summary>
    /// Quem está pedindo: a pessoa logada ou, sem login, o IP. Atrás do BFF todos chegam com o IP do
    /// BFF; com <c>RateLimiting:TrustForwardedFor</c> ligado, usa o último X-Forwarded-For (o que o BFF
    /// acrescentou). Ligue só quando a API não fica exposta direto, senão o cabeçalho pode ser forjado.
    /// </summary>
    public static string PartitionKey(HttpContext context, IConfiguration configuration)
    {
        var userId = context.User?.FindFirst("sub")?.Value;
        if (!string.IsNullOrEmpty(userId)) return $"user:{userId}";

        if (configuration.GetValue<bool>("RateLimiting:TrustForwardedFor"))
        {
            var forwarded = context.Request.Headers["X-Forwarded-For"].ToString();
            var last = forwarded.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault();
            if (!string.IsNullOrEmpty(last)) return $"ip:{last}";
        }

        return $"ip:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";
    }
}
