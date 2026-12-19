using System.Numerics;
using Meitou.Modding;

namespace MeitouBetterBuilding.Placement;

/// <summary>
/// The limit Slopeless keeps once the levelness refusal is lifted: the ghost's origin must stay within reach of the terrain under its footprint,
/// so a building can be pushed into a hill but not buried whole or left in mid-air.
/// </summary>
static class GroundReach
{
    /// <summary>
    /// World units per metre (the world is in decimetres).
    /// </summary>
    const float UnitsPerMetre = 10;

    /// <summary>
    /// Null when the ghost's origin lies at most <paramref name="maxSink"/> below the lowest terrain under its footprint (its hull corners and
    /// its origin) and at most <paramref name="maxLift"/> above the highest; else why not, for the placement notice. A limit of
    /// <see cref="float.PositiveInfinity"/> never fails.
    /// </summary>
    public static string? Problem(Func<float, float, float> heightAt, PlacementAsk ask, float maxSink, float maxLift)
    {
        if (Heights(heightAt, ask) is not { } ground) return "the terrain height is not known here";

        float y = ask.Position.Y;
        float sink = ground.Lowest - y - maxSink;
        if (sink > 0) return Metres(sink) + " too deep below the lowest terrain corner";

        float lift = y - ground.Highest - maxLift;
        return lift > 0 ? Metres(lift) + " too high above the highest terrain corner" : null;
    }

    /// <summary>
    /// A distance in world units as metres, one decimal.
    /// </summary>
    public static string Metres(float units) => (units / UnitsPerMetre).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " m";

    /// <summary>
    /// The lowest and highest terrain under the ghost, or null when the terrain cannot be read (before the game runs, or its heightmap does
    /// not open).
    /// </summary>
    static (float Lowest, float Highest)? Heights(Func<float, float, float> heightAt, PlacementAsk ask)
    {
        float lowest = float.MaxValue;
        float highest = float.MinValue;

        try
        {
            foreach (var point in Points(ask))
            {
                float height = heightAt(point.X, point.Y);
                lowest = MathF.Min(lowest, height);
                highest = MathF.Max(highest, height);
            }
        }
        catch (Exception e) when (e is InvalidOperationException or IOException)
        {
            return null;
        }

        return float.IsFinite(lowest) && float.IsFinite(highest) ? (lowest, highest) : null;
    }

    /// <summary>
    /// The ghost's origin and its footprint hull corners, in world x and z.
    /// </summary>
    static IEnumerable<Vector2> Points(PlacementAsk ask)
    {
        yield return new Vector2(ask.Position.X, ask.Position.Z);
        if (ask.Hull is null) yield break;

        foreach (var corner in ask.Hull) yield return corner;
    }
}
