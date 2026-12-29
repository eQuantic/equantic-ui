namespace eQuantic.UI.Primitives;

/// <summary>
/// The slot of the segmented controls (<c>docs/ELEMENT-TREE-PLAN.md</c> §3.10): SegmentedControl and
/// Stepper, every member OPTIONAL and laid over <see cref="Default"/>'s recipes. For the height, the padding, the
/// label's size and the radius, a member left null is the slot's own <see cref="Controls"/>, then the theme's
/// <see cref="IAppTheme.Controls"/>, then <see cref="Sizing"/>.
/// <para>
/// A segment's look is laid in this order: the theme's size look (<see cref="ControlsTheme.Container"/>),
/// <see cref="Segment"/>, this slot's size look, its place (<see cref="First"/>, <see cref="Last"/> or <see cref="Only"/>),
/// then <see cref="Selected"/> when it is the selected one, each member by member. The disabled look is each
/// part's own <see cref="PartStyle.Disabled"/>.
/// </para>
/// <para>
/// <em>How does Flutter solve it?</em> <c>SegmentedButtonThemeData</c>, a button style for Material's, and
/// Cupertino's sliding control is another widget with its numbers written in it. Here a thumb over a track, joined
/// segments and connected buttons are values of one slot.
/// </para>
/// </summary>
public sealed record SegmentedTheme
{
    /// <summary>
    /// A ladder for segmented controls alone, ahead of the theme's. A size's <see cref="ControlsTheme.Container"/> is laid
    /// over <see cref="Segment"/>, except its corners, which are the track's; <see cref="ControlsTheme.OutlineWidth"/> is the
    /// width of a segment's outline, and <see cref="ControlsTheme.Gap"/> the mark's distance to the content where
    /// <see cref="SelectedMark"/> states no padding. A stepper lays the size's look over its container, and takes its type
    /// for the value and its icon size for the glyphs. The theme's own ladder is every control's, so it says a segment's type
    /// and icon size alone.
    /// </summary>
    public ControlsTheme? Controls { get; init; }

    /// <summary>What the control does with a label that does not fit (<see cref="SegmentedOverflow.Truncate"/>).
    /// </summary>
    public SegmentedOverflow? Overflow { get; init; }

    /// <summary>The box around the segments: its fill, border, corners and padding.</summary>
    public PartStyle? Track { get; init; }

    /// <summary>A segment at rest.</summary>
    public PartStyle? Segment { get; init; }

    /// <summary>Laid over the selected segment.</summary>
    public PartStyle? Selected { get; init; }

    /// <summary>Laid over the first segment of two or more.</summary>
    public PartStyle? First { get; init; }

    /// <summary>Laid over the last segment of two or more.</summary>
    public PartStyle? Last { get; init; }

    /// <summary>Laid over the segment of a control that has one.</summary>
    public PartStyle? Only { get; init; }

    /// <summary>The distance between segments (0), below zero an overlap (<see cref="FlexNode.Gap"/>).</summary>
    public float? Gap { get; init; }

    /// <summary>The distance between the lines of a wrapped control (<see cref="Gap"/>).</summary>
    public float? RunGap { get; init; }

    /// <summary>The glyph a selected segment shows before its content. None, no mark.</summary>
    public IconGlyph? SelectedGlyph { get; init; }

    /// <summary>The mark's look: its <see cref="PartStyle.IconSize"/>, its ink, and, as the end of its padding, its
    /// distance to the content, the size's <see cref="ControlsTheme.Gap"/> where it states none.</summary>
    public PartStyle? SelectedMark { get; init; }

    /// <summary>The stepper's parts.</summary>
    public StepperParts? Stepper { get; init; }

    /// <summary>
    /// The SDK's own segmented controls (spec B9, B14), what a theme that states no recipe draws, from that theme's roles:
    /// a thumb raised over a track of <see cref="ColorRole.SurfaceSubtle"/> with a lip of 3, labels cut where they do not
    /// fit, and a stepper in a frame of 1 in <see cref="ColorRole.BorderStrong"/> with glyphs of 20.
    /// </summary>
    public static SegmentedTheme Default { get; } = Recipes();

    private static SegmentedTheme Recipes()
    {
        var muted = new PartDiff { Foreground = ColorRole.TextMuted };
        return new SegmentedTheme
        {
            Overflow = SegmentedOverflow.Truncate,
            Track = new PartStyle { Padding = EdgeInsets.All(3), Background = ColorRole.SurfaceSubtle },
            Segment = new PartStyle
            {
                Foreground = ColorRole.TextSecondary,
                Transition = TransitionSpec.Of(StyleChannels.Colors | StyleChannels.Shadow, Motion.Press),
            },
            Selected = new PartStyle { Background = ColorRole.Surface, Foreground = ColorRole.TextPrimary, Elevation = 1 },
            Gap = 0,
            Stepper = new StepperParts
            {
                Container = new PartStyle { Background = ColorRole.Surface, Border = new ThemeBorder(1, ColorRole.BorderStrong) },
                Button = new PartStyle { IconSize = IconSize.Dense, Foreground = ColorRole.TextPrimary, Disabled = muted },
                Value = new PartStyle { Foreground = ColorRole.TextPrimary, Disabled = muted },
            },
        };
    }

    /// <summary>
    /// <paramref name="over"/>'s members laid over <paramref name="under"/>'s: what <paramref name="over"/>
    /// names wins, what it leaves null is <paramref name="under"/>'s, a nested slot merged the same way. Null
    /// when both are. It is how <see cref="AppThemeExtensions.With"/> lays a slot over a theme's.
    /// </summary>
    public static SegmentedTheme? Merge(SegmentedTheme? under, SegmentedTheme? over) =>
        under is null ? over : over is null ? under : new SegmentedTheme
        {
            Controls = ControlsTheme.Merge(under.Controls, over.Controls),
            Overflow = over.Overflow ?? under.Overflow,
            Track = PartStyle.Merge(under.Track, over.Track),
            Segment = PartStyle.Merge(under.Segment, over.Segment),
            Selected = PartStyle.Merge(under.Selected, over.Selected),
            First = PartStyle.Merge(under.First, over.First),
            Last = PartStyle.Merge(under.Last, over.Last),
            Only = PartStyle.Merge(under.Only, over.Only),
            Gap = over.Gap ?? under.Gap,
            RunGap = over.RunGap ?? under.RunGap,
            SelectedGlyph = over.SelectedGlyph ?? under.SelectedGlyph,
            SelectedMark = PartStyle.Merge(under.SelectedMark, over.SelectedMark),
            Stepper = StepperParts.Merge(under.Stepper, over.Stepper),
        };
}
