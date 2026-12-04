namespace Arah.Domain.Territories;

/// <summary>Em que ponto o território está na fundação.</summary>
public enum TerritoryFoundingPhase
{
    /// <summary>Ninguém fundou ainda: a primeira pessoa que confirmar que mora aqui funda.</summary>
    Open,

    /// <summary>Há fundadora, com curadoria provisória, até o mínimo de moradores ou o prazo.</summary>
    Founding,

    /// <summary>A fundação terminou: falta a eleição de curadoria confirmar quem fica.</summary>
    ElectionDue,

    /// <summary>A curadoria foi eleita (ou o território já tinha curadoria/moradores antes).</summary>
    Established
}

/// <summary>
/// Fundação de um território novo (um registro por território). A pessoa fundadora vira moradora
/// verificada pela localização e curadora provisória; isso vale até <see cref="EndsAtUtc"/> ou até o
/// território ter o mínimo de moradores, e a eleição de curadoria confirma quem fica.
/// </summary>
public sealed class TerritoryFounding
{
    public TerritoryFounding(
        Guid territoryId,
        Guid founderUserId,
        Guid founderCapabilityId,
        int residentGoal,
        DateTime startedAtUtc,
        DateTime endsAtUtc,
        DateTime? establishedAtUtc)
    {
        if (territoryId == Guid.Empty) throw new ArgumentException("Territory is required.", nameof(territoryId));
        if (founderUserId == Guid.Empty) throw new ArgumentException("Founder is required.", nameof(founderUserId));
        if (founderCapabilityId == Guid.Empty) throw new ArgumentException("Capability is required.", nameof(founderCapabilityId));
        if (residentGoal < 1) throw new ArgumentException("Resident goal must be at least 1.", nameof(residentGoal));
        if (endsAtUtc <= startedAtUtc) throw new ArgumentException("End must be after start.", nameof(endsAtUtc));

        TerritoryId = territoryId;
        FounderUserId = founderUserId;
        FounderCapabilityId = founderCapabilityId;
        ResidentGoal = residentGoal;
        StartedAtUtc = startedAtUtc;
        EndsAtUtc = endsAtUtc;
        EstablishedAtUtc = establishedAtUtc;
    }

    public Guid TerritoryId { get; }
    public Guid FounderUserId { get; }

    /// <summary>A curadoria provisória dada à fundadora (revogada se a eleição não a confirmar).</summary>
    public Guid FounderCapabilityId { get; }

    /// <summary>Quantos moradores encerram a fundação (fixado quando ela começa).</summary>
    public int ResidentGoal { get; }
    public DateTime StartedAtUtc { get; }
    public DateTime EndsAtUtc { get; }
    public DateTime? EstablishedAtUtc { get; private set; }

    /// <summary>Fase atual, dado o número de moradores verificados agora.</summary>
    public TerritoryFoundingPhase PhaseAt(DateTime nowUtc, int residentCount) =>
        EstablishedAtUtc is not null
            ? TerritoryFoundingPhase.Established
            : residentCount >= ResidentGoal || nowUtc >= EndsAtUtc
                ? TerritoryFoundingPhase.ElectionDue
                : TerritoryFoundingPhase.Founding;

    public void MarkEstablished(DateTime nowUtc) => EstablishedAtUtc ??= nowUtc;
}
