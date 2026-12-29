namespace eQuantic.UI.Primitives;

/// <summary>
/// Style channels a <see cref="TransitionSpec"/> animates — combine freely (<c>Colors | Transform</c>).
/// <para>
/// The six members from <see cref="Colors"/> to <see cref="Size"/> are the families: every number a box glides belongs to
/// one of them, so <see cref="All"/> is the whole style surface, and a number added later joins a family and glides under
/// <see cref="All"/> from that day. <see cref="Corners"/> names a part of one, so it can be given a motion apart.
/// </para>
/// </summary>
[Flags]
public enum StyleChannels : byte
{
    None = 0,
    /// <summary>Background, border and content colors (the hover-tint channel).</summary>
    Colors = 1,
    Opacity = 2,
    Transform = 4,
    /// <summary>box-shadow — elevation swaps and glow hovers.</summary>
    Shadow = 8,
    /// <summary>Element blur and backdrop blur (the scrolled header's frosted veil).</summary>
    Filters = 16,
    /// <summary>The box's geometry: its width, height and caps (the panel morph), its corners, and a state's size
    /// (#2569).</summary>
    Size = 32,
    All = Colors | Opacity | Transform | Shadow | Filters | Size,
    /// <summary>The corners alone, a part of <see cref="Size"/> (#2728): an entry over <see cref="Size"/> or
    /// <see cref="All"/> covers them, and an entry over this covers nothing else.</summary>
    Corners = 64,
}
