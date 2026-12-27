using eQuantic.UI.Primitives;

namespace eQuantic.UI.Material;

/// <summary>
/// Material 3's segmented button as the values a theme states it in (#814), from Compose Material 3 at version 41.1.19:
/// <c>OutlinedSegmentedButtonTokens.kt</c>, <c>ShapeTokens.kt</c> and <c>StateLayerTokens.kt</c>, and what the token
/// files do not state from <c>SegmentedButton.kt</c> and <c>Button.kt</c>. Material names no stepper, so the slot's is
/// drawn as its outlined text field's container.
/// </summary>
internal static class MaterialSegments
{
    // OutlinedSegmentedButtonTokens: ContainerHeight, OutlineWidth, IconSize, and the disabled opacities
    // (DisabledLabelTextOpacity and DisabledOutlineOpacity).
    private const float ContainerHeight = 40;
    private const float OutlineWidth = 1;
    private const float Glyph = 18;
    private const float DisabledContent = 0.38f;
    private const float DisabledOutline = 0.12f;

    // StateLayerTokens, of the content's colour, which Compose's indication draws over a segment (Surface.kt).
    private const float Hover = 0.08f;
    private const float Focus = 0.1f;
    private const float Pressed = 0.1f;

    // SegmentedButton.kt's contentPadding: 12 at each end, and ButtonDefaults.ContentPadding's 8 above and below.
    private const float Side = 12;
    private const float Above = 8;

    // SegmentedButtonDefaults.IconSpacing.
    private const float IconSpacing = 8;

    // ShapeTokens.CornerFull, a circle: any radius past half the height.
    private const float Full = 999;

    public static SegmentedTheme Slot { get; } = Recipes();

    private static SegmentedTheme Recipes()
    {
        ThemeColor ink = ColorRole.TextPrimary;                               // OnSurface
        var container = ThemeColor.Of(ColorRole.Subtle, Variant.Secondary);    // SecondaryContainer
        var selected = ThemeColor.Of(ColorRole.OnSubtle, Variant.Secondary);   // OnSecondaryContainer
        return new SegmentedTheme
        {
            // Material gives the control one size, so every rung of the ladder is that size, at either density.
            Controls = new ControlsTheme { Height = MaterialTheme.OneSize(ContainerHeight) },
            // SegmentedButton.kt: each segment weighted alike with a minimum height and no height, and Text's defaults
            // (softWrap, no line limit), so a label that does not fit breaks onto lines and grows its segment alone.
            Overflow = SegmentedOverflow.BreakLabel,
            // No track: the row is the segments.
            Track = new PartStyle { Background = ThemeColor.None, Padding = EdgeInsets.Zero },
            Segment = new PartStyle
            {
                Type = MaterialTheme.Scale.LabelLarge,
                Foreground = ink,
                Padding = EdgeInsets.Symmetric(Side, Above),
                CornerRadius = CornerRadii.Zero,                              // itemShape: a rectangle between the ends
                Border = Outline(ColorRole.BorderStrong),                     // OutlineColor = Outline
                // Compose animates no segment's colour.
                Transition = new TransitionSpec(StyleChannels.None, 0),
                Hover = new PartDiff { Background = ink.WithOpacity(Hover) },
                Focus = new PartDiff { Background = ink.WithOpacity(Focus) },
                Pressed = new PartDiff { Background = ink.WithOpacity(Pressed) },
                Disabled = new PartDiff
                {
                    Foreground = ink.WithOpacity(DisabledContent),
                    // DisabledOutlineColor = OnSurface; Compose's SegmentedButtonDefaults.colors draws Outline there.
                    Border = Outline(ink.WithOpacity(DisabledOutline)),
                },
            },
            // SelectedContainerColor, kept while disabled (disabledActiveContainerColor), and flat.
            Selected = new PartStyle
            {
                Background = container,
                Foreground = selected,
                Elevation = 0,
                Hover = new PartDiff { Background = selected.WithOpacity(Hover).Over(container) },
                Focus = new PartDiff { Background = selected.WithOpacity(Focus).Over(container) },
                Pressed = new PartDiff { Background = selected.WithOpacity(Pressed).Over(container) },
            },
            // itemShape: the start of CornerFull first, its end last, and whole where there is one segment.
            First = new PartStyle { CornerRadius = new CornerRadii(Full, 0, 0, Full) },
            Last = new PartStyle { CornerRadius = new CornerRadii(0, Full, Full, 0) },
            Only = new PartStyle { CornerRadius = new CornerRadii(Full) },
            // SingleChoiceSegmentedButtonRow's space = BorderWidth, spacedBy(-space): two outlines are one line.
            Gap = -OutlineWidth,
            // SegmentedButtonDefaults.Icon: Icons.Filled.Check at IconSize, IconSpacing before the label.
            SelectedGlyph = Icons.Check,
            SelectedMark = new PartStyle { IconSize = Glyph, Padding = new EdgeInsets(0, 0, IconSpacing, 0) },
            // OutlinedTextFieldTokens' container: CornerExtraSmall, an outline of 1 in Outline, no fill, and disabled
            // OnSurface at 0.12; its glyphs at the segmented button's icon size.
            Stepper = new StepperParts
            {
                Container = new PartStyle
                {
                    Background = ThemeColor.None,
                    CornerRadius = new CornerRadii(4),
                    Border = new ThemeBorder(OutlineWidth, ColorRole.BorderStrong),
                    Disabled = new PartDiff { Border = new ThemeBorder(OutlineWidth, ink.WithOpacity(DisabledOutline)) },
                },
                Button = new PartStyle { IconSize = Glyph },
                Value = new PartStyle { Type = MaterialTheme.Scale.LabelLarge },
            },
        };
    }

    // Compose draws a segment's outline over it, so it takes no room.
    private static ThemeBorder Outline(ThemeColor color) => new ThemeBorder(OutlineWidth, color) { Overlay = true };
}
