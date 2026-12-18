using MeitouBetterBuilding.Placement;
using MeitouBetterBuilding.Records;
using MeitouBetterBuilding.Ui;
using Meitou.Modding;

namespace MeitouBetterBuilding;

/// <summary>
/// Slopeless (workshop 1740462542) and Better Building System as one MeitouClient code mod. Both originals are data mods listing fixed records
/// (Slopeless: <c>max slope</c> 9999 on 462 buildings, footprints moved to the doors of houses and gates, raised <c>vertical position
/// tolerance</c>, <c>match slope</c> off on farms; Better Building System: <c>max slope</c> 99 and <c>affects footprint</c> off on furniture,
/// moved use nodes and collision); this mod reaches every building and furniture piece, vanilla or modded:
/// <list type="bullet">
/// <item>a placement rule (<see cref="RelaxedPlacement"/>) lifting the slope and spacing refusals per build profile and building category, with
/// character and doorway safety checks and an optional notice saying why;</item>
/// <item>a late data pass (<see cref="DoorFootprints"/>, <see cref="FarmsAndGates"/>) applying Slopeless's record rules at game start;</item>
/// <item>a check for the original mods in the load order (<see cref="OriginalMods"/>).</item>
/// </list>
/// </summary>
public sealed class BetterBuildingMod : IMod, IModDataPhase
{
    /// <summary>
    /// The notice shown when a setting read only at game start changes.
    /// </summary>
    const string RestartNotice = ": takes effect after the game restarts.";

    /// <summary>
    /// Nothing: the records are changed in the late pass, so buildings other code mods add in their data phase are included.
    /// </summary>
    public void EditData(ModDataContext context)
    {
    }

    /// <summary>
    /// Slopeless's record rules on every loaded building, as the saved settings have them: farms levelled in every profile, sunken footprints
    /// and the gates' height range only while Slopeless is on (not in the Strict profile).
    /// </summary>
    public void EditLateData(ModDataContext context)
    {
        var saved = SavedSettings.Read(context.Id, context.Log);
        var edits = new RecordEdits(context);
        if (saved.LevelFarms) context.Log($"Slopeless farms: {FarmsAndGates.LevelFarms(edits)} farms no longer match the slope.");

        if (!saved.Slopeless)
        {
            context.Log("Slopeless is off: building footprints and height ranges are left as the data has them.");
            return;
        }

        if (saved.SinkIntoTerrain)
        {
            var o = DoorFootprints.Apply(edits, saved.VerticalTolerance);
            context.Log($"Slopeless footprints: {o.Buildings} buildings sink to their doors ({o.PartsOff} parts off, {o.PartsCloned} shared parts "
                + $"cloned, {o.DoorPartsOn} door parts on), height range at least {saved.VerticalTolerance}.");
        }

        context.Log($"Slopeless gates: {FarmsAndGates.RaiseGates(edits, saved.VerticalTolerance)} wall gates get the height range.");
    }

    /// <summary>
    /// The settings with their profile and restart notices, the placement rule, the frame view it reads interiors, characters and doors
    /// through, the original-mod check and the keys.
    /// </summary>
    public void Initialize(ModContext context)
    {
        var settings = new BetterBuildingSettings();
        var group = context.AddSettings(settings);
        var profiles = new ProfileSync(group, settings);
        profiles.Reconcile();

        var kinds = new BuildingKinds(context.Data);
        var placement = new RelaxedPlacement(settings, context.Terrain, kinds);
        var originals = new OriginalMods(context.Data.Files, context.Log);
        context.AddPlacementRule(placement.Rule);
        context.AddFrame(frame => OnFrame(frame, placement, originals));
        group.Changed += setting => Tell(context, placement.Frame, Notice(profiles, setting));
        ToggleKeys.Register(context, group, profiles);

        context.Log($"loaded: profile {settings.Profile}; {kinds.Count(BuildingKind.Defence)} defences, {kinds.Count(BuildingKind.PowerFarming)} "
            + $"power and farming, {kinds.Count(BuildingKind.StorageInterior)} storage and interior buildings.");
    }

    /// <summary>
    /// Once a frame: the frame view kept for the rule, and the original-mod notice.
    /// </summary>
    static void OnFrame(ModFrame frame, RelaxedPlacement placement, OriginalMods originals)
    {
        placement.Frame = frame;
        originals.Frame(frame);
    }

    /// <summary>
    /// The notice for one changed setting: the profile's, else the restart one for a setting read only at game start, else none.
    /// </summary>
    static string? Notice(ProfileSync profiles, ModSetting setting)
    {
        if (profiles.Changed(setting) is { } notice) return notice;
        return BetterBuildingSettings.RestartOnly.Contains(setting.Key) ? setting.Label + RestartNotice : null;
    }

    /// <summary>
    /// Shows <paramref name="text"/> on the notice line in a world, or logs it on the title screen (no notice line there).
    /// </summary>
    static void Tell(ModContext context, ModFrame? frame, string? text)
    {
        if (text is null) return;

        if (frame is not null && !frame.TitleOpen) frame.Notify(text);
        else context.Log(text);
    }
}
