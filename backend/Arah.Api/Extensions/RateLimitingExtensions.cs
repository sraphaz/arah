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
            // Páginas públicas: chegam pelo Hosting, então várias pessoas podem dividir o mesmo IP.
            AddPartitionedPolicy(options, configuration, "public-page", permitLimit: 300, queueLimit: 0);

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
    /// BFF; o último X-Forwarded-For (o que o BFF acrescentou) só vale com
    /// <c>RateLimiting:TrustForwardedFor</c> ligado e quando o pedido vem de um IP listado em
    /// <c>RateLimiting:TrustedProxies</c> (separados por vírgula), ou de qualquer origem com
    /// <c>RateLimiting:TrustAnyProxy</c> (Cloud Run: o front-end do Google sempre acrescenta o IP real no fim).
    /// Sem isso, o cabeçalho é ignorado: quem chama a API direto não consegue escolher o próprio balde.
    /// Vindo do BFF, vale o IP que o BFF informa, provado pela chave <c>RateLimiting:BffClientIpKey</c>.
    /// </summary>
    public static string PartitionKey(HttpContext context, IConfiguration configuration)
    {
        var userId = context.User?.FindFirst("sub")?.Value;
        if (!string.IsNullOrEmpty(userId)) return $"user:{userId}";

        // Pedido vindo do BFF: o BFF diz qual é o IP de quem chamou e prova com a chave compartilhada.
        // Sem a chave certa o cabeçalho é ignorado (quem chama a API direto não escolhe o próprio balde).
        var bffKey = configuration.GetValue<string>("RateLimiting:BffClientIpKey");
        if (!string.IsNullOrEmpty(bffKey) &&
            context.Request.Headers.TryGetValue(BffClientIpKeyHeader, out var presented) &&
            FixedTimeEquals(presented.ToString(), bffKey) &&
            System.Net.IPAddress.TryParse(context.Request.Headers[BffClientIpHeader].ToString(), out var bffClient))
        {
            return $"ip:{bffClient}";
        }

        var remote = context.Connection.RemoteIpAddress;
        if (configuration.GetValue<bool>("RateLimiting:TrustForwardedFor") &&
            (configuration.GetValue<bool>("RateLimiting:TrustAnyProxy") || IsTrustedProxy(remote, configuration)))
        {
            var forwarded = context.Request.Headers["X-Forwarded-For"].ToString();
            var last = forwarded.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault();
            if (!string.IsNullOrEmpty(last)) return $"ip:{last}";
        }

        return $"ip:{remote?.ToString() ?? "unknown"}";
    }

    /// <summary>IP de quem chamou o BFF, enviado pelo BFF.</summary>
    public const string BffClientIpHeader = "X-Arah-Client-Ip";

    /// <summary>Chave compartilhada BFF ↔ API que prova que <see cref="BffClientIpHeader"/> veio do BFF.</summary>
    public const string BffClientIpKeyHeader = "X-Arah-Client-Ip-Key";

    private static bool FixedTimeEquals(string presented, string expected) =>
        System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.UTF8.GetBytes(presented),
            System.Text.Encoding.UTF8.GetBytes(expected));

    private static bool IsTrustedProxy(System.Net.IPAddress? remote, IConfiguration configuration)
    {
        if (remote is null) return false;
        var list = configuration.GetValue<string>("RateLimiting:TrustedProxies") ?? string.Empty;
        var address = remote.IsIPv4MappedToIPv6 ? remote.MapToIPv4() : remote;
        return list
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(entry => System.Net.IPAddress.TryParse(entry, out var proxy) && proxy.Equals(address));
    }
}
