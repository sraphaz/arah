using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Projects;
using Arah.Api.Contracts.Users;
using Arah.Domain.Membership;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>Projetos do Território pela API: login, quem cria, contrato e erros com código.</summary>
public sealed class TerritoryProjectsApiTests
{
    private static CreateProjectRequest Request(string category = "Regeneration") =>
        new("Mata ciliar do Rio do Peixe (demonstração)", "Replantar 200 mudas nativas na margem.", null, category, "Personal",
            null, false, null, "Public", null, null, null);

    [Fact]
    public async Task Create_WithoutToken_Is401_AndAnonymousListIsEmpty()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var territoryId = Guid.NewGuid();

        var create = await client.PostAsJsonAsync($"api/v1/territories/{territoryId}/projects", Request());
        var list = await client.GetFromJsonAsync<ProjectListResponse>($"api/v1/territories/{territoryId}/projects");
        var missing = await client.GetAsync($"api/v1/territories/{territoryId}/projects/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, create.StatusCode);
        Assert.Empty(list!.Items);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Resident_CreatesAddsANeed_AndOthersSeeIt_NonResidentGets403()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "projects-resident");
        AuthTestHelper.SetupAuthenticatedClient(client, token);
        var profile = await client.GetFromJsonAsync<UserProfileResponse>("api/v1/users/me/profile");
        var territoryId = Guid.NewGuid();

        // Onde não mora, não cria (outro território: a resposta do acesso fica em cache por pessoa e território).
        var notResident = await client.PostAsJsonAsync($"api/v1/territories/{Guid.NewGuid()}/projects", Request());
        Assert.Equal(HttpStatusCode.Forbidden, notResident.StatusCode);

        factory.GetSharedStore().Memberships.Add(new TerritoryMembership(
            Guid.NewGuid(), profile!.Id, territoryId, MembershipRole.Resident, ResidencyVerification.GeoVerified,
            DateTime.UtcNow, null, DateTime.UtcNow));

        var badCategory = await client.PostAsJsonAsync($"api/v1/territories/{territoryId}/projects", Request("Nave"));
        var numericCategory = await client.PostAsJsonAsync($"api/v1/territories/{territoryId}/projects", Request("1"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, badCategory.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, numericCategory.StatusCode);

        var created = await client.PostAsJsonAsync($"api/v1/territories/{territoryId}/projects", Request());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var project = await created.Content.ReadFromJsonAsync<ProjectDetailResponse>();
        Assert.Equal("Active", project!.Status);
        Assert.Equal("Lead", project.MyRole);

        var withNeed = await client.PostAsJsonAsync($"api/v1/territories/{territoryId}/projects/{project.Id}/needs",
            new AddProjectNeedRequest("Material", "Mudas nativas", null, 200, "mudas"));
        Assert.Equal(HttpStatusCode.OK, withNeed.StatusCode);
        var detail = await withNeed.Content.ReadFromJsonAsync<ProjectDetailResponse>();
        Assert.Equal("Open", Assert.Single(detail!.Needs).Status);

        var stale = await client.PutAsJsonAsync($"api/v1/territories/{territoryId}/projects/{project.Id}",
            new UpdateProjectRequest(project.Title, project.Objective, null, "Regeneration", "Public", null, null, null, project.Version));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        var list = await client.GetFromJsonAsync<ProjectListResponse>($"api/v1/territories/{territoryId}/projects?status=active");
        var item = Assert.Single(list!.Items);
        Assert.Equal(1, item.OpenNeedCount);
        var mine = await client.GetFromJsonAsync<List<ProjectSummaryResponse>>($"api/v1/territories/{territoryId}/projects/me");
        Assert.Single(mine!);

        // Outro território não acha o projeto.
        var elsewhere = await client.GetAsync($"api/v1/territories/{Guid.NewGuid()}/projects/{project.Id}");
        Assert.Equal(HttpStatusCode.NotFound, elsewhere.StatusCode);
    }

    [Fact]
    public async Task Lead_OrganizesThroughHttp()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "projects-lead-http");
        AuthTestHelper.SetupAuthenticatedClient(client, token);
        var profile = await client.GetFromJsonAsync<UserProfileResponse>("api/v1/users/me/profile");
        var territoryId = Guid.NewGuid();
        factory.GetSharedStore().Memberships.Add(new TerritoryMembership(
            Guid.NewGuid(), profile!.Id, territoryId, MembershipRole.Resident, ResidencyVerification.GeoVerified,
            DateTime.UtcNow, null, DateTime.UtcNow));
        var created = await (await client.PostAsJsonAsync($"api/v1/territories/{territoryId}/projects", Request()))
            .Content.ReadFromJsonAsync<ProjectDetailResponse>();
        var path = $"api/v1/territories/{territoryId}/projects/{created!.Id}";

        var step = await client.PostAsJsonAsync($"{path}/steps", new AddProjectStepRequest("Juntar as mudas", "Milestone", null, null, null));
        var stepId = (await step.Content.ReadFromJsonAsync<ProjectDetailResponse>())!.Steps.Single().Id;
        var done = await client.PostAsJsonAsync($"{path}/steps/{stepId}/status", new SetProjectStepStatusRequest("Done"));
        var badStatus = await client.PostAsJsonAsync($"{path}/steps/{stepId}/status", new SetProjectStepStatusRequest("Talvez"));
        var lastLead = await client.PostAsync($"{path}/leave", null);
        var note = await client.PostAsJsonAsync($"{path}/updates", new AddProjectUpdateRequest("Note", "Começamos o mapeamento", null));
        var missingLink = await client.PostAsJsonAsync($"{path}/links", new AddProjectLinkRequest("Event", Guid.NewGuid()));
        var notCurator = await client.PostAsJsonAsync($"{path}/decision", new DecideProjectRequest(true, null));
        var complete = await client.PostAsJsonAsync($"{path}/complete", new CompleteProjectRequest("Mudas plantadas", "Plantar nas chuvas"));

        Assert.Equal(HttpStatusCode.OK, step.StatusCode);
        Assert.Equal("Done", (await done.Content.ReadFromJsonAsync<ProjectDetailResponse>())!.Steps.Single().Status);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, badStatus.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, lastLead.StatusCode);
        Assert.Equal(HttpStatusCode.OK, note.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingLink.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, notCurator.StatusCode);
        var completed = await complete.Content.ReadFromJsonAsync<ProjectDetailResponse>();
        Assert.Equal("Completed", completed!.Status);
        Assert.Equal("Plantar nas chuvas", completed.Learnings);
    }
}
