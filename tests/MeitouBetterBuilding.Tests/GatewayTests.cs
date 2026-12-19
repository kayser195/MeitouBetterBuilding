using System.Numerics;
using Meitou.Data.Gameplay.Construction;
using MeitouBetterBuilding.Placement;
using static MeitouBetterBuilding.Tests.TestData;

namespace MeitouBetterBuilding.Tests;

/// <summary>
/// "Keep gateways walkable": the headroom under a gate's door, the door found from the gate's own door meshes, and the rule refusing a gate sunk
/// too far in Balanced only.
/// </summary>
static class GatewayTests
{
    /// <summary>A door like Defensive Gate III's: the leaf thin in x (the way through), 54 wide in z, 0 to 84 high.</summary>
    static readonly DoorSpan Door = new(new Vector3(0, 0, 80), new Vector3(4, 84, 134));

    /// <summary>Bounds for the made-up gate's leaf mesh: Defensive Gate III's door.</summary>
    static (Vector3, Vector3)? Bounds(string mesh) => mesh.EndsWith("gateleaf.mesh") ? (Door.Min, Door.Max) : null;

    public static readonly (string Name, Action<Checks> Run)[] All =
    [
        ("headroom on flat ground: the door's top minus the sink", c =>
        {
            c.Equal(84, GatewayReach.Headroom((_, _) => 0, Vector3.Zero, Quaternion.Identity, null, Door), "on the ground");
            c.Equal(34, GatewayReach.Headroom((_, _) => 50, Vector3.Zero, Quaternion.Identity, null, Door), "sunk 50");
            c.That(GatewayReach.Problem((_, _) => 64, Vector3.Zero, Quaternion.Identity, null, Door, 20) is null, "sunk 64: 20 left, allowed");
            c.That(GatewayReach.Problem((_, _) => 65, Vector3.Zero, Quaternion.Identity, null, Door, 20) is { } p && p.Contains("1.9 m"),
                "sunk 65: 19 left, refused, says how much");
        }),
        ("the ground is read under the door only: a hill beside the opening does not count, one in it does", c =>
        {
            // Ground rising to 200 past z 140 (beyond the door, which spans z 80..134): the gate's end post is buried, the opening is not.
            c.Equal(84, GatewayReach.Headroom((_, z) => z > 140 ? 200 : 0, Vector3.Zero, Quaternion.Identity, null, Door), "hill beside");
            // A hump at the door's middle.
            c.Equal(14, GatewayReach.Headroom((x, z) => MathF.Abs(z - 107) < 3 && MathF.Abs(x - 2) < 3 ? 70 : 0, Vector3.Zero, Quaternion.Identity,
                null, Door), "hump in the opening");
            // Ground rising across the way through: read at the gate's faces (the hull, here x -10..14) as well.
            var hull = new List<Vector2> { new(-10, 0), new(14, 0), new(14, 200), new(-10, 200) };
            c.Equal(84 - 60, GatewayReach.Headroom((x, _) => x > 13 ? 60 : 0, Vector3.Zero, Quaternion.Identity, hull, Door), "rise at the front face");
        }),
        ("a turned gate is measured in its own frame", c =>
        {
            var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2);
            // Turned 90 degrees about y: local z (across the door) runs along world +x; the door spans world x 80..134.
            c.Equal(84, GatewayReach.Headroom((x, _) => x < 0 ? 200 : 0, Vector3.Zero, turn, null, Door), "a hill on the other side");
            c.Equal(34, GatewayReach.Headroom((x, _) => x > 70 && x < 140 ? 50 : 0, Vector3.Zero, turn, null, Door), "ground under the door");
            c.That(GatewayReach.Headroom((_, z) => z > 70 ? 50 : 0, Vector3.Zero, turn, null, Door) > 80, "turned, ground at world z 70+: not under it");
        }),
        ("the gate's door comes from its door meshes", c => Run(c, (c, db) =>
        {
            var doors = new GateDoors(db, Bounds);
            var span = doors.Of(BuildingBuildData.From(db.Find(Gate)!));
            c.That(span is { } s && s.Min == Door.Min && s.Max == Door.Max, "the gate's door span", span?.ToString());
            c.That(doors.Of(BuildingBuildData.From(db.Find(House)!)) is null, "a house (no linking, no wall gate) is no gate");
            c.That(new GateDoors(db, _ => null).Of(BuildingBuildData.From(db.Find(Gate)!)) is null, "unreadable meshes: no span");
        })),
        ("the rule refuses a gate sunk too far, in Balanced only, also on flat ground", c => Run(c, (c, db) =>
        {
            var doors = new GateDoors(db, Bounds);
            string? Refusal(BetterBuildingSettings s, float ground, string? parent = null)
            {
                var rule = new RelaxedPlacement(s, (_, _) => ground, new BuildingKinds(db), doors) { InteriorLookup = _ => null }.Rule;
                return rule.Refuse!(Ask(db, Gate, Vector3.Zero, parent));
            }
            var balanced = Profile(BuildProfile.Balanced);
            c.That(Refusal(balanced, 0) is null, "Balanced, on the ground: allowed");
            c.That(Refusal(balanced, 64) is null, "Balanced, sunk 64 (20 left): allowed");
            c.That(Refusal(balanced, 70) == "Gateway too low to walk through.", "Balanced, sunk 70: refused");
            c.That(Refusal(Profile(BuildProfile.Freebuild), 70) is null, "Freebuild, sunk 70: allowed");
            c.That(Refusal(Profile(BuildProfile.Strict), 70) is null, "Strict, sunk 70: allowed (base game)");
            balanced.GatewayHeadroom = 40;
            c.That(Refusal(balanced, 50) is not null, "headroom 40, sunk 50: refused");
            c.That(Refusal(balanced, 70, parent: "a building") is null, "inside a building: not a gateway check");
        })),
    ];
}
