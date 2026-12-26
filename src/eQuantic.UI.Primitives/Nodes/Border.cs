namespace eQuantic.UI.Primitives;

/// <summary>
/// A box's border as its author states it (#712): four <see cref="BorderSide"/>s, start, top, end and bottom, each a
/// width, a colour and a line, the start and the end following the reading direction as <see cref="EdgeInsets"/> do.
/// <code>
/// Border = new Border(1, theme.Border)                                 // every side, solid
/// Border = new Border(1, theme.BorderStrong, BorderLine.Dashed)        // an uploader's drop zone
/// Border = Border.Only(BorderSides.Bottom, 1, theme.Border)            // a rule under a header
/// Border = new Border(stroke, stroke, stroke, accessible)              // four sides of their own
/// </code>
/// <para>
/// The band a border fills is CSS's: between the box's rounded rectangle and the one inside it, inset by each side's
/// width, each corner's radius less the two widths that meet there, so a side that meets no side runs out to nothing
/// around the corner, and two colours meet on the line from the box's corner to the inner one.
/// </para>
/// <para>
/// By default it sits inside the box's edge and the box keeps its content out of it (<see cref="Room"/>).
/// <see cref="Align"/> moves it onto or outside the edge, and <see cref="Overlay"/> draws it over the box and its
/// content, taking no room. Both ask for four sides alike.
/// </para>
/// </summary>
public readonly record struct Border
{
    private readonly BorderSide _start;

    // The other three, only when they differ from the start: a border with four sides alike allocates nothing, and a
    // BoxStyle, which every box carries each frame, holds one side's worth of bytes.
    private readonly Rest? _rest;

    private readonly BorderAlign _align;
    private readonly bool _overlay;
    private readonly bool _cutout;

    /// <summary>A solid border of <paramref name="width"/> on every side, in one colour.</summary>
    /// <param name="width">The width of each side, zero or more.</param>
    /// <param name="color">The colour of each side.</param>
    public Border(float width, ColorToken color)
        : this(width, color, BorderLine.Solid)
    {
    }

    /// <summary>A border of <paramref name="width"/> on every side, in one colour and one line.</summary>
    /// <param name="width">The width of each side, zero or more.</param>
    /// <param name="color">The colour of each side.</param>
    /// <param name="line">The line of each side.</param>
    public Border(float width, ColorToken color, BorderLine line)
    {
        _start = new BorderSide(width, color, line);
        _rest = null;
        _align = BorderAlign.Inside;
        _overlay = false;
        _cutout = false;
    }

    /// <summary>A border of four sides, in the order <see cref="EdgeInsets"/> takes its four.</summary>
    [System.Text.Json.Serialization.JsonConstructor]
    public Border(BorderSide start, BorderSide top, BorderSide end, BorderSide bottom)
    {
        _start = start;
        _rest = top == start && end == start && bottom == start ? null : new Rest(top, end, bottom);
        _align = BorderAlign.Inside;
        _overlay = false;
        _cutout = false;
    }

    /// <summary>A border on <paramref name="sides"/> alone, the others none.</summary>
    /// <param name="sides">The sides that are drawn.</param>
    /// <param name="width">The width of each drawn side.</param>
    /// <param name="color">The colour of each drawn side.</param>
    /// <param name="line">The line of each drawn side.</param>
    public static Border Only(BorderSides sides, float width, ColorToken color, BorderLine line = BorderLine.Solid)
    {
        var side = width == 0 ? default : new BorderSide(width, color, line);
        return new Border(
            (sides & BorderSides.Start) != 0 ? side : default,
            (sides & BorderSides.Top) != 0 ? side : default,
            (sides & BorderSides.End) != 0 ? side : default,
            (sides & BorderSides.Bottom) != 0 ? side : default);
    }

    /// <summary>The side the reading direction starts at.</summary>
    public BorderSide Start => _start;

    /// <summary>The top side.</summary>
    public BorderSide Top => _rest?.Top ?? _start;

    /// <summary>The side the reading direction ends at.</summary>
    public BorderSide End => _rest?.End ?? _start;

    /// <summary>The bottom side.</summary>
    public BorderSide Bottom => _rest?.Bottom ?? _start;

    /// <summary>Where the border sits against the box's edge. Anything but <see cref="BorderAlign.Inside"/> asks for
    /// four sides alike.</summary>
    /// <exception cref="ArgumentException">Sides that differ, naming <c>Align</c>.</exception>
    public BorderAlign Align
    {
        get => _align;
        init
        {
            if (value != BorderAlign.Inside && !IsUniform)
                throw new ArgumentException(
                    "A border centred on its box's edge or outside it has four sides alike: state one width, colour and line.",
                    nameof(Align));
            _align = value;
        }
    }

    /// <summary>Whether the border is drawn over the box and its content, taking no room: Compose's border, and a design
    /// tool's stroke. Asks for four sides alike.</summary>
    /// <exception cref="ArgumentException">Sides that differ, naming <c>Overlay</c>.</exception>
    public bool Overlay
    {
        get => _overlay;
        init
        {
            if (value && !IsUniform)
                throw new ArgumentException(
                    "A border drawn over its box has four sides alike: state one width, colour and line.", nameof(Overlay));
            _overlay = value;
        }
    }

    /// <summary>
    /// Whether the border makes way for a child that sits on it (#3011): a <see cref="BorderCutout"/> the box claims.
    /// The top side is left undrawn where the child's laid out rectangle starts above its inner edge, and the bottom
    /// side where it ends below its inner edge, along the rectangle grown by the node's padding. A box that states it
    /// and claims no <see cref="BorderCutout"/> is refused.
    /// </summary>
    public bool Cutout
    {
        get => _cutout;
        init => _cutout = value;
    }

    /// <summary>Whether the four sides are alike.</summary>
    public bool IsUniform => _rest is null;

    /// <summary>Whether no side has a width, so there is nothing to draw.</summary>
    public bool IsNone => Start.IsNone && Top.IsNone && End.IsNone && Bottom.IsNone;

    /// <summary>
    /// What the box keeps between its edge and its padding for this border: the part of each side inside the edge, all
    /// of it for <see cref="BorderAlign.Inside"/>, half for <see cref="BorderAlign.Center"/>, none for
    /// <see cref="BorderAlign.Outside"/> or an <see cref="Overlay"/>.
    /// </summary>
    public EdgeInsets Room
    {
        get
        {
            var inside = _overlay ? 0 : _align switch { BorderAlign.Center => 0.5f, BorderAlign.Outside => 0f, _ => 1f };
            return new EdgeInsets(Start.Width * inside, Top.Width * inside, End.Width * inside, Bottom.Width * inside);
        }
    }

    /// <summary>The same border in <paramref name="color"/>: what a state that recolours one writes. A side with no
    /// width stays none.</summary>
    public Border WithColor(ColorToken color)
    {
        BorderSide In(BorderSide side) => side.IsNone ? side : side with { Color = color };
        var recoloured = new Border(In(Start), In(Top), In(End), In(Bottom));
        return recoloured with { Align = _align, Overlay = _overlay, Cutout = _cutout };
    }

    /// <summary>The four sides, in the order the four-argument constructor takes them.</summary>
    public void Deconstruct(out BorderSide start, out BorderSide top, out BorderSide end, out BorderSide bottom)
    {
        start = Start;
        top = Top;
        end = End;
        bottom = Bottom;
    }

    private sealed record Rest(BorderSide Top, BorderSide End, BorderSide Bottom);
}
