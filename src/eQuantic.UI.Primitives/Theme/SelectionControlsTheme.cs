namespace eQuantic.UI.Primitives;

/// <summary>
/// The slot of the selection controls (<c>docs/ELEMENT-TREE-PLAN.md</c> §3.10): Checkbox, RadioGroup, Switch and Slider,
/// each a record of its parts, every member OPTIONAL and laid over <see cref="Default"/>'s recipes. A checkbox, a radio and
/// a switch state their parts at rest and, as sets laid over it, on a compact target and in each condition; the component
/// writes no look of its own.
/// <para>
/// <em>How does Flutter solve it?</em> <c>CheckboxThemeData</c>, <c>RadioThemeData</c>, <c>SwitchThemeData</c> and
/// <c>SliderThemeData</c>, one each, their colours functions of the states and the switch's handle size a private constant.
/// Here a part is data, its size among it, and a condition is a set of parts.
/// </para>
/// </summary>
public sealed record SelectionControlsTheme
{
    /// <summary>The checkbox's parts.</summary>
    public CheckboxTheme? Checkbox { get; init; }

    /// <summary>The radio group's parts.</summary>
    public RadioTheme? Radio { get; init; }

    /// <summary>The switch's parts.</summary>
    public SwitchTheme? Switch { get; init; }

    /// <summary>The slider's parts.</summary>
    public SliderTheme? Slider { get; init; }

    /// <summary>
    /// The SDK's own selection controls (spec B11-B13, C7), what a theme that states no recipe draws, from that theme's
    /// roles: a box of 22 and a ring of 22 with a 2dp border, filled or ringed with the primary when selected; a 52 by 32
    /// switch with a 26dp handle; a slider's 4dp track under a 24dp handle; and 20, 44 by 26 and 20 on a compact target.
    /// </summary>
    public static SelectionControlsTheme Default { get; } = Recipes();

    private static SelectionControlsTheme Recipes()
    {
        // A part that states an empty disabled diff is drawn as at rest, where one that states none is dimmed.
        var kept = new PartDiff();
        var primary = ThemeColor.Of(ColorRole.Base, Variant.Primary);
        var destructive = ThemeColor.Of(ColorRole.Base, Variant.Destructive);
        var label = new PartStyle
        {
            Role = TypeRole.BodyM,
            Foreground = ColorRole.TextPrimary,
            Disabled = new PartDiff { Foreground = ColorRole.TextMuted },
        };
        var filled = new CheckboxParts
        {
            Box = new PartStyle { Background = primary, Border = new ThemeBorder(0, ColorRole.BorderStrong) },
        };
        var fade = TransitionSpec.Of(StyleChannels.Colors, Motion.Press);
        return new SelectionControlsTheme
        {
            Checkbox = new CheckboxTheme
            {
                Rest = new CheckboxParts
                {
                    Box = Square(Sizing.SelectionBox(Density.Comfortable)) with
                    {
                        Shape = ShapeScale.ExtraSmall,
                        Border = new ThemeBorder(2, ColorRole.BorderStrong),
                        Disabled = kept,
                    },
                    Mark = new PartStyle { IconSize = IconSize.Sm, Foreground = ThemeColor.Of(ColorRole.OnBase, Variant.Primary), Disabled = kept },
                    Label = label,
                },
                Compact = new CheckboxParts { Box = Square(Sizing.SelectionBox(Density.Compact)) },
                Selected = filled,
                Mixed = filled,
                Error = new CheckboxParts { Box = new PartStyle { Border = new ThemeBorder(2, destructive) } },
                SelectedError = new CheckboxParts { Box = new PartStyle { Border = new ThemeBorder(0, destructive) } },
                Gap = Space.S3,
            },
            Radio = new RadioTheme
            {
                Rest = new RadioParts
                {
                    Ring = Square(Sizing.SelectionBox(Density.Comfortable)) with
                    {
                        Shape = ShapeScale.Full,
                        Border = new ThemeBorder(2, ColorRole.BorderStrong),
                        Disabled = kept,
                    },
                    Dot = Square(Sizing.RadioDot(Density.Comfortable)) with { Shape = ShapeScale.Full, Background = primary, Disabled = kept },
                    Label = label,
                    // The heading of a disabled group reads as at rest.
                    Title = new PartStyle { Role = TypeRole.Caption, Foreground = ColorRole.TextMuted, Disabled = new() },
                },
                Compact = new RadioParts
                {
                    Ring = Square(Sizing.SelectionBox(Density.Compact)),
                    Dot = Square(Sizing.RadioDot(Density.Compact)),
                },
                Selected = new RadioParts { Ring = new PartStyle { Border = new ThemeBorder(2, primary) } },
                Gap = Space.S3,
                RowHeight = 44,
                OptionGap = Space.S1,
            },
            Switch = new SwitchTheme
            {
                Rest = new SwitchParts
                {
                    Track = new PartStyle
                    {
                        Width = Sizing.SwitchWidth(Density.Comfortable),
                        Height = Sizing.SwitchHeight(Density.Comfortable),
                        Shape = ShapeScale.Full,
                        Background = ColorRole.BorderStrong,
                    },
                    // The handle of a disabled switch is drawn as at rest, over its dimmed track.
                    Handle = Square(Sizing.SwitchThumb(Density.Comfortable)) with
                    {
                        Shape = ShapeScale.Full,
                        Background = ColorRole.Surface,
                        Elevation = 1,
                        Disabled = kept,
                    },
                },
                Compact = new SwitchParts
                {
                    Track = new PartStyle { Width = Sizing.SwitchWidth(Density.Compact), Height = Sizing.SwitchHeight(Density.Compact) },
                    Handle = Square(Sizing.SwitchThumb(Density.Compact)),
                },
                Selected = new SwitchParts { Track = new PartStyle { Background = primary } },
            },
            Slider = new SliderTheme
            {
                // The track takes the slider's own variant; disabled, the strong border, the whole control dimmed.
                ActiveTrack = new PartStyle
                {
                    Height = 4,
                    Background = ColorRole.Base,
                    Transition = fade,
                    Disabled = new PartDiff { Background = ColorRole.BorderStrong },
                },
                // Spec C7: the rest of the track is a groove, not a border.
                InactiveTrack = new PartStyle { Height = 4, Background = ColorRole.SurfaceSubtle, Transition = fade, Disabled = kept },
                // Spec C7: a 24dp target under a hairline ring, the elevation contract's, not the accent's.
                Handle = Square(24) with
                {
                    Shape = ShapeScale.Full,
                    Background = ColorRole.Surface,
                    Border = new ThemeBorder(1, ColorRole.Border),
                    Elevation = 2,
                    Transition = fade,
                    Disabled = kept,
                },
                HandleGap = 0,
                MinWidth = 120,
            },
        };
    }

    private static PartStyle Square(float side) => new() { Width = side, Height = side };

    /// <summary>
    /// <paramref name="over"/>'s members laid over <paramref name="under"/>'s: what <paramref name="over"/>
    /// names wins, what it leaves null is <paramref name="under"/>'s, a nested slot merged the same way. Null
    /// when both are. It is how <see cref="AppThemeExtensions.With"/> lays a slot over a theme's.
    /// </summary>
    public static SelectionControlsTheme? Merge(SelectionControlsTheme? under, SelectionControlsTheme? over) =>
        under is null ? over : over is null ? under : new SelectionControlsTheme
        {
            Checkbox = CheckboxTheme.Merge(under.Checkbox, over.Checkbox),
            Radio = RadioTheme.Merge(under.Radio, over.Radio),
            Switch = SwitchTheme.Merge(under.Switch, over.Switch),
            Slider = SliderTheme.Merge(under.Slider, over.Slider),
        };
}
