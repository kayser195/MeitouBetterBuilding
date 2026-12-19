using System.Numerics;
using Meitou.Modding;

namespace MeitouBetterBuilding.Placement;

/// <summary>
/// The limits Better Building System keeps once "Too close to another building." is lifted for furniture, read through the frame's
/// <see cref="ModFrame.InteriorAt"/>, which tests a point against the buildings' indoor hulls. Strict: indoors the footprint stays inside its own
/// building (furniture may touch furniture, never poke through a wall), outdoors it reaches into no building. Doorway: a footprint may straddle
/// one building's wall (a bench in a doorway, a sign against a wall), as long as it touches no other building. Each answer is null when the
/// footprint keeps to its limit, else why not, for the placement notice.
/// </summary>
static class InteriorReach
{
    /// <summary>
    /// How far over the ghost's origin each corner is tested, inside the 2-unit prism the game tests furniture in, so a sloping floor does not
    /// put a corner under it.
    /// </summary>
    const float ProbeHeight = 2;

    /// <summary>
    /// Why the indoor ghost's footprint does not keep to the building it stands in (<see cref="PlacementAsk.Parent"/>): every corner must be
    /// inside it, or with <paramref name="doorway"/> inside it or outdoors. Null when it keeps to it.
    /// </summary>
    public static string? ParentProblem(Func<Vector3, string?>? interiorAt, PlacementAsk ask, bool doorway)
    {
        if (interiorAt is null || ask.Parent is not { } parent || ask.Hull is not { Count: > 0 } hull) return "its building is not known yet";

        foreach (var corner in hull)
        {
            string? building = interiorAt(Probe(ask, corner));
            if (building == parent || doorway && building is null) continue;

            return building is null ? "furniture reaches outside its building's interior" : "furniture reaches into another building";
        }
        return null;
    }

    /// <summary>
    /// Why the outdoor ghost's footprint does not keep out of buildings: no corner may be inside one, or with <paramref name="doorway"/> none
    /// inside two different ones. Null when it keeps out.
    /// </summary>
    public static string? OutsideProblem(Func<Vector3, string?>? interiorAt, PlacementAsk ask, bool doorway)
    {
        if (interiorAt is null || ask.Hull is not { Count: > 0 } hull) return "its footprint is not known yet";

        string? touched = null;
        foreach (var corner in hull)
        {
            if (interiorAt(Probe(ask, corner)) is not { } building) continue;
            if (!doorway) return "furniture reaches into a building";
            if (touched is not null && touched != building) return "furniture reaches into two buildings";

            touched = building;
        }
        return null;
    }

    /// <summary>
    /// The point tested for one footprint corner.
    /// </summary>
    static Vector3 Probe(PlacementAsk ask, Vector2 corner) => new(corner.X, ask.Position.Y + ProbeHeight, corner.Y);
}
