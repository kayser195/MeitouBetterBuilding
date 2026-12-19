using System.Numerics;
using Meitou.Data;
using Meitou.Data.Gameplay.Construction;
using MeitouBetterBuilding.Placement;
using MeitouBetterBuilding.Ui;
using static MeitouBetterBuilding.Tests.TestData;

namespace MeitouBetterBuilding.Tests;

/// <summary>
/// The placement rule's Freebuild inside/outside options, and the profiles: the new switches on in Freebuild only, every 1.0 switch as 1.0 had it.
/// </summary>
static class PlacementTests
{
    /// <summary>The 1.0.0 preset table (Strict, Balanced, Freebuild), as shipped.</summary>
    static readonly (string Key, bool Strict, bool Balanced, bool Freebuild)[] Presets100 =
    [
        ("Slopeless", false, true, true), ("LimitGroundReach", true, true, false), ("BuildingSystem", false, true, true),
        ("FurnitureOverlap", false, true, true), ("OutdoorFurnitureOverlap", false, true, true), ("DoorwayOverlap", false, false, true),
        ("KeepDoorwaysClear", true, true, false), ("FurnitureAnySlope", false, true, true), ("FreeWalls", false, true, true),
        ("AnyBuildingOverlap", false, false, true), ("CharactersBlock", true, true, false), ("DefencesFree", false, true, true),
        ("PowerFarmingRules", false, true, false), ("StorageLikeFurniture", false, true, true),
    ];

    /// <summary>The rule over <paramref name="settings"/> on flat ground at 0, with every point outside any building unless
    /// <paramref name="interior"/> says otherwise.</summary>
    static PlacementRuleView Rule(GameDatabase db, BetterBuildingSettings settings, Func<Vector3, string?>? interior = null)
    {
        var placement = new RelaxedPlacement(settings, (_, _) => 0f, new BuildingKinds(db), null) { InteriorLookup = interior ?? (_ => null) };
        var rule = placement.Rule;
        return new PlacementRuleView(rule.Waive!, rule.Refuse!);
    }

    sealed record PlacementRuleView(Func<Meitou.Modding.PlacementAsk, PlacementFailure, bool> Waive, Func<Meitou.Modding.PlacementAsk, string?> Refuse);

    public static readonly (string Name, Action<Checks> Run)[] All =
    [
        ("the new switches are on in Freebuild only; every 1.0 switch keeps its 1.0 preset", c =>
        {
            foreach (var (key, strict, balanced, freebuild) in Presets100)
            {
                c.That(ProfileSync.PresetValue(key, BuildProfile.Strict) == strict, key + " in Strict as in 1.0");
                c.That(ProfileSync.PresetValue(key, BuildProfile.Balanced) == balanced, key + " in Balanced as in 1.0");
                c.That(ProfileSync.PresetValue(key, BuildProfile.Freebuild) == freebuild, key + " in Freebuild as in 1.0");
            }
            foreach (string key in new[] { "InsideOnlyOutdoors", "OutsideOnlyIndoors" })
            {
                c.That(!ProfileSync.PresetValue(key, BuildProfile.Strict) && !ProfileSync.PresetValue(key, BuildProfile.Balanced)
                    && ProfileSync.PresetValue(key, BuildProfile.Freebuild), key + ": off, off, on");
            }
            c.That(!ProfileSync.PresetValue("LevelFarms", BuildProfile.Strict) && ProfileSync.PresetValue("LevelFarms", BuildProfile.Balanced)
                && ProfileSync.PresetValue("LevelFarms", BuildProfile.Freebuild), "LevelFarms: off, on, on");
            c.That(!ProfileSync.PresetValue("GatewaysWalkable", BuildProfile.Strict) && ProfileSync.PresetValue("GatewaysWalkable", BuildProfile.Balanced)
                && !ProfileSync.PresetValue("GatewaysWalkable", BuildProfile.Freebuild), "GatewaysWalkable: off, on, off");
            var defaults = new BetterBuildingSettings();
            c.That(ProfileSync.Governed.All(k => Equals(typeof(BetterBuildingSettings).GetProperty(k)!.GetValue(defaults),
                ProfileSync.PresetValue(k, BuildProfile.Balanced))), "the defaults are the Balanced preset");
        }),
        ("indoor-only furniture outside: Freebuild only", c => Run(c, (c, db) =>
        {
            var ask = Ask(db, Bed, new Vector3(100, 0, 100));
            c.That(Rule(db, Profile(BuildProfile.Freebuild)).Waive(ask, PlacementFailure.MustBeInside), "Freebuild lifts it");
            c.That(!Rule(db, Profile(BuildProfile.Balanced)).Waive(ask, PlacementFailure.MustBeInside), "Balanced keeps it");
            c.That(!Rule(db, Profile(BuildProfile.Strict)).Waive(ask, PlacementFailure.MustBeInside), "Strict keeps it");
            var off = Profile(BuildProfile.Freebuild);
            off.BuildingSystem = false;
            c.That(!Rule(db, off).Waive(ask, PlacementFailure.MustBeInside), "Better Building System off (Ctrl+Shift+B) keeps it");
            var custom = Profile(BuildProfile.Balanced);
            custom.InsideOnlyOutdoors = true;
            c.That(Rule(db, custom).Waive(ask, PlacementFailure.MustBeInside), "the switch alone (Custom) lifts it");
        })),
        ("indoor-only furniture outside: never into a building, never power, farming or stairs", c => Run(c, (c, db) =>
        {
            var free = Profile(BuildProfile.Freebuild);
            free.DoorwayOverlap = false;
            var at = new Vector3(100, 0, 100);
            c.That(!Rule(db, free, p => p.X > 104 ? "some house" : null).Waive(Ask(db, Bed, at), PlacementFailure.MustBeInside),
                "a corner inside a building keeps it");
            c.That(!Rule(db, free, null).Waive(Ask(db, Hydro, at), PlacementFailure.MustBeInside), "hydroponics stay indoors");
            c.That(!Rule(db, free, null).Waive(Ask(db, Stairs, at), PlacementFailure.MustBeInside), "stairs stay indoors");
            c.That(!Rule(db, free, null).Waive(Ask(db, TownStairs, at), PlacementFailure.MustBeInside),
                "interior stairs filed under BUILDINGS (Forgotten Buildings') stay indoors");
            c.That(Rule(db, free, null).Waive(Ask(db, Bench, at), PlacementFailure.MustBeInside),
                "a research bench marked 'creates player town', like most player furniture, may go outside");
            var unknown = new RelaxedPlacement(free, (_, _) => 0f, new BuildingKinds(db), null).Rule;
            c.That(!unknown.Waive!(Ask(db, Bed, at), PlacementFailure.MustBeInside), "before the first frame (interiors unknown) it is kept");
        })),
        ("outdoor-only buildings inside: Freebuild only", c => Run(c, (c, db) =>
        {
            var ask = Ask(db, Rain, new Vector3(100, 0, 100), parent: "house site");
            c.That(Rule(db, Profile(BuildProfile.Freebuild)).Waive(ask, PlacementFailure.MustBeOutside), "Freebuild lifts it");
            c.That(!Rule(db, Profile(BuildProfile.Balanced)).Waive(ask, PlacementFailure.MustBeOutside), "Balanced keeps it");
            c.That(!Rule(db, Profile(BuildProfile.Strict)).Waive(ask, PlacementFailure.MustBeOutside), "Strict keeps it");
            c.That(new BuildingKinds(db).InsideOnly == 5 && new BuildingKinds(db).OutsideOnly == 1, "counted: 5 indoor-only (bed, hydroponics, "
                + "two stairs, bench; not the lamp, which may stand outside), 1 outdoor-only",
                new BuildingKinds(db).InsideOnly + "/" + new BuildingKinds(db).OutsideOnly);
        })),
        ("no profile lifts the town block or any other refusal", c => Run(c, (c, db) =>
        {
            var ask = Ask(db, Bed, new Vector3(100, 0, 100));
            foreach (var profile in new[] { BuildProfile.Strict, BuildProfile.Balanced, BuildProfile.Freebuild })
            {
                var rule = Rule(db, Profile(profile));
                foreach (var f in new[] { PlacementFailure.TooCloseToTown, PlacementFailure.NotOwnedBuilding, PlacementFailure.NoResources,
                             PlacementFailure.NeedsSnapNode, PlacementFailure.InvalidGround, PlacementFailure.InsideIncomplete })
                    c.That(!rule.Waive(ask, f), $"{profile} keeps {f}");
            }
        })),
    ];
}
