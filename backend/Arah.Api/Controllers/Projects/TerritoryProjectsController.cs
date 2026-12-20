using Arah.Api.Contracts.Projects;
using Arah.Api.Security;
using Arah.Application.Services.Projects;
using Arah.Domain.Projects;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

/// <summary>
/// Projetos do Território (FASE63, ADR-026): iniciativas com pessoas, etapas, necessidades, contribuições
/// voluntárias, vínculos com o resto do Ará, linha do tempo e resultado. Toda mutação devolve o projeto
/// inteiro (como quem pede o vê). Erros: 403 sem permissão, 404 fora do território ou invisível, 409 estado
/// ou versão, 422 dados inválidos — sempre com <c>code</c>.
/// </summary>
[ApiController]
[Route("api/v1/territories/{territoryId:guid}/projects")]
[Produces("application/json")]
[Tags("Projects")]
public sealed class TerritoryProjectsController : ControllerBase
{
    private readonly TerritoryProjectService _service;
    private readonly CurrentUserAccessor _currentUserAccessor;

    public TerritoryProjectsController(TerritoryProjectService service, CurrentUserAccessor currentUserAccessor)
    {
        _service = service;
        _currentUserAccessor = currentUserAccessor;
    }

    /// <summary>Projetos do território. Query: status (Active padrão; vários separados por vírgula), category, skip, take.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ProjectListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ProjectListResponse>> List(
        [FromRoute] Guid territoryId,
        [FromQuery] string? status,
        [FromQuery] string? category,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 20,
        CancellationToken cancellationToken = default)
    {
        var statuses = new List<ProjectStatus>();
        foreach (var part in (status ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!TryParse<ProjectStatus>(part, out var parsed)) return Invalid("invalid_status");
            statuses.Add(parsed);
        }

        ProjectCategory? categoryFilter = null;
        if (!string.IsNullOrWhiteSpace(category))
        {
            if (!TryParse<ProjectCategory>(category, out var parsed)) return Invalid("invalid_category");
            categoryFilter = parsed;
        }

        var userId = await UserIdAsync(cancellationToken);
        var safeSkip = Math.Max(0, skip);
        var safeTake = Math.Clamp(take, 1, 50);
        var (items, total) = await _service.ListAsync(userId, territoryId, statuses, categoryFilter, safeSkip, safeTake, cancellationToken);
        return Ok(new ProjectListResponse(items.Select(ToSummary).ToList(), total, safeSkip, safeTake));
    }

    /// <summary>Projetos em que participo.</summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(IReadOnlyList<ProjectSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<ProjectSummaryResponse>>> Mine([FromRoute] Guid territoryId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        var items = await _service.ListMineAsync(userId.Value, territoryId, cancellationToken);
        return Ok(items.Select(ToSummary).ToList());
    }

    [HttpPost]
    [ProducesResponseType(typeof(ProjectDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ProjectDetailResponse>> Create(
        [FromRoute] Guid territoryId, [FromBody] CreateProjectRequest request, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        if (!TryParse<ProjectCategory>(request.Category, out var category)) return Invalid("invalid_category");
        if (!TryParse<ProjectOrigin>(request.Origin, out var origin)) return Invalid("invalid_origin");
        var visibility = ProjectVisibility.Public;
        if (!string.IsNullOrWhiteSpace(request.Visibility) && !TryParse(request.Visibility, out visibility)) return Invalid("invalid_visibility");

        var result = await _service.CreateAsync(userId.Value, territoryId, new CreateProjectInput(
            request.Title ?? string.Empty, request.Objective ?? string.Empty, request.Justification, category, origin,
            request.OrganizationName, request.RequestsTerritoryFund, request.FundRequestNote, visibility,
            request.Latitude, request.Longitude, request.PlaceMapEntityId), cancellationToken);
        return result.Succeeded
            ? StatusCode(StatusCodes.Status201Created, ToDetail(result.Project!))
            : Failure(result);
    }

    [HttpGet("{projectId:guid}")]
    [ProducesResponseType(typeof(ProjectDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectDetailResponse>> Get([FromRoute] Guid territoryId, [FromRoute] Guid projectId, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        return Reply(await _service.GetAsync(userId, territoryId, projectId, cancellationToken));
    }

    [HttpPut("{projectId:guid}")]
    [ProducesResponseType(typeof(ProjectDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public Task<ActionResult<ProjectDetailResponse>> Update(
        [FromRoute] Guid territoryId, [FromRoute] Guid projectId, [FromBody] UpdateProjectRequest request, CancellationToken cancellationToken) =>
        Run(async userId =>
        {
            if (!TryParse<ProjectCategory>(request.Category, out var category)) return ProjectResult.Fail(ProjectError.Invalid, "invalid_category");
            var visibility = ProjectVisibility.Public;
            if (!string.IsNullOrWhiteSpace(request.Visibility) && !TryParse(request.Visibility, out visibility))
                return ProjectResult.Fail(ProjectError.Invalid, "invalid_visibility");
            return await _service.UpdateAsync(userId, territoryId, projectId, new UpdateProjectInput(
                request.Title ?? string.Empty, request.Objective ?? string.Empty, request.Justification, category, visibility,
                request.Latitude, request.Longitude, request.PlaceMapEntityId, request.Version), cancellationToken);
        }, cancellationToken);

    [HttpPost("{projectId:guid}/join")]
    public Task<ActionResult<ProjectDetailResponse>> Join([FromRoute] Guid territoryId, [FromRoute] Guid projectId, CancellationToken cancellationToken) =>
        Run(userId => _service.JoinAsync(userId, territoryId, projectId, cancellationToken), cancellationToken);

    [HttpPost("{projectId:guid}/leave")]
    public Task<ActionResult<ProjectDetailResponse>> Leave([FromRoute] Guid territoryId, [FromRoute] Guid projectId, CancellationToken cancellationToken) =>
        Run(userId => _service.LeaveAsync(userId, territoryId, projectId, cancellationToken), cancellationToken);

    [HttpPut("{projectId:guid}/participants/{targetUserId:guid}")]
    public Task<ActionResult<ProjectDetailResponse>> SetRole(
        [FromRoute] Guid territoryId, [FromRoute] Guid projectId, [FromRoute] Guid targetUserId,
        [FromBody] SetProjectRoleRequest request, CancellationToken cancellationToken) =>
        Run(userId => TryParse<ProjectRole>(request.Role, out var role)
            ? _service.SetRoleAsync(userId, territoryId, projectId, targetUserId, role, cancellationToken)
            : Task.FromResult(ProjectResult.Fail(ProjectError.Invalid, "invalid_role")), cancellationToken);

    [HttpDelete("{projectId:guid}/participants/{targetUserId:guid}")]
    public Task<ActionResult<ProjectDetailResponse>> RemoveParticipant(
        [FromRoute] Guid territoryId, [FromRoute] Guid projectId, [FromRoute] Guid targetUserId, CancellationToken cancellationToken) =>
        Run(userId => _service.RemoveParticipantAsync(userId, territoryId, projectId, targetUserId, cancellationToken), cancellationToken);

    [HttpPost("{projectId:guid}/steps")]
    public Task<ActionResult<ProjectDetailResponse>> AddStep(
        [FromRoute] Guid territoryId, [FromRoute] Guid projectId, [FromBody] AddProjectStepRequest request, CancellationToken cancellationToken) =>
        Run(userId =>
        {
            var kind = ProjectStepKind.Task;
            if (!string.IsNullOrWhiteSpace(request.Kind) && !TryParse(request.Kind, out kind))
                return Task.FromResult(ProjectResult.Fail(ProjectError.Invalid, "invalid_kind"));
            return _service.AddStepAsync(userId, territoryId, projectId,
                new AddStepInput(request.Title ?? string.Empty, kind, request.DueAtUtc, request.AssigneeUserId, request.DependsOnStepId),
                cancellationToken);
        }, cancellationToken);

    [HttpPost("{projectId:guid}/steps/{stepId:guid}/status")]
    public Task<ActionResult<ProjectDetailResponse>> SetStepStatus(
        [FromRoute] Guid territoryId, [FromRoute] Guid projectId, [FromRoute] Guid stepId,
        [FromBody] SetProjectStepStatusRequest request, CancellationToken cancellationToken) =>
        Run(userId => TryParse<ProjectStepStatus>(request.Status, out var status)
            ? _service.SetStepStatusAsync(userId, territoryId, projectId, stepId, status, cancellationToken)
            : Task.FromResult(ProjectResult.Fail(ProjectError.Invalid, "invalid_status")), cancellationToken);

    [HttpPost("{projectId:guid}/needs")]
    public Task<ActionResult<ProjectDetailResponse>> AddNeed(
        [FromRoute] Guid territoryId, [FromRoute] Guid projectId, [FromBody] AddProjectNeedRequest request, CancellationToken cancellationToken) =>
        Run(userId => TryParse<ProjectNeedKind>(request.Kind, out var kind)
            ? _service.AddNeedAsync(userId, territoryId, projectId,
                new AddNeedInput(kind, request.Title ?? string.Empty, request.Description, request.Quantity, request.Unit), cancellationToken)
            : Task.FromResult(ProjectResult.Fail(ProjectError.Invalid, "invalid_kind")), cancellationToken);

    [HttpPost("{projectId:guid}/needs/{needId:guid}/cancel")]
    public Task<ActionResult<ProjectDetailResponse>> CancelNeed(
        [FromRoute] Guid territoryId, [FromRoute] Guid projectId, [FromRoute] Guid needId, CancellationToken cancellationToken) =>
        Run(userId => _service.CancelNeedAsync(userId, territoryId, projectId, needId, cancellationToken), cancellationToken);

    [HttpPost("{projectId:guid}/contributions")]
    public Task<ActionResult<ProjectDetailResponse>> OfferContribution(
        [FromRoute] Guid territoryId, [FromRoute] Guid projectId, [FromBody] OfferProjectContributionRequest request,
        CancellationToken cancellationToken) =>
        Run(userId => _service.OfferContributionAsync(userId, territoryId, projectId, request.NeedId,
            request.Description ?? string.Empty, request.Quantity, cancellationToken), cancellationToken);

    [HttpPost("{projectId:guid}/contributions/{contributionId:guid}/confirm")]
    public Task<ActionResult<ProjectDetailResponse>> ConfirmContribution(
        [FromRoute] Guid territoryId, [FromRoute] Guid projectId, [FromRoute] Guid contributionId, CancellationToken cancellationToken) =>
        Run(userId => _service.DecideContributionAsync(userId, territoryId, projectId, contributionId, confirm: true, cancellationToken), cancellationToken);

    [HttpPost("{projectId:guid}/contributions/{contributionId:guid}/decline")]
    public Task<ActionResult<ProjectDetailResponse>> DeclineContribution(
        [FromRoute] Guid territoryId, [FromRoute] Guid projectId, [FromRoute] Guid contributionId, CancellationToken cancellationToken) =>
        Run(userId => _service.DecideContributionAsync(userId, territoryId, projectId, contributionId, confirm: false, cancellationToken), cancellationToken);

    [HttpPost("{projectId:guid}/contributions/{contributionId:guid}/withdraw")]
    public Task<ActionResult<ProjectDetailResponse>> WithdrawContribution(
        [FromRoute] Guid territoryId, [FromRoute] Guid projectId, [FromRoute] Guid contributionId, CancellationToken cancellationToken) =>
        Run(userId => _service.WithdrawContributionAsync(userId, territoryId, projectId, contributionId, cancellationToken), cancellationToken);

    [HttpPost("{projectId:guid}/links")]
    public Task<ActionResult<ProjectDetailResponse>> AddLink(
        [FromRoute] Guid territoryId, [FromRoute] Guid projectId, [FromBody] AddProjectLinkRequest request, CancellationToken cancellationToken) =>
        Run(userId => TryParse<ProjectLinkKind>(request.Kind, out var kind)
            ? _service.AddLinkAsync(userId, territoryId, projectId, kind, request.TargetId, cancellationToken)
            : Task.FromResult(ProjectResult.Fail(ProjectError.Invalid, "invalid_kind")), cancellationToken);

    [HttpDelete("{projectId:guid}/links/{linkId:guid}")]
    public Task<ActionResult<ProjectDetailResponse>> RemoveLink(
        [FromRoute] Guid territoryId, [FromRoute] Guid projectId, [FromRoute] Guid linkId, CancellationToken cancellationToken) =>
        Run(userId => _service.RemoveLinkAsync(userId, territoryId, projectId, linkId, cancellationToken), cancellationToken);

    [HttpPost("{projectId:guid}/updates")]
    public Task<ActionResult<ProjectDetailResponse>> AddUpdate(
        [FromRoute] Guid territoryId, [FromRoute] Guid projectId, [FromBody] AddProjectUpdateRequest request, CancellationToken cancellationToken) =>
        Run(userId =>
        {
            var kind = ProjectUpdateKind.Note;
            if (!string.IsNullOrWhiteSpace(request.Kind) && !TryParse(request.Kind, out kind))
                return Task.FromResult(ProjectResult.Fail(ProjectError.Invalid, "invalid_kind"));
            return _service.AddUpdateAsync(userId, territoryId, projectId, kind, request.Text ?? string.Empty, request.EvidenceUrl, cancellationToken);
        }, cancellationToken);

    [HttpPost("{projectId:guid}/complete")]
    public Task<ActionResult<ProjectDetailResponse>> Complete(
        [FromRoute] Guid territoryId, [FromRoute] Guid projectId, [FromBody] CompleteProjectRequest request, CancellationToken cancellationToken) =>
        Run(userId => _service.CompleteAsync(userId, territoryId, projectId, request.Outcome ?? string.Empty, request.Learnings, cancellationToken),
            cancellationToken);

    [HttpPost("{projectId:guid}/cancel")]
    public Task<ActionResult<ProjectDetailResponse>> Cancel(
        [FromRoute] Guid territoryId, [FromRoute] Guid projectId, [FromBody] CancelProjectRequest request, CancellationToken cancellationToken) =>
        Run(userId => _service.CancelAsync(userId, territoryId, projectId, request.Reason ?? string.Empty, cancellationToken), cancellationToken);

    [HttpPost("{projectId:guid}/decision")]
    public Task<ActionResult<ProjectDetailResponse>> Decide(
        [FromRoute] Guid territoryId, [FromRoute] Guid projectId, [FromBody] DecideProjectRequest request, CancellationToken cancellationToken) =>
        Run(userId => _service.DecideAsync(userId, territoryId, projectId, request.Approve, request.Reason, cancellationToken), cancellationToken);

    [HttpPost("{projectId:guid}/archive")]
    public Task<ActionResult<ProjectDetailResponse>> Archive([FromRoute] Guid territoryId, [FromRoute] Guid projectId, CancellationToken cancellationToken) =>
        Run(userId => _service.ArchiveAsync(userId, territoryId, projectId, cancellationToken), cancellationToken);

    // ---------------------------------------------------------------- apoio

    private async Task<ActionResult<ProjectDetailResponse>> Run(Func<Guid, Task<ProjectResult>> action, CancellationToken cancellationToken)
    {
        var userId = await UserIdAsync(cancellationToken);
        if (userId is null) return Unauthorized();
        return Reply(await action(userId.Value));
    }

    private ActionResult<ProjectDetailResponse> Reply(ProjectResult result) =>
        result.Succeeded ? Ok(ToDetail(result.Project!)) : Failure(result);

    private ActionResult Failure(ProjectResult result)
    {
        var body = new { error = result.Code, code = result.Code };
        return result.Error switch
        {
            ProjectError.NotFound or ProjectError.TargetNotFound => NotFound(body),
            ProjectError.Forbidden => StatusCode(StatusCodes.Status403Forbidden, body),
            ProjectError.Conflict or ProjectError.VersionConflict => Conflict(body),
            _ => UnprocessableEntity(body)
        };
    }

    private ActionResult Invalid(string code) => UnprocessableEntity(new { error = code, code });

    private static bool TryParse<TEnum>(string? value, out TEnum parsed) where TEnum : struct, Enum =>
        Enum.TryParse(value?.Trim(), ignoreCase: true, out parsed) && Enum.IsDefined(parsed)
        // Número no texto ("2") não vale: o contrato é o nome.
        && !int.TryParse(value, out _);

    private async Task<Guid?> UserIdAsync(CancellationToken cancellationToken)
    {
        var user = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        return user.Status == TokenStatus.Valid && user.User is not null ? user.User.Id : null;
    }

    private static ProjectSummaryResponse ToSummary(ProjectSummaryView view) => new(
        view.Project.Id,
        view.Project.Title,
        view.Project.Objective,
        view.Project.Category.ToString(),
        view.Project.Origin.ToString(),
        view.Project.Status.ToString(),
        view.Project.Visibility.ToString(),
        view.Project.RequestsTerritoryFund,
        view.ParticipantCount,
        view.OpenNeedCount,
        view.StepCount,
        view.StepsDone,
        view.MyRole?.ToString(),
        view.Project.CreatedAtUtc,
        view.Project.UpdatedAtUtc);

    private static ProjectDetailResponse ToDetail(ProjectDetailView view)
    {
        var p = view.Project;
        return new ProjectDetailResponse(
            p.Id, p.TerritoryId, p.Title, p.Objective, p.Justification, p.Category.ToString(), p.Origin.ToString(),
            p.OrganizationName, p.RequestsTerritoryFund, p.FundRequestNote, p.Visibility.ToString(), p.Latitude, p.Longitude,
            p.PlaceMapEntityId, p.Status.ToString(), p.CreatedByUserId, p.CreatedAtUtc, p.UpdatedAtUtc, p.ClosedAtUtc,
            p.OutcomeSummary, p.Learnings, p.CloseReason, p.Version, view.MyRole?.ToString(), view.CanManage, view.CanDecide,
            view.CanJoin,
            view.Participants.Select(x => new ProjectParticipantResponse(x.UserId, x.DisplayName, x.Role.ToString(), x.JoinedAtUtc)).ToList(),
            p.Steps.OrderBy(s => s.Order).Select(s => new ProjectStepResponse(s.Id, s.Kind.ToString(), s.Title, s.Order, s.DueAtUtc,
                s.AssigneeUserId, s.DependsOnStepId, s.Status.ToString(), s.CompletedAtUtc)).ToList(),
            p.Needs.Select(n => new ProjectNeedResponse(n.Id, n.Kind.ToString(), n.Title, n.Description, n.Quantity, n.Unit,
                n.CoveredQuantity, n.Status.ToString())).ToList(),
            view.Contributions.Select(c => new ProjectContributionResponse(c.Contribution.Id, c.Contribution.NeedId, c.Contribution.UserId,
                c.DisplayName, c.Contribution.Description, c.Contribution.Quantity, c.Contribution.Status.ToString(),
                c.Contribution.CreatedAtUtc)).ToList(),
            view.Links.Select(l => new ProjectLinkResponse(l.Link.Id, l.Link.Kind.ToString(), l.Link.TargetId, l.Title, l.Available)).ToList(),
            view.Updates.Select(u => new ProjectUpdateResponse(u.Update.Id, u.Update.Kind.ToString(), u.Update.AuthorUserId, u.AuthorName,
                u.Update.Text, u.Update.EvidenceUrl, u.Update.CreatedAtUtc)).ToList());
    }
}
