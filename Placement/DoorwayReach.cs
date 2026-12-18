using System.Numerics;
using Meitou.Modding;

namespace MeitouBetterBuilding.Placement;

/// <summary>
/// The doorway keep-out zone: how near the ghost's footprint comes to a door's leaf. Doors are the shown snapshot's <c>DoorPicks</c>, each at its
/// closed leaf's centre; a pick whose position is its fixture's origin (the leaf not known, which is the building's origin) is passed over, as it
/// would put a keep-out zone in the middle of the room.
/// </summary>
static class DoorwayReach
{
    /// <summary>
    /// How far below the ghost's origin a door's leaf centre still counts (a leaf centre sits about half a door over its floor).
    /// </summary>
    const float Below = 10;

    /// <summary>
    /// How far above the ghost's origin a door's leaf centre still counts: one storey's door, not the floor above.
    /// </summary>
    const float Above = 30;

    /// <summary>
    /// The distance from the footprint to the nearest door leaf within <paramref name="radius"/> at the ghost's storey, or null when there is
    /// none, no frame or no known footprint.
    /// </summary>
    public static float? Nearest(ModFrame? frame, PlacementAsk ask, float radius)
    {
        if (frame is null || ask.Hull is not { Count: >= 3 } hull) return null;

        float? nearest = null;
        foreach (var door in frame.Snapshot.DoorPicks)
        {
            var at = door.Position;
            if (at == door.Origin) continue;

            float rise = at.Y - ask.Position.Y;
            if (rise < -Below || rise > Above) continue;

            float distance = FootprintShape.Outside(hull, new Vector2(at.X, at.Z));
            if (distance < radius && (nearest is null || distance < nearest)) nearest = distance;
        }
        return nearest;
    }
}
