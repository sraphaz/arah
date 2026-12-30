using Arah.Api.Contracts.Media;
using Arah.Api.Contracts.Projects;
using Arah.Api.Security;
using Arah.Application.Services;
using Arah.Application.Services.Media;
using Arah.Domain.Media;
using Arah.Domain.Projects;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Arah.Api.Controllers;

/// <summary>
/// Projetos do território (FASE63): moradores propõem e participam; vizinhos seguem e oferecem
/// ajuda às necessidades; a organização confirma e acompanha. Dinheiro não passa pelo projeto.
/// </summary>
[ApiController]
[Route("api/v1/projects")]
[Produces("application/json")]
[Tags("Projects")]
public sealed class ProjectsController : ControllerBase
{
    private readonly ProjectService _projects;
    private readonly CurrentUserAccessor _currentUserAccessor;
    private readonly EntityMediaService _media;

    public ProjectsController(ProjectService projects, CurrentUserAccessor currentUserAccessor, EntityMediaService media)
    {
        _projects = projects;
        _currentUserAccessor = currentUserAccessor;
        _media = media;
    }

    /// <summary>Projetos do território. Query: territoryId, filter (near|featured|mine), pageNumber, pageSize (até 50).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ListProjectsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ListProjectsResponse>> List(
        [FromQuery] Guid territoryId,
        CancellationToken cancellationToken,
        [FromQuery] string? filter = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (territoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });

        var listFilter = ProjectListFilter.Near;
        if (!string.IsNullOrWhiteSpace(filter) && !TryName(filter, out listFilter))
            return BadRequest(new { error = "Invalid filter." });

        var page = await _projects.ListAsync(userId.Value, territoryId, listFilter, pageNumber, pageSize, cancellationToken);
        var media = await _media.ListAsync(MediaOwnerType.Project, page.Items.Select(i => i.Project.Id).ToList(), cancellationToken);
        return Ok(new ListProjectsResponse(page.Items.Select(i => ToResponse(i, media)).ToList(), page.HasMore));
    }

    /// <summary>Propõe um projeto (só moradores). Nasce em formação.</summary>
    [HttpPost]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(ProjectDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create([FromBody] CreateProjectRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (request.TerritoryId == Guid.Empty) return BadRequest(new { error = "territoryId is required." });

        var area = ProjectArea.Other;
        if (!string.IsNullOrWhiteSpace(request.Area) && !TryName(request.Area, out area))
            return BadRequest(new { error = "Invalid area." });
        if (!TrySteps(request.Steps, out var steps))
            return BadRequest(new { error = "Invalid steps." });

        var result = await _projects.CreateAsync(
            userId.Value,
            new CreateProjectInput(
                request.TerritoryId, request.Title ?? string.Empty, request.Goal ?? string.Empty, area, steps,
                request.Location is null ? null : new ProjectLocation(request.Location.Latitude, request.Location.Longitude, request.Location.Label)),
            cancellationToken);
        if (!result.IsSuccess) return Failure(result.Error!.Value, result.Message);

        var detail = await _projects.GetAsync(userId.Value, result.Value!.Id, cancellationToken);
        return detail.IsSuccess
            ? CreatedAtAction(nameof(Get), new { projectId = result.Value.Id }, await ToResponseAsync(detail.Value!, cancellationToken))
            : Failure(detail.Error!.Value, detail.Message);
    }

    /// <summary>Detalhe do projeto (membros do território).</summary>
    [HttpGet("{projectId:guid}")]
    [ProducesResponseType(typeof(ProjectDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Get(Guid projectId, CancellationToken cancellationToken) =>
        DetailAsync((u, ct) => _projects.GetAsync(u, projectId, ct), cancellationToken);

    /// <summary>Edita título, objetivo e área (organização).</summary>
    [HttpPatch("{projectId:guid}")]
    [EnableRateLimiting("write")]
    public Task<IActionResult> Update(Guid projectId, [FromBody] UpdateProjectRequest request, CancellationToken cancellationToken)
    {
        var area = ProjectArea.Other;
        if (!string.IsNullOrWhiteSpace(request.Area) && !TryName(request.Area, out area))
            return Task.FromResult<IActionResult>(BadRequest(new { error = "Invalid area." }));
        return DetailAsync((u, ct) => _projects.EditAsync(u, projectId, request.Title ?? string.Empty, request.Goal ?? string.Empty, area, ct), cancellationToken);
    }

    /// <summary>Participa (só moradores).</summary>
    [HttpPost("{projectId:guid}/participants/me")]
    [EnableRateLimiting("write")]
    public Task<IActionResult> Join(Guid projectId, CancellationToken cancellationToken) =>
        DetailAsync((u, ct) => _projects.JoinAsync(u, projectId, ct), cancellationToken);

    /// <summary>Sai do projeto.</summary>
    [HttpDelete("{projectId:guid}/participants/me")]
    [EnableRateLimiting("write")]
    public Task<IActionResult> Leave(Guid projectId, CancellationToken cancellationToken) =>
        DetailAsync((u, ct) => _projects.LeaveAsync(u, projectId, ct), cancellationToken);

    /// <summary>Segue o projeto.</summary>
    [HttpPost("{projectId:guid}/followers/me")]
    [EnableRateLimiting("write")]
    public Task<IActionResult> Follow(Guid projectId, CancellationToken cancellationToken) =>
        DetailAsync((u, ct) => _projects.SetFollowingAsync(u, projectId, true, ct), cancellationToken);

    /// <summary>Deixa de seguir.</summary>
    [HttpDelete("{projectId:guid}/followers/me")]
    [EnableRateLimiting("write")]
    public Task<IActionResult> Unfollow(Guid projectId, CancellationToken cancellationToken) =>
        DetailAsync((u, ct) => _projects.SetFollowingAsync(u, projectId, false, ct), cancellationToken);

    /// <summary>Define onde o projeto acontece; com local, ele aparece no mapa (organização).</summary>
    [HttpPut("{projectId:guid}/location")]
    [EnableRateLimiting("write")]
    public Task<IActionResult> SetLocation(Guid projectId, [FromBody] ProjectLocationRequest request, CancellationToken cancellationToken) =>
        DetailAsync((u, ct) => _projects.SetLocationAsync(
            u, projectId, new ProjectLocation(request.Latitude, request.Longitude, request.Label), ct), cancellationToken);

    /// <summary>Tira o local (o projeto sai do mapa) (organização).</summary>
    [HttpDelete("{projectId:guid}/location")]
    [EnableRateLimiting("write")]
    public Task<IActionResult> ClearLocation(Guid projectId, CancellationToken cancellationToken) =>
        DetailAsync((u, ct) => _projects.SetLocationAsync(u, projectId, null, ct), cancellationToken);

    /// <summary>Liga a página pública, que quem não tem conta pode ler (organização).</summary>
    [HttpPut("{projectId:guid}/public-page")]
    [EnableRateLimiting("write")]
    public Task<IActionResult> OpenPublicPage(Guid projectId, CancellationToken cancellationToken) =>
        DetailAsync((u, ct) => _projects.SetPublicAsync(u, projectId, true, ct), cancellationToken);

    /// <summary>Desliga a página pública (organização).</summary>
    [HttpDelete("{projectId:guid}/public-page")]
    [EnableRateLimiting("write")]
    public Task<IActionResult> ClosePublicPage(Guid projectId, CancellationToken cancellationToken) =>
        DetailAsync((u, ct) => _projects.SetPublicAsync(u, projectId, false, ct), cancellationToken);

    /// <summary>Troca as etapas (organização).</summary>
    [HttpPut("{projectId:guid}/steps")]
    [EnableRateLimiting("write")]
    public Task<IActionResult> ReplaceSteps(Guid projectId, [FromBody] ReplaceProjectStepsRequest request, CancellationToken cancellationToken)
    {
        if (!TrySteps(request.Steps, out var steps))
            return Task.FromResult<IActionResult>(BadRequest(new { error = "Invalid steps." }));
        return DetailAsync((u, ct) => _projects.ReplaceStepsAsync(u, projectId, steps, ct), cancellationToken);
    }

    /// <summary>Acrescenta uma necessidade (organização).</summary>
    [HttpPost("{projectId:guid}/needs")]
    [EnableRateLimiting("write")]
    public Task<IActionResult> AddNeed(Guid projectId, [FromBody] ProjectNeedRequest request, CancellationToken cancellationToken)
    {
        if (!TryNeed(request, out var input))
            return Task.FromResult<IActionResult>(BadRequest(new { error = "Invalid kind." }));
        return DetailAsync((u, ct) => _projects.AddNeedAsync(u, projectId, input, ct), cancellationToken);
    }

    /// <summary>Edita uma necessidade (organização).</summary>
    [HttpPatch("{projectId:guid}/needs/{needId:guid}")]
    [EnableRateLimiting("write")]
    public Task<IActionResult> UpdateNeed(Guid projectId, Guid needId, [FromBody] ProjectNeedRequest request, CancellationToken cancellationToken)
    {
        if (!TryNeed(request, out var input))
            return Task.FromResult<IActionResult>(BadRequest(new { error = "Invalid kind." }));
        return DetailAsync((u, ct) => _projects.UpdateNeedAsync(u, projectId, needId, input, ct), cancellationToken);
    }

    /// <summary>Tira uma necessidade sem compromissos em aberto (organização).</summary>
    [HttpDelete("{projectId:guid}/needs/{needId:guid}")]
    [EnableRateLimiting("write")]
    public Task<IActionResult> RemoveNeed(Guid projectId, Guid needId, CancellationToken cancellationToken) =>
        DetailAsync((u, ct) => _projects.RemoveNeedAsync(u, projectId, needId, ct), cancellationToken);

    /// <summary>Oferece ajuda a uma necessidade (membros, visitantes inclusive).</summary>
    [HttpPost("{projectId:guid}/needs/{needId:guid}/commitments")]
    [EnableRateLimiting("write")]
    [ProducesResponseType(typeof(ProjectCommitmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Commit(Guid projectId, Guid needId, [FromBody] CreateProjectCommitmentRequest request, CancellationToken cancellationToken) =>
        CommitmentAsync((u, ct) => _projects.CommitAsync(u, projectId, needId, request.Quantity, request.Note, ct), cancellationToken);

    /// <summary>Compromissos: todos para a organização; os seus para os demais.</summary>
    [HttpGet("{projectId:guid}/commitments")]
    [ProducesResponseType(typeof(ListProjectCommitmentsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListCommitments(Guid projectId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await _projects.ListCommitmentsAsync(userId.Value, projectId, cancellationToken);
        return result.IsSuccess
            ? Ok(new ListProjectCommitmentsResponse(result.Value!.Select(ToResponse).ToList()))
            : Failure(result.Error!.Value, result.Message);
    }

    /// <summary>Organização confirma o compromisso.</summary>
    [HttpPost("{projectId:guid}/commitments/{commitmentId:guid}/confirm")]
    [EnableRateLimiting("write")]
    public Task<IActionResult> Confirm(Guid projectId, Guid commitmentId, CancellationToken cancellationToken) =>
        CommitmentAsync((u, ct) => _projects.ConfirmCommitmentAsync(u, projectId, commitmentId, ct), cancellationToken);

    /// <summary>Organização marca como cumprido.</summary>
    [HttpPost("{projectId:guid}/commitments/{commitmentId:guid}/fulfill")]
    [EnableRateLimiting("write")]
    public Task<IActionResult> Fulfill(Guid projectId, Guid commitmentId, CancellationToken cancellationToken) =>
        CommitmentAsync((u, ct) => _projects.FulfillCommitmentAsync(u, projectId, commitmentId, ct), cancellationToken);

    /// <summary>Quem ofereceu desiste.</summary>
    [HttpPost("{projectId:guid}/commitments/{commitmentId:guid}/withdraw")]
    [EnableRateLimiting("write")]
    public Task<IActionResult> Withdraw(Guid projectId, Guid commitmentId, CancellationToken cancellationToken) =>
        CommitmentAsync((u, ct) => _projects.WithdrawCommitmentAsync(u, projectId, commitmentId, ct), cancellationToken);

    private async Task<IActionResult> DetailAsync(
        Func<Guid, CancellationToken, Task<CommunityResult<ProjectDetail>>> action,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await action(userId.Value, cancellationToken);
        return result.IsSuccess ? Ok(await ToResponseAsync(result.Value!, cancellationToken)) : Failure(result.Error!.Value, result.Message);
    }

    private async Task<IActionResult> CommitmentAsync(
        Func<Guid, CancellationToken, Task<CommunityResult<ProjectCommitmentView>>> action,
        CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var result = await action(userId.Value, cancellationToken);
        return result.IsSuccess ? Ok(ToResponse(result.Value!)) : Failure(result.Error!.Value, result.Message);
    }

    private async Task<Guid?> UserIdAsync(CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        return userContext.Status == TokenStatus.Valid && userContext.User is not null ? userContext.User.Id : null;
    }

    private IActionResult Failure(CommunityError error, string? message) => error switch
    {
        CommunityError.NotFound => NotFound(new { error = message }),
        // 403 e não 401: o app trata 401 como sessão expirada.
        CommunityError.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error = message }),
        CommunityError.Conflict => Conflict(new { error = message }),
        _ => BadRequest(new { error = message })
    };

    /// <summary>Só o nome exato do enum, sem números.</summary>
    private static bool TryName<TEnum>(string text, out TEnum value) where TEnum : struct, Enum
    {
        var name = Enum.GetNames<TEnum>().FirstOrDefault(n => string.Equals(n, text.Trim(), StringComparison.OrdinalIgnoreCase));
        value = name is null ? default : Enum.Parse<TEnum>(name);
        return name is not null;
    }

    private static bool TrySteps(IReadOnlyList<ProjectStepRequest>? requests, out IReadOnlyList<ProjectStep> steps)
    {
        var list = new List<ProjectStep>();
        foreach (var step in requests ?? Array.Empty<ProjectStepRequest>())
        {
            // Etapa nula no JSON ("steps": [null]) é pedido inválido, não erro do servidor.
            if (step is null)
            {
                steps = Array.Empty<ProjectStep>();
                return false;
            }

            var status = ProjectStepStatus.Planned;
            if (!string.IsNullOrWhiteSpace(step.Status) && !TryName(step.Status, out status))
            {
                steps = Array.Empty<ProjectStep>();
                return false;
            }

            list.Add(new ProjectStep(step.Title ?? string.Empty, status));
        }

        steps = list;
        return true;
    }

    private static bool TryNeed(ProjectNeedRequest request, out ProjectNeedInput input)
    {
        var kind = ProjectNeedKind.Other;
        var ok = string.IsNullOrWhiteSpace(request.Kind) || TryName(request.Kind, out kind);
        input = new ProjectNeedInput(request.Title ?? string.Empty, kind, request.Requested, request.Unit);
        return ok;
    }

    private async Task<ProjectDetailResponse> ToResponseAsync(ProjectDetail detail, CancellationToken cancellationToken)
    {
        var media = await _media.ListAsync(MediaOwnerType.Project, new[] { detail.Summary.Project.Id }, cancellationToken);
        return ToResponse(detail, media);
    }

    private static ProjectResponse ToResponse(
        ProjectSummary summary,
        IReadOnlyDictionary<Guid, IReadOnlyList<EntityMediaItem>>? media = null)
    {
        var p = summary.Project;
        return new ProjectResponse(
            p.Id, p.TerritoryId, p.Title, p.Goal, p.Area.ToString(), p.Status.ToString(),
            new ProjectPersonResponse(p.CreatedByUserId, summary.CreatorDisplayName),
            summary.ParticipantCount, summary.OpenNeedCount, summary.ProgressPercent,
            summary.IsParticipant, summary.IsOrganizer, summary.IsFollowing,
            p.Steps.Select(s => new ProjectStepResponse(s.Title, s.Status.ToString())).ToList(),
            p.CreatedAtUtc, p.UpdatedAtUtc, MediaItemResponse.For(media, p.Id),
            p.Location is null ? null : new ProjectLocationResponse(p.Location.Latitude, p.Location.Longitude, p.Location.Label),
            p.IsPublic);
    }

    private static ProjectDetailResponse ToResponse(
        ProjectDetail detail,
        IReadOnlyDictionary<Guid, IReadOnlyList<EntityMediaItem>>? media) => new(
        ToResponse(detail.Summary, media),
        detail.Needs.Select(n => new ProjectNeedResponse(
            n.Need.Id, n.Need.Title, n.Need.Kind.ToString(), n.Need.Requested, n.Committed, n.Need.Unit)).ToList(),
        detail.Participants.Select(p => new ProjectParticipantResponse(
            p.Participant.UserId, p.DisplayName, p.Participant.Role.ToString(), p.Participant.JoinedAtUtc)).ToList(),
        detail.MyCommitments.Select(ToResponse).ToList(),
        detail.History.Select(h => new ProjectHistoryResponse(h.Change, h.AtUtc)).ToList(),
        detail.ParticipantsToActivate);

    private static ProjectCommitmentResponse ToResponse(ProjectCommitmentView view)
    {
        var c = view.Commitment;
        return new ProjectCommitmentResponse(
            c.Id, c.NeedId, new ProjectPersonResponse(c.UserId, view.DisplayName), c.Quantity, c.Note,
            c.Status.ToString(), view.IsMine, c.CreatedAtUtc);
    }
}
