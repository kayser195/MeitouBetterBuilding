using Meitou.Modding;

namespace MeitouBetterBuilding.Ui;

/// <summary>
/// Keeps <see cref="BetterBuildingSettings.Profile"/> and the switches it governs in step, through the settings group so the Mods page always
/// shows the values in force and the game saves them: choosing a profile sets each governed switch to the preset's value; changing a governed
/// switch by hand turns the profile to <see cref="BuildProfile.Custom"/> once the switches match no preset. The limits (sink, lift, keep-out
/// distance, gateway headroom) and the next-start footprint settings are the player's in every profile; farm levelling follows the profile since
/// 1.1.0. Runs on the interface's thread, as the group's <c>Changed</c> does.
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
        // 1.1.0: farm levelling follows the profile; the gateway check; the Freebuild inside/outside options.
        (nameof(BetterBuildingSettings.LevelFarms), false, true, true),
        (nameof(BetterBuildingSettings.GatewaysWalkable), false, true, false),
        (nameof(BetterBuildingSettings.InsideOnlyOutdoors), false, false, true),
        (nameof(BetterBuildingSettings.OutsideOnlyIndoors), false, false, true),
    ];

    /// <summary>
    /// The governed switches new in 1.1.0: a file saved by 1.0 has none of them, so they take the saved profile's values (<see cref="Reconcile"/>).
    /// </summary>
    static readonly string[] NewIn110 =
    [
        nameof(BetterBuildingSettings.GatewaysWalkable),
        nameof(BetterBuildingSettings.InsideOnlyOutdoors),
        nameof(BetterBuildingSettings.OutsideOnlyIndoors),
    ];

    /// <summary>
    /// The governed switches, by property name.
    /// </summary>
    public static IEnumerable<string> Governed => Presets.Select(p => p.Key);

    /// <summary>
    /// Whether the data pass levels farms for <paramref name="saved"/> (read from the file before the page exists): never in Strict, which is the
    /// base game for farms since 1.1.0 (a 1.0 file with Strict kept farm levelling on, as 1.0 did in every profile); else the saved switch.
    /// </summary>
    public static bool LevelsFarms(BetterBuildingSettings saved) => saved.Profile != BuildProfile.Strict && saved.LevelFarms;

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
    /// Brings settings saved by 1.0 up to 1.1.0, then makes the profile Custom when the saved switches no longer match it (a value saved before
    /// profiles existed, or the file edited). A named profile whose 1.0 switches match it gets its values for the switches new in 1.1.0 (the
    /// player never set them: changing one by hand makes the profile Custom), and Strict turns farm levelling off, which 1.0 kept on in every
    /// profile. A Balanced or Freebuild player who had turned farm levelling off keeps it off, as Custom. Returns the note to log, or null.
    /// </summary>
    public string? Reconcile()
    {
        var profile = settings.Profile;
        if (profile == BuildProfile.Custom) return null;

        bool oldMatch = Presets.Where(p => !NewIn110.Contains(p.Key) && p.Key != nameof(BetterBuildingSettings.LevelFarms))
            .All(p => Setting(p.Key).Get() is bool on && on == PresetValue(p.Key, profile));
        if (!oldMatch)
        {
            SetQuietly(nameof(BetterBuildingSettings.Profile), BuildProfile.Custom);
            return null;
        }

        string? note = null;
        foreach (string key in NewIn110)
        {
            if (Setting(key).Get() is bool on && on == PresetValue(key, profile)) continue;
            SetQuietly(key, PresetValue(key, profile));
            note = $"settings from 1.0 brought up to 1.1.0 for the {profile} profile";
        }

        if (profile == BuildProfile.Strict && settings.LevelFarms)
        {
            SetQuietly(nameof(BetterBuildingSettings.LevelFarms), false);
            note = "Strict profile: farm levelling is now off, as in the base game (from the next start)";
        }
        else if (!settings.LevelFarms)
        {
            SetQuietly(nameof(BetterBuildingSettings.Profile), BuildProfile.Custom);
        }
        return note;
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
    /// Sets every governed switch to <paramref name="profile"/>'s value; returns the notice, which says when the startup changes (sunken
    /// footprints, farm levelling) follow only after a restart.
    /// </summary>
    string Apply(BuildProfile profile)
    {
        if (profile == BuildProfile.Custom) return "Build profile: Custom";

        bool slopelessBefore = settings.Slopeless, farmsBefore = settings.LevelFarms;
        foreach (var (key, _, _, _) in Presets) SetQuietly(key, PresetValue(key, profile));

        return "Build profile: " + profile + RestartNote(settings.Slopeless != slopelessBefore, settings.LevelFarms != farmsBefore);
    }

    /// <summary>
    /// The note on a profile notice naming the startup changes that follow only after a restart; empty when none does.
    /// </summary>
    public static string RestartNote(bool footprints, bool farms) => (footprints, farms) switch
    {
        (true, true) => " (sunken footprints and farm levelling change after a restart)",
        (true, false) => " (sunken footprints change after a restart)",
        (false, true) => " (farm levelling changes after a restart)",
        _ => "",
    };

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
