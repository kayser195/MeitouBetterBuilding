using Meitou.Modding;

namespace MeitouBetterBuilding.Ui;

/// <summary>
/// Finds the original Slopeless and Better Building System data mods in the loaded files (<c>GameDatabase.Files</c>: a mod by its
/// <c>mods.cfg</c> name, <c>&lt;stem&gt;.mod</c>). Their fixed record changes would be merged with this mod's on the same buildings (and Better
/// Building System's own records added), so the player is told to disable them: a warning in the log at start, and a notice each time a world is
/// entered.
/// </summary>
sealed class OriginalMods
{
    /// <summary>
    /// The originals' file names.
    /// </summary>
    static readonly string[] Originals = ["Slopeless.mod", "Better Building System.mod"];

    /// <summary>
    /// The notice for the loaded originals, or null when none is loaded.
    /// </summary>
    readonly string? _notice;

    /// <summary>
    /// Whether the notice was shown since the title screen was last open.
    /// </summary>
    bool _shown;

    /// <summary>
    /// Looks for the originals among <paramref name="loaded"/> and logs a warning through <paramref name="log"/> for each.
    /// </summary>
    public OriginalMods(IEnumerable<string> loaded, Action<string> log)
    {
        var found = Originals.Where(o => loaded.Contains(o, StringComparer.OrdinalIgnoreCase)).ToList();
        foreach (string file in found)
            log($"WARNING: the original {file} is enabled too. Its fixed record changes conflict with this mod's: disable it in the launcher.");

        if (found.Count > 0) _notice = "MeitouBetterBuilding: disable " + string.Join(" and ", found) + " in the launcher to avoid conflicts.";
    }

    /// <summary>
    /// Once a frame: shows the notice on the first frame of each world.
    /// </summary>
    public void Frame(ModFrame frame)
    {
        if (_notice is null) return;
        if (frame.TitleOpen)
        {
            _shown = false;
            return;
        }

        if (_shown) return;

        _shown = true;
        frame.Notify(_notice, error: true);
    }
}
