using System.Numerics;
using System.Reflection;
using Meitou.Content;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Construction;
using Meitou.Modding;
using MeitouBetterBuilding.Records;

namespace MeitouBetterBuilding.Tests;

/// <summary>
/// A made-up base game of buildings, loaded by the game's own loader, and the data pass run through a real <see cref="ModDataContext"/>.
/// </summary>
static class TestData
{
    public const string House = "1-house", HouseWall = "2-house wall", HouseDoor = "3-house door", HouseLeaf = "4-house leaf",
        House2 = "5-house2", SharedWall = "6-shared wall", House2Door = "7-house2 door", House2Leaf = "8-house2 leaf", Shed = "9-shed",
        Farm = "10-farm", FarmData = "11-farm data", Gate = "12-gate", GateDoor = "13-gate door", GateLeaf = "14-gate leaf", Bed = "15-bed",
        Hydro = "16-hydroponics", Stairs = "17-stairs", StairsPart = "18-stairs part", Rain = "19-rain collector", RainFunction = "20-rain",
        Lamp = "21-exterior lamp", HouseFloor = "22-house floor", TownStairs = "23-interior stairs", Bench = "24-research bench";

    static FcsRecord Building(string id, string name, Action<FcsRecord>? fill = null)
    {
        var r = new FcsRecord { StringId = id, Name = name, Type = (int)FcsRecordType.Building };
        fill?.Invoke(r);
        return r;
    }

    static FcsRecord Part(string id, string mesh, bool footprint, bool above = false, float vertical = 0, bool stairs = false)
    {
        var r = new FcsRecord { StringId = id, Name = id, Type = (int)FcsRecordType.BuildingPart };
        r.Filenames["phs or mesh"] = mesh;
        r.Bools["affects footprint"] = footprint;
        r.Bools["above ground"] = above;
        r.Floats["footprint vertical"] = vertical;
        if (stairs) r.Bools["is stairs"] = true;
        return r;
    }

    static void Refs(FcsRecord r, string list, params string[] targets) =>
        r.References[list] = [.. targets.Select(t => new FcsReference(t, 0, 0, 0))];

    /// <summary>The records: two houses with doors (one door part already set as the rule wants), a shed sharing a wall part, a farm, a gate, and
    /// furniture for the inside/outside rules.</summary>
    static FcsRecord[] Records() =>
    [
        Building(House, "House", r => { Refs(r, "parts", HouseWall, HouseFloor); Refs(r, "doors", HouseDoor); r.Floats["vertical position tolerance"] = 31; }),
        Part(HouseWall, "house.mesh", footprint: true),
        Part(HouseFloor, "floor.mesh", footprint: false),
        Building(HouseDoor, "House door", r => { Refs(r, "parts", HouseLeaf); r.Floats["vertical position tolerance"] = 31; }),
        Part(HouseLeaf, "door.mesh", footprint: true, above: true, vertical: 3),
        Building(House2, "House 2", r => { Refs(r, "parts", SharedWall); Refs(r, "doors", House2Door); r.Floats["vertical position tolerance"] = 70; }),
        Part(SharedWall, "shared.mesh", footprint: true),
        Building(House2Door, "House 2 door", r => Refs(r, "parts", House2Leaf)),
        Part(House2Leaf, "door2.mesh", footprint: false),
        Building(Shed, "Shed", r => Refs(r, "parts", SharedWall)),
        Building(Farm, "Farm", r => { Refs(r, "farm data", FarmData); r.Bools["match slope"] = true; }),
        new FcsRecord { StringId = FarmData, Name = "Farm data", Type = (int)FcsRecordType.FarmData },
        Building(Gate, "Gate", r =>
        {
            r.Bools["links together"] = true; r.Bools["is wall gate"] = true; r.Floats["vertical position tolerance"] = -45;
            Refs(r, "doors", GateDoor);
        }),
        Building(GateDoor, "Gate door", r => Refs(r, "parts", GateLeaf)),
        Part(GateLeaf, "gateleaf.mesh", footprint: false),
        Building(Bed, "Bed", r => r.Bools["is interior furniture"] = true),
        Building(Hydro, "Hydroponics", r => { r.Bools["is interior furniture"] = true; Refs(r, "farm data", FarmData); }),
        Building(Stairs, "Stairs", r => { r.Bools["is interior furniture"] = true; Refs(r, "parts", StairsPart); }),
        Part(StairsPart, "stairs.mesh", footprint: false, stairs: true),
        Building(Rain, "Rain collector", r => { r.Bools["is exterior furniture"] = true; Refs(r, "functionality", RainFunction); }),
        new FcsRecord { StringId = RainFunction, Name = "Rain", Type = (int)FcsRecordType.BuildingFunctionality, Ints = { ["function"] = 26 } },
        Building(Lamp, "Lamp", r => { r.Bools["is interior furniture"] = true; r.Bools["is exterior furniture"] = true; }),
        Building(TownStairs, "Interior stairs", r =>
        {
            r.Bools["is interior furniture"] = true; r.Bools["creates player town"] = true; r.Strings["building category"] = "BUILDINGS";
        }),
        Building(Bench, "Research bench", r => { r.Bools["is interior furniture"] = true; r.Bools["creates player town"] = true; }),
    ];

    /// <summary>Runs <paramref name="test"/> on the made-up data in a temporary folder.</summary>
    public static void Run(Checks c, Action<Checks, GameDatabase> test)
    {
        string folder = Path.Combine(Path.GetTempPath(), "meitoubetterbuilding-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var file = new FcsFile { FileType = FcsFileType.V17 };
            file.Records.AddRange(Records());
            string path = Path.Combine(folder, "gamedata.base");
            FcsWriter.WriteFile(file, path);
            var order = new LoadOrder();
            order.Entries.Add(new LoadOrderEntry("gamedata.base", path));
            test(c, GameDatabase.Load(order));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>The data pass with <paramref name="saved"/> through a real context; its queued changes in order and its log.</summary>
    public static (IReadOnlyList<FcsRecord> Changes, List<string> Log) Pass(GameDatabase data, BetterBuildingSettings saved)
    {
        var manifest = new CodeModManifest("MeitouBetterBuilding", 5, ["MeitouBetterBuilding.dll"], "MeitouBetterBuilding.BetterBuildingMod");
        var ctor = typeof(ModDataContext).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance).Single();
        var context = (ModDataContext)ctor.Invoke([null, manifest, data]);
        var log = new List<string>();
        BetterBuildingMod.DataPass(new RecordEdits(context), saved, log.Add);
        var changes = (IReadOnlyList<FcsRecord>)typeof(ModDataContext).GetProperty("Changes", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(context)!;
        return (changes, log);
    }

    /// <summary>Settings set to <paramref name="profile"/>'s preset, as choosing it on the page does.</summary>
    public static BetterBuildingSettings Profile(BuildProfile profile)
    {
        var s = new BetterBuildingSettings { Profile = profile };
        foreach (string key in Ui.ProfileSync.Governed)
            typeof(BetterBuildingSettings).GetProperty(key)!.SetValue(s, Ui.ProfileSync.PresetValue(key, profile));
        return s;
    }

    /// <summary>A placement ask for building <paramref name="id"/> at <paramref name="at"/>, with a square footprint of half side
    /// <paramref name="half"/>.</summary>
    public static PlacementAsk Ask(GameDatabase db, string id, Vector3 at, string? parent = null, float half = 5, Quaternion? rotation = null) =>
        new(BuildingBuildData.From(db.Find(id)!, db), at, 0, parent, 0, false)
        {
            Rotation = rotation ?? Quaternion.Identity,
            Hull = [new(at.X - half, at.Z - half), new(at.X + half, at.Z - half), new(at.X + half, at.Z + half), new(at.X - half, at.Z + half)],
        };
}
