using Meitou.Modding;

namespace MeitouBetterBuilding.Ui;

/// <summary>
/// Keeps <see cref="BetterBuildingSettings.Profile"/> and the switches it governs in step, through the settings group so the Mods page always
/// shows the values in force and the game saves them: choosing a profile sets each governed switch to the preset's value; changing a governed
/// switch by hand turns the profile to <see cref="BuildProfile.Custom"/> once the switches match no preset. The limits (sink, lift, keep-out
/// distance) and the next-start settings are the player's in every profile. Runs on the interface's thread, as the group's <c>Changed</c> does.
/// </summary>
sealed class ProfileSync(ModSettingsGroup group, BetterBuildingSettings settings)
{
    /// <summary>
    /// Each governed switch and its value in Strict, Balanced and Freebuild.
    /// </summary>
    static readonly (string Key, bool Strict, bool Balanced, bool Freebuild)[] Presets =
    [
        (nameof(BetterBuildingSettings.Slopeless), false, true, true),
        (nameof(BetterBuildingSettings.LimitGroundReach), true, true, false),
        (nameof(BetterBuildingSettings.BuildingSystem), false, true, true),
        (nameof(BetterBuildingSettings.FurnitureOverlap), false, true, true),
        (nameof(BetterBuildingSettings.OutdoorFurnitureOverlap), false, true, true),
        (nameof(BetterBuildingSettings.DoorwayOverlap), false, false, true),
        (nameof(BetterBuildingSettings.KeepDoorwaysClear), true, true, false),
        (nameof(BetterBuildingSettings.FurnitureAnySlope), false, true, true),
        (nameof(BetterBuildingSettings.FreeWalls), false, true, true),
        (nameof(BetterBuildingSettings.AnyBuildingOverlap), false, false, true),
        (nameof(BetterBuildingSettings.CharactersBlock), true, true, false),
        (nameof(BetterBuildingSettings.DefencesFree), false, true, true),
        (nameof(BetterBuildingSettings.PowerFarmingRules), false, true, false),
        (nameof(BetterBuildingSettings.StorageLikeFurniture), false, true, true),
    ];

    /// <summary>
    /// The order the cycle key steps through; Custom steps to Balanced.
    /// </summary>
    static readonly BuildProfile[] Cycle = [BuildProfile.Strict, BuildProfile.Balanced, BuildProfile.Freebuild];

    /// <summary>
    /// Set while this class changes settings itself, so their <c>Changed</c> is not taken for the player's.
    /// </summary>
    bool _applying;

    /// <summary>
    /// Whether the value of switch <paramref name="key"/> in <paramref name="profile"/> is on.
    /// </summary>
    public static bool PresetValue(string key, BuildProfile profile)
    {
        var row = Presets.First(p => p.Key == key);
        return profile switch
        {
            BuildProfile.Strict => row.Strict,
            BuildProfile.Freebuild => row.Freebuild,
            _ => row.Balanced,
        };
    }

    /// <summary>
    /// Makes the profile Custom when the saved switches no longer match it (a value saved before profiles existed, or the file edited).
    /// </summary>
    public void Reconcile()
    {
        if (settings.Profile != BuildProfile.Custom && !Matches(settings.Profile)) SetQuietly(nameof(BetterBuildingSettings.Profile), BuildProfile.Custom);
    }

    /// <summary>
    /// Steps to the next profile, as choosing it on the page does (its <c>Changed</c> applies it).
    /// </summary>
    public void Next()
    {
        int at = Array.IndexOf(Cycle, settings.Profile);
        var next = at < 0 ? BuildProfile.Balanced : Cycle[(at + 1) % Cycle.Length];
        Setting(nameof(BetterBuildingSettings.Profile)).Set(next);
    }

    /// <summary>
    /// Follows one changed setting; returns the notice to show, or null.
    /// </summary>
    public string? Changed(ModSetting setting)
    {
        if (_applying) return null;
        if (setting.Key == nameof(BetterBuildingSettings.Profile)) return Apply(settings.Profile);
        if (!Presets.Any(p => p.Key == setting.Key) || settings.Profile == BuildProfile.Custom || Matches(settings.Profile)) return null;

        SetQuietly(nameof(BetterBuildingSettings.Profile), BuildProfile.Custom);
        return "Build profile: Custom";
    }

    /// <summary>
    /// Sets every governed switch to <paramref name="profile"/>'s value; returns the notice, which says when the startup footprints change too.
    /// </summary>
    string Apply(BuildProfile profile)
    {
        if (profile == BuildProfile.Custom) return "Build profile: Custom";

        bool slopelessBefore = settings.Slopeless;
        foreach (var (key, _, _, _) in Presets) SetQuietly(key, PresetValue(key, profile));

        string notice = "Build profile: " + profile;
        return settings.Slopeless == slopelessBefore ? notice : notice + " (sunken footprints change after a restart)";
    }

    /// <summary>
    /// Whether every governed switch has <paramref name="profile"/>'s value.
    /// </summary>
    bool Matches(BuildProfile profile) => Presets.All(p => Setting(p.Key).Get() is bool on && on == PresetValue(p.Key, profile));

    /// <summary>
    /// Sets a setting without taking its <c>Changed</c> for the player's.
    /// </summary>
    void SetQuietly(string key, object value)
    {
        _applying = true;
        try
        {
            Setting(key).Set(value);
        }
        finally
        {
            _applying = false;
        }
    }

    /// <summary>
    /// The group's setting of property <paramref name="key"/>.
    /// </summary>
    ModSetting Setting(string key) => group.Settings.First(s => s.Key == key);
}
