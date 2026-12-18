using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Construction;

namespace MeitouBetterBuilding.Records;

/// <summary>
/// Slopeless's other record changes, worked out for every loaded building: farms no longer lie down along the slope, and wall gates get the raised
/// height range its houses get.
/// </summary>
static class FarmsAndGates
{
    /// <summary>
    /// Turns <c>match slope</c> off on every farm (a BUILDING with a <c>farm data</c> list, as Meitou's navigation tells farms) that has it on;
    /// returns how many. Slopeless did this for the 21 farms of its load order. Build mode tilts a ghost that does not match the slope only by the
    /// player's tilt amount (the build tilt keys), so a farm can then be laid level on a hillside instead of along it.
    /// </summary>
    public static int LevelFarms(RecordEdits edits)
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

    /// <summary>
    /// Raises <c>vertical position tolerance</c> to <paramref name="tolerance"/> on every wall gate (<c>is wall gate</c>); returns how many.
    /// Slopeless gave its gates 47 to 137 besides the slope limit, which the placement rule lifts.
    /// </summary>
    public static int RaiseGates(RecordEdits edits, float tolerance)
    {
        var gates = edits.Data.OfType(FcsRecordType.Building)
            .Where(b => BuildingBuildData.From(b).IsWallGate)
            .Select(b => b.StringId)
            .ToList();
        return DoorFootprints.RaiseTolerance(edits, gates, tolerance);
    }
}
