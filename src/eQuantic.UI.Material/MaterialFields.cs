using eQuantic.UI.Primitives;

namespace eQuantic.UI.Material;

/// <summary>
/// Material 3's text fields and search bar, as the values a theme's <see cref="InputTheme"/> states them in (#815), from
/// Compose Material 3 at <c>androidx-main</c>, tokens version 41.1.19, read on 2026-12-29:
/// <c>tokens/FilledTextFieldTokens.kt</c>, <c>tokens/OutlinedTextFieldTokens.kt</c>, <c>tokens/SearchBarTokens.kt</c>,
/// <c>TextFieldDefaults.kt</c> and <c>internal/TextFieldImpl.kt</c>, under
/// <c>https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/</c>.
/// The motions are Material Web's (<c>field/internal/field.ts</c> and <c>_content.scss</c>, under
/// <c>https://raw.githubusercontent.com/material-components/material-web/main/</c>, the same day), since Compose moves
/// the field on springs, which the vocabulary cannot state yet (#2465, #341).
/// </summary>
public static class MaterialFields
{
    // FilledTextFieldTokens.DisabledContainerOpacity, its content opacities and OutlinedTextFieldTokens.DisabledOutlineOpacity.
    private const float DisabledContainer = 0.04f;
    private const float Disabled = 0.38f;
    private const float DisabledOutline = 0.12f;

    // field.ts and _content.scss: EASING.STANDARD and easing-emphasized are one curve.
    private static readonly Curve Standard = new(0.2f, 0, 0, 1);

    // field.ts, the label's animation: 150ms.
    private const float Label = 150;

    // _content.scss: the content shows over 5/9 of the label's time, 83ms, after waiting the rest of it, 67ms.
    private const float Content = 83;
    private const float ContentDelay = 67;

    private static ThemeColor Primary => ThemeColor.Of(ColorRole.Base, Variant.Primary);
    private static ThemeColor Error => ThemeColor.Of(ColorRole.Base, Variant.Destructive);

    // OnErrorContainer, the destructive variant's ink on its container (MaterialColors).
    private static ThemeColor OnErrorContainer => ThemeColor.Of(ColorRole.OnSubtle, Variant.Destructive);

    private static ThemeColor OnSurface => ColorRole.TextPrimary;
    private static ThemeColor OnSurfaceVariant => ColorRole.TextSecondary;
    private static ThemeColor Outline => ColorRole.BorderStrong;
    private static ThemeBorder NoBorder => new(0, ThemeColor.None);

    private static TransitionSpec Colors => new(StyleChannels.Colors, Label) { Easing = Standard };

    private static TypeStyle BodyLarge => MaterialTheme.Scale.BodyLarge;
    private static TypeStyle BodySmall => MaterialTheme.Scale.BodySmall;

    /// <summary>
    /// Material's outlined field, a style an instance takes (<c>style: MaterialFields.Outlined</c>), laid over
    /// <see cref="MaterialTheme"/>'s filled field: no fill and no indicator, corners of 4 and an outline drawn over them,
    /// its label cut into it (<c>OutlinedTextFieldTokens.kt</c>).
    /// </summary>
    public static InputTheme Outlined { get; } = new()
    {
        LabelPlacement = LabelPlacement.Cutout,
        CutoutPadding = 4,                                                  // TextFieldImpl.kt, the outline's gap
        IconInset = 12,                                                     // TextFieldImpl.kt, textFieldHorizontalIconPadding
        MultilinePadding = EdgeInsets.All(16),                              // TextFieldDefaults, TextFieldPadding
        MultilineAlign = CrossAlign.Center,                                 // TextFieldImpl.kt, CenterVertically
        UnlabelledPadding = EdgeInsets.All(16),                             // TextFieldDefaults, TextFieldPadding
        Rest = new FieldParts
        {
            Container = new PartStyle
            {
                Background = ThemeColor.None,
                CornerRadius = new CornerRadii(4),                          // ContainerShape, CornerExtraSmall
                Padding = EdgeInsets.All(16),                               // TextFieldDefaults, TextFieldPadding
                Border = Stroke(1, Outline),                                // OutlineWidth, OutlineColor
                Transition = Colors,
                Hover = new PartDiff { Border = Stroke(1, OnSurface) },     // HoverOutlineWidth, HoverOutlineColor
                Focus = new PartDiff { Border = Stroke(3, Primary) },       // FocusOutlineWidth, FocusOutlineColor
                Disabled = new PartDiff
                {
                    Background = ThemeColor.None,
                    Border = Stroke(1, OnSurface.WithOpacity(DisabledOutline)), // DisabledOutlineWidth, DisabledOutlineColor
                },
            },
            Indicator = new PartStyle { Opacity = 0 },
            Label = new PartStyle { Hover = new PartDiff { Foreground = OnSurface } }, // HoverLabelColor
        },
        Error = new FieldParts
        {
            Container = new PartStyle
            {
                Border = Stroke(1, Error),                                  // ErrorOutlineColor
                Hover = new PartDiff { Border = Stroke(1, OnErrorContainer) }, // ErrorHoverOutlineColor
                Focus = new PartDiff { Border = Stroke(3, Error) },         // ErrorFocusOutlineColor, FocusOutlineWidth
            },
            Label = new PartStyle { Hover = new PartDiff { Foreground = OnErrorContainer } }, // ErrorHoverLabelColor
        },
    };

    /// <summary>The theme's slot, with the scheme's own tokens where the vocabulary names no role for Material's
    /// (<c>SurfaceContainerHighest</c>, <c>SurfaceContainerHigh</c>).</summary>
    internal static InputTheme Slot(MaterialColorRoles roles)
    {
        var filled = Filled(roles.SurfaceContainerHighest);
        return filled with
        {
            Search = Search(roles.SurfaceContainerHigh),
            Picker = Picker(),
            Upload = new InputTheme
            {
                Rest = new FieldParts
                {
                    Container = new PartStyle { Border = new ThemeBorder(1, Outline), CornerRadius = new CornerRadii(4) },
                },
            },
        };
    }

    // An outline drawn over the box, which takes no room from what it holds (BorderStroke).
    private static ThemeBorder Stroke(float width, ThemeColor color) => new(width, color) { Overlay = true };

    // The indicator: a line along the container's bottom edge.
    private static ThemeBorder Line(float width, ThemeColor color) => new(
        new ThemeBorderSide(0, ThemeColor.None), new ThemeBorderSide(0, ThemeColor.None),
        new ThemeBorderSide(0, ThemeColor.None), new ThemeBorderSide(width, color));

    // A label, an affix or a glyph: its type or size and its colour, and the disabled one.
    private static PartStyle Ink(ThemeColor rest, ThemeColor disabled) => new()
    {
        Foreground = rest,
        Disabled = new PartDiff { Foreground = disabled },
    };

    private static InputTheme Filled(ThemeColor container)
    {
        var disabledInk = OnSurface.WithOpacity(Disabled);
        // The content shows once the label is out of its way, and hides at once.
        var content = Colors.And(new TransitionSpec(StyleChannels.Opacity, Content) { Easing = Standard });
        var entering = new PartDiff
        {
            Transition = Colors.And(new TransitionSpec(StyleChannels.Opacity, Content, ContentDelay) { Easing = Standard }),
        };
        // InputPlaceholderColor, InputPrefixColor and InputSuffixColor; disabled, TextFieldDefaults draws the
        // placeholder in the input's disabled colour and an affix in its own at 0.38.
        PartStyle Hinted(ThemeColor disabled) => Ink(OnSurfaceVariant, disabled) with
        {
            Type = BodyLarge, Transition = content, Focus = entering, Populated = entering,
        };
        var affix = Hinted(OnSurfaceVariant.WithOpacity(Disabled));
        var line = Ink(OnSurfaceVariant, disabledInk) with { Type = BodySmall, Transition = Colors }; // SupportingColor, SupportingFont
        return new InputTheme
        {
            Controls = new ControlsTheme { Height = MaterialTheme.OneSize(56) },    // TextFieldDefaults.MinHeight
            LabelPlacement = Primitives.LabelPlacement.Inside,
            Gap = 0,                                                               // each part states its own room
            IconInset = 12,                                                        // TextFieldImpl.kt, textFieldHorizontalIconPadding
            SupportingGap = 4,                                                     // TextFieldImpl.kt, SupportingTopPadding
            MultilinePadding = EdgeInsets.Symmetric(16, 8),                        // TextFieldWithLabelVerticalPadding
            MultilineAlign = CrossAlign.Center,                                    // TextFieldImpl.kt, CenterVertically
            UnlabelledPadding = EdgeInsets.All(16),                                // TextFieldDefaults, TextFieldPadding
            PanelElevation = 2,                                                    // the menu's, ElevationTokens.Level2
            PanelRowHeight = 48,                                                   // the menu item's height
            Rest = new FieldParts
            {
                Container = new PartStyle
                {
                    Background = container,                                        // ContainerColor
                    Foreground = OnSurface,
                    Border = NoBorder,
                    CornerRadius = new CornerRadii(4, 4, 0, 0),                    // ContainerShape, CornerExtraSmallTop
                    Padding = EdgeInsets.Symmetric(16, 8),                         // TextFieldPadding, and with a label 8
                    Transition = Colors,
                    Focus = new PartDiff { Border = NoBorder },
                    Disabled = new PartDiff { Background = OnSurface.WithOpacity(DisabledContainer) }, // DisabledContainerColor
                },
                Indicator = new PartStyle
                {
                    Border = Line(1, OnSurfaceVariant),                            // ActiveIndicatorHeight and Color
                    Transition = new TransitionSpec(StyleChannels.Colors | StyleChannels.Size, Label) { Easing = Standard },
                    Hover = new PartDiff { Border = Line(1, OnSurface) },          // HoverActiveIndicatorColor
                    Focus = new PartDiff { Border = Line(2, Primary) },            // FocusActiveIndicatorHeight and Color
                    Disabled = new PartDiff { Border = Line(1, disabledInk) },     // DisabledActiveIndicatorColor
                },
                // LabelColor in LabelFont, raised to BodySmall (TextFieldImpl.kt).
                Label = Ink(OnSurfaceVariant, disabledInk) with
                {
                    Type = BodyLarge,
                    Transition = new TransitionSpec(StyleChannels.Colors | StyleChannels.Transform | StyleChannels.Size, Label)
                    {
                        Easing = Standard,
                    },
                    Populated = new PartDiff { Type = BodySmall },
                    Focus = new PartDiff { Foreground = Primary },                 // FocusLabelColor
                },
                Input = Ink(OnSurface, disabledInk) with { Type = BodyLarge, Caret = Primary }, // InputColor, CaretColor
                Placeholder = Hinted(disabledInk),
                Prefix = affix with { Padding = new EdgeInsets(0, 0, 2, 0) },      // PrefixSuffixTextPadding
                Suffix = affix with { Padding = new EdgeInsets(2, 0, 0, 0) },
                Leading = Ink(OnSurfaceVariant, disabledInk) with                  // LeadingIconColor, LeadingIconSize
                {
                    IconSize = 24, Padding = new EdgeInsets(0, 0, 16, 0), Transition = Colors,
                },
                Trailing = Ink(OnSurfaceVariant, disabledInk) with                 // TrailingIconColor, TrailingIconSize
                {
                    IconSize = 24, Padding = new EdgeInsets(16, 0, 0, 0), Transition = Colors,
                },
                // The line under the field, 16 from each end, and 16 between it and the count (Material Web).
                Supporting = line with { Padding = new EdgeInsets(16, 0, 16, 0) },
                Counter = line with { Padding = new EdgeInsets(0, 0, 16, 0) },
            },
            Error = new FieldParts
            {
                Container = new PartStyle { Border = NoBorder, Focus = new PartDiff { Border = NoBorder } },
                Indicator = new PartStyle
                {
                    Border = Line(1, Error),                                       // ErrorActiveIndicatorColor
                    Hover = new PartDiff { Border = Line(1, OnErrorContainer) },   // ErrorHoverActiveIndicatorColor
                    Focus = new PartDiff { Border = Line(2, Error) },              // ErrorFocusActiveIndicatorColor
                },
                Label = new PartStyle
                {
                    Foreground = Error,                                            // ErrorLabelColor
                    Hover = new PartDiff { Foreground = OnErrorContainer },        // ErrorHoverLabelColor
                    Focus = new PartDiff { Foreground = Error },                   // ErrorFocusLabelColor
                },
                Input = new PartStyle { Caret = Error },                           // ErrorFocusCaretColor
                Trailing = new PartStyle
                {
                    Foreground = Error,                                            // ErrorTrailingIconColor
                    Hover = new PartDiff { Foreground = OnErrorContainer },        // ErrorHoverTrailingIconColor
                    Focus = new PartDiff { Foreground = Error },                   // ErrorFocusTrailingIconColor
                },
                Supporting = new PartStyle { Foreground = Error },                 // ErrorSupportingColor
                Counter = new PartStyle { Foreground = Error },
            },
        };
    }

    // Material's search field is its search bar (SearchBarTokens.kt): a pill with no line.
    private static InputTheme Search(ThemeColor container) => new()
    {
        Gap = 16,                                                                  // LeadingSpace, TrailingSpace
        IconInset = 16,                                                            // LeadingSpace, TrailingSpace
        UnlabelledPadding = EdgeInsets.Symmetric(16, 0),
        Rest = new FieldParts
        {
            Container = new PartStyle
            {
                Background = container,                                            // ContainerColor
                Border = NoBorder,
                Shape = ShapeScale.Full,                                           // ContainerShape, CornerFull
                Padding = EdgeInsets.Symmetric(16, 0),
                Elevation = 3,                                                     // ContainerElevation, Level3
                Focus = new PartDiff { Border = NoBorder },
            },
            Indicator = new PartStyle { Opacity = 0 },
            Input = new PartStyle { Type = BodyLarge, Foreground = OnSurface },    // InputTextFont and Color
            Placeholder = new PartStyle { Type = BodyLarge, Foreground = OnSurfaceVariant }, // SupportingTextFont and Color
            Leading = new PartStyle { Foreground = OnSurface, Padding = EdgeInsets.Zero }, // LeadingIconColor
            Trailing = new PartStyle                                               // TrailingIconColor, IconSize
            {
                Foreground = OnSurfaceVariant, IconSize = 24, Shape = ShapeScale.Full, Padding = EdgeInsets.Zero,
            },
        },
    };

    // The menu's field is the text field its menu anchors to (ExposedDropdownMenu.kt), where the SDK's picker states its
    // own type, padding, outline and disabled fade.
    private static InputTheme Picker() => new()
    {
        Gap = 16,                                                                  // also a row's, of the menu's items
        IconInset = 12,                                                            // TextFieldImpl.kt, textFieldHorizontalIconPadding
        Rest = new FieldParts
        {
            Container = new PartStyle
            {
                Padding = EdgeInsets.Symmetric(16, 8),
                Border = NoBorder,
                Hover = new PartDiff { Border = NoBorder },
                Focus = new PartDiff { Border = NoBorder },
                Disabled = new PartDiff { Background = OnSurface.WithOpacity(DisabledContainer), Opacity = 1 },
            },
            Input = new PartStyle { Type = BodyLarge },
            Placeholder = new PartStyle { Type = BodyLarge, Foreground = OnSurfaceVariant },
            Leading = new PartStyle { Padding = EdgeInsets.Zero },
            Trailing = new PartStyle { Foreground = OnSurfaceVariant, IconSize = 24, Padding = EdgeInsets.Zero },
        },
    };
}
