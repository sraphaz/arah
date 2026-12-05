using Arah.Domain.Wellness;

namespace Arah.Infrastructure.InMemory;

public sealed partial class InMemoryDataStore
{
    /// <summary>Bem-estar (FASE51): uma trava para as quatro listas, como uma transação.</summary>
    public object WellnessLock { get; } = new();

    public List<WellnessSpace> WellnessSpaces { get; } = new();
    public List<WellnessOffering> WellnessOfferings { get; } = new();
    public List<WellnessSession> WellnessSessions { get; } = new();
    public List<WellnessBooking> WellnessBookings { get; } = new();
    public List<WellnessReview> WellnessReviews { get; } = new();
}
