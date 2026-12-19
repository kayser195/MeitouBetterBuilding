using System.Numerics;
using Meitou.Content;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Construction;
using Meitou.Data.World;

namespace MeitouBetterBuilding.Placement;

/// <summary>
/// The door of each gate, worked out once per building record on first ask: a gate is a BUILDING that links to walls or is a wall gate and lists
/// doors. Its parts are laid out as the game lays out a placed building (<c>WorldObjectLayout.Building</c>, the doors at the gate's origin) and the
/// door leaf meshes' bounds give the <see cref="DoorSpan"/>. The bounds come from <paramref name="bounds"/> (mesh path to its box, null when it
/// cannot be read); a gate whose door bounds are unknown has no span, and the gateway check passes it by.
/// </summary>
sealed class GateDoors(GameDatabase db, Func<string, (Vector3 Min, Vector3 Max)?> bounds)
{
    /// <summary>
    /// The span found for each gate record, null for a building that is no gate or whose door is unknown.
    /// </summary>
    readonly Dictionary<string, DoorSpan?> _spans = new(StringComparer.Ordinal);

    /// <summary>
    /// The door span of building <paramref name="b"/>, or null when it is no gate or its door is unknown.
    /// </summary>
    public DoorSpan? Of(BuildingBuildData b)
    {
        if (!b.LinksTogether && !b.IsWallGate) return null;
        if (_spans.TryGetValue(b.Id, out var known)) return known;

        DoorSpan? span = null;
        try
        {
            span = db.Find(b.Id) is { } record && record.GetReferences("doors").Count > 0 ? Measure(record) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or InvalidDataException)
        {
        }
        return _spans[b.Id] = span;
    }

    /// <summary>
    /// The box the door leaf meshes of <paramref name="gate"/> fill in its local space, or null when none has known bounds.
    /// </summary>
    DoorSpan? Measure(GameRecord gate)
    {
        var parts = WorldObjectLayout.Building(db, gate, "mbb-gateway:" + gate.StringId, Vector3.Zero, Quaternion.Identity, new BuildingState());
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        foreach (var part in parts)
        {
            if (part.DoorIndex < 0 || bounds(part.MeshPath) is not { } box) continue;

            foreach (var corner in Corners(box.Min, box.Max))
            {
                var p = Vector3.Transform(corner, part.Transform);
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }
        }
        return max.X >= min.X ? new DoorSpan(min, max) : null;
    }

    /// <summary>
    /// The eight corners of a box.
    /// </summary>
    static IEnumerable<Vector3> Corners(Vector3 a, Vector3 b)
    {
        foreach (float x in new[] { a.X, b.X })
            foreach (float y in new[] { a.Y, b.Y })
                foreach (float z in new[] { a.Z, b.Z })
                    yield return new Vector3(x, y, z);
    }

    /// <summary>
    /// A bounds reader over the game's own mesh lookup (<c>BuildingFootprints.PartBounds</c>) for the install the game runs from: the one
    /// MeitouClient finds (<c>GameInstall.Locate</c>), else the one above the mod's folder (<c>mods/&lt;mod&gt;</c>, or a Workshop item's
    /// <c>steamapps/workshop/content/233860/&lt;id&gt;</c> beside <c>steamapps/common/Kenshi</c>). Null when no install is found.
    /// </summary>
    public static Func<string, (Vector3 Min, Vector3 Max)?>? GameBounds(GameDatabase db, string modFolder)
    {
        if (FindInstall(modFolder) is not { } install) return null;

        var footprints = new Meitou.Simulation.Navigation.BuildingFootprints(install, db, null);
        return footprints.PartBounds;
    }

    /// <summary>
    /// The install the game runs from, or null.
    /// </summary>
    static GameInstall? FindInstall(string modFolder)
    {
        try
        {
            if (GameInstall.Locate() is { } found) return found;

            var folder = new DirectoryInfo(modFolder);
            foreach (string candidate in new[]
                     {
                         folder.Parent?.Parent?.FullName ?? "",
                         Path.Combine(folder.Parent?.Parent?.Parent?.Parent?.FullName ?? "", "common", "Kenshi"),
                     })
                if (candidate.Length > 0 && GameInstall.IsValid(candidate)) return GameInstall.Open(candidate);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
        }
        return null;
    }
}
