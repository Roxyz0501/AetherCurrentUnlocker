using System.Numerics;
using AetherCurrentUnlocker.Models;

namespace AetherCurrentUnlocker.Data;

// Lifetime is one synchronous target selection. Actual departure planning still
// reads fresh destinations and validates every ground path for the chosen target.
internal readonly struct TravelDistances(Vector3 player, bool swimming, List<TeleportDestination> destinations)
{
    private static float Squared(Vector3 from, Vector3 to)
    {
        float dx = from.X - to.X;
        float dz = from.Z - to.Z;
        return dx * dx + dz * dz;
    }

    public static IReadOnlyList<TeleportDestination> OrderCandidates(List<TeleportDestination> candidates, Vector3 target) =>
        candidates.Select(d => (Destination: d, DistanceSquared: Squared(d.Position, target)))
            .GroupBy(x => (x.Destination.AetheryteId, x.Destination.SubIndex))
            .Select(x => x.OrderBy(y => y.DistanceSquared).First())
            .OrderBy(x => x.DistanceSquared)
            .Select(x => x.Destination)
            .ToList();

    public float Score(Vector3 target)
    {
        float direct = MathF.Sqrt(Squared(player, target));
        if (swimming)
            direct *= 2.2f;

        // Only the minimum matters here. Grouping by ID and sorting are needed
        // for the ordered fallback list, not for the minimum of all distances.
        float nearest = float.PositiveInfinity;
        foreach (TeleportDestination destination in destinations)
            nearest = MathF.Min(nearest, Squared(destination.Position, target));
        return MathF.Min(direct, MathF.Sqrt(nearest) + 100f);
    }
}
