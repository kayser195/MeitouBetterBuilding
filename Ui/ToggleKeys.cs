using Meitou.Game.Host.Input;
using Meitou.Modding;

namespace MeitouBetterBuilding.Ui;

/// <summary>
/// The mod's rebindable key actions (docs/modding.md "Key actions"), on the settings' Controls page: one per ported mod flipping its switch, and
/// one stepping through the build profiles. Each goes through the settings, so the Mods page shows it, the game saves it and the profile follows.
/// </summary>
static class ToggleKeys
{
    /// <summary>
    /// The switch actions: saved name, Controls label, the switch's property name, the name shown in the notice, what the notice adds, default
    /// chord.
    /// </summary>
    static readonly (string Name, string Label, string Setting, string Shown, string After, Binding Default)[] Switches =
    [
        ("toggle-slopeless", "Better Building: toggle Slopeless", nameof(BetterBuildingSettings.Slopeless), "Slopeless",
            " (sunken footprints change after a restart)", Binding.Of(Key.L).With(KeyModifiers.Ctrl | KeyModifiers.Shift)),
        ("toggle-building-system", "Better Building: toggle Better Building System", nameof(BetterBuildingSettings.BuildingSystem),
            "Better Building System", "", Binding.Of(Key.B).With(KeyModifiers.Ctrl | KeyModifiers.Shift)),
    ];

    /// <summary>
    /// Adds the actions for the switches of <paramref name="group"/> and the profile cycle of <paramref name="profiles"/>; the profile's own
    /// notice comes from the group's <c>Changed</c>.
    /// </summary>
    public static void Register(ModContext context, ModSettingsGroup group, ProfileSync profiles)
    {
        foreach (var (name, label, setting, shown, after, binding) in Switches)
        {
            var target = group.Settings.First(s => s.Key == setting);
            context.AddKeyAction(name, label, press => Toggle(press, target, shown, after), binding);
        }

        context.AddKeyAction("cycle-profile", "Better Building: next build profile", _ => profiles.Next(),
            Binding.Of(Key.P).With(KeyModifiers.Ctrl | KeyModifiers.Shift));
    }

    /// <summary>
    /// One press: the switch flipped and its new state on the notice line.
    /// </summary>
    static void Toggle(ModKeyContext press, ModSetting setting, string shown, string after)
    {
        bool on = setting.Get() is not true;
        setting.Set(on);
        press.Frame?.Notify((on ? shown + ": on" : shown + ": off") + after);
    }
}
