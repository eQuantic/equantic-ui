namespace eQuantic.UI.Primitives;

/// <summary>
/// A border a part of a component states (#712): <see cref="Border"/> with its sides' colours as
/// <see cref="ThemeColor"/>s, so a recipe names a role and a theme that recolours the role recolours the border.
/// <see cref="Border"/> converts to one, a literal.
/// <code>
/// Border = new ThemeBorder(1, ColorRole.BorderStrong)                  // an outline in a role
/// Border = new ThemeBorder(1, ColorRole.Border) { Overlay = true }     // Material's outline, taking no room
/// Border = new Border(2, brand)                                        // a literal
/// </code>
/// <para>
/// <see cref="Resolve(IAppTheme, Variant)"/> answers the <see cref="Border"/> a box takes, where the component builds
/// (<see cref="PartStyle.ApplyTo"/>), so no node ever holds a <c>ThemeBorder</c> and no realizer learns of a role. A look
/// merged over another replaces its border whole. It says nothing of a gap (<see cref="Border.Cutout"/>, #3011): the box
/// states one, and keeps it under every border a look gives it.
/// </para>
/// </summary>
public readonly record struct ThemeBorder
{
    private readonly BorderAlign _align;
    private readonly bool _overlay;

    /// <summary>A solid border of <paramref name="width"/> on every side, in one colour.</summary>
    public ThemeBorder(float width, ThemeColor color)
        : this(width, color, BorderLine.Solid)
    {
    }

    /// <summary>A border of <paramref name="width"/> on every side, in one colour and one line.</summary>
    public ThemeBorder(float width, ThemeColor color, BorderLine line)
    {
        Start = Top = End = Bottom = new ThemeBorderSide(width, color, line);
        _align = BorderAlign.Inside;
        _overlay = false;
    }

    /// <summary>A border of four sides, in the order <see cref="Border"/> takes them.</summary>
    [System.Text.Json.Serialization.JsonConstructor]
    public ThemeBorder(ThemeBorderSide start, ThemeBorderSide top, ThemeBorderSide end, ThemeBorderSide bottom)
    {
        Start = start;
        Top = top;
        End = end;
        Bottom = bottom;
        _align = BorderAlign.Inside;
        _overlay = false;
    }

    /// <summary><see cref="Border.Start"/>.</summary>
    public ThemeBorderSide Start { get; }

    /// <summary><see cref="Border.Top"/>.</summary>
    public ThemeBorderSide Top { get; }

    /// <summary><see cref="Border.End"/>.</summary>
    public ThemeBorderSide End { get; }

    /// <summary><see cref="Border.Bottom"/>.</summary>
    public ThemeBorderSide Bottom { get; }

    /// <summary>The four sides, as <see cref="Border"/> deconstructs into its own.</summary>
    public void Deconstruct(out ThemeBorderSide start, out ThemeBorderSide top, out ThemeBorderSide end, out ThemeBorderSide bottom)
    {
        start = Start;
        top = Top;
        end = End;
        bottom = Bottom;
    }

    /// <summary><see cref="Border.Align"/>.</summary>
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

    /// <summary><see cref="Border.Overlay"/>.</summary>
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

    /// <summary><see cref="Border.IsUniform"/>.</summary>
    public bool IsUniform => Top == Start && End == Start && Bottom == Start;

    /// <summary><see cref="Border.IsNone"/>.</summary>
    public bool IsNone => Start.IsNone && Top.IsNone && End.IsNone && Bottom.IsNone;

    /// <summary>A literal: a border whose colours the theme does not answer.</summary>
    /// <exception cref="ArgumentException">A border that states a <see cref="Border.Cutout"/>, which is the box's to state,
    /// naming <c>border</c>.</exception>
    public static implicit operator ThemeBorder(Border border) => border.Cutout
        ? throw new ArgumentException(
            "A look's border states no gap: the box it is laid over states Border.Cutout, and keeps it under any border a look gives it.",
            nameof(border))
        : new ThemeBorder(border.Start, border.Top, border.End, border.Bottom) with
        {
            Align = border.Align,
            Overlay = border.Overlay,
        };

    /// <summary>The border this is under <paramref name="theme"/>, for a part drawn in <paramref name="variant"/>: each
    /// side resolved (<see cref="ThemeBorderSide.Resolve"/>), where it sits as stated.</summary>
    public Border Resolve(IAppTheme theme, Variant variant = Variant.Primary) =>
        new Border(Start.Resolve(theme, variant), Top.Resolve(theme, variant), End.Resolve(theme, variant),
            Bottom.Resolve(theme, variant)) with
        {
            Align = _align,
            Overlay = _overlay,
        };

    /// <summary>
    /// This border with every side that has a width at <paramref name="width"/>: how a size states how wide the outline of a
    /// control's kind is drawn (<see cref="ControlsTheme.OutlineWidth"/>). A side with no width keeps none, and where the
    /// border sits is as it was.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A width below zero or not a number, naming <c>Width</c>.</exception>
    public ThemeBorder WithWidth(float width) =>
        new ThemeBorder(Start.WithWidth(width), Top.WithWidth(width), End.WithWidth(width), Bottom.WithWidth(width)) with
        {
            Align = _align,
            Overlay = _overlay,
        };

    /// <summary>Each side's colour at <paramref name="opacity"/>: how a disabled part with no look of its own is dimmed.</summary>
    internal ThemeBorder WithOpacity(float opacity) =>
        new ThemeBorder(Start.WithOpacity(opacity), Top.WithOpacity(opacity), End.WithOpacity(opacity),
            Bottom.WithOpacity(opacity)) with
        {
            Align = _align,
            Overlay = _overlay,
        };
}
