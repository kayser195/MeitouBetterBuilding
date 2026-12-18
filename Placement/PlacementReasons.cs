using Meitou.Modding;

namespace MeitouBetterBuilding.Placement;

/// <summary>
/// The placement notice: why the rule lifted or kept a refusal, on the frame's notice line while
/// <see cref="BetterBuildingSettings.ExplainPlacement"/> is on. Build mode asks about every ghost each frame it moves (and every piece of a wall
/// line), so a notice is shown at most every <see cref="ChangedGapMs"/>, and the same notice again at most every <see cref="RepeatGapMs"/>.
/// </summary>
sealed class PlacementReasons(BetterBuildingSettings settings, Func<ModFrame?> frame)
{
    /// <summary>
    /// The least time between two different notices, in milliseconds.
    /// </summary>
    const long ChangedGapMs = 750;

    /// <summary>
    /// The least time before the same notice is shown again, in milliseconds.
    /// </summary>
    const long RepeatGapMs = 4000;

    /// <summary>
    /// The last notice shown.
    /// </summary>
    string? _last;

    /// <summary>
    /// When it was shown (<see cref="Environment.TickCount64"/>).
    /// </summary>
    long _shownAt = long.MinValue / 2;

    /// <summary>
    /// Whether notices are wanted now, so callers can skip building the text.
    /// </summary>
    public bool On => settings.ExplainPlacement;

    /// <summary>
    /// The rule kept a refusal, for <paramref name="why"/>.
    /// </summary>
    public void Blocked(string why) => Tell("Blocked: " + why);

    /// <summary>
    /// The rule lifted a refusal, for <paramref name="why"/>.
    /// </summary>
    public void Allowed(string why) => Tell("Allowed: " + why);

    /// <summary>
    /// Shows <paramref name="text"/> unless notices are off, there is no frame, or one was shown too recently.
    /// </summary>
    void Tell(string text)
    {
        if (!On || frame() is not { } f) return;

        long now = Environment.TickCount64;
        long gap = text == _last ? RepeatGapMs : ChangedGapMs;
        if (now - _shownAt < gap) return;

        _last = text;
        _shownAt = now;
        f.Notify(text);
    }
}
