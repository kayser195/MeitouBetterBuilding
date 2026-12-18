using Meitou.Data.Gameplay.Construction;
using Meitou.Game.Building;
using Meitou.Modding;

namespace MeitouBetterBuilding.Placement;

/// <summary>
/// The mod's placement rule (docs/modding.md "Placement rules"): which of the game's refusals it lifts, read from the settings at every ask so
/// the switches and the build profile act at once. "Ground needs to be more level." (slope and vertical margins) is lifted by Slopeless for
/// every building, by Better Building System for furniture and walls and by the category rules for defences and power and farming, within the
/// ground limits. "Too close to another building." is lifted for defences, furniture that keeps to its room or out of buildings, walls and
/// linking pieces, or every building, and never for power and farming with their rule on. An overlap it lifts still meets the
/// characters-in-the-way test the game then skips (<see cref="CharacterReach"/>) and, for furniture, the doorway keep-out zone
/// (<see cref="DoorwayReach"/>). Every other refusal stands. Asked on the host's thread, as is <see cref="Frame"/>'s update.
/// </summary>
sealed class RelaxedPlacement
{
    #region Rule

    /// <summary>
    /// The text a ghost in a doorway's keep-out zone is refused with.
    /// </summary>
    const string DoorwayText = "Too close to a doorway.";

    /// <summary>
    /// The settings, read at every ask.
    /// </summary>
    readonly BetterBuildingSettings _settings;

    /// <summary>
    /// The terrain the ground limits are measured against.
    /// </summary>
    readonly ModTerrain _terrain;

    /// <summary>
    /// Each building's rule category.
    /// </summary>
    readonly BuildingKinds _kinds;

    /// <summary>
    /// The placement notice.
    /// </summary>
    readonly PlacementReasons _reasons;

    /// <summary>
    /// The rule over <paramref name="settings"/>, measuring against <paramref name="terrain"/>, sorting buildings by <paramref name="kinds"/>.
    /// </summary>
    public RelaxedPlacement(BetterBuildingSettings settings, ModTerrain terrain, BuildingKinds kinds)
    {
        _settings = settings;
        _terrain = terrain;
        _kinds = kinds;
        _reasons = new PlacementReasons(settings, () => Frame);
    }

    /// <summary>
    /// The interface's frame view, kept from the mod's frame callback; null before the first frame in a world.
    /// </summary>
    public ModFrame? Frame { get; set; }

    /// <summary>
    /// The rule as registered.
    /// </summary>
    public PlacementRule Rule => new() { Waive = Waive, Refuse = Refuse };

    /// <summary>
    /// Whether to lift <paramref name="failure"/> for <paramref name="ask"/>.
    /// </summary>
    bool Waive(PlacementAsk ask, PlacementFailure failure)
    {
        Begin(ask);
        if (failure == PlacementFailure.NotLevel) return LiftLevel(ask);
        if (failure != PlacementFailure.TooCloseToBuilding) return false;

        _liftedOverlap = LiftOverlap(ask, out _furnitureOverlap);
        return _liftedOverlap;
    }

    /// <summary>
    /// For a ghost whose overlap this rule lifted: the game's characters-in-the-way text while someone stands in it, else for furniture the
    /// doorway text inside a keep-out zone; null otherwise. The game asks this only of a ghost it allows, so the reasons gathered for it are told
    /// here.
    /// </summary>
    string? Refuse(PlacementAsk ask)
    {
        Begin(ask);
        string? refusal = _liftedOverlap ? SafetyRefusal(ask) : null;
        if (refusal is null && _allowed.Count > 0) _reasons.Allowed(string.Join("; ", _allowed));

        _current = null;
        return refusal;
    }

    /// <summary>
    /// The characters and doorway checks after a lifted overlap; null when both pass.
    /// </summary>
    string? SafetyRefusal(PlacementAsk ask)
    {
        if (_settings.CharactersBlock && CharacterReach.Blocked(Frame, ask))
        {
            _reasons.Blocked("a character is standing inside the footprint");
            return PlacementCheck.Message(PlacementFailure.CharactersInTheWay);
        }

        if (!_furnitureOverlap || !_settings.KeepDoorwaysClear) return null;
        if (DoorwayReach.Nearest(Frame, ask, _settings.DoorwayRadius) is not { } distance) return null;

        _reasons.Blocked("too close to a doorway (" + GroundReach.Metres(distance) + " from a door, keep-out "
            + GroundReach.Metres(_settings.DoorwayRadius) + ")");
        return DoorwayText;
    }

    #endregion

    #region Per-ghost state

    /// <summary>
    /// The ghost being asked about; the game asks Waive for each refusal of one ghost, then Refuse, before the next ghost.
    /// </summary>
    PlacementAsk? _current;

    /// <summary>
    /// Whether this rule lifted the current ghost's "Too close to another building.".
    /// </summary>
    bool _liftedOverlap;

    /// <summary>
    /// Whether that overlap was lifted for furniture (the doorway keep-out applies).
    /// </summary>
    bool _furnitureOverlap;

    /// <summary>
    /// What this rule lifted for the current ghost, for the placement notice.
    /// </summary>
    readonly List<string> _allowed = [];

    /// <summary>
    /// Starts the per-ghost state over when <paramref name="ask"/> is another ghost.
    /// </summary>
    void Begin(PlacementAsk ask)
    {
        if (_current is { } current && current.Equals(ask)) return;

        _current = ask;
        _liftedOverlap = false;
        _furnitureOverlap = false;
        _allowed.Clear();
    }

    /// <summary>
    /// Notes a lifted refusal for the notice; true, for the caller to return.
    /// </summary>
    bool Allow(string why)
    {
        if (_reasons.On) _allowed.Add(why);
        return true;
    }

    /// <summary>
    /// Tells why a refusal stands; false, for the caller to return.
    /// </summary>
    bool Keep(string why)
    {
        _reasons.Blocked(why);
        return false;
    }

    #endregion

    #region Slope

    /// <summary>
    /// Lifts "Ground needs to be more level." when a rule grants it and the ghost is within its ground limits.
    /// </summary>
    bool LiftLevel(PlacementAsk ask)
    {
        var kind = _kinds.Of(ask.Building);
        if (LevelGrant(ask, kind) is not { } grant) return false;
        if (ask.WallPiece || ask.Parent is not null) return Allow("slope lifted (" + grant + ")");

        bool furnitureOnly = grant == "furniture";
        return GroundProblem(ask, kind, furnitureOnly) is { } problem ? Keep(problem) : Allow("slope lifted (" + grant + ")");
    }

    /// <summary>
    /// The rule that lifts the slope for this ghost, by name, or null when none does.
    /// </summary>
    string? LevelGrant(PlacementAsk ask, BuildingKind kind)
    {
        var s = _settings;
        if (s.Slopeless) return "Slopeless";
        if (s.BuildingSystem && s.FreeWalls && IsWall(ask)) return "walls";
        if (s.BuildingSystem && s.FurnitureAnySlope && FurnitureLike(ask.Building, kind)) return "furniture";
        if (s.PowerFarmingRules && kind == BuildingKind.PowerFarming) return "power and farming";
        return s.DefencesFree && kind == BuildingKind.Defence ? "defences" : null;
    }

    /// <summary>
    /// Why an outdoor ghost is beyond its ground limits, or null: furniture may not sink, defences with their rule may sink without limit, the
    /// rest within the Slopeless limits; none at all with the limits off.
    /// </summary>
    string? GroundProblem(PlacementAsk ask, BuildingKind kind, bool furnitureOnly)
    {
        var s = _settings;
        if (!s.LimitGroundReach) return null;

        float sink = furnitureOnly ? 0 : s.DefencesFree && kind == BuildingKind.Defence ? float.PositiveInfinity : s.MaxSink;
        return GroundReach.Problem(_terrain, ask, sink, s.MaxLift);
    }

    #endregion

    #region Overlap

    /// <summary>
    /// Lifts "Too close to another building." by the first rule that decides this ghost; <paramref name="furniture"/> says whether it was lifted
    /// as furniture.
    /// </summary>
    bool LiftOverlap(PlacementAsk ask, out bool furniture)
    {
        var s = _settings;
        var kind = _kinds.Of(ask.Building);
        furniture = FurnitureLike(ask.Building, kind);

        if (s.PowerFarmingRules && kind == BuildingKind.PowerFarming) return Keep("power and farming buildings keep their spacing");
        if (s.DefencesFree && kind == BuildingKind.Defence) return Allow("overlap lifted (defences)");
        if (!s.BuildingSystem) return false;
        if (s.AnyBuildingOverlap) return Allow("overlap lifted (any building)");
        if (IsWall(ask)) return s.FreeWalls && Allow("overlap lifted (walls)");

        return furniture && LiftFurnitureOverlap(ask);
    }

    /// <summary>
    /// Furniture's overlap: indoors while it keeps to its building, outdoors while it keeps out of buildings (either may straddle one wall with
    /// the doorway setting).
    /// </summary>
    bool LiftFurnitureOverlap(PlacementAsk ask)
    {
        var s = _settings;
        bool indoors = ask.Parent is not null;
        if (indoors ? !s.FurnitureOverlap : !s.OutdoorFurnitureOverlap) return false;

        string? problem = indoors
            ? InteriorReach.ParentProblem(Frame, ask, s.DoorwayOverlap)
            : InteriorReach.OutsideProblem(Frame, ask, s.DoorwayOverlap);
        if (problem is not null) return Keep(problem);

        return Allow(indoors ? "overlap lifted (furniture inside its building)" : "overlap lifted (furniture outdoors)");
    }

    /// <summary>
    /// A piece of a wall line, or a building that links to its neighbours (walls, gates, wedges).
    /// </summary>
    static bool IsWall(PlacementAsk ask) => ask.WallPiece || ask.Building.LinksTogether;

    /// <summary>
    /// Furniture or a node, or with the storage rule any storage or interior piece; never a door or anything with rooms of its own or that founds
    /// a town.
    /// </summary>
    bool FurnitureLike(BuildingBuildData b, BuildingKind kind)
    {
        if (b.IsDoor || b.HasInterior || b.CreatesPlayerTown) return false;

        bool flagged = b.IsInteriorFurniture || b.IsExteriorFurniture || b.IsNode;
        return flagged || _settings.StorageLikeFurniture && kind == BuildingKind.StorageInterior;
    }

    #endregion
}
