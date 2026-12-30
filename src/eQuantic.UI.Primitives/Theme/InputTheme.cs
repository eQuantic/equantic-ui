namespace eQuantic.UI.Primitives;

/// <summary>
/// The slot of the fields (<c>docs/ELEMENT-TREE-PLAN.md</c> §3.10, #815): the field every <c>Field</c> draws, around a
/// text input, a search field or a picker's closed field, every member OPTIONAL and laid over <see cref="Default"/>'s.
/// A field's look is a set of part looks, <see cref="FieldParts"/>, at rest, with the sets laid over it while the field
/// has an error or is read-only; a part's hover, focus, press, disabled and populated looks are its own diffs. A search
/// field, a picker's closed field and an upload's area are each a record laid over this one.
/// <para>
/// <em>How does Flutter solve it?</em> <c>InputDecorationTheme</c>: borders, paddings and label styles, a member per state
/// (<c>enabledBorder</c>, <c>focusedBorder</c>, <c>errorBorder</c>...). Here a state is a diff of a part and a condition is
/// a set of parts, so a language states every combination its author does with no member per combination.
/// </para>
/// </summary>
public sealed record InputTheme
{
    /// <summary>A ladder for fields alone: the height per size, and what a size lays over the container.</summary>
    public ControlsTheme? Controls { get; init; }

    /// <summary>Where the label sits (<see cref="Primitives.LabelPlacement.Above"/>).</summary>
    public LabelPlacement? LabelPlacement { get; init; }

    /// <summary>Whether a label inside or cut out stays raised at rest, which shows the placeholder and the affixes of an
    /// empty field (Compose's <c>isAlwaysMinimized</c>).</summary>
    public bool? LabelAlwaysRaised { get; init; }

    /// <summary>The parts at rest.</summary>
    public FieldParts? Rest { get; init; }

    /// <summary>What is laid over <see cref="Rest"/> while the field has an error.</summary>
    public FieldParts? Error { get; init; }

    /// <summary>What is laid over <see cref="Rest"/> while the field is read-only.</summary>
    public FieldParts? ReadOnly { get; init; }

    /// <summary>Laid over this record for a search field.</summary>
    public InputTheme? Search { get; init; }

    /// <summary>Laid over this record for a picker's closed field, a select's or a time's.</summary>
    public InputTheme? Picker { get; init; }

    /// <summary>Laid over this record for a <c>FileUpload</c>'s area, which takes its fill, border and corners from the
    /// container it states.</summary>
    public InputTheme? Upload { get; init; }

    /// <summary>The gap between the row's parts.</summary>
    public float? Gap { get; init; }

    /// <summary>How far a leading or a trailing part stands from the container's edge. Null keeps the container's padding
    /// there, as an end with no part does, and so does a padding a nearer layer states for the container.</summary>
    public float? IconInset { get; init; }

    /// <summary>Above: the gap between the label and the container.</summary>
    public float? LabelGap { get; init; }

    /// <summary>The gap between the container and the supporting line.</summary>
    public float? SupportingGap { get; init; }

    /// <summary>Cut out: how far the gap in the border reaches past each end of the label.</summary>
    public float? CutoutPadding { get; init; }

    /// <summary>The container's padding when a label inside or cut out is not drawn. Null keeps the container's, and the sides
    /// a nearer layer states for the container beat it.</summary>
    public EdgeInsets? UnlabelledPadding { get; init; }

    /// <summary>The container's padding when the field holds several lines. Null keeps the container's sides, and the top
    /// and the bottom a field of one line keeps around its line. The sides a nearer layer states for the container beat
    /// it.</summary>
    public EdgeInsets? MultilinePadding { get; init; }

    /// <summary>Where a leading and a trailing part stand beside several lines: <see cref="CrossAlign.Start"/> beside the
    /// first, as a field of one line has them, and <see cref="CrossAlign.Center"/> in the middle of them all. Null is the
    /// first. A prefix and a suffix are always on the first.</summary>
    public CrossAlign? MultilineAlign { get; init; }

    /// <summary>The elevation of a picker's open panel (2).</summary>
    public int? PanelElevation { get; init; }

    /// <summary>The border colour of a picker's open panel (<see cref="IAppTheme.Border"/>).</summary>
    public ColorToken? PanelBorderColor { get; init; }

    /// <summary>The height of a row of a picker's open panel (the field's own height).</summary>
    public float? PanelRowHeight { get; init; }

    /// <summary>
    /// The SDK's own fields (spec B9, B10), what a theme that states nothing draws, from that theme's roles: the label
    /// above in the label role; a surface with a 1dp strong border and the medium corner, 2dp in the primary while focused
    /// and in the destructive colour on an error; muted affixes and a muted line under it; a search pill on the subtle
    /// surface; a picker's padding and gap; an upload area of the subtle surface at large corners.
    /// </summary>
    public static InputTheme Default { get; } = Recipes();

    private static InputTheme Recipes()
    {
        // A part that states an empty disabled diff is drawn as at rest, where one that states none is dimmed.
        var kept = new PartDiff();
        var primary = ThemeColor.Of(ColorRole.Base, Variant.Primary);
        var destructive = ThemeColor.Of(ColorRole.Base, Variant.Destructive);
        var none = new ThemeBorder(0, ColorRole.BorderStrong);
        var affix = new PartStyle { Role = TypeRole.BodyL, Foreground = ColorRole.TextMuted, Disabled = kept };
        var line = new PartStyle { Role = TypeRole.Caption, Foreground = ColorRole.TextMuted, Disabled = kept };
        var chevron = new PartStyle { Foreground = ColorRole.TextSecondary, IconSize = IconSize.Sm, Disabled = kept };
        return new InputTheme
        {
            LabelPlacement = Primitives.LabelPlacement.Above,
            Gap = 10,
            LabelGap = 6,
            SupportingGap = 5,
            CutoutPadding = 4,
            PanelElevation = 2,
            Rest = new FieldParts
            {
                Container = new PartStyle
                {
                    Background = ColorRole.Surface,
                    Border = new ThemeBorder(1, ColorRole.BorderStrong),
                    Shape = ShapeScale.Medium,
                    Padding = EdgeInsets.Symmetric(14, 0),
                    // The ink of what the row holds that states none, a trailing button's among them.
                    Foreground = ColorRole.TextPrimary,
                    Focus = new PartDiff { Border = new ThemeBorder(2, primary) },
                    Disabled = new PartDiff { Background = ColorRole.SurfaceSubtle },
                },
                Label = new PartStyle { Role = TypeRole.Label, Foreground = ColorRole.TextSecondary, Disabled = kept },
                Input = new PartStyle { Role = TypeRole.BodyL, Foreground = ColorRole.TextPrimary, Disabled = kept },
                Placeholder = new PartStyle { Role = TypeRole.BodyL, Foreground = ColorRole.Placeholder, Disabled = kept },
                Prefix = affix,
                Suffix = affix,
                Leading = new PartStyle { Foreground = ColorRole.TextMuted, IconSize = IconSize.Dense, Disabled = kept },
                Supporting = line,
                Counter = line,
            },
            Error = new FieldParts
            {
                Container = new PartStyle
                {
                    Border = new ThemeBorder(1, destructive),
                    Focus = new PartDiff { Border = new ThemeBorder(2, destructive) },
                },
                Supporting = new PartStyle { Foreground = destructive },
            },
            Search = new InputTheme
            {
                Rest = new FieldParts
                {
                    // A pill with no border, at rest and focused.
                    Container = new PartStyle
                    {
                        Background = ColorRole.SurfaceSubtle,
                        Border = none,
                        Shape = ShapeScale.Full,
                        Focus = new PartDiff { Border = none },
                    },
                    Input = new PartStyle { Role = TypeRole.BodyM },
                    Placeholder = new PartStyle { Role = TypeRole.BodyM },
                    // B10: the clear button, a circle in the pill's end, hovering between the fill and the border.
                    Trailing = new PartStyle
                    {
                        Foreground = ColorRole.TextMuted,
                        IconSize = IconSize.Dense,
                        Shape = ShapeScale.Full,
                        Hover = new PartDiff { Background = ThemeColor.Of(ColorRole.SurfaceSubtle, Variant.Primary).MidpointWith(ColorRole.Border) },
                        Pressed = new PartDiff { Background = ColorRole.Border },
                    },
                },
            },
            Picker = new InputTheme
            {
                Gap = Space.S2,
                Rest = new FieldParts
                {
                    Container = new PartStyle
                    {
                        Padding = EdgeInsets.Symmetric(Space.S3, 0),
                        // A picker's field takes the accent under the pointer and keeps its border under the keyboard.
                        Hover = new PartDiff { Border = new ThemeBorder(1, primary) },
                        Focus = new PartDiff { Border = new ThemeBorder(1, ColorRole.BorderStrong) },
                        Disabled = new PartDiff { Background = ColorRole.Surface, Opacity = 0.38f },
                    },
                    Input = new PartStyle { Role = TypeRole.BodyM },
                    Placeholder = new PartStyle { Role = TypeRole.BodyM, Foreground = ColorRole.TextMuted },
                    Trailing = chevron,
                },
            },
            // The upload area keeps the fields' corners.
            Upload = new InputTheme
            {
                Rest = new FieldParts { Container = new PartStyle { Background = ColorRole.SurfaceSubtle } },
            },
        };
    }

    /// <summary>
    /// <paramref name="over"/>'s members laid over <paramref name="under"/>'s: what <paramref name="over"/>
    /// names wins, what it leaves null is <paramref name="under"/>'s, a nested slot merged the same way. Null
    /// when both are. It is how <see cref="AppThemeExtensions.With"/> lays a slot over a theme's.
    /// </summary>
    public static InputTheme? Merge(InputTheme? under, InputTheme? over) =>
        under is null ? over : over is null ? under : new InputTheme
        {
            Controls = ControlsTheme.Merge(under.Controls, over.Controls),
            LabelPlacement = over.LabelPlacement ?? under.LabelPlacement,
            LabelAlwaysRaised = over.LabelAlwaysRaised ?? under.LabelAlwaysRaised,
            Rest = FieldParts.Merge(under.Rest, over.Rest),
            Error = FieldParts.Merge(under.Error, over.Error),
            ReadOnly = FieldParts.Merge(under.ReadOnly, over.ReadOnly),
            Search = Merge(under.Search, over.Search),
            Picker = Merge(under.Picker, over.Picker),
            Upload = Merge(under.Upload, over.Upload),
            Gap = over.Gap ?? under.Gap,
            IconInset = over.IconInset ?? under.IconInset,
            LabelGap = over.LabelGap ?? under.LabelGap,
            SupportingGap = over.SupportingGap ?? under.SupportingGap,
            CutoutPadding = over.CutoutPadding ?? under.CutoutPadding,
            UnlabelledPadding = over.UnlabelledPadding ?? under.UnlabelledPadding,
            MultilinePadding = over.MultilinePadding ?? under.MultilinePadding,
            MultilineAlign = over.MultilineAlign ?? under.MultilineAlign,
            PanelElevation = over.PanelElevation ?? under.PanelElevation,
            PanelBorderColor = over.PanelBorderColor ?? under.PanelBorderColor,
            PanelRowHeight = over.PanelRowHeight ?? under.PanelRowHeight,
        };
}
