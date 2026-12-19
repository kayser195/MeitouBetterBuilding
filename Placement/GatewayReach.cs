using System.Numerics;

namespace MeitouBetterBuilding.Placement;

/// <summary>
/// A gate's door as the gate's own parts lay it out: the box its door leaf meshes fill, in the gate's local space (y up from the gate's origin).
/// The leaf fills the opening, so its top is the gateway's lintel, its long horizontal side runs across the opening and its short one is the way
/// through.
/// </summary>
readonly record struct DoorSpan(Vector3 Min, Vector3 Max)
{
    /// <summary>
    /// Whether the way through runs along local x (the leaf is thinner in x than in z), else along z.
    /// </summary>
    public bool ThroughX => Max.X - Min.X <= Max.Z - Min.Z;
}

/// <summary>
/// "Keep gateways walkable": the ground in a gate's doorway must stay at least the headroom below the top of its door, so characters (19 tall; the
/// navigation mesh needs 18, MeitouClient NavBuildSettings.AgentHeight) can still walk through. The ground is read at nine points under the
/// lintel: across the opening at its two edges (inset a little) and its middle, each at the middle of the way through and at both faces of the
/// gate (the gate's footprint hull along the way through, at most <see cref="MaxThrough"/> from the door; <see cref="NoHullThrough"/> without a
/// hull).
/// </summary>
static class GatewayReach
{
    /// <summary>
    /// The farthest the way through is sampled from the door's middle (world units).
    /// </summary>
    public const float MaxThrough = 30;

    /// <summary>
    /// How far the way through is sampled from the door's middle when the hull is not known.
    /// </summary>
    public const float NoHullThrough = 10;

    /// <summary>
    /// The least clear height under the door's top over the sample points, for a gate at <paramref name="position"/> turned by
    /// <paramref name="rotation"/>, with footprint <paramref name="hull"/> (world x and z) and the ground from <paramref name="heightAt"/>.
    /// </summary>
    public static float Headroom(Func<float, float, float> heightAt, Vector3 position, Quaternion rotation, IReadOnlyList<Vector2>? hull, DoorSpan door)
    {
        float least = float.PositiveInfinity;
        foreach (var local in SamplePoints(position, rotation, hull, door))
        {
            var lintel = position + Vector3.Transform(local, rotation);
            least = MathF.Min(least, lintel.Y - heightAt(lintel.X, lintel.Z));
        }
        return least;
    }

    /// <summary>
    /// Null when the gateway keeps <paramref name="headroom"/>; else why not, for the placement notice.
    /// </summary>
    public static string? Problem(Func<float, float, float> heightAt, Vector3 position, Quaternion rotation, IReadOnlyList<Vector2>? hull,
        DoorSpan door, float headroom)
    {
        float clear = Headroom(heightAt, position, rotation, hull, door);
        return clear >= headroom ? null
            : "the gateway would be too low to walk through (" + GroundReach.Metres(MathF.Max(clear, 0)) + " under the door, needs "
              + GroundReach.Metres(headroom) + ")";
    }

    /// <summary>
    /// The nine points under the lintel, in the gate's local space at the door's top.
    /// </summary>
    static IEnumerable<Vector3> SamplePoints(Vector3 position, Quaternion rotation, IReadOnlyList<Vector2>? hull, DoorSpan door)
    {
        float top = door.Max.Y;
        float acrossMin = door.ThroughX ? door.Min.Z : door.Min.X, acrossMax = door.ThroughX ? door.Max.Z : door.Max.X;
        float throughMid = door.ThroughX ? (door.Min.X + door.Max.X) / 2 : (door.Min.Z + door.Max.Z) / 2;
        float inset = MathF.Min(5, (acrossMax - acrossMin) / 4);
        var (back, front) = Through(position, rotation, hull, door.ThroughX, throughMid);

        foreach (float across in new[] { acrossMin + inset, (acrossMin + acrossMax) / 2, acrossMax - inset })
            foreach (float through in new[] { back, throughMid, front })
                yield return door.ThroughX ? new Vector3(through, top, across) : new Vector3(across, top, through);
    }

    /// <summary>
    /// The two faces of the gate along the way through: the hull's extent in the gate's local space, within <see cref="MaxThrough"/> of the
    /// door's middle.
    /// </summary>
    static (float Back, float Front) Through(Vector3 position, Quaternion rotation, IReadOnlyList<Vector2>? hull, bool throughX, float mid)
    {
        if (hull is not { Count: >= 3 }) return (mid - NoHullThrough, mid + NoHullThrough);

        var back = Quaternion.Inverse(rotation);
        float min = float.MaxValue, max = float.MinValue;
        foreach (var corner in hull)
        {
            var local = Vector3.Transform(new Vector3(corner.X - position.X, 0, corner.Y - position.Z), back);
            float along = throughX ? local.X : local.Z;
            min = MathF.Min(min, along);
            max = MathF.Max(max, along);
        }
        return (Math.Clamp(min, mid - MaxThrough, mid), Math.Clamp(max, mid, mid + MaxThrough));
    }
}
