namespace MeitouBetterBuilding;

/// <summary>
/// A preset of the placement switches (<see cref="Ui.ProfileSync"/>), shown as a list on the Mods page by these names.
/// </summary>
public enum BuildProfile
{
    /// <summary>
    /// The base game's slope and spacing checks; only the startup farm-levelling change stays.
    /// </summary>
    Strict,

    /// <summary>
    /// Slopeless, furniture that may touch inside its building, doorways kept clear and characters still blocking.
    /// </summary>
    Balanced,

    /// <summary>
    /// The developer mode's freedom without opening it: no slope, overlap, doorway or character checks.
    /// </summary>
    Freebuild,

    /// <summary>
    /// The switches as the player set them, matching no preset.
    /// </summary>
    Custom,
}
