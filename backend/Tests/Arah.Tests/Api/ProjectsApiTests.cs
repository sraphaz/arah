using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Map;
using Arah.Api.Contracts.Projects;
using Arah.Api.Contracts.Users;
using Arah.Domain.Membership;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>Projetos do território pela API (FASE63): autenticação, validação, criação e participação.</summary>
public sealed class ProjectsApiTests
{
    private static async Task<(HttpClient Client, Guid UserId)> SignedInAsync(ApiFactory factory, string externalId)
    {
        var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", externalId);
        AuthTestHelper.SetupAuthenticatedClient(client, token);
        var profile = await client.GetFromJsonAsync<UserProfileResponse>("api/v1/users/me/profile");
        return (client, profile!.Id);
    }

    private static void Member(ApiFactory factory, Guid userId, Guid territoryId, MembershipRole role) =>
        factory.GetSharedStore().Memberships.Add(new TerritoryMembership(
            Guid.NewGuid(), userId, territoryId, role,
            role == MembershipRole.Resident ? ResidencyVerification.GeoVerified : ResidencyVerification.None,
            role == MembershipRole.Resident ? DateTime.UtcNow : null, null, DateTime.UtcNow));

    [Fact]
    public async Task List_WithoutToken_Returns401()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"api/v1/projects?territoryId={Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_ValidatesInput_AndOnlyResidentsPropose()
    {
        using var factory = new ApiFactory();
        var (client, userId) = await SignedInAsync(factory, "projects-validate");
        using var _ = client;
        var territoryId = Guid.NewGuid();

        var notMember = await client.PostAsJsonAsync("api/v1/projects",
            new CreateProjectRequest(territoryId, "Horta", "Horta da escola", "Food", null));
        Member(factory, userId, territoryId, MembershipRole.Resident);
        var badArea = await client.PostAsJsonAsync("api/v1/projects",
            new CreateProjectRequest(territoryId, "Horta", "Horta da escola", "Nave", null));
        var badStep = await client.PostAsJsonAsync("api/v1/projects",
            new CreateProjectRequest(territoryId, "Horta", "Horta da escola", "Food", new[] { new ProjectStepRequest("Canteiros", "Talvez") }));
        var nullStep = await client.PostAsync("api/v1/projects", JsonContent.Create(new
        {
            territoryId,
            title = "Horta",
            goal = "Horta da escola",
            area = "Food",
            steps = new object?[] { null }
        }));
        var badFilter = await client.GetAsync($"api/v1/projects?territoryId={territoryId}&filter=2");
        var missing = await client.GetAsync($"api/v1/projects/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Forbidden, notMember.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badArea.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badStep.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, nullStep.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badFilter.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Resident_Proposes_VisitorFollowsAndOffers_ButCannotJoin()
    {
        using var factory = new ApiFactory();
        var (resident, residentId) = await SignedInAsync(factory, "projects-resident");
        var (visitor, visitorId) = await SignedInAsync(factory, "projects-visitor");
        using var _r = resident;
        using var _v = visitor;
        var territoryId = Guid.NewGuid();
        Member(factory, residentId, territoryId, MembershipRole.Resident);
        Member(factory, visitorId, territoryId, MembershipRole.Visitor);

        var created = await resident.PostAsJsonAsync("api/v1/projects",
            new CreateProjectRequest(territoryId, "Mata ciliar", "Replantar a margem", "Regeneration",
                new[] { new ProjectStepRequest("Limpeza", "Now"), new ProjectStepRequest("Plantio", null) }));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var detail = await created.Content.ReadFromJsonAsync<ProjectDetailResponse>();
        Assert.Equal("Forming", detail!.Project.Status);
        Assert.True(detail.Project.IsOrganizer);
        Assert.Equal(2, detail.Project.Steps.Count);
        var projectId = detail.Project.Id;

        var withNeed = await resident.PostAsJsonAsync($"api/v1/projects/{projectId}/needs",
            new ProjectNeedRequest("Mudas nativas", "Material", 200, "mudas"));
        var need = (await withNeed.Content.ReadFromJsonAsync<ProjectDetailResponse>())!.Needs.Single();

        var join = await visitor.PostAsync($"api/v1/projects/{projectId}/participants/me", null);
        var follow = await visitor.PostAsync($"api/v1/projects/{projectId}/followers/me", null);
        var offer = await visitor.PostAsJsonAsync($"api/v1/projects/{projectId}/needs/{need.Id}/commitments",
            new CreateProjectCommitmentRequest(20, "Levo no sábado"));
        var again = await visitor.PostAsJsonAsync($"api/v1/projects/{projectId}/needs/{need.Id}/commitments",
            new CreateProjectCommitmentRequest(5, null));
        var removeNeed = await resident.DeleteAsync($"api/v1/projects/{projectId}/needs/{need.Id}");
        var organizerView = await resident.GetFromJsonAsync<ListProjectCommitmentsResponse>($"api/v1/projects/{projectId}/commitments");
        var mine = await visitor.GetFromJsonAsync<ListProjectsResponse>($"api/v1/projects?territoryId={territoryId}&filter=mine");

        Assert.Equal(HttpStatusCode.Forbidden, join.StatusCode);
        Assert.Equal(HttpStatusCode.OK, follow.StatusCode);
        Assert.Equal(HttpStatusCode.OK, offer.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, removeNeed.StatusCode);
        Assert.Single(organizerView!.Items);
        Assert.Equal("Offered", organizerView.Items[0].Status);
        Assert.Equal(new[] { projectId }, mine!.Items.Select(p => p.Id));
    }

    [Fact]
    public async Task PublicPage_OnlyExistsWhenTheOrganizerTurnsItOn_AndHidesPeopleAndPlace()
    {
        using var factory = new ApiFactory();
        var (resident, residentId) = await SignedInAsync(factory, "projects-public-resident");
        var (visitor, visitorId) = await SignedInAsync(factory, "projects-public-visitor");
        using var _r = resident;
        using var _v = visitor;
        using var anonymous = factory.CreateClient();
        var territoryId = Guid.NewGuid();
        Member(factory, residentId, territoryId, MembershipRole.Resident);
        Member(factory, visitorId, territoryId, MembershipRole.Visitor);

        var created = await resident.PostAsJsonAsync("api/v1/projects",
            new CreateProjectRequest(territoryId, "Mata <script>alert(1)</script>", "Replantar a margem", "Regeneration",
                new[] { new ProjectStepRequest("Limpeza", "Now") }, new ProjectLocationRequest(-22.59, -46.53, "Margem nas Lavras")));
        var project = (await created.Content.ReadFromJsonAsync<ProjectDetailResponse>())!.Project;
        await resident.PostAsJsonAsync($"api/v1/projects/{project.Id}/needs", new ProjectNeedRequest("Mudas nativas", "Material", 200, "mudas"));

        var before = await anonymous.GetAsync($"p/projects/{project.Id}");
        var byVisitor = await visitor.PutAsync($"api/v1/projects/{project.Id}/public-page", null);
        var on = await resident.PutAsync($"api/v1/projects/{project.Id}/public-page", null);
        var page = await anonymous.GetAsync($"p/projects/{project.Id}");
        var html = await page.Content.ReadAsStringAsync();
        await resident.DeleteAsync($"api/v1/projects/{project.Id}/public-page");
        var after = await anonymous.GetAsync($"p/projects/{project.Id}");

        Assert.False(project.IsPublic);
        Assert.Equal(HttpStatusCode.NotFound, before.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, byVisitor.StatusCode);
        Assert.True((await on.Content.ReadFromJsonAsync<ProjectDetailResponse>())!.Project.IsPublic);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal("text/html", page.Content.Headers.ContentType!.MediaType);
        Assert.Contains("Mudas nativas", html);
        Assert.Contains("0 de 200 mudas", html);
        Assert.Contains($"/join?territoryId={territoryId}", html);
        // Texto de pessoas nunca vira marcação; nomes e local não saem do território.
        Assert.DoesNotContain("<script", html);
        Assert.DoesNotContain(project.CreatedBy.DisplayName, html);
        Assert.DoesNotContain("Lavras", html);
        Assert.Equal(HttpStatusCode.NotFound, after.StatusCode);
    }

    [Fact]
    public async Task ProjectWithLocation_ShowsOnTheMap_ForTerritoryMembersOnly()
    {
        using var factory = new ApiFactory();
        var (resident, residentId) = await SignedInAsync(factory, "projects-map-resident");
        var (outsider, _) = await SignedInAsync(factory, "projects-map-outsider");
        using var _r = resident;
        using var _o = outsider;
        var territoryId = Guid.NewGuid();
        Member(factory, residentId, territoryId, MembershipRole.Resident);

        var created = await resident.PostAsJsonAsync("api/v1/projects",
            new CreateProjectRequest(territoryId, "Mata ciliar", "Replantar a margem", "Regeneration", null,
                new ProjectLocationRequest(-22.59, -46.53, "Margem nas Lavras")));
        var detail = await created.Content.ReadFromJsonAsync<ProjectDetailResponse>();
        var projectId = detail!.Project.Id;
        var badLocation = await resident.PutAsJsonAsync($"api/v1/projects/{projectId}/location", new ProjectLocationRequest(120, 0, null));

        var pins = await resident.GetFromJsonAsync<List<MapPinResponse>>($"api/v1/map/pins?territoryId={territoryId}&types=project");
        var outsiderPins = await outsider.GetFromJsonAsync<List<MapPinResponse>>($"api/v1/map/pins?territoryId={territoryId}&types=project");
        var cleared = await resident.DeleteAsync($"api/v1/projects/{projectId}/location");
        var afterClear = await resident.GetFromJsonAsync<List<MapPinResponse>>($"api/v1/map/pins?territoryId={territoryId}&types=project");

        Assert.Equal("Margem nas Lavras", detail.Project.Location!.Label);
        Assert.Equal(HttpStatusCode.BadRequest, badLocation.StatusCode);
        var pin = Assert.Single(pins!);
        Assert.Equal("project", pin.PinType);
        Assert.Equal(projectId, pin.ProjectId);
        Assert.Empty(outsiderPins!);
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.Empty(afterClear!);
    }
}
