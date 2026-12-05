using System.Security.Cryptography;
using System.Text;
using Arah.Infrastructure.Background;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers.Platform;

/// <summary>
/// Gatilho das tarefas periódicas para quem roda a API escalando a zero (ex.: Cloud Run com
/// Cloud Scheduler). Só existe com <c>BackgroundJobs:Mode=Scheduled</c> e um
/// <c>BackgroundJobs:TriggerToken</c> configurado; fora disso responde 404. TE-25.4.
/// </summary>
[ApiController]
[Route("api/v1/internal/jobs")]
[Produces("application/json")]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class InternalJobsController : ControllerBase
{
    public const string TokenHeader = "X-Arah-Jobs-Token";

    private readonly RecurringJobRunner _runner;
    private readonly IConfiguration _configuration;

    public InternalJobsController(RecurringJobRunner runner, IConfiguration configuration)
    {
        _runner = runner;
        _configuration = configuration;
    }

    [HttpPost("run")]
    [AllowAnonymous]
    public async Task<IActionResult> Run(
        [FromHeader(Name = TokenHeader)] string? token,
        CancellationToken cancellationToken)
    {
        var options = BackgroundJobsOptions.From(_configuration);
        if (!options.IsScheduled || string.IsNullOrWhiteSpace(options.TriggerToken))
        {
            return NotFound();
        }

        if (!TokenMatches(options.TriggerToken, token))
        {
            return Unauthorized();
        }

        var results = await _runner.RunDueAsync(DateTimeOffset.UtcNow, cancellationToken);
        if (results is null)
        {
            return Conflict(new { error = "already_running" });
        }

        return Ok(new { jobs = results });
    }

    public static bool TokenMatches(string expected, string? provided)
    {
        if (string.IsNullOrEmpty(provided))
        {
            return false;
        }

        var expectedBytes = SHA256.HashData(Encoding.UTF8.GetBytes(expected));
        var providedBytes = SHA256.HashData(Encoding.UTF8.GetBytes(provided));
        return CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }
}
