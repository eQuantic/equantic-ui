using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// What each channel of one element glides on, as its <c>transition</c> list reads it (#2728): the timing of the entry
/// its resting transition has for the channel, or, for a channel a state states a motion for, the custom property the
/// element declares at rest and each such state declares again (#3012). The cascade then answers which state's motion a
/// channel takes, as it answers every other member of a state. The TypeScript twin is <c>GlideTimings</c>.
/// </summary>
/// <param name="Rest">The element's own transition.</param>
/// <param name="States">The channels its states state a motion for.</param>
internal readonly record struct GlideTimings(TransitionSpec? Rest, StyleChannels States)
{
    /// <summary>Every channel a list reads on its own, each with the custom property a state's motion is written as.</summary>
    public static readonly (StyleChannels Channel, string Variable)[] Channels =
    [
        (StyleChannels.Colors, "--eq-glide-colors"),
        (StyleChannels.Opacity, "--eq-glide-opacity"),
        (StyleChannels.Transform, "--eq-glide-transform"),
        (StyleChannels.Shadow, "--eq-glide-shadow"),
        (StyleChannels.Filters, "--eq-glide-filters"),
        (StyleChannels.Size, "--eq-glide-size"),
        (StyleChannels.Corners, "--eq-glide-corners"),
    ];

    /// <summary>Whether anything of the element glides, at rest or into a state.</summary>
    public bool Moves => Rest is not null || States != StyleChannels.None;

    /// <summary>The channels <paramref name="states"/> state a motion for; one that is null states none.</summary>
    public static StyleChannels NamedBy(params ReadOnlySpan<StyleDiff?> states)
    {
        var named = StyleChannels.None;
        foreach (var state in states)
        {
            if (state?.Transition is not { } motion) continue;
            foreach (var (channel, _) in Channels)
                if (motion.MotionOf(channel) is not null) named |= channel;
        }
        return named;
    }

    /// <summary>What the list writes after a property of <paramref name="channel"/>, or null where it leaves the property
    /// out.</summary>
    public string? Of(StyleChannels channel)
    {
        if ((States & channel) == 0) return TokenCss.Timing(Rest, channel);
        foreach (var (named, variable) in Channels)
            if (named == channel) return $"var({variable})";
        return null;
    }

    /// <summary>The custom properties the element declares at rest, for the channels its states name: the resting timing,
    /// and no time where it does not glide the channel.</summary>
    public IEnumerable<(string Property, string Value)> Declarations()
    {
        foreach (var (channel, variable) in Channels)
            if ((States & channel) != 0) yield return (variable, TokenCss.Timing(Rest, channel) ?? "0s");
    }

    /// <summary>The custom properties a state's rule declares, for the channels its motion names.</summary>
    public static IEnumerable<(string Property, string Value)> Declarations(TransitionSpec motion)
    {
        foreach (var (channel, variable) in Channels)
            if (motion.MotionOf(channel) is not null) yield return (variable, TokenCss.Timing(motion, channel) ?? "0s");
    }
}
