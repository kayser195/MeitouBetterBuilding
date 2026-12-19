using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Construction;

namespace MeitouBetterBuilding.Records;

/// <summary>
/// Slopeless's footprint changes, worked out for every loaded building instead of a fixed list. The ghost's footprint is one box per BUILDING_PART
/// with <c>affects footprint</c> among a building's parts and its doors' parts, and the same parts give its vertical margins
/// (MeitouClient docs/game/buildings-production.md "Placement"). Slopeless turns the flag off on a building's own parts and on, with
/// <c>above ground</c>, for its doors' parts, so only the doors are measured: the rest of the building may sink into a hill while its doors stay
/// above ground. It also raises <c>vertical position tolerance</c> on those buildings (Slopeless used 50 to 60 for houses): MeitouClient reads it
/// only for the building being placed, to measure how far its door footprints may go below or above the ground (<c>PlacementCheck.Margins</c>),
/// never for a door record (doors are not placed alone) or a gate (linking pieces have no vertical margins), so only the buildings get it. A part
/// another building shares is cloned for the qualifying building (<see cref="OwnParts"/>), so the other building keeps its footprint. Nothing is
/// written where the record already holds the value.
/// </summary>
static class DoorFootprints
{
    /// <summary>
    /// The <c>footprint vertical</c> a door part gets when it has none: Slopeless's value for most doors.
    /// </summary>
    const float DoorFootprintHeight = 3;

    /// <summary>
    /// What the pass changed: the buildings, their own parts turned off in place, the parts cloned to be turned off, the door parts it changed,
    /// the door parts that already had every value, and the buildings whose height range it raised.
    /// </summary>
    public readonly record struct Outcome(int Buildings, int PartsOff, int PartsCloned, int DoorPartsOn, int DoorPartsAlready, int Raised);

    /// <summary>
    /// Queues the changes: footprints off on the own parts of every qualifying building, on for its doors' parts, and <paramref name="tolerance"/>
    /// as the least vertical position tolerance of the qualifying buildings (not of their doors).
    /// </summary>
    public static Outcome Apply(RecordEdits edits, float tolerance)
    {
        var db = edits.Data;
        var owners = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var qualifying = new SortedSet<string>(StringComparer.Ordinal);
        var doors = new HashSet<string>(StringComparer.Ordinal);

        foreach (var building in db.OfType(FcsRecordType.Building))
        {
            foreach (string part in PartTree.Of(db, building)) Owners(owners, part).Add(building.StringId);
            if (QualifyingDoors(db, building) is not { Count: > 0 } found) continue;

            qualifying.Add(building.StringId);
            doors.UnionWith(found);
        }

        var doorParts = doors.SelectMany(d => PartTree.Of(db, db.Find(d)!)).ToHashSet(StringComparer.Ordinal);
        var own = new OwnParts(edits, owners, qualifying, doorParts);
        foreach (string id in qualifying) own.Building(db.Find(id)!);

        var (on, already) = TurnOnDoorParts(edits, doorParts);
        int raised = RaiseTolerance(edits, qualifying, tolerance);
        return new Outcome(qualifying.Count, own.TurnedOff, own.Cloned, on, already, raised);
    }

    /// <summary>
    /// Raises <c>vertical position tolerance</c> to <paramref name="tolerance"/> on the buildings that have less; returns how many.
    /// </summary>
    public static int RaiseTolerance(RecordEdits edits, IEnumerable<string> buildings, float tolerance)
    {
        int count = 0;
        foreach (string id in buildings.Distinct(StringComparer.Ordinal))
        {
            if (edits.Data.Find(id)!.GetFloat("vertical position tolerance") >= tolerance) continue;

            edits.For(id).Floats["vertical position tolerance"] = tolerance;
            count++;
        }
        return count;
    }

    /// <summary>
    /// The list of buildings that own <paramref name="part"/>, made on first use.
    /// </summary>
    static List<string> Owners(Dictionary<string, List<string>> owners, string part)
    {
        if (!owners.TryGetValue(part, out var list)) owners[part] = list = [];
        return list;
    }

    /// <summary>
    /// The door BUILDINGs of <paramref name="building"/> that have a part with a mesh (so the ghost keeps a footprint), or null when the building
    /// is not one Slopeless's rule fits: furniture, nodes, doors themselves and linking walls and gates are left as they are.
    /// </summary>
    static List<string>? QualifyingDoors(GameDatabase db, GameRecord building)
    {
        var b = BuildingBuildData.From(building);
        if (b.IsInteriorFurniture || b.IsExteriorFurniture || b.IsNode || b.IsDoor || b.LinksTogether) return null;

        return building.GetReferences("doors")
            .Select(r => db.Find(r.TargetStringId))
            .Where(door => door is { Type: FcsRecordType.Building } && PartTree.Of(db, door).Any(p => PartTree.HasMesh(db.Find(p)!)))
            .Select(door => door!.StringId)
            .ToList();
    }

    /// <summary>
    /// Turns <c>affects footprint</c> and <c>above ground</c> on for the door parts with a mesh, with a footprint height where they have none,
    /// writing only the values that differ; returns how many parts it changed and how many already had every value.
    /// </summary>
    static (int Changed, int Already) TurnOnDoorParts(RecordEdits edits, HashSet<string> doorParts)
    {
        int changed = 0, already = 0;
        foreach (string id in doorParts.Order(StringComparer.Ordinal))
        {
            var part = edits.Data.Find(id)!;
            if (!PartTree.HasMesh(part)) continue;

            bool footprint = !part.GetBool("affects footprint"), above = !part.GetBool("above ground");
            bool height = part.GetFloat("footprint vertical") <= 0;
            if (!footprint && !above && !height)
            {
                already++;
                continue;
            }

            var edit = edits.For(id);
            if (footprint) edit.Bools["affects footprint"] = true;
            if (above) edit.Bools["above ground"] = true;
            if (height) edit.Floats["footprint vertical"] = DoorFootprintHeight;
            changed++;
        }
        return (changed, already);
    }
}
