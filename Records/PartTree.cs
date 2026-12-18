using Meitou.Data;
using Meitou.Data.Fcs;

namespace MeitouBetterBuilding.Records;

/// <summary>
/// A building's BUILDING_PARTs: its <c>parts</c> list and, in turn, each part's own, as the game lays them out (WorldObjectLayout follows them
/// 8 levels deep).
/// </summary>
static class PartTree
{
    /// <summary>
    /// How deep the <c>parts</c> lists are followed.
    /// </summary>
    public const int MaxDepth = 8;

    /// <summary>
    /// Every BUILDING_PART under <paramref name="holder"/>, each once.
    /// </summary>
    public static HashSet<string> Of(GameDatabase db, GameRecord holder)
    {
        var found = new HashSet<string>(StringComparer.Ordinal);
        Collect(db, holder, found, 0);
        return found;
    }

    /// <summary>
    /// The BUILDING_PARTs directly in <paramref name="holder"/>'s <c>parts</c> list, in list order.
    /// </summary>
    public static IEnumerable<GameRecord> Children(GameDatabase db, GameRecord holder) =>
        holder.GetReferences("parts")
            .Select(r => db.Find(r.TargetStringId))
            .Where(part => part is { Type: FcsRecordType.BuildingPart })
            .Select(part => part!);

    /// <summary>
    /// Whether the part has a mesh the game lays out (its <c>phs or mesh</c> names a <c>.mesh</c>, as WorldObjectLayout.AddPart asks), so it can
    /// give a footprint box.
    /// </summary>
    public static bool HasMesh(GameRecord part) => part.GetPath("phs or mesh").Contains(".mesh", StringComparison.Ordinal);

    /// <summary>
    /// One level of <see cref="Of"/>.
    /// </summary>
    static void Collect(GameDatabase db, GameRecord holder, HashSet<string> found, int depth)
    {
        if (depth > MaxDepth) return;

        foreach (var part in Children(db, holder))
            if (found.Add(part.StringId)) Collect(db, part, found, depth + 1);
    }
}
