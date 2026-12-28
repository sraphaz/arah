using Arah.Domain.Events;

namespace Arah.Api.Contracts.Events;

/// <summary>Leitura do tipo do evento nos pedidos: sem ele, é um evento comum.</summary>
public static class EventKinds
{
    public const string InvalidMessage = "Invalid kind. Valid values: General, TradeFair.";

    public static bool TryParse(string? value, out EventKind kind)
    {
        kind = EventKind.General;
        return string.IsNullOrWhiteSpace(value) || (Enum.TryParse(value, true, out kind) && Enum.IsDefined(kind));
    }
}
