namespace Arah.Domain.Projects;

/// <summary>Em formação até ter pessoas suficientes; ativo; concluído; encerrado (pela organização ou moderação).</summary>
public enum ProjectStatus
{
    Forming = 1,
    Active = 2,
    Completed = 3,
    Closed = 4
}

/// <summary>Área do projeto, para descoberta e filtros.</summary>
public enum ProjectArea
{
    Regeneration = 1,
    Food = 2,
    Care = 3,
    Culture = 4,
    Knowledge = 5,
    Infrastructure = 6,
    Other = 7
}

/// <summary>Quem organiza (edita etapas e necessidades, confirma compromissos) ou só participa.</summary>
public enum ProjectRole
{
    Organizer = 1,
    Participant = 2
}

/// <summary>Etapa planejada, a de agora ou feita.</summary>
public enum ProjectStepStatus
{
    Planned = 1,
    Now = 2,
    Done = 3
}

/// <summary>Do que o projeto precisa.</summary>
public enum ProjectNeedKind
{
    Material = 1,
    Tool = 2,
    People = 3,
    Transport = 4,
    Knowledge = 5,
    Other = 6
}

/// <summary>Compromisso de ajuda: oferecido, confirmado pela organização, cumprido ou retirado por quem ofereceu.</summary>
public enum ProjectCommitmentStatus
{
    Offered = 1,
    Confirmed = 2,
    Fulfilled = 3,
    Withdrawn = 4
}
