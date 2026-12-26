using System.Text.Json.Serialization;

namespace eQuantic.UI.Primitives;

/// <summary>
/// Animates CHANGES to a box's style (spec S6): whenever a covered channel's value swaps — a hover
/// diff engaging, the scrolled variant kicking in, a re-render landing a different transform or
/// max-width — the change GLIDES over <see cref="DurationMs"/> along <see cref="Easing"/> instead
/// of snapping. The web writes CSS transitions; Photon runs the same glide on its frame clock.
/// <para>
/// One value holds a motion for each group of channels (#2728): its own, and the entries in
/// <see cref="Others"/>, written <c>first.And(next)</c>. A channel glides on the LAST entry that covers it
/// (<see cref="MotionOf"/>), so <c>TransitionSpec.All().And(TransitionSpec.Colors(15))</c> is one motion for
/// everything and another for the colours, and a channel no entry names changes at once. Every realizer asks
/// <see cref="MotionOf"/>: <see cref="Channels"/>, <see cref="DurationMs"/>, <see cref="DelayMs"/> and
/// <see cref="Easing"/> are the first entry's alone.
/// </para>
/// </summary>
public readonly record struct TransitionSpec(StyleChannels Channels, float DurationMs = Motion.BaseMs, float DelayMs = 0)
{
    /// <summary>The bezier the change follows; defaults to the spec §06 standard curve.</summary>
    public Curve Easing { get; init; } = Curve.Standard;

    /// <summary>The entries after this one, each with its own channels, duration, delay and curve, or null where there is
    /// one. None of them holds a list of its own: <see cref="And"/> is what adds one, and the wire reads them back.</summary>
    [JsonInclude]
    public IReadOnlyList<TransitionSpec>? Others
    {
        get => _others;
        private init => _others = Flattened(value);
    }

    private readonly IReadOnlyList<TransitionSpec>? _others;

    /// <summary>These entries followed by <paramref name="next"/>'s, so where both name a channel
    /// <paramref name="next"/>'s wins.</summary>
    public TransitionSpec And(TransitionSpec next) => this with { Others = [.. Others ?? [], next] };

    /// <summary>
    /// <paramref name="over"/>'s entries after <paramref name="under"/>'s: what a nearer layer states wins its channels
    /// and the farther one keeps the rest. Null when both are.
    /// </summary>
    public static TransitionSpec? Merge(TransitionSpec? under, TransitionSpec? over) =>
        under is not { } first ? over : over is { } next ? first.And(next) : first;

    /// <summary>
    /// The motion <paramref name="channel"/> glides on: the last entry that covers it, as a spec of that one entry, or
    /// null when none does and it changes at once. An entry over <see cref="StyleChannels.Size"/> covers
    /// <see cref="StyleChannels.Corners"/> too, which are a part of it, and one over the corners covers nothing else.
    /// </summary>
    public TransitionSpec? MotionOf(StyleChannels channel)
    {
        var covering = channel == StyleChannels.Corners ? StyleChannels.Corners | StyleChannels.Size : channel;
        if (Others is { } others)
        {
            for (var i = others.Count - 1; i >= 0; i--)
                if ((others[i].Channels & covering) != 0) return others[i];
        }
        return (Channels & covering) != 0 ? this with { Others = null } : null;
    }

    /// <summary>An entry of no time: <paramref name="channels"/> change at once, said on purpose (Flutter's
    /// <c>AnimationStyle.noAnimation</c>).</summary>
    public static TransitionSpec Snap(StyleChannels channels = StyleChannels.All) => new(channels, 0);

    /// <summary>
    /// A NAMED motion role applied to channels — <c>TransitionSpec.Of(StyleChannels.Colors,
    /// Motion.Press)</c>. Prefer this to a hand-picked number: the role carries both the duration
    /// AND the curve the spec pairs with it, so authors never land off the 100/200/300 scale.
    /// </summary>
    public static TransitionSpec Of(StyleChannels channels, MotionSpec motion) =>
        new(channels, motion.DurationMs) { Easing = motion.Curve };

    /// <summary>Color-only glide — the ubiquitous hover-tint transition (spec §06: fast feedback).</summary>
    public static TransitionSpec Colors(float durationMs = Motion.FastMs) => new(StyleChannels.Colors, durationMs);

    /// <summary>Everything glides — state swaps that recolor, move and re-shadow at once.</summary>
    public static TransitionSpec All(float durationMs = Motion.BaseMs) => new(StyleChannels.All, durationMs);

    /// <summary>Two transitions are equal when they hold the same entries in the same order.</summary>
    public bool Equals(TransitionSpec other)
    {
        if (Channels != other.Channels || DurationMs != other.DurationMs || DelayMs != other.DelayMs || Easing != other.Easing
            || Others?.Count != other.Others?.Count)
            return false;
        if (Others is { } others)
        {
            for (var i = 0; i < others.Count; i++)
                if (!others[i].Equals(other.Others![i])) return false;
        }
        return true;
    }

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Channels, DurationMs, DelayMs, Easing, Others?.Count ?? 0);

    private static IReadOnlyList<TransitionSpec>? Flattened(IReadOnlyList<TransitionSpec>? entries)
    {
        if (entries is not { Count: > 0 }) return null;
        var flat = new List<TransitionSpec>(entries.Count);
        foreach (var entry in entries)
        {
            flat.Add(entry with { Others = null });
            if (entry.Others is { } nested) flat.AddRange(nested);
        }
        return flat;
    }
}
