namespace Arah.Domain.Stays;

/// <summary>O que o lugar tem. Os números vão para o banco: não mudam nem são reaproveitados.</summary>
[Flags]
public enum StayAmenities
{
    None = 0,
    Wifi = 1,
    Kitchen = 2,

    /// <summary>Aceita animais.</summary>
    PetsAllowed = 4,

    Parking = 8,
    WashingMachine = 16,
    AirConditioning = 32,

    /// <summary>Entrada sem degraus.</summary>
    StepFreeAccess = 64
}

/// <summary>As comodidades pelo nome, como entram e saem da API.</summary>
public static class StayAmenityNames
{
    private static readonly StayAmenities[] Each = Enum.GetValues<StayAmenities>().Where(a => a != StayAmenities.None).ToArray();

    /// <summary>Todas as que existem, juntas.</summary>
    public static readonly StayAmenities Every = Each.Aggregate((all, next) => all | next);

    public static IReadOnlyList<string> List(StayAmenities amenities) =>
        Each.Where(a => amenities.HasFlag(a)).Select(a => a.ToString()).ToList();

    /// <summary>Junta os nomes, sem diferenciar maiúsculas. False se algum não existe (números também não valem).</summary>
    public static bool TryCombine(IEnumerable<string?> names, out StayAmenities amenities)
    {
        amenities = StayAmenities.None;
        foreach (var name in names)
        {
            var found = Each.FirstOrDefault(a => string.Equals(a.ToString(), name?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (found == StayAmenities.None) return false;
            amenities |= found;
        }

        return true;
    }
}
