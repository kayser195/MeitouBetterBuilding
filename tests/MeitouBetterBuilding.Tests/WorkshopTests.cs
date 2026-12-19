using System.Text.Json;
using Meitou.Data.Fcs;

namespace MeitouBetterBuilding.Tests;

/// <summary>
/// The files the build carries: the Workshop identity (FCS updates item 3857485248 only with them), the licences and the versions.
/// </summary>
static class WorkshopTests
{
    const string Name = "MeitouBetterBuilding", WorkshopId = "3857485248";

    /// <summary>The .mod header version of the Workshop's 1.0.0; the project's must be one above it.</summary>
    const int PreviousVersion = 1;

    /// <summary>The mod's folder, above the runner or the working folder; the project file marks it.</summary>
    static string Root
    {
        get
        {
            foreach (string start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
                for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
                    if (File.Exists(Path.Combine(dir.FullName, Name + ".csproj"))) return dir.FullName;
            throw new DirectoryNotFoundException("the mod's folder");
        }
    }

    public static readonly (string Name, Action<Checks> Run)[] All =
    [
        ("the .mod: FCS type 17, no records, version raised by one, author kept, description credits and fixed claims", c =>
        {
            var file = FcsReader.ReadFile(Path.Combine(Root, Name + ".mod"));
            c.That(file.FileType == FcsFileType.V17, "type 17", file.FileType.ToString());
            c.That(file.Records.Count == 0, "no records");
            c.That(file.Version == PreviousVersion + 1, $"header version {PreviousVersion + 1}", file.Version.ToString());
            c.That(file.Author == "kayser195", "author kept", file.Author);
            string d = file.Description;
            c.That(d.Contains("Gyropilot2") && d.Contains("SCARaw") && d.Contains("CC BY-SA 4.0"), "credits and licence");
            c.That(d.Contains("Level farms on slopes (next start)"), "the restart note lists farm levelling");
            c.That(!d.Contains("expanded height ranges"), "no claim that gates and doors get height ranges");
            c.That(d.Contains("0.34") && d.Contains("0.35"), "says it runs on 0.34 and 0.35");
        }),
        ("the .info names this mod and its Workshop item, with a non-zero id; the picture is there", c =>
        {
            string info = File.ReadAllText(Path.Combine(Root, "_" + Name + ".info"));
            var id = System.Text.RegularExpressions.Regex.Match(info, @"<id>\s*(\d+)\s*</id>").Groups[1].Value;
            c.That(id == WorkshopId && id != "0", "id " + WorkshopId, id);
            c.That(info.Contains($"<mod>{Name}</mod>"), "mod name");
            c.That(new FileInfo(Path.Combine(Root, "_" + Name + ".img")).Length > 1000, "the picture is there");
        }),
        ("the licences are in the project and the project file carries them and the Workshop files", c =>
        {
            c.That(File.ReadAllText(Path.Combine(Root, "LICENSE")).StartsWith("Attribution-ShareAlike 4.0 International"), "LICENSE is CC BY-SA 4.0");
            string bbs = Path.Combine(Root, "licenses", "Better Building System - License.txt");
            c.That(File.Exists(bbs) && File.ReadAllText(bbs).Contains("SCARaw"), "SCARaw's licence file");
            string project = File.ReadAllText(Path.Combine(Root, Name + ".csproj"));
            foreach (string item in new[] { "_MeitouBetterBuilding.info", "_MeitouBetterBuilding.img", "MeitouBetterBuilding.mod", "LICENSE", "licenses/**" })
                c.That(project.Contains($"<None Include=\"{item}\" CopyToOutputDirectory=\"PreserveNewest\" />"), item + " copied when newer");
            c.That(project.Contains("CheckWorkshopInfo") && project.Contains("'$(_WorkshopId)' == '0'"), "the build checks the .info id");
        }),
        ("versions agree", c =>
        {
            using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "meitou.json")));
            string version = manifest.RootElement.GetProperty("version").GetString()!;
            c.That(version == "1.1.0", "meitou.json 1.1.0", version);
            c.That(manifest.RootElement.GetProperty("apiVersion").GetInt32() == 5, "API 5 kept (runs on 0.33.0)");
            c.That(File.ReadAllText(Path.Combine(Root, Name + ".csproj")).Contains("<Version>1.1.0</Version>"), "the project 1.1.0");
            c.That(typeof(BetterBuildingMod).Assembly.GetName().Version?.ToString(3) == "1.1.0", "the DLL 1.1.0",
                typeof(BetterBuildingMod).Assembly.GetName().Version?.ToString());
        }),
    ];
}
