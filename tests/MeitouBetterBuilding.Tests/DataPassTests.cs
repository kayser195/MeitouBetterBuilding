using Meitou.Data.Fcs;
using static MeitouBetterBuilding.Tests.TestData;

namespace MeitouBetterBuilding.Tests;

/// <summary>
/// The data pass: only values that change are written, the height range goes to the qualifying buildings only (not their doors, not gates), and
/// farm levelling follows the profile.
/// </summary>
static class DataPassTests
{
    /// <summary>Every bool and float the queued changes write to <paramref name="id"/>, by field.</summary>
    static Dictionary<string, object> Written(IReadOnlyList<FcsRecord> changes, string id)
    {
        var values = new Dictionary<string, object>();
        foreach (var r in changes.Where(r => r.StringId == id))
        {
            foreach (var (k, v) in r.Bools) values[k] = v;
            foreach (var (k, v) in r.Floats) values[k] = v;
        }
        return values;
    }

    public static readonly (string Name, Action<Checks> Run)[] All =
    [
        ("Balanced: footprints, farms and the houses' height range; no write where the value is already there", c => Run(c, (c, db) =>
        {
            var (changes, log) = Pass(db, Profile(BuildProfile.Balanced));
            c.That(!changes.Any(r => r.StringId == HouseLeaf), "the door part that already has every value is not touched");
            var leaf2 = Written(changes, House2Leaf);
            c.That(leaf2.Count == 3 && Equals(leaf2["affects footprint"], true) && Equals(leaf2["above ground"], true)
                && Equals(leaf2["footprint vertical"], 3f), "the other door part gets footprint, above ground and height 3",
                string.Join(",", leaf2.Select(kv => kv.Key + "=" + kv.Value)));
            c.That(Equals(Written(changes, HouseWall).GetValueOrDefault("affects footprint"), false), "the house's own part is turned off");
            c.That(!changes.Any(r => r.StringId == HouseFloor), "a part without the footprint flag is not touched");
            c.That(changes.Any(r => r.StringId == SharedWall + "@" + House2), "the shared part is cloned for the house (id <part>@<building>)");
            c.That(!changes.Any(r => r.StringId == SharedWall), "the shared part itself is left for the shed");
            c.That(Equals(Written(changes, House).GetValueOrDefault("vertical position tolerance"), 60f), "the house's height range 31 -> 60");
            c.That(!Written(changes, House2).ContainsKey("vertical position tolerance"), "a house already at 70 is not touched");
            c.That(!Written(changes, HouseDoor).ContainsKey("vertical position tolerance"), "the door record's height range is not touched");
            c.That(!changes.Any(r => r.StringId == Gate), "the gate is not touched (1.0 raised its height range)");
            c.That(Equals(Written(changes, Farm).GetValueOrDefault("match slope"), false), "the farm no longer matches the slope");
            c.That(log.Any(l => l.Contains("1 door parts on, 1 already were") && l.Contains("1 buildings get the height range 60")), "log counts",
                string.Join(" | ", log));
        })),
        ("a second pass over data already changed writes nothing but the clone and its list", c => Run(c, (c, db) =>
        {
            var applied = new FcsFile { FileType = FcsFileType.V17 };
            applied.Records.AddRange(Pass(db, Profile(BuildProfile.Balanced)).Changes);
            db.Apply(applied, "MeitouBetterBuilding.mod");
            var (again, _) = Pass(db, Profile(BuildProfile.Balanced));
            var ids = again.Select(r => r.StringId).Distinct().ToList();
            c.That(!ids.Contains(House) && !ids.Contains(Farm) && !ids.Contains(House2Leaf) && !ids.Contains(HouseWall),
                "nothing already right is written again", string.Join(",", ids));
        })),
        ("height range setting: the qualifying buildings get the slider's value, nothing else", c => Run(c, (c, db) =>
        {
            var s = Profile(BuildProfile.Balanced);
            s.VerticalTolerance = 80;
            var (changes, _) = Pass(db, s);
            c.That(Equals(Written(changes, House).GetValueOrDefault("vertical position tolerance"), 80f), "house 31 -> 80");
            c.That(Equals(Written(changes, House2).GetValueOrDefault("vertical position tolerance"), 80f), "house 2 70 -> 80");
            c.That(!changes.Any(r => r.Floats.ContainsKey("vertical position tolerance") && r.StringId is HouseDoor or House2Door or Gate),
                "doors and the gate keep theirs");
        })),
        ("farm levelling per profile", c => Run(c, (c, db) =>
        {
            bool Levels(BetterBuildingSettings s) => Pass(db, s).Changes.Any(r => r.StringId == Farm);
            c.That(!Levels(Profile(BuildProfile.Strict)), "Strict: farms left alone");
            c.That(Levels(Profile(BuildProfile.Balanced)), "Balanced: farms levelled");
            c.That(Levels(Profile(BuildProfile.Freebuild)), "Freebuild: farms levelled");
            c.That(!Levels(new BetterBuildingSettings { Profile = BuildProfile.Strict, LevelFarms = true, Slopeless = false }),
                "a 1.0 Strict file (farm levelling on, as 1.0 kept it) levels no farms");
            c.That(!Levels(new BetterBuildingSettings { Profile = BuildProfile.Custom, LevelFarms = false }), "Custom with the switch off: none");
            c.That(Levels(new BetterBuildingSettings { Profile = BuildProfile.Custom, LevelFarms = true, Slopeless = false }),
                "Custom with the switch on and Slopeless off: farms levelled");
        })),
        ("Strict leaves every record alone", c => Run(c, (c, db) =>
        {
            var (changes, log) = Pass(db, Profile(BuildProfile.Strict));
            c.That(changes.Count == 0, "no change queued", changes.Count.ToString());
            c.That(log.Any(l => l.Contains("Strict profile")), "the log says why farms are left");
        })),
    ];
}
