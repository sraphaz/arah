namespace Arah.Domain.Events;

/// <summary>Tipo do evento.</summary>
public enum EventKind
{
    General = 0,

    /// <summary>Feira de trocas (FASE20): quem participa pode dizer o que vai levar.</summary>
    TradeFair = 1
}
