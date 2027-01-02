namespace Arah.Application.Events;

/// <summary>Tipos de aviso de projetos do território.</summary>
public enum ProjectNotificationKind
{
    /// <summary>Para participantes: o projeto saiu da formação.</summary>
    Activated,

    /// <summary>Para a organização: alguém ofereceu ajuda.</summary>
    CommitmentOffered,

    /// <summary>Para quem ofereceu: a organização confirmou.</summary>
    CommitmentConfirmed,

    /// <summary>Para quem ofereceu: a ajuda foi marcada como cumprida.</summary>
    CommitmentFulfilled,

    /// <summary>Para a organização: quem ofereceu desistiu.</summary>
    CommitmentWithdrawn,

    /// <summary>Para quem oferece algo no território: o projeto precisa de algo parecido.</summary>
    NeedMatchesOffer
}

/// <summary>Aviso para uma pessoa sobre um projeto (FASE63).</summary>
public sealed record ProjectNotificationEvent(
    Guid RecipientUserId,
    ProjectNotificationKind Kind,
    Guid ProjectId,
    Guid TerritoryId,
    string ProjectTitle,
    string? NeedTitle,
    DateTime OccurredAtUtc) : IAppEvent;
