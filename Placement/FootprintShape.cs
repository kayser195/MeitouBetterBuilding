using System.Numerics;

namespace MeitouBetterBuilding.Placement;

/// <summary>
/// Distances to a ghost's footprint hull (<see cref="Meitou.Modding.PlacementAsk.Hull"/>, convex, world x and z), measured as the game measures
/// them (MeitouClient PlacementCheck.Distance): the greatest distance past any edge's line, 0 inside.
/// </summary>
static class FootprintShape
{
    /// <summary>
    /// How far <paramref name="point"/> lies outside the convex <paramref name="hull"/> (0 inside, either winding).
    /// </summary>
    public static float Outside(IReadOnlyList<Vector2> hull, Vector2 point)
    {
        float sign = Winding(hull);
        float outside = 0;
        for (int i = 0; i < hull.Count; i++)
        {
            var a = hull[i];
            var edge = hull[(i + 1) % hull.Count] - a;
            float length = edge.Length();
            if (length < 1e-6f) continue;

            float past = -sign * (edge.X * (point.Y - a.Y) - edge.Y * (point.X - a.X)) / length;
            outside = MathF.Max(outside, past);
        }
        return outside;
    }

    /// <summary>
    /// 1 when the hull winds counter-clockwise (or is flat), else -1. Summed relative to its first corner, as world coordinates are large.
    /// </summary>
    static float Winding(IReadOnlyList<Vector2> hull)
    {
        float area = 0;
        var origin = hull[0];
        for (int i = 1; i + 1 < hull.Count; i++)
        {
            var a = hull[i] - origin;
            var b = hull[i + 1] - origin;
            area += a.X * b.Y - b.X * a.Y;
        }
        return area >= 0 ? 1 : -1;
    }
}
