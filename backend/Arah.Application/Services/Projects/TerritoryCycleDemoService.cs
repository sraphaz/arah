using System.Security.Cryptography;
using System.Text;
using Arah.Application.Interfaces;
using Arah.Domain.Demands;
using Arah.Domain.Events;
using Arah.Domain.Health;
using Arah.Domain.Membership;
using Arah.Domain.Projects;
using Arah.Domain.Users;

namespace Arah.Application.Services.Projects;

public enum CycleDemoStatus { Done, AlreadyThere, Forbidden, NotFound }

public sealed record CycleDemoResult(CycleDemoStatus Status, int Projects, int Demands, int Alerts, bool EventCreated);

/// <summary>
/// Cenário do ciclo territorial (FASE63/64, cenário de Socorro): o cuidado do Rio do Peixe. Cria, só para a administração,
/// alertas confirmados na margem, pedidos parecidos de mudas e a oferta de um viveiro, o mutirão de plantio, o projeto de
/// mata ciliar com etapas, necessidades e contribuições, um projeto já concluído com aprendizado e um projeto comunitário
/// que pede o fundo. Tudo leva "(demonstração)" e as pessoas são contas de demonstração sem login e sem vínculo de
/// morador. Cada registro tem um id fixo derivado do território: rodar de novo só cria o que faltar (uma execução que
/// parou no meio se completa) e duas execuções ao mesmo tempo esbarram na chave do banco em vez de duplicar.
/// </summary>
public sealed class TerritoryCycleDemoService
{
    public const string Marker = "(demonstração)";
    public const string ProjectTitle = "Mata ciliar do Rio do Peixe " + Marker;
    private const string DemoProvider = "demo";

    private readonly ITerritoryRepository _territories;
    private readonly IUserRepository _users;
    private readonly IDemandRepository _demands;
    private readonly ITerritoryEventRepository _events;
    private readonly IHealthAlertRepository _alerts;
    private readonly ITerritoryProjectStore _projects;
    private readonly AccessEvaluator _access;
    private readonly IUnitOfWork _unitOfWork;
    private readonly Func<DateTime> _clock;

    public TerritoryCycleDemoService(
        ITerritoryRepository territories,
        IUserRepository users,
        IDemandRepository demands,
        ITerritoryEventRepository events,
        IHealthAlertRepository alerts,
        ITerritoryProjectStore projects,
        AccessEvaluator access,
        IUnitOfWork unitOfWork,
        Func<DateTime>? clock = null)
    {
        _territories = territories;
        _users = users;
        _demands = demands;
        _events = events;
        _alerts = alerts;
        _projects = projects;
        _access = access;
        _unitOfWork = unitOfWork;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    public Task<bool> CanRunAsync(Guid userId, CancellationToken cancellationToken) =>
        _access.IsSystemAdminAsync(userId, cancellationToken);

    public async Task<CycleDemoResult> RunAsync(Guid adminUserId, Guid territoryId, CancellationToken cancellationToken)
    {
        if (!await _access.IsSystemAdminAsync(adminUserId, cancellationToken))
        {
            return new CycleDemoResult(CycleDemoStatus.Forbidden, 0, 0, 0, false);
        }

        var territory = await _territories.GetByIdAsync(territoryId, cancellationToken);
        if (territory is null)
        {
            return new CycleDemoResult(CycleDemoStatus.NotFound, 0, 0, 0, false);
        }

        var created = 0;
        var projectsCreated = 0;
        Guid Id(string label) => DemoId(territoryId, label);

        var now = _clock();
        var lat = territory.Latitude;
        var lon = territory.Longitude;

        async Task<Guid> PersonAsync(string name)
        {
            var id = Id("person:" + name);
            if (await _users.GetByIdAsync(id, cancellationToken) is null)
            {
                await _users.AddAsync(new User(id, $"{name} {Marker}", null, null, $"DEMO-{id:N}"[..17], null, null, DemoProvider, $"demo-{id:N}", now),
                    cancellationToken);
                created++;
            }

            return id;
        }

        var marta = await PersonAsync("Marta");
        var ze = await PersonAsync("Seu Zé");
        var lia = await PersonAsync("Lia");
        var caio = await PersonAsync("Caio");
        var viveiro = await PersonAsync("Viveiro Mata Viva");

        // 1–2. Observações da margem, já confirmadas pela curadoria.
        var litter = new HealthAlert(Id("alert:litter"), territoryId, ze, $"Lixo acumulado na margem do Rio do Peixe {Marker}",
            "Sacos e garrafas presos nas raízes depois da última cheia.", HealthAlertStatus.Validated, now.AddDays(-12));
        var erosion = new HealthAlert(Id("alert:erosion"), territoryId, lia, $"Barranco cedendo perto da ponte {Marker}",
            "A margem sem mata está desmoronando a cada chuva forte.", HealthAlertStatus.Validated, now.AddDays(-9));
        foreach (var alert in new[] { litter, erosion })
        {
            if (await _alerts.GetByIdAsync(alert.Id, cancellationToken) is null)
            {
                await _alerts.AddAsync(alert, cancellationToken);
                created++;
            }
        }

        // Pedidos parecidos (a Visão do território sugere juntar) e a oferta de um viveiro.
        Demand Need(Guid who, string title, int daysAgo) => new(Id("demand:" + title), territoryId, who, DemandKind.Item, title,
            "Pedido fictício para demonstrar o app.", "mudas", null, null, DemandVisibility.Public, DemandStatus.Active, null,
            now.AddDays(-daysAgo), now.AddDays(-daysAgo));
        var needs = new[]
        {
            Need(lia, $"Mudas nativas para a margem do rio {Marker}", 6),
            Need(caio, $"Mudas de ingá para plantar na beira do rio {Marker}", 4),
            Need(ze, $"Preciso de mudas para o quintal {Marker}", 2)
        };
        var nurseryOffer = new Demand(Id("demand:nursery-offer"), territoryId, viveiro, DemandKind.Item, $"Ofereço mudas nativas do viveiro {Marker}",
            "Ipê, ingá, aroeira e pitanga. Oferta fictícia para demonstrar o app.", "mudas", null, null, DemandVisibility.Public,
            DemandStatus.Active, null, now.AddDays(-3), now.AddDays(-3), DemandDirection.Offer);
        foreach (var demand in needs.Append(nurseryOffer))
        {
            if (await _demands.GetByIdAsync(demand.Id, cancellationToken) is null)
            {
                await _demands.AddAsync(demand, cancellationToken);
                created++;
            }
        }

        // 8. O mutirão é um evento comum do território.
        var saturday = now.Date.AddDays(((int)DayOfWeek.Saturday - (int)now.DayOfWeek + 7) % 7 + 7).AddHours(11); // 8h em Brasília
        var mutirao = new TerritoryEvent(Id("event:mutirao"), territoryId, $"Mutirão de plantio no Rio do Peixe {Marker}",
            "Plantio das mudas na margem, perto da ponte. Leve chapéu, água e luvas. Evento fictício para demonstrar o app.",
            saturday, saturday.AddHours(4), lat, lon, $"Margem do Rio do Peixe {Marker}", marta, MembershipRole.Resident,
            EventStatus.Scheduled, now, now);
        var eventCreated = false;
        if (await _events.GetByIdAsync(mutirao.Id, cancellationToken) is null)
        {
            await _events.AddAsync(mutirao, cancellationToken);
            eventCreated = true;
            created++;
        }

        await _unitOfWork.CommitAsync(cancellationToken);

        // 4–7, 10. O projeto de regeneração com quem faz, o que falta, quem ajudou e o que já aconteceu.
        var map = new ProjectStep { Id = Guid.NewGuid(), Kind = ProjectStepKind.Milestone, Title = "Mapear o trecho sem mata", Order = 1,
            Status = ProjectStepStatus.Done, CompletedAtUtc = now.AddDays(-7), AssigneeUserId = ze };
        var seedlings = new ProjectStep { Id = Guid.NewGuid(), Kind = ProjectStepKind.Task, Title = "Juntar 200 mudas nativas", Order = 2,
            Status = ProjectStepStatus.InProgress, AssigneeUserId = marta, DependsOnStepId = map.Id, DueAtUtc = saturday.AddDays(-2) };
        var planting = new ProjectStep { Id = Guid.NewGuid(), Kind = ProjectStepKind.Milestone, Title = "Plantio no mutirão", Order = 3,
            Status = ProjectStepStatus.Open, DependsOnStepId = seedlings.Id, DueAtUtc = saturday };
        var seedlingNeed = new ProjectNeed { Id = Guid.NewGuid(), Kind = ProjectNeedKind.Material, Title = "Mudas nativas", Quantity = 200,
            Unit = "mudas", CoveredQuantity = 80, Status = ProjectNeedStatus.Open, CreatedAtUtc = now.AddDays(-8) };
        var toolNeed = new ProjectNeed { Id = Guid.NewGuid(), Kind = ProjectNeedKind.Tool, Title = "Enxadas e cavadeiras", Quantity = 10,
            Unit = "ferramentas", CoveredQuantity = 4, Status = ProjectNeedStatus.Open, CreatedAtUtc = now.AddDays(-8) };
        var transportNeed = new ProjectNeed { Id = Guid.NewGuid(), Kind = ProjectNeedKind.Transport, Title = "Caminhonete para levar as mudas",
            Quantity = 1, Unit = "viagem", CoveredQuantity = 0, Status = ProjectNeedStatus.Open, CreatedAtUtc = now.AddDays(-8) };
        var project = new TerritoryProject
        {
            Id = Id("project:mata-ciliar"),
            TerritoryId = territoryId,
            Title = ProjectTitle,
            Objective = "Replantar 300 m da margem do Rio do Peixe com mudas nativas para segurar o barranco e trazer a sombra de volta.",
            Justification = "Os alertas de lixo e de barranco cedendo mostram a margem sem proteção.",
            Category = ProjectCategory.Regeneration,
            Origin = ProjectOrigin.Community,
            Visibility = ProjectVisibility.Public,
            Latitude = lat,
            Longitude = lon,
            Status = ProjectStatus.Active,
            CreatedByUserId = marta,
            CreatedAtUtc = now.AddDays(-8),
            UpdatedAtUtc = now.AddDays(-1),
            Version = 1,
            Participants =
            {
                new ProjectParticipant { UserId = marta, Role = ProjectRole.Lead, JoinedAtUtc = now.AddDays(-8) },
                new ProjectParticipant { UserId = ze, Role = ProjectRole.Collaborator, JoinedAtUtc = now.AddDays(-8) },
                new ProjectParticipant { UserId = lia, Role = ProjectRole.Participant, JoinedAtUtc = now.AddDays(-6) },
                new ProjectParticipant { UserId = viveiro, Role = ProjectRole.Participant, JoinedAtUtc = now.AddDays(-3) }
            },
            Steps = { map, seedlings, planting },
            Needs = { seedlingNeed, toolNeed, transportNeed },
            Contributions =
            {
                new ProjectContribution { Id = Guid.NewGuid(), NeedId = seedlingNeed.Id, UserId = viveiro, Description = "80 mudas do viveiro",
                    Quantity = 80, Status = ProjectContributionStatus.Confirmed, CreatedAtUtc = now.AddDays(-3), DecidedAtUtc = now.AddDays(-2) },
                new ProjectContribution { Id = Guid.NewGuid(), NeedId = toolNeed.Id, UserId = lia, Description = "Levo 4 enxadas",
                    Quantity = 4, Status = ProjectContributionStatus.Confirmed, CreatedAtUtc = now.AddDays(-2), DecidedAtUtc = now.AddDays(-1) },
                new ProjectContribution { Id = Guid.NewGuid(), NeedId = transportNeed.Id, UserId = caio, Description = "Posso levar com o meu carro, duas viagens",
                    Status = ProjectContributionStatus.Offered, CreatedAtUtc = now.AddDays(-1) }
            },
            Links =
            {
                new ProjectLink { Id = Guid.NewGuid(), Kind = ProjectLinkKind.Alert, TargetId = erosion.Id, CreatedByUserId = marta, CreatedAtUtc = now.AddDays(-8) },
                new ProjectLink { Id = Guid.NewGuid(), Kind = ProjectLinkKind.Alert, TargetId = litter.Id, CreatedByUserId = marta, CreatedAtUtc = now.AddDays(-8) },
                new ProjectLink { Id = Guid.NewGuid(), Kind = ProjectLinkKind.Event, TargetId = mutirao.Id, CreatedByUserId = marta, CreatedAtUtc = now.AddDays(-2) },
                new ProjectLink { Id = Guid.NewGuid(), Kind = ProjectLinkKind.Demand, TargetId = nurseryOffer.Id, CreatedByUserId = marta, CreatedAtUtc = now.AddDays(-3) }
            },
            Updates =
            {
                Update(ProjectUpdateKind.Created, marta, "active", now.AddDays(-8)),
                Update(ProjectUpdateKind.StepDone, ze, map.Title, now.AddDays(-7)),
                Update(ProjectUpdateKind.Note, ze, "Medimos 300 m de margem sem mata, entre a ponte e a curva do rio.", now.AddDays(-7)),
                Update(ProjectUpdateKind.ContributionConfirmed, marta, "80 mudas do viveiro", now.AddDays(-2)),
                Update(ProjectUpdateKind.ContributionConfirmed, marta, "Levo 4 enxadas", now.AddDays(-1))
            }
        };
        await AddProjectAsync(project);

        // 12. Um cuidado anterior, concluído, com o que a comunidade aprendeu.
        await AddProjectAsync(new TerritoryProject
        {
            Id = Id("project:nascente"),
            TerritoryId = territoryId,
            Title = $"Limpeza da nascente do Bairro Alto {Marker}",
            Objective = "Retirar o lixo da nascente e cercar a área para o gado não pisotear.",
            Category = ProjectCategory.Care,
            Origin = ProjectOrigin.Community,
            Visibility = ProjectVisibility.Public,
            Status = ProjectStatus.Completed,
            CreatedByUserId = ze,
            CreatedAtUtc = now.AddMonths(-3),
            UpdatedAtUtc = now.AddMonths(-2),
            ClosedAtUtc = now.AddMonths(-2),
            OutcomeSummary = "120 kg de lixo retirados e 80 m de cerca em volta da nascente.",
            Learnings = "Fazer no fim da seca, quando a água está baixa, e avisar a escola antes: as crianças ajudaram muito.",
            Version = 1,
            Participants = { new ProjectParticipant { UserId = ze, Role = ProjectRole.Lead, JoinedAtUtc = now.AddMonths(-3) },
                new ProjectParticipant { UserId = lia, Role = ProjectRole.Participant, JoinedAtUtc = now.AddMonths(-3) } },
            Updates = { Update(ProjectUpdateKind.Created, ze, "active", now.AddMonths(-3)),
                Update(ProjectUpdateKind.StatusChanged, ze, "completed", now.AddMonths(-2)) }
        }, cancellationToken);

        // 9. O viveiro comunitário pede o fundo: espera a decisão da curadoria (nenhum valor é movimentado).
        await AddProjectAsync(new TerritoryProject
        {
            Id = Id("project:viveiro"),
            TerritoryId = territoryId,
            Title = $"Viveiro comunitário de mudas nativas {Marker}",
            Objective = "Produzir as mudas no próprio território para os próximos plantios da margem.",
            Justification = "Os pedidos de mudas se repetem e hoje dependem de um viveiro só.",
            Category = ProjectCategory.Regeneration,
            Origin = ProjectOrigin.Community,
            RequestsTerritoryFund = true,
            FundRequestNote = "Sombrite, irrigação por gotejamento e sementes para o primeiro ano.",
            Visibility = ProjectVisibility.Public,
            Status = ProjectStatus.Proposed,
            CreatedByUserId = lia,
            CreatedAtUtc = now.AddDays(-1),
            UpdatedAtUtc = now.AddDays(-1),
            Version = 1,
            Participants = { new ProjectParticipant { UserId = lia, Role = ProjectRole.Lead, JoinedAtUtc = now.AddDays(-1) } },
            Updates = { Update(ProjectUpdateKind.Created, lia, "proposed", now.AddDays(-1)) }
        });

        return created == 0
            ? new CycleDemoResult(CycleDemoStatus.AlreadyThere, 0, 0, 0, false)
            : new CycleDemoResult(CycleDemoStatus.Done, projectsCreated, needs.Length + 1, 2, eventCreated);

        async Task AddProjectAsync(TerritoryProject demoProject)
        {
            if (await _projects.GetAsync(demoProject.Id, cancellationToken) is not null) return;
            try
            {
                await _projects.AddAsync(demoProject, cancellationToken);
                projectsCreated++;
                created++;
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                // Outra execução gravou o mesmo projeto agora (chave repetida): fica o dela. Qualquer outro erro volta.
                if (await _projects.GetAsync(demoProject.Id, cancellationToken) is null) throw;
            }
        }
    }

    /// <summary>Id fixo de um registro da demonstração no território (o mesmo a cada execução).</summary>
    public static Guid DemoId(Guid territoryId, string label)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"arah-cycle-demo:{territoryId:N}:{label}"));
        return new Guid(bytes.AsSpan(0, 16));
    }

    private static ProjectUpdate Update(ProjectUpdateKind kind, Guid author, string text, DateTime at) => new()
    {
        Id = Guid.NewGuid(),
        Kind = kind,
        AuthorUserId = author,
        Text = text,
        CreatedAtUtc = at
    };
}
