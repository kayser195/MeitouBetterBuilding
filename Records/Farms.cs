using Meitou.Data.Fcs;

namespace MeitouBetterBuilding.Records;

/// <summary>
/// Slopeless's farm change, worked out for every loaded building: farms no longer lie down along the slope. (Slopeless also raised its wall gates'
/// <c>vertical position tolerance</c>; MeitouClient's placement never reads that field for a gate, which links to its walls and so has no
/// vertical margins (<c>PlacementCheck.Margins</c>), so 1.1.0 no longer changes it.)
/// </summary>
static class Farms
{
    /// <summary>
    /// Turns <c>match slope</c> off on every farm (a BUILDING with a <c>farm data</c> list, as Meitou's navigation tells farms) that has it on;
    /// returns how many. Slopeless did this for the 21 farms of its load order. Build mode tilts a ghost that does not match the slope only by the
    /// player's tilt amount (the build tilt keys), so a farm can then be laid level on a hillside instead of along it.
    /// </summary>
    public static int Level(RecordEdits edits)
    {
        int count = 0;
        foreach (var building in edits.Data.OfType(FcsRecordType.Building))
        {
            if (building.ReferenceCount("farm data") == 0 || !building.GetBool("match slope")) continue;

            edits.For(building.StringId).Bools["match slope"] = false;
            count++;
        }
        return count;
    }
}
