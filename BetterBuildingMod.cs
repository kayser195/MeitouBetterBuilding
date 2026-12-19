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
/// <item>a late data pass (<see cref="DoorFootprints"/>, <see cref="Farms"/>) applying Slopeless's record rules at game start;</item>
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
    /// Slopeless's record rules on every loaded building, as the saved settings have them (<see cref="DataPass"/>).
    /// </summary>
    public void EditLateData(ModDataContext context) => DataPass(new RecordEdits(context), SavedSettings.Read(context.Id, context.Log), context.Log);

    /// <summary>
    /// The data pass over <paramref name="edits"/>: farms levelled unless the profile is Strict or the switch is off
    /// (<see cref="ProfileSync.LevelsFarms"/>); sunken footprints and the houses' height range only while Slopeless is on (not in Strict). Only
    /// values that differ are written.
    /// </summary>
    internal static void DataPass(RecordEdits edits, BetterBuildingSettings saved, Action<string> log)
    {
        if (ProfileSync.LevelsFarms(saved)) log($"Slopeless farms: {Farms.Level(edits)} farms no longer match the slope.");
        else log("farms are left as the data has them" + (saved.Profile == BuildProfile.Strict ? " (Strict profile)." : "."));

        if (!saved.Slopeless)
        {
            log("Slopeless is off: building footprints and height ranges are left as the data has them.");
            return;
        }

        if (!saved.SinkIntoTerrain) return;

        var o = DoorFootprints.Apply(edits, saved.VerticalTolerance);
        log($"Slopeless footprints: {o.Buildings} buildings sink to their doors ({o.PartsOff} parts off, {o.PartsCloned} shared parts cloned, "
            + $"{o.DoorPartsOn} door parts on, {o.DoorPartsAlready} already were); {o.Raised} buildings get the height range {saved.VerticalTolerance}.");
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
        if (profiles.Reconcile() is { } note) context.Log(note + ".");

        var kinds = new BuildingKinds(context.Data);
        var terrain = context.Terrain;
        var bounds = GateDoors.GameBounds(context.Data, context.Folder);
        if (bounds is null) context.Log("the game folder was not found: gates' doors are unknown, so 'Keep gateways walkable' checks nothing.");
        var gates = bounds is null ? null : new GateDoors(context.Data, bounds);
        var placement = new RelaxedPlacement(settings, terrain.HeightAt, kinds, gates);
        var originals = new OriginalMods(context.Data.Files, context.Log);
        context.AddPlacementRule(placement.Rule);
        context.AddFrame(frame => OnFrame(frame, placement, originals));
        group.Changed += setting => Tell(context, placement.Frame, Notice(profiles, setting));
        ToggleKeys.Register(context, group, profiles);

        context.Log($"loaded: profile {settings.Profile}; {kinds.Count(BuildingKind.Defence)} defences, {kinds.Count(BuildingKind.PowerFarming)} "
            + $"power and farming, {kinds.Count(BuildingKind.StorageInterior)} storage and interior buildings; {kinds.InsideOnly} indoor-only and "
            + $"{kinds.OutsideOnly} outdoor-only buildings.");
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
    /// The notice for one changed setting: the profile's and the restart one for a setting read only at game start, either, or none.
    /// </summary>
    static string? Notice(ProfileSync profiles, ModSetting setting)
    {
        string? profile = profiles.Changed(setting);
        string? restart = BetterBuildingSettings.RestartOnly.Contains(setting.Key) ? setting.Label + RestartNotice : null;
        return profile is not null && restart is not null ? profile + "; " + restart : profile ?? restart;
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
