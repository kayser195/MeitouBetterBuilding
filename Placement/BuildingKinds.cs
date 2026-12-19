using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Construction;

namespace MeitouBetterBuilding.Placement;

/// <summary>
/// The rule category of a building, for the per-category settings.
/// </summary>
enum BuildingKind
{
    /// <summary>
    /// Anything else: houses, workshops, shacks.
    /// </summary>
    Other,

    /// <summary>
    /// Walls, gates and turrets.
    /// </summary>
    Defence,

    /// <summary>
    /// Generators, batteries, farms.
    /// </summary>
    PowerFarming,

    /// <summary>
    /// Furniture, storage and interior pieces.
    /// </summary>
    StorageInterior,
}

/// <summary>
/// Every BUILDING's <see cref="BuildingKind"/>, worked out once from the merged data. <c>building category</c> is free text that mods make up
/// ("WALLS", "STORAGE", "BBS Furnitures"), so record facts come first and the category's words only fill in: a linking wall, wall gate or gun
/// turret is a defence; a <c>farm data</c> list or a power output or capacity is power and farming; furniture or a node is storage and
/// interiors; then the category's words; last, a building with an inventory is storage. Checked in that order, so a turret, or a building in a
/// defence category, with an inventory is a defence.
/// </summary>
sealed class BuildingKinds
{
    /// <summary>
    /// Category words of each kind, matched case-insensitively within the category, for buildings the record facts leave as Other.
    /// </summary>
    static readonly (BuildingKind Kind, string[] Words)[] CategoryWords =
    [
        (BuildingKind.Defence, ["WALL", "DEFEN", "TURRET", "GATE"]),
        (BuildingKind.PowerFarming, ["POWER", "FARM", "GENERATOR"]),
        (BuildingKind.StorageInterior, ["STORAGE", "INTERIOR", "FURNITURE", "LIGHT"]),
    ];

    /// <summary>
    /// The kind of each BUILDING, by string id.
    /// </summary>
    readonly Dictionary<string, BuildingKind> _kinds = new(StringComparer.Ordinal);

    /// <summary>
    /// The kinds of every BUILDING in <paramref name="db"/>.
    /// </summary>
    public BuildingKinds(GameDatabase db)
    {
        foreach (var record in db.OfType(FcsRecordType.Building))
        {
            _kinds[record.StringId] = Classify(record);
            var b = BuildingBuildData.From(record, db);
            if (IsInsideOnly(b)) InsideOnly++;
            if (b.IsRainCollector) OutsideOnly++;
            if (b.SnapsTo.Count > 0 || Records.PartTree.Of(db, record).Any(p => db.Find(p)?.GetBool("is stairs") == true))
                _structural.Add(record.StringId);
        }
    }

    /// <summary>
    /// The buildings that are part of a building's structure: stairs (a part marked <c>is stairs</c>) and what snaps onto another building
    /// (<c>snaps to</c>: ramps, stairs).
    /// </summary>
    readonly HashSet<string> _structural = new(StringComparer.Ordinal);

    /// <summary>
    /// Whether <paramref name="building"/> is stairs or snaps onto another building, so it needs a building around it.
    /// </summary>
    public bool Structural(BuildingBuildData building) => _structural.Contains(building.Id);

    /// <summary>
    /// How many buildings the game lets stand only inside a building (interior-only furniture: "Must be placed inside a building.").
    /// </summary>
    public int InsideOnly { get; }

    /// <summary>
    /// How many buildings the game keeps off covered floors (rain collectors: "Must be placed outside or on a roof.").
    /// </summary>
    public int OutsideOnly { get; }

    /// <summary>
    /// Whether the game lets <paramref name="b"/> stand only inside a building (MeitouClient PlacementCheck.GameVerdict): interior furniture that
    /// is neither exterior furniture nor a node.
    /// </summary>
    public static bool IsInsideOnly(BuildingBuildData b) => b.IsInteriorFurniture && !b.IsExteriorFurniture && !b.IsNode;

    /// <summary>
    /// How many buildings are of <paramref name="kind"/>.
    /// </summary>
    public int Count(BuildingKind kind) => _kinds.Values.Count(k => k == kind);

    /// <summary>
    /// The kind of <paramref name="building"/>; one not in the data (none should be) by its build data alone.
    /// </summary>
    public BuildingKind Of(BuildingBuildData building) =>
        _kinds.TryGetValue(building.Id, out var kind) ? kind : ByFacts(building) ?? ByCategory(building.Category);

    /// <summary>
    /// One record's kind.
    /// </summary>
    static BuildingKind Classify(GameRecord record)
    {
        var b = BuildingBuildData.From(record);
        if (ByFacts(b) is BuildingKind.Defence) return BuildingKind.Defence;

        bool power = record.ReferenceCount("farm data") > 0 || record.GetInt("power output") > 0 || record.GetInt("power capacity") > 0;
        if (power) return BuildingKind.PowerFarming;

        if (ByFacts(b) is { } flagged) return flagged;
        if (ByCategory(b.Category) is var named and not BuildingKind.Other) return named;
        return record.GetBool("has inventory") ? BuildingKind.StorageInterior : BuildingKind.Other;
    }

    /// <summary>
    /// The kind the build data's flags give, or null when they say nothing.
    /// </summary>
    static BuildingKind? ByFacts(BuildingBuildData b)
    {
        if (b.LinksTogether || b.IsWallGate || b.HasGunTurret) return BuildingKind.Defence;
        if (b.IsInteriorFurniture || b.IsExteriorFurniture || b.IsNode) return BuildingKind.StorageInterior;
        return null;
    }

    /// <summary>
    /// The kind the category's words give, else Other.
    /// </summary>
    static BuildingKind ByCategory(string category)
    {
        foreach (var (kind, words) in CategoryWords)
            if (words.Any(w => category.Contains(w, StringComparison.OrdinalIgnoreCase))) return kind;
        return BuildingKind.Other;
    }
}
