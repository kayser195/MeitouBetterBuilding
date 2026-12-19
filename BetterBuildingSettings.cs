using Meitou.Modding;

namespace MeitouBetterBuilding;

/// <summary>
/// The mod's group on the Settings screen's Mods page (docs/modding.md "Settings"): the build profile and the placement notices on top, then one
/// folding sub-group per ported mod (each headed by its own switch) and one for the per-category rules. Distances are in world units
/// (decimetres: a character is 19 tall). The settings marked "next start" are read once by the data pass from the saved values in
/// <c>meitou.user.json</c> (<see cref="SavedSettings"/>), as the data is built before the page exists. The defaults are the
/// <see cref="BuildProfile.Balanced"/> preset (<see cref="Ui.ProfileSync"/>).
/// </summary>
public sealed class BetterBuildingSettings
{
    /// <summary>
    /// The sub-group of the Slopeless settings.
    /// </summary>
    const string SlopelessGroup = "Slopeless";

    /// <summary>
    /// The sub-group of the Better Building System settings.
    /// </summary>
    const string BuildingSystemGroup = "Better Building System";

    /// <summary>
    /// The sub-group of the per-category rules.
    /// </summary>
    const string CategoryGroup = "By category";

    /// <summary>
    /// The settings read only at game start, by property name: changing one shows a notice.
    /// </summary>
    public static readonly IReadOnlySet<string> RestartOnly = new HashSet<string>(StringComparer.Ordinal)
    {
        nameof(SinkIntoTerrain),
        nameof(VerticalTolerance),
        nameof(LevelFarms),
    };

    #region Profile and notices

    /// <summary>
    /// The preset the switches below follow; changing it sets them, changing one of them by hand makes it Custom.
    /// </summary>
    [Setting("Build profile",
        Hint = "Strict: the base game's checks (after a restart, as the farm and footprint changes are made at game start). Balanced: "
            + "Slopeless with safe furniture rules and walkable gateways. Freebuild: place anything anywhere; characters can get trapped and "
            + "buildings can overlap, and indoor-only furniture may stand outside and outdoor-only buildings inside. Cycle in game with Ctrl+Shift+P.")]
    public BuildProfile Profile { get; set; } = BuildProfile.Balanced;

    /// <summary>
    /// Says on the notice line why the mod lifted or kept a placement refusal (throttled).
    /// </summary>
    [Setting("Explain placement decisions",
        Hint = "Shows on the notice line why the mod allowed or blocked the building you are placing, at most every few seconds.")]
    public bool ExplainPlacement { get; set; }

    #endregion

    #region Slopeless

    /// <summary>
    /// Slopeless: no slope or levelness refusal for any building, within <see cref="MaxSink"/> and <see cref="MaxLift"/> of the terrain.
    /// </summary>
    [Setting("Slopeless", SubGroup = SlopelessGroup, Header = true,
        Hint = "Buildings may be placed on any slope, as the Slopeless mod allows. Toggle in game with Ctrl+Shift+L (Controls page); "
            + "the sunken footprints below follow only after a restart.")]
    public bool Slopeless { get; set; } = true;

    /// <summary>
    /// Whether <see cref="MaxSink"/> and <see cref="MaxLift"/> hold; off, a building may be buried or float as far as the build keys reach.
    /// </summary>
    [Setting("Limit sinking and floating", SubGroup = SlopelessGroup,
        Hint = "Keeps buildings within the two limits below. Off, they may be buried or float as far as the height keys reach.")]
    public bool LimitGroundReach { get; set; } = true;

    /// <summary>
    /// How far a building's origin may sit below the lowest terrain under its footprint before the levelness refusal stands again.
    /// </summary>
    [Setting("Deepest sink below the ground", SubGroup = SlopelessGroup, Min = 0, Max = 500, Step = 10, VisibleWhen = nameof(LimitGroundReach),
        Hint = "How far a building may be pushed below the lowest ground under it (world units; 19 is a character's height).")]
    public float MaxSink { get; set; } = 150;

    /// <summary>
    /// How far a building's origin may float above the highest terrain under its footprint before the levelness refusal stands again.
    /// </summary>
    [Setting("Highest lift above the ground", SubGroup = SlopelessGroup, Min = 0, Max = 300, Step = 5, VisibleWhen = nameof(LimitGroundReach),
        Hint = "How far a building may float above the highest ground under it, so it cannot be placed in mid-air.")]
    public float MaxLift { get; set; } = 60;

    /// <summary>
    /// The data pass: buildings with doors keep only their doors' footprints (which stay above ground), so they sink into hills (next start).
    /// </summary>
    [Setting("Sink buildings into hills (next start)", SubGroup = SlopelessGroup,
        Hint = "Buildings with doors are only kept above ground at their doors, so the rest can be buried in a hillside. Applies from the next game start.")]
    public bool SinkIntoTerrain { get; set; } = true;

    /// <summary>
    /// The least <c>vertical position tolerance</c> the data pass gives those buildings (next start). MeitouClient reads it only for the building
    /// being placed (<c>PlacementCheck.Margins</c>), so door records and wall gates are left as they are.
    /// </summary>
    [Setting("Height adjustment range (next start)", SubGroup = SlopelessGroup, Min = 0, Max = 200, Step = 5,
        Hint = "How far the doors of those buildings may go up or down from the ground when you raise or lower them (Slopeless used 50 to 60). "
            + "Applies from the next game start.")]
    public float VerticalTolerance { get; set; } = 60;

    /// <summary>
    /// The data pass: farms no longer lie down along the slope, so they can be laid level with the build tilt keys (next start). Set by the profile
    /// (off in Strict) since 1.1.0.
    /// </summary>
    [Setting("Level farms on slopes (next start)", SubGroup = SlopelessGroup,
        Hint = "Farms stop tilting with the ground, so the build tilt keys can lay them level on a hillside. Off in Strict, on in Balanced "
            + "and Freebuild. Applies from the next game start.")]
    public bool LevelFarms { get; set; } = true;

    #endregion

    #region Better Building System

    /// <summary>
    /// Better Building System: tighter furniture spacing and free walls.
    /// </summary>
    [Setting("Better Building System", SubGroup = BuildingSystemGroup, Header = true,
        Hint = "Furniture may stand close together and walls go where you put them. Toggle in game with Ctrl+Shift+B (Controls page).")]
    public bool BuildingSystem { get; set; } = true;

    /// <summary>
    /// Indoor furniture may touch and overlap other furniture, as long as its footprint stays inside its own building.
    /// </summary>
    [Setting("Furniture may touch indoors", SubGroup = BuildingSystemGroup,
        Hint = "Furniture inside a building may touch or overlap other furniture, but never reach outside the building's walls.")]
    public bool FurnitureOverlap { get; set; } = true;

    /// <summary>
    /// Outdoor furniture may touch and overlap, as long as no corner of it reaches into a building.
    /// </summary>
    [Setting("Furniture may touch outdoors", SubGroup = BuildingSystemGroup,
        Hint = "Furniture outside may touch or overlap other objects, but never reach into a building.")]
    public bool OutdoorFurnitureOverlap { get; set; } = true;

    /// <summary>
    /// Furniture may straddle one building's wall: indoors part of it may stick outside, outdoors part of it may reach into a single building.
    /// </summary>
    [Setting("Furniture may straddle doorways and walls", SubGroup = BuildingSystemGroup,
        Hint = "Furniture may stand half in a doorway or against a wall, reaching into one building, but never into two.")]
    public bool DoorwayOverlap { get; set; }

    /// <summary>
    /// Furniture whose overlap the mod lifted is still refused within <see cref="DoorwayRadius"/> of a door's leaf.
    /// </summary>
    [Setting("Keep doorways clear", SubGroup = BuildingSystemGroup,
        Hint = "Furniture the mod lets overlap may still not stand in front of a door, so paths through doorways stay open.")]
    public bool KeepDoorwaysClear { get; set; } = true;

    /// <summary>
    /// The keep-out distance around a door's leaf, from the footprint's edge.
    /// </summary>
    [Setting("Doorway keep-out distance", SubGroup = BuildingSystemGroup, Min = 2, Max = 60, Step = 1, VisibleWhen = nameof(KeepDoorwaysClear),
        Hint = "How far from a door's leaf furniture must stay (world units; a door is about 15 wide).")]
    public float DoorwayRadius { get; set; } = 12;

    /// <summary>
    /// Furniture ignores the floor's or ground's slope.
    /// </summary>
    [Setting("Furniture on any slope", SubGroup = BuildingSystemGroup,
        Hint = "Furniture ignores the slope of the floor or the ground under it.")]
    public bool FurnitureAnySlope { get; set; } = true;

    /// <summary>
    /// Walls and other linking pieces skip the slope and overlap refusals. (The key keeps its 1.0 name; the label no longer speaks of F12.)
    /// </summary>
    [Setting("Walls and gates on slopes and against buildings", SubGroup = BuildingSystemGroup,
        Hint = "Walls, gates and other pieces that link together may be laid over slopes and may touch or cross other buildings.")]
    public bool FreeWalls { get; set; } = true;

    /// <summary>
    /// Any building may overlap any other: the developer mode's freedom.
    /// </summary>
    [Setting("Any building may overlap", SubGroup = BuildingSystemGroup,
        Hint = "Lifts 'Too close to another building' for every building. Overlapping walls can block paths, so use it with care.")]
    public bool AnyBuildingOverlap { get; set; }

    /// <summary>
    /// Characters standing in the footprint still block a ghost whose overlap the mod lifted, as the game's own test would.
    /// </summary>
    [Setting("Characters still block placement", SubGroup = BuildingSystemGroup,
        Hint = "When the mod lets something overlap, a character standing in its footprint still blocks it, as in the base game.")]
    public bool CharactersBlock { get; set; } = true;

    /// <summary>
    /// Lifts "Must be placed inside a building." for interior-only furniture (Freebuild): it may stand on the ground outside, but not reach into a
    /// building.
    /// </summary>
    [Setting("Indoor-only furniture may stand outside", SubGroup = BuildingSystemGroup,
        Hint = "Furniture the game only lets you build inside (beds, benches, research tables...) may also stand outdoors, but not reach into a "
            + "building. Outdoors it counts as outside: no shelter. Freebuild only by default.")]
    public bool InsideOnlyOutdoors { get; set; }

    /// <summary>
    /// Lifts "Must be placed outside or on a roof." (Freebuild): rain collectors may stand on a covered floor.
    /// </summary>
    [Setting("Outdoor-only buildings may stand inside", SubGroup = BuildingSystemGroup,
        Hint = "Buildings the game only lets you build outside or on a roof (rain collectors) may also stand under a roof, where they collect "
            + "no rain. Freebuild only by default.")]
    public bool OutsideOnlyIndoors { get; set; }

    #endregion

    #region Per-category rules

    /// <summary>
    /// Defences and walls (linking walls, gates, turrets): no sink limit, and they may overlap other buildings.
    /// </summary>
    [Setting("Defences and walls: sink and overlap freely", SubGroup = CategoryGroup,
        Hint = "Walls, gates and turrets may be buried as deep as you like and built into other buildings (gates only as deep as "
            + "'Keep gateways walkable' allows).")]
    public bool DefencesFree { get; set; } = true;

    /// <summary>
    /// A gate (a building that links to walls or is a wall gate, with a door) is refused when the ground under its gateway comes within
    /// <see cref="GatewayHeadroom"/> of the top of its door: characters could no longer walk through. Checked on every gate ghost outdoors, also on
    /// flat ground, where the base game has no limit.
    /// </summary>
    [Setting("Keep gateways walkable", SubGroup = CategoryGroup,
        Hint = "A gate may not be sunk so far that the ground in its doorway comes closer to the top of the door than the headroom below, so "
            + "characters can still walk through. Also on flat ground.")]
    public bool GatewaysWalkable { get; set; } = true;

    /// <summary>
    /// The clear height a gateway keeps between the ground and the top of its door (world units; a character is 19 tall, the navigation mesh needs 18).
    /// </summary>
    [Setting("Gateway headroom", SubGroup = CategoryGroup, Min = 18, Max = 100, Step = 1, VisibleWhen = nameof(GatewaysWalkable),
        Hint = "The clear height kept under the top of a gate's door (world units; a character is 19 tall, the pathfinding needs 18).")]
    public float GatewayHeadroom { get; set; } = 20;

    /// <summary>
    /// Power and farming buildings: any slope within the ground limits, but never overlapping, whatever else is on.
    /// </summary>
    [Setting("Power and farming: level on slopes, keep spacing", SubGroup = CategoryGroup,
        Hint = "Generators, batteries and farms may go on slopes but never overlap other buildings, even when other rules would allow it.")]
    public bool PowerFarmingRules { get; set; } = true;

    /// <summary>
    /// Storage and interior pieces not flagged as furniture follow the furniture rules.
    /// </summary>
    [Setting("Storage and interiors: follow furniture rules", SubGroup = CategoryGroup,
        Hint = "Storage boxes and interior pieces may touch like furniture, with the same keep-inside and doorway rules.")]
    public bool StorageLikeFurniture { get; set; } = true;

    #endregion
}
