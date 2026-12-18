using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Modding;

namespace MeitouBetterBuilding.Records;

/// <summary>
/// The data pass's changes, queued on the <see cref="ModDataContext"/> as a <c>.mod</c> file's records (docs/modding.md "Data phase"): one value
/// change per record, clones of loaded records, and <c>parts</c> lists pointed at those clones without changing their order.
/// </summary>
sealed class RecordEdits(ModDataContext context)
{
    /// <summary>
    /// The value changes queued so far, by string id.
    /// </summary>
    readonly Dictionary<string, FcsRecord> _queued = new(StringComparer.Ordinal);

    /// <summary>
    /// The loaded data the changes are made against.
    /// </summary>
    public GameDatabase Data => context.Data;

    /// <summary>
    /// The value change of loaded record <paramref name="id"/>, queued on first use.
    /// </summary>
    public FcsRecord For(string id)
    {
        if (!_queued.TryGetValue(id, out var edit)) _queued[id] = edit = context.Edit(id);
        return edit;
    }

    /// <summary>
    /// A new record <paramref name="id"/> holding every value, reference list and instance of <paramref name="source"/>, queued to be added.
    /// </summary>
    public FcsRecord Clone(GameRecord source, string id)
    {
        var from = source.ToFcsRecord();
        var copy = context.Add(id, source.Type, source.Name);

        foreach (var (key, value) in from.Bools) copy.Bools[key] = value;
        foreach (var (key, value) in from.Floats) copy.Floats[key] = value;
        foreach (var (key, value) in from.Ints) copy.Ints[key] = value;
        foreach (var (key, value) in from.Vector3S) copy.Vector3S[key] = value;
        foreach (var (key, value) in from.Vector4S) copy.Vector4S[key] = value;
        foreach (var (key, value) in from.Strings) copy.Strings[key] = value;
        foreach (var (key, value) in from.Filenames) copy.Filenames[key] = value;
        foreach (var (list, targets) in from.References) copy.References[list] = [.. targets];
        copy.Instances.AddRange(from.Instances);
        return copy;
    }

    /// <summary>
    /// Points loaded record <paramref name="holder"/>'s <c>parts</c> entries at other targets (<paramref name="replacements"/>: old target to new),
    /// keeping their values and the list's order: the order decides the game's part draws (WorldObjectLayout.ChooseParts). The merge appends a
    /// new target at the end, so two changes are queued: the first takes out every entry from the first replaced one on, the second adds them back
    /// in order, the replaced ones by their new targets.
    /// </summary>
    public void Repoint(GameRecord holder, IReadOnlyDictionary<string, string> replacements)
    {
        var entries = holder.GetReferences("parts");
        int first = IndexOfFirst(entries, replacements);
        if (first < 0) return;

        var tail = entries.Skip(first).ToList();
        context.Edit(holder.StringId).References["parts"] = [.. tail.Select(e => FcsReference.Removed(e.TargetStringId))];
        context.Edit(holder.StringId).References["parts"] = [.. tail.Select(e => Moved(e, replacements))];
    }

    /// <summary>
    /// Points clone <paramref name="holder"/>'s own <c>parts</c> list at other targets, in place (the clone is new, so its list is written whole).
    /// </summary>
    public static void Repoint(FcsRecord holder, IReadOnlyDictionary<string, string> replacements)
    {
        if (!holder.References.TryGetValue("parts", out var entries)) return;

        holder.References["parts"] = [.. entries.Select(e => e with { TargetStringId = replacements.GetValueOrDefault(e.TargetStringId, e.TargetStringId) })];
    }

    /// <summary>
    /// The index of the first entry that has a replacement, or -1.
    /// </summary>
    static int IndexOfFirst(IReadOnlyList<GameReference> entries, IReadOnlyDictionary<string, string> replacements)
    {
        for (int i = 0; i < entries.Count; i++)
            if (replacements.ContainsKey(entries[i].TargetStringId)) return i;
        return -1;
    }

    /// <summary>
    /// An entry with its values, pointed at its replacement when it has one.
    /// </summary>
    static FcsReference Moved(GameReference entry, IReadOnlyDictionary<string, string> replacements)
    {
        string target = replacements.GetValueOrDefault(entry.TargetStringId, entry.TargetStringId);
        var v = entry.Values;
        return new FcsReference(target, v.Value0, v.Value1, v.Value2);
    }
}
