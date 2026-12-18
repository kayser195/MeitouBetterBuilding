using System.Numerics;
using Meitou.Modding;

namespace MeitouBetterBuilding.Placement;

/// <summary>
/// The game's "There are characters in the way." test, which it runs only after the overlap test passes, so lifting "Too close to another
/// building." skips it (MeitouClient PlacementCheck.HullBlock, CharacterBlock). Repeated here over the same characters, the shown snapshot's:
/// a living character no one carries, whose height range meets the ghost's, standing within <see cref="Radius"/> of its footprint.
/// </summary>
static class CharacterReach
{
    /// <summary>
    /// How near a character's position may come to the footprint (the game's character radius, 2.5).
    /// </summary>
    const float Radius = 2.5f;

    /// <summary>
    /// A character's height, from its position up (the game's 19).
    /// </summary>
    const float Height = 19;

    /// <summary>
    /// Whether a character stands in the ghost's way. The ghost's height runs from its origin to the top of its footprint boxes, else to the
    /// record's <c>building height</c>: the game reads its footprint's own bounds, which a mod cannot, so this may block a little higher up.
    /// False without a frame or a known footprint.
    /// </summary>
    public static bool Blocked(ModFrame? frame, PlacementAsk ask)
    {
        if (frame is null || ask.Hull is not { Count: >= 3 } hull) return false;

        float bottom = ask.Position.Y;
        float top = Top(ask);
        foreach (var c in frame.Snapshot.Characters)
        {
            if (c.Body is { Dead: true } || !c.CarriedBy.IsNone) continue;
            if (c.Position.Y > top || c.Position.Y + Height < bottom) continue;
            if (FootprintShape.Outside(hull, new Vector2(c.Position.X, c.Position.Z)) < Radius) return true;
        }
        return false;
    }

    /// <summary>
    /// The top of the ghost: the highest corner of its footprint boxes, else its origin plus the record's <c>building height</c>.
    /// </summary>
    static float Top(PlacementAsk ask)
    {
        if (ask.Boxes is not { Count: > 0 } boxes) return ask.Position.Y + ask.Building.BuildingHeight;

        float top = float.MinValue;
        foreach (var box in boxes)
        {
            float reach = MathF.Abs(box.Axes.X.Y) * box.Half.X + MathF.Abs(box.Axes.Y.Y) * box.Half.Y + MathF.Abs(box.Axes.Z.Y) * box.Half.Z;
            top = MathF.Max(top, box.Centre.Y + reach);
        }
        return top;
    }
}
