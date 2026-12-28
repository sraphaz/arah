using Arah.Domain.Events;

namespace Arah.Api.Contracts.Events;

/// <summary>Leitura do tipo do evento nos pedidos: só pelo nome (número não vale); sem ele, é um evento comum.</summary>
public static class EventKinds
{
    public const string InvalidMessage = "Invalid kind. Valid values: General, TradeFair.";

    public static bool TryParse(string? value, out EventKind kind)
    {
        kind = EventKind.General;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        return Enum.GetNames<EventKind>().Contains(value, StringComparer.OrdinalIgnoreCase) && Enum.TryParse(value, true, out kind);
    }
}
