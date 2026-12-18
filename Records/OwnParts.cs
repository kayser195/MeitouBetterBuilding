using Meitou.Data;
using Meitou.Data.Fcs;

namespace MeitouBetterBuilding.Records;

/// <summary>
/// Turns <c>affects footprint</c> off on a qualifying building's own parts (not its doors'). A part only qualifying buildings use is changed in
/// place; a part a building outside the rule also uses is cloned for this building (id <c>&lt;part&gt;@&lt;building&gt;</c>, the same on every
/// start), and the list holding it is pointed at the clone, so the other building keeps its footprint. A part is only cloned when something under
/// it needs the change, and the clones carry the same walk down.
/// </summary>
sealed class OwnParts(RecordEdits edits, Dictionary<string, List<string>> owners, IReadOnlySet<string> qualifying, IReadOnlySet<string> doorParts)
{
    /// <summary>
    /// Whether each part, or a part under it, needs the change: memo of <see cref="NeedsChange"/>.
    /// </summary>
    readonly Dictionary<string, bool> _needs = new(StringComparer.Ordinal);

    /// <summary>
    /// The parts already walked in place.
    /// </summary>
    readonly HashSet<string> _walked = new(StringComparer.Ordinal);

    /// <summary>
    /// The clones made so far, by their id.
    /// </summary>
    readonly HashSet<string> _clones = new(StringComparer.Ordinal);

    /// <summary>
    /// How many parts were turned off in place.
    /// </summary>
    public int TurnedOff { get; private set; }

    /// <summary>
    /// How many parts were cloned.
    /// </summary>
    public int Cloned => _clones.Count;

    /// <summary>
    /// The loaded data.
    /// </summary>
    GameDatabase Db => edits.Data;

    /// <summary>
    /// Changes the parts of qualifying <paramref name="building"/>.
    /// </summary>
    public void Building(GameRecord building)
    {
        var replacements = Walk(building, building.StringId, 0);
        if (replacements.Count > 0) edits.Repoint(building, replacements);
    }

    /// <summary>
    /// Changes the parts under loaded <paramref name="holder"/> for <paramref name="owner"/>; returns the clones its list must point at instead.
    /// </summary>
    Dictionary<string, string> Walk(GameRecord holder, string owner, int depth)
    {
        var replacements = new Dictionary<string, string>(StringComparer.Ordinal);
        if (depth > PartTree.MaxDepth) return replacements;

        foreach (var part in PartTree.Children(Db, holder))
        {
            if (doorParts.Contains(part.StringId) || !NeedsChange(part, depth)) continue;

            if (Shared(part)) replacements[part.StringId] = CloneFor(part, owner, depth);
            else InPlace(part, owner, depth);
        }
        return replacements;
    }

    /// <summary>
    /// Turns <paramref name="part"/> off where it is (once), and walks under it.
    /// </summary>
    void InPlace(GameRecord part, string owner, int depth)
    {
        if (!_walked.Add(part.StringId)) return;

        if (part.GetBool("affects footprint"))
        {
            edits.For(part.StringId).Bools["affects footprint"] = false;
            TurnedOff++;
        }

        var replacements = Walk(part, owner, depth + 1);
        if (replacements.Count > 0) edits.Repoint(part, replacements);
    }

    /// <summary>
    /// The id of <paramref name="part"/>'s clone for <paramref name="owner"/>: made, turned off and walked under on first use.
    /// </summary>
    string CloneFor(GameRecord part, string owner, int depth)
    {
        string id = part.StringId + "@" + owner;
        if (!_clones.Add(id)) return id;

        var clone = edits.Clone(part, id);
        if (part.GetBool("affects footprint")) clone.Bools["affects footprint"] = false;
        var replacements = Walk(part, owner, depth + 1);
        if (replacements.Count > 0) RecordEdits.Repoint(clone, replacements);
        return id;
    }

    /// <summary>
    /// Whether a building outside the rule also uses <paramref name="part"/>.
    /// </summary>
    bool Shared(GameRecord part) => owners.TryGetValue(part.StringId, out var users) && !users.TrueForAll(qualifying.Contains);

    /// <summary>
    /// Whether <paramref name="part"/> has <c>affects footprint</c>, or a part under it that is no door's part has it.
    /// </summary>
    bool NeedsChange(GameRecord part, int depth)
    {
        if (_needs.TryGetValue(part.StringId, out bool known)) return known;
        if (depth > PartTree.MaxDepth) return false;

        // Marked first, so a part listed under itself ends the walk.
        _needs[part.StringId] = false;
        bool needs = part.GetBool("affects footprint")
            || PartTree.Children(Db, part).Any(child => !doorParts.Contains(child.StringId) && NeedsChange(child, depth + 1));
        _needs[part.StringId] = needs;
        return needs;
    }
}
