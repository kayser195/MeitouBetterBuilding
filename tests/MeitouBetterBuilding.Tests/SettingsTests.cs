using System.Reflection;
using Meitou.Modding;
using MeitouBetterBuilding.Ui;

namespace MeitouBetterBuilding.Tests;

/// <summary>
/// Settings: every 1.0.0 key still loads (in the data pass's reader and in the game's own settings group), and 1.0 files are brought up to 1.1.0.
/// </summary>
static class SettingsTests
{
    const string ModId = "MeitouBetterBuilding";

    /// <summary>Every 1.0.0 setting key with a value other than its default, as the game saves them.</summary>
    static readonly Dictionary<string, string> Every100 = new()
    {
        ["Profile"] = "Custom", ["ExplainPlacement"] = "true", ["Slopeless"] = "false", ["LimitGroundReach"] = "false", ["MaxSink"] = "200",
        ["MaxLift"] = "40", ["SinkIntoTerrain"] = "false", ["VerticalTolerance"] = "80", ["LevelFarms"] = "false", ["BuildingSystem"] = "false",
        ["FurnitureOverlap"] = "false", ["OutdoorFurnitureOverlap"] = "false", ["DoorwayOverlap"] = "true", ["KeepDoorwaysClear"] = "false",
        ["DoorwayRadius"] = "20", ["FurnitureAnySlope"] = "false", ["FreeWalls"] = "false", ["AnyBuildingOverlap"] = "true",
        ["CharactersBlock"] = "false", ["DefencesFree"] = "false", ["PowerFarmingRules"] = "false", ["StorageLikeFurniture"] = "false",
    };

    /// <summary>The 1.0.0 profiles as the game saved them (a default is not kept; LevelFarms was on in every profile).</summary>
    static readonly Dictionary<string, string> Strict100 = new()
    {
        ["Profile"] = "Strict", ["Slopeless"] = "false", ["BuildingSystem"] = "false", ["FurnitureOverlap"] = "false",
        ["OutdoorFurnitureOverlap"] = "false", ["FurnitureAnySlope"] = "false", ["FreeWalls"] = "false", ["DefencesFree"] = "false",
        ["PowerFarmingRules"] = "false", ["StorageLikeFurniture"] = "false",
    };

    static readonly Dictionary<string, string> Freebuild100 = new()
    {
        ["Profile"] = "Freebuild", ["LimitGroundReach"] = "false", ["DoorwayOverlap"] = "true", ["KeepDoorwaysClear"] = "false",
        ["AnyBuildingOverlap"] = "true", ["CharactersBlock"] = "false", ["PowerFarmingRules"] = "false",
    };

    static string Json(Dictionary<string, string> saved) =>
        System.Text.Json.JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["frameLimit"] = 150, ["modSettings"] = new Dictionary<string, object> { [ModId] = saved, ["OtherMod"] = new { MaxSink = "9" } },
        });

    /// <summary>A settings group as the game makes one (internal constructor), with <paramref name="saved"/> loaded as the game loads them.</summary>
    static (ModSettingsGroup Group, BetterBuildingSettings Settings, List<string> Refused) Game(Dictionary<string, string> saved)
    {
        var settings = new BetterBuildingSettings();
        var group = (ModSettingsGroup)typeof(ModSettingsGroup)
            .GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, [typeof(string), typeof(string), typeof(object)])!
            .Invoke([ModId, ModId, settings]);
        var refused = (List<string>)typeof(ModSettingsGroup).GetMethod("Load", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(group, [saved])!;
        return (group, settings, refused);
    }

    /// <summary>The data pass's reader over a file holding <paramref name="saved"/>, read from a temporary working folder.</summary>
    static BetterBuildingSettings Read(Dictionary<string, string> saved)
    {
        string folder = Path.Combine(Path.GetTempPath(), "meitoubetterbuilding-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string before = Directory.GetCurrentDirectory();
        try
        {
            File.WriteAllText(Path.Combine(folder, "meitou.user.json"), Json(saved));
            Directory.SetCurrentDirectory(folder);
            return SavedSettings.Read(ModId, _ => { });
        }
        finally
        {
            Directory.SetCurrentDirectory(before);
            Directory.Delete(folder, recursive: true);
        }
    }

    static object? Value(BetterBuildingSettings s, string key) => typeof(BetterBuildingSettings).GetProperty(key)!.GetValue(s);

    static string Text(object? v) => v switch
    {
        bool b => b ? "true" : "false",
        float f => f.ToString(System.Globalization.CultureInfo.InvariantCulture),
        _ => v?.ToString() ?? "",
    };

    public static readonly (string Name, Action<Checks> Run)[] All =
    [
        ("every 1.0.0 key is still a setting of the same name and type", c =>
        {
            foreach (string key in Every100.Keys)
            {
                var p = typeof(BetterBuildingSettings).GetProperty(key);
                c.That(p?.GetCustomAttribute<SettingAttribute>() is not null, key + " is a setting");
            }
        }),
        ("the data pass's reader loads every 1.0.0 key", c =>
        {
            var s = Read(Every100);
            foreach (var (key, text) in Every100)
                c.That(Text(Value(s, key)) == text, key + " = " + text, Text(Value(s, key)));
        }),
        ("the game's settings group loads every 1.0.0 key, refusing none", c =>
        {
            var (_, s, refused) = Game(Every100);
            c.That(refused.Count == 0, "nothing refused", string.Join(",", refused));
            foreach (var (key, text) in Every100)
                c.That(Text(Value(s, key)) == text, key + " = " + text, Text(Value(s, key)));
        }),
        ("a 1.0 Strict file: Strict kept, the new switches off, farm levelling turned off", c =>
        {
            var (group, s, _) = Game(Strict100);
            string? note = new ProfileSync(group, s).Reconcile();
            c.That(s.Profile == BuildProfile.Strict, "still Strict", s.Profile.ToString());
            c.That(!s.LevelFarms && !s.GatewaysWalkable && !s.InsideOnlyOutdoors && !s.OutsideOnlyIndoors, "1.1 switches as Strict has them");
            c.That(note?.Contains("farm levelling is now off") == true, "the log says farm levelling changed", note);
            c.That(!ProfileSync.LevelsFarms(Read(Strict100)), "the data pass reading the same 1.0 file levels no farms");
        }),
        ("a 1.0 Freebuild file: Freebuild kept, the new switches as Freebuild has them", c =>
        {
            var (group, s, _) = Game(Freebuild100);
            new ProfileSync(group, s).Reconcile();
            c.That(s.Profile == BuildProfile.Freebuild, "still Freebuild", s.Profile.ToString());
            c.That(s.LevelFarms && !s.GatewaysWalkable && s.InsideOnlyOutdoors && s.OutsideOnlyIndoors, "1.1 switches as Freebuild has them");
        }),
        ("a 1.0 default file: Balanced, nothing changed", c =>
        {
            var (group, s, _) = Game([]);
            c.That(new ProfileSync(group, s).Reconcile() is null, "no note");
            c.That(s.Profile == BuildProfile.Balanced && s.LevelFarms && s.GatewaysWalkable && !s.InsideOnlyOutdoors, "Balanced as before, gateways on");
        }),
        ("a 1.0 Balanced player with farm levelling off keeps it off, as Custom", c =>
        {
            var (group, s, _) = Game(new() { ["LevelFarms"] = "false" });
            new ProfileSync(group, s).Reconcile();
            c.That(s.Profile == BuildProfile.Custom && !s.LevelFarms, "Custom, farms off", s.Profile + "/" + s.LevelFarms);
        }),
        ("choosing a profile sets the new switches; changing one by hand makes it Custom; restart notes", c =>
        {
            var (group, s, _) = Game([]);
            var sync = new ProfileSync(group, s);
            group.Settings.First(x => x.Key == "Profile").Set(BuildProfile.Freebuild);
            string? notice = sync.Changed(group.Settings.First(x => x.Key == "Profile"));
            c.That(s.InsideOnlyOutdoors && s.OutsideOnlyIndoors && !s.GatewaysWalkable, "Freebuild's switches set");
            c.That(notice == "Build profile: Freebuild", "no restart note (Slopeless and farms unchanged)", notice);
            group.Settings.First(x => x.Key == "Profile").Set(BuildProfile.Strict);
            notice = sync.Changed(group.Settings.First(x => x.Key == "Profile"));
            c.That(notice == "Build profile: Strict (sunken footprints and farm levelling change after a restart)", "Strict's restart note", notice);
            group.Settings.First(x => x.Key == "OutsideOnlyIndoors").Set(true);
            notice = sync.Changed(group.Settings.First(x => x.Key == "OutsideOnlyIndoors"));
            c.That(s.Profile == BuildProfile.Custom && notice == "Build profile: Custom", "a new switch by hand: Custom", s.Profile.ToString());
        }),
        ("the reader also finds the file in MeitouClient's data folder", c =>
        {
            string data = Meitou.Content.DataFolder.Root;
            string folder = Path.Combine(Path.GetTempPath(), "meitoubetterbuilding-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string before = Directory.GetCurrentDirectory();
            try
            {
                File.WriteAllText(Path.Combine(data, "meitou.user.json"), Json(Strict100));
                Directory.SetCurrentDirectory(folder);
                c.That(SavedSettings.Read(ModId, _ => { }).Profile == BuildProfile.Strict, "read from the data folder");
            }
            finally
            {
                Directory.SetCurrentDirectory(before);
                File.Delete(Path.Combine(data, "meitou.user.json"));
                Directory.Delete(folder, recursive: true);
            }
        }),
    ];
}
