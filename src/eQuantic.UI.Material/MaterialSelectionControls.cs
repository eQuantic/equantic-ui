using eQuantic.UI.Primitives;

namespace eQuantic.UI.Material;

/// <summary>
/// Material 3's checkbox, radio button, switch and slider as the values a theme states them in (#2998), from Compose
/// Material 3's token files at version 41.1.19 (<c>CheckboxTokens</c>, <c>RadioButtonTokens</c>, <c>SwitchTokens</c>,
/// <c>SliderTokens</c>, <c>StateLayerTokens</c> and <c>MeasurementTokens</c>). Three things those files do not state are
/// taken from the source that does: the radio's dot, drawn 10 across (<c>RadioButton.kt</c>), the slider's inner corner of
/// 2 (<c>Slider.kt</c>'s <c>TrackInsideCornerSize</c>), and the colour of each state layer (Material Web's
/// <c>_md-comp-checkbox</c>, <c>_md-comp-radio-button</c> and <c>_md-comp-switch</c> tokens).
/// </summary>
internal static class MaterialSelectionControls
{
    // StateLayerTokens, and the controls' disabled opacities.
    private const float Hover = 0.08f;
    private const float Focus = 0.1f;
    private const float Pressed = 0.1f;
    private const float Disabled = 0.38f;
    private const float DisabledTrack = 0.12f;

    private static ThemeColor Primary => ThemeColor.Of(ColorRole.Base, Variant.Primary);
    private static ThemeColor OnPrimary => ThemeColor.Of(ColorRole.OnBase, Variant.Primary);
    private static ThemeColor Error => ThemeColor.Of(ColorRole.Base, Variant.Destructive);
    private static ThemeColor OnSurface => ColorRole.TextPrimary;
    private static ThemeBorder NoOutline => new(0, ThemeColor.None);

    /// <summary>The theme's slot, in the scheme's own token where the vocabulary names no role for Material's
    /// (<c>SurfaceContainerHighest</c>).</summary>
    public static SelectionControlsTheme Slot(MaterialColorRoles roles) => new()
    {
        Checkbox = Checkbox(),
        Radio = Radio(),
        Switch = Switch(roles.SurfaceContainerHighest),
        Slider = Slider(),
    };

    // A state layer of 40, round: the colour under the pointer and the focus, and the one under a press, which Material
    // swaps on a checkbox and a radio button.
    private static PartStyle Layer(ThemeColor resting, ThemeColor pressed) => new()
    {
        Width = 40,
        Height = 40,
        Shape = ShapeScale.Full,
        Hover = new PartDiff { Background = resting.WithOpacity(Hover) },
        Focus = new PartDiff { Background = resting.WithOpacity(Focus) },
        Pressed = new PartDiff { Background = pressed.WithOpacity(Pressed) },
    };

    // An outline of one width and colour, restated under the pointer, the focus and the press.
    private static PartStyle Outlined(float width, ThemeColor rest, ThemeColor reached) => new()
    {
        Border = new ThemeBorder(width, rest),
        Hover = new PartDiff { Border = new ThemeBorder(width, reached) },
        Focus = new PartDiff { Border = new ThemeBorder(width, reached) },
        Pressed = new PartDiff { Border = new ThemeBorder(width, reached) },
    };

    private static CheckboxTheme Checkbox()
    {
        var filled = new PartStyle
        {
            Background = Primary,
            Border = NoOutline,
            Hover = new PartDiff { Border = NoOutline },
            Focus = new PartDiff { Border = NoOutline },
            Pressed = new PartDiff { Border = NoOutline },
            Disabled = new PartDiff { Background = OnSurface.WithOpacity(Disabled), Border = NoOutline },
        };
        var selected = new CheckboxParts
        {
            Box = filled,
            Mark = new PartStyle { Disabled = new PartDiff { Foreground = ColorRole.Surface } },
            StateLayer = Layer(Primary, OnSurface),
        };
        return new CheckboxTheme
        {
            Rest = new CheckboxParts
            {
                Box = Outlined(2, ColorRole.TextSecondary, OnSurface) with
                {
                    Width = 18,
                    Height = 18,
                    CornerRadius = new CornerRadii(2),
                    Disabled = new PartDiff { Border = new ThemeBorder(2, OnSurface.WithOpacity(Disabled)) },
                },
                Mark = new PartStyle { IconSize = 18, Foreground = OnPrimary },
                StateLayer = Layer(OnSurface, Primary),
            },
            Selected = selected,
            Mixed = selected,
            Error = new CheckboxParts { Box = Outlined(2, Error, Error), StateLayer = Layer(Error, Error) },
            SelectedError = new CheckboxParts
            {
                Box = filled with { Background = Error },
                Mark = new PartStyle { Foreground = ThemeColor.Of(ColorRole.OnBase, Variant.Destructive) },
            },
        };
    }

    private static RadioTheme Radio()
    {
        var dimmed = new PartDiff { Border = new ThemeBorder(2, OnSurface.WithOpacity(Disabled)) };
        return new RadioTheme
        {
            Rest = new RadioParts
            {
                Ring = Outlined(2, ColorRole.TextSecondary, OnSurface) with { Width = 20, Height = 20, Disabled = dimmed },
                Dot = new PartStyle
                {
                    Width = 10,
                    Height = 10,
                    Disabled = new PartDiff { Background = OnSurface.WithOpacity(Disabled) },
                },
                StateLayer = Layer(OnSurface, Primary),
            },
            Selected = new RadioParts
            {
                Ring = Outlined(2, Primary, Primary) with { Disabled = dimmed },
                StateLayer = Layer(Primary, OnSurface),
            },
            RowHeight = 48,
        };
    }

    private static SwitchTheme Switch(ColorToken containerHighest)
    {
        ThemeColor track = containerHighest;
        ThemeColor container = ThemeColor.Of(ColorRole.Subtle, Variant.Primary);
        PartDiff Handle(ThemeColor fill, float? size = null) => new() { Background = fill, Width = size, Height = size };
        return new SwitchTheme
        {
            Rest = new SwitchParts
            {
                Track = new PartStyle
                {
                    Width = 52,
                    Height = 32,
                    Background = track,
                    Border = new ThemeBorder(2, ColorRole.BorderStrong),
                    Disabled = new PartDiff
                    {
                        Background = track.WithOpacity(DisabledTrack),
                        Border = new ThemeBorder(2, OnSurface.WithOpacity(DisabledTrack)),
                    },
                },
                Handle = new PartStyle
                {
                    Width = 16,
                    Height = 16,
                    Background = ColorRole.BorderStrong,
                    Elevation = 0,
                    Hover = Handle(ColorRole.TextSecondary),
                    Focus = Handle(ColorRole.TextSecondary),
                    Pressed = Handle(ColorRole.TextSecondary, 28),
                    Disabled = Handle(OnSurface.WithOpacity(Disabled)),
                },
                StateLayer = Layer(OnSurface, OnSurface),
            },
            Selected = new SwitchParts
            {
                Track = new PartStyle
                {
                    Background = Primary,
                    Border = NoOutline,
                    Disabled = new PartDiff { Background = OnSurface.WithOpacity(DisabledTrack), Border = NoOutline },
                },
                Handle = new PartStyle
                {
                    Width = 24,
                    Height = 24,
                    Background = OnPrimary,
                    Hover = Handle(container),
                    Focus = Handle(container),
                    Pressed = Handle(container),
                    Disabled = Handle(ColorRole.Surface),
                },
                StateLayer = Layer(Primary, Primary),
            },
        };
    }

    private static SliderTheme Slider()
    {
        var secondary = ThemeColor.Of(ColorRole.Subtle, Variant.Secondary);
        // The handle is a bar that halves its width under a press and the focus.
        var narrow = new PartDiff { Width = 2 };
        return new SliderTheme
        {
            // Each part states its own disabled look, so the group is not dimmed.
            Container = new PartStyle { Disabled = new PartDiff { Opacity = 1 } },
            ActiveTrack = new PartStyle
            {
                Height = 16,
                CornerRadius = new CornerRadii(8, 2, 2, 8),
                Disabled = new PartDiff { Background = OnSurface.WithOpacity(Disabled) },
            },
            InactiveTrack = new PartStyle
            {
                Height = 16,
                Background = secondary,
                CornerRadius = new CornerRadii(2, 8, 8, 2),
                // The stop's space from the track's end (StopIndicatorTrailingSpace).
                Padding = new EdgeInsets(0, 0, 4, 0),
                Disabled = new PartDiff { Background = OnSurface.WithOpacity(DisabledTrack) },
            },
            Handle = new PartStyle
            {
                Width = 4,
                Height = 44,
                Background = ColorRole.Base,
                Border = NoOutline,
                Elevation = 0,
                Focus = narrow,
                Pressed = narrow,
                Disabled = new PartDiff { Background = OnSurface.WithOpacity(Disabled) },
            },
            Stop = new PartStyle
            {
                Width = 4,
                Height = 4,
                Shape = ShapeScale.Full,
                Background = ThemeColor.Of(ColorRole.OnSubtle, Variant.Secondary),
                Disabled = new PartDiff { Background = OnSurface },
            },
            HandleGap = 6,
        };
    }
}
