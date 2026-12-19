namespace MeitouBetterBuilding;

/// <summary>
/// A preset of the placement switches (<see cref="Ui.ProfileSync"/>), shown as a list on the Mods page by these names.
/// </summary>
public enum BuildProfile
{
    /// <summary>
    /// The base game's slope and spacing checks, and no farm levelling (from the next start, like the sunken footprints).
    /// </summary>
    Strict,

    /// <summary>
    /// Slopeless, furniture that may touch inside its building, doorways kept clear, characters still blocking and gateways kept walkable.
    /// </summary>
    Balanced,

    /// <summary>
    /// The developer mode's freedom without opening it: no slope, overlap, doorway, character or gateway checks, and indoor-only furniture
    /// outside and outdoor-only buildings inside. Characters can get trapped and buildings can overlap.
    /// </summary>
    Freebuild,

    /// <summary>
    /// The switches as the player set them, matching no preset.
    /// </summary>
    Custom,
}
