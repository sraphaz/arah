using Arah.Application.Services.Projects;
using Arah.Domain.Projects;
using Arah.Infrastructure.Postgres.Migrations;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// A CI não sobe Postgres: confere-se o SQL da migração e que o documento jsonb do agregado volta igual.
/// A prova no banco real é criar um projeto no piloto depois do deploy.
/// </summary>
public sealed class TerritoryProjectStorageTests
{
    private sealed class Exposed : AddTerritoryProjects
    {
        public IReadOnlyList<string> Sql(bool up)
        {
            var builder = new MigrationBuilder("Npgsql.EntityFrameworkCore.PostgreSQL");
            if (up) Up(builder); else Down(builder);
            return builder.Operations.OfType<SqlOperation>().Select(o => o.Sql).ToList();
        }
    }

    [Fact]
    public void Migration_CreatesTheTable_WithVersionParticipantsAndDocument_AndDropsItBack()
    {
        var up = string.Join("\n", new Exposed().Sql(up: true));

        Assert.Contains("CREATE TABLE IF NOT EXISTS territory_projects", up);
        Assert.Contains("\"Version\" integer NOT NULL", up);
        Assert.Contains("\"ParticipantIds\" uuid[] NOT NULL", up);
        Assert.Contains("\"Document\" jsonb NOT NULL", up);
        Assert.Contains("USING GIN (\"ParticipantIds\")", up);
        Assert.Contains(new Exposed().Sql(up: false), s => s.Contains("DROP TABLE IF EXISTS territory_projects"));
    }

    [Fact]
    public void Document_RoundTrips_TheWholeAggregate()
    {
        var lead = Guid.NewGuid();
        var step = Guid.NewGuid();
        var project = new TerritoryProject
        {
            Id = Guid.NewGuid(),
            TerritoryId = Guid.NewGuid(),
            Title = "Mata ciliar (demonstração)",
            Objective = "Replantar a margem do rio.",
            Category = ProjectCategory.Regeneration,
            Origin = ProjectOrigin.Community,
            RequestsTerritoryFund = true,
            Visibility = ProjectVisibility.ResidentsOnly,
            Latitude = -22.59,
            Longitude = -46.53,
            Status = ProjectStatus.Active,
            CreatedByUserId = lead,
            CreatedAtUtc = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc),
            UpdatedAtUtc = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc),
            Version = 7,
            Participants = { new ProjectParticipant { UserId = lead, Role = ProjectRole.Lead, JoinedAtUtc = DateTime.UtcNow } },
            Steps = { new ProjectStep { Id = step, Kind = ProjectStepKind.Milestone, Title = "Mudas", Order = 1, Status = ProjectStepStatus.Done } },
            Needs = { new ProjectNeed { Id = Guid.NewGuid(), Kind = ProjectNeedKind.Transport, Title = "Caminhonete", Quantity = 1.5m, CoveredQuantity = 0.5m } },
            Contributions = { new ProjectContribution { Id = Guid.NewGuid(), UserId = lead, Description = "Levo", Quantity = 2m } },
            Links = { new ProjectLink { Id = Guid.NewGuid(), Kind = ProjectLinkKind.NaturalAsset, TargetId = Guid.NewGuid() } },
            Updates = { new ProjectUpdate { Id = Guid.NewGuid(), Kind = ProjectUpdateKind.Evidence, Text = "Foto", EvidenceUrl = "https://example.org/a.jpg" } }
        };

        var back = TerritoryProjectJson.Deserialize(TerritoryProjectJson.Serialize(project));

        Assert.Equal(project.Title, back.Title);
        Assert.Equal(ProjectVisibility.ResidentsOnly, back.Visibility);
        Assert.Equal(7, back.Version);
        Assert.Equal(-22.59, back.Latitude);
        Assert.Equal(ProjectStepStatus.Done, Assert.Single(back.Steps).Status);
        Assert.Equal(1.5m, Assert.Single(back.Needs).Quantity);
        Assert.Equal(ProjectLinkKind.NaturalAsset, Assert.Single(back.Links).Kind);
        Assert.Equal("https://example.org/a.jpg", Assert.Single(back.Updates).EvidenceUrl);
        Assert.Equal(ProjectRole.Lead, Assert.Single(back.Participants).Role);
    }
}
