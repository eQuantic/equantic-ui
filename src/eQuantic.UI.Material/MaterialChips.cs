using eQuantic.UI.Primitives;

namespace eQuantic.UI.Material;

/// <summary>
/// Material 3's chips as the values a theme states them in (#2997), from Compose Material 3's token files at version 41.1.19
/// (<c>FilterChipTokens</c>, <c>InputChipTokens</c>, <c>SuggestionChipTokens</c>, <c>AssistChipTokens</c> and
/// <c>StateLayerTokens</c>) and <c>Chip.kt</c>'s paddings. <see cref="MaterialTheme"/> states the filter and input chips;
/// Material names no tag, so the package draws <see cref="ChipKind.Tag"/> as its suggestion chip, flat and not pressed. The
/// assist and suggestion chips are styles a page hands a chip:
/// <code>Chip("Add to calendar", onPressed: Add, style: MaterialChips.Assist)</code>
/// </summary>
public static class MaterialChips
{
    // StateLayerTokens, and the chips' disabled opacities (DisabledLabelTextOpacity, the container's and outline's).
    private const float Hover = 0.08f;
    private const float Focus = 0.1f;
    private const float Pressed = 0.1f;
    private const float DisabledContent = 0.38f;
    private const float DisabledContainer = 0.12f;

    // Compose draws a chip's outline over it, so it takes no room.
    private static ThemeBorder Outline(ThemeColor color) => new ThemeBorder(1, color) { Overlay = true };

    private static ThemeBorder NoOutline => new(0, ThemeColor.None);

    /// <summary>An assist chip: an outline, the label in <c>OnSurface</c> and what leads it in <c>Primary</c>.</summary>
    public static ChipTheme Assist { get; } = Named(ColorRole.TextPrimary, ColorRole.TextPrimary);

    /// <summary>A suggestion chip: an outline, the label in <c>OnSurfaceVariant</c> and what leads it in <c>Primary</c>.</summary>
    public static ChipTheme Suggestion { get; } = Named(ColorRole.TextSecondary, ColorRole.TextSecondary);

    private static ChipTheme Named(ThemeColor ink, ThemeColor focused) => new()
    {
        Container = ChipStyles.Every(Flat(ink, focused)),
        Icon = ChipStyles.Every(Leading(ThemeColor.Of(ColorRole.Base, Variant.Primary))),
    };

    /// <summary>The theme's slot.</summary>
    internal static ChipTheme Slot { get; } = Recipes();

    private static ChipTheme Recipes()
    {
        var primary = ThemeColor.Of(ColorRole.Base, Variant.Primary);
        var unselected = Flat(ColorRole.TextSecondary, ColorRole.TextSecondary);
        var inputLeading = Leading(ColorRole.TextSecondary) with
        {
            Hover = new PartDiff { Foreground = primary },
            Focus = new PartDiff { Foreground = primary },
            Pressed = new PartDiff { Foreground = primary },
        };
        return new ChipTheme
        {
            Gap = 8,
            Container = new ChipStyles
            {
                All = new PartStyle
                {
                    Role = TypeRole.Label,
                    Type = MaterialTheme.Scale.LabelLarge,
                    Shape = ShapeScale.Small,
                    IconSize = 18,
                    Height = 32,
                    Padding = EdgeInsets.Symmetric(16, 0),
                },
                Filter = unselected,
                Input = unselected with { Padding = EdgeInsets.Symmetric(12, 0) },
                Tag = unselected,
            },
            Selected = new ChipStyles
            {
                // A selected filter chip leads with its check: 8 before it, 16 after the label.
                Filter = OnSelection(1) with { Padding = new EdgeInsets(8, 0, 16, 0) },
                Input = OnSelection(0),
            },
            // Chip.kt's inputChipPadding: 4 before an avatar, and 8 after the remove glyph.
            WithLeading = new ChipStyles { Input = new PartStyle { Padding = new EdgeInsets(4, 0, 0, 0) } },
            WithRemove = new ChipStyles { Input = new PartStyle { Padding = new EdgeInsets(0, 0, 8, 0) } },
            Icon = new ChipStyles { Filter = Leading(primary), Input = inputLeading, Tag = Leading(primary) },
            SelectedIcon = new ChipStyles
            {
                Filter = new PartStyle { Foreground = ThemeColor.Of(ColorRole.OnSubtle, Variant.Secondary) },
                Input = new PartStyle { Foreground = primary },
            },
            // The trailing icon takes the label's ink, whichever the condition.
            Remove = new PartStyle { Foreground = ThemeColor.None, IconSize = 18 },
        };
    }

    // An unselected chip: no container, an outline of OutlineVariant, the ink on it and its state layers.
    private static PartStyle Flat(ThemeColor ink, ThemeColor focused) => new()
    {
        Background = ThemeColor.None,
        Foreground = ink,
        Border = Outline(ColorRole.Border),
        Hover = new PartDiff { Background = ink.WithOpacity(Hover) },
        Focus = new PartDiff { Background = ink.WithOpacity(Focus), Border = Outline(focused) },
        Pressed = new PartDiff { Background = ink.WithOpacity(Pressed) },
        Disabled = new PartDiff
        {
            Foreground = ColorRole.TextPrimary.WithOpacity(DisabledContent),
            Border = Outline(ColorRole.TextPrimary.WithOpacity(DisabledContainer)),
        },
    };

    // A selected chip: the secondary container and the ink on it, no outline, raised by hover at the level its file states.
    private static PartStyle OnSelection(int hovered)
    {
        var container = ThemeColor.Of(ColorRole.Subtle, Variant.Secondary);
        var ink = ThemeColor.Of(ColorRole.OnSubtle, Variant.Secondary);
        return new PartStyle
        {
            Background = container,
            Foreground = ink,
            Border = NoOutline,
            Hover = new PartDiff { Background = ink.WithOpacity(Hover).Over(container), Elevation = hovered },
            Focus = new PartDiff { Background = ink.WithOpacity(Focus).Over(container), Border = NoOutline },
            Pressed = new PartDiff { Background = ink.WithOpacity(Pressed).Over(container) },
            Disabled = new PartDiff
            {
                Background = ColorRole.TextPrimary.WithOpacity(DisabledContainer),
                Foreground = ColorRole.TextPrimary.WithOpacity(DisabledContent),
                Border = NoOutline,
            },
        };
    }

    private static PartStyle Leading(ThemeColor ink) => new()
    {
        Foreground = ink,
        Disabled = new PartDiff { Foreground = ColorRole.TextPrimary.WithOpacity(DisabledContent) },
    };
}
