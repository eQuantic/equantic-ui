using eQuantic.UI.Primitives;

namespace eQuantic.UI.Material;

/// <summary>
/// Material 3's buttons as the values a theme states them in (#2568), from Compose Material 3's token files at version
/// 41.1.19 (<c>FilledButtonTokens</c>, <c>FilledTonalButtonTokens</c>, <c>ElevatedButtonTokens</c>,
/// <c>OutlinedButtonTokens</c>, <c>TextButtonTokens</c>, <c>StateLayerTokens</c>, <c>ElevationTokens</c> and
/// <c>ButtonSmallTokens</c>). <see cref="MaterialTheme"/> states four of the five kinds as the recipes of its variants;
/// the fifth, the elevated button, is no variant of the vocabulary, so it is a style a page hands a button:
/// <code>Button("Save", style: MaterialButtons.Elevated)</code>
/// <para>
/// Every colour is a role of the theme and none is a literal, so the buttons follow <see cref="MaterialTheme.FromSeed"/>
/// and a theme laid over this one. The files state each state layer's OPACITY and not its colour: it is the label's, which
/// is what Compose draws it in (<c>Ripple.kt</c>: "the color of the ripple state layers ... is usually the same color used
/// by the text or iconography in the component", read as <c>LocalContentColor</c>), and what Flutter's pages state.
/// </para>
/// <para>
/// Compose's own code departs from its tokens in three places, each under a <c>TODO(b/588071802)</c> in its source: the
/// tonal button's disabled container is drawn at 0.12 where the token says 0.1; its disabled label reads <c>OnSurface</c>
/// where the token says <c>OnSurfaceVariant</c>; and the outlined button's disabled outline is the outline at 0.1 where the
/// token names <c>DisabledOutlineColor</c>. The values here are the token files'.
/// </para>
/// </summary>
public static class MaterialButtons
{
    // StateLayerTokens: HoverOpacity 0.08, FocusOpacity 0.1, PressedOpacity 0.1; the disabled opacities are the
    // buttons' own tokens (DisabledContainerOpacity 0.1, DisabledLabelTextOpacity 0.38).
    private const float Hover = 0.08f;
    private const float Focus = 0.1f;
    private const float Pressed = 0.1f;
    private const float DisabledContainer = 0.1f;
    private const float DisabledLabel = 0.38f;

    // The roles of Material's names (MaterialColors): OnSurface is TextPrimary, OnSurfaceVariant is TextSecondary,
    // OutlineVariant is Border, SurfaceContainerLow is Surface, and a variant's container and the ink on it are its Subtle
    // and OnSubtle.

    // Ripple.kt, DefaultTweenSpec: a state layer comes and goes over 15 ms, linearly.
    private static readonly Curve Linear = new(0, 0, 1, 1);

    // internal/Elevation.kt, OutgoingSpecEasing.
    private static readonly Curve Outgoing = new(0.4f, 0, 0.6f, 1);

    // internal/Elevation.kt, DefaultIncomingSpec: FastOutSlowInEasing.
    private static readonly Curve Incoming = new(0.4f, 0, 0.2f, 1);

    /// <summary>
    /// The motion at rest of a control that casts no shadow, an icon button: the state layer's colours over
    /// <c>DefaultTweenSpec</c> (15 ms), and the shape, which a press changes to its size's (<c>PressedContainerShape</c>, on
    /// the theme's ladder), over the 100 ms it had: Compose moves it on a spring, which the vocabulary cannot state yet
    /// (#2465, #341).
    /// </summary>
    internal static TransitionSpec Morph { get; } = new TransitionSpec(StyleChannels.Colors, 15) { Easing = Linear }
        .And(TransitionSpec.Of(StyleChannels.Corners, Motion.Press));

    /// <summary>A button's motion at rest: <see cref="Morph"/>, and the shadow back over <c>HoveredOutgoingSpec</c>
    /// (120 ms).</summary>
    internal static TransitionSpec Rest { get; } = Morph.And(new TransitionSpec(StyleChannels.Shadow, 120) { Easing = Outgoing });

    // Ripple.kt, the incoming FocusInteraction.Focus: 45 ms, linearly.
    internal static TransitionSpec IntoFocus { get; } = new(StyleChannels.Colors, 45) { Easing = Linear };

    // internal/Elevation.kt, DefaultIncomingSpec: 120 ms into a hover.
    private static TransitionSpec IntoHover { get; } = new(StyleChannels.Shadow, 120) { Easing = Incoming };

    /// <summary>
    /// A container's look: the container <paramref name="container"/>, the ink <paramref name="ink"/> on it, and the
    /// state layer of the ink over it that a hover, a focus and a press draw, at the elevations the token file states for each
    /// (<c>HoveredContainerElevation</c>, <c>FocusedContainerElevation</c>, <c>PressedContainerElevation</c>,
    /// <c>DisabledContainerElevation</c>). Disabled is <c>OnSurface</c> at 0.1 under a label of <c>OnSurfaceVariant</c> at
    /// 0.38.
    /// </summary>
    internal static PartStyle Contained(ThemeColor container, ThemeColor ink, int rest, int hovered, int focused, int pressed) => new()
    {
        Background = container,
        Foreground = ink,
        Elevation = rest,
        Hover = Layer(ink, container, Hover, hovered) with { Transition = IntoHover },
        Focus = Layer(ink, container, Focus, focused) with { Transition = IntoFocus },
        Pressed = Layer(ink, container, Pressed, pressed),
        Disabled = new PartDiff
        {
            Background = ColorRole.TextPrimary.WithOpacity(DisabledContainer),
            Foreground = ColorRole.TextSecondary.WithOpacity(DisabledLabel),
            Elevation = 0,
            Transition = TransitionSpec.Snap(),
        },
    };

    private static PartDiff Layer(ThemeColor ink, ThemeColor container, float opacity, int elevation) =>
        new() { Background = ink.WithOpacity(opacity).Over(container), Elevation = elevation };

    /// <summary>
    /// What a button's icon states apart from its label: disabled, <c>OnSurface</c> at 0.38 (<c>DisabledIconColor</c>,
    /// <c>DisabledIconOpacity</c>) where the label is <c>OnSurfaceVariant</c> at 0.38. Every other state of the five
    /// token files gives the icon the label's colour, which it takes from the container.
    /// </summary>
    internal static PartStyle Icon { get; } = new()
    {
        Disabled = new PartDiff { Foreground = ColorRole.TextPrimary.WithOpacity(DisabledLabel) },
    };

    /// <summary>Filled: <c>Primary</c> under <c>OnPrimary</c>, level 0 at rest, 1 hovered, 0 focused and pressed.</summary>
    internal static PartStyle Filled { get; } = Contained(ColorRole.Base, ColorRole.OnBase, 0, 1, 0, 0);

    /// <summary>Filled tonal: <c>SecondaryContainer</c> under <c>OnSecondaryContainer</c>, at the filled button's levels.</summary>
    internal static PartStyle FilledTonal { get; } = Contained(ColorRole.Subtle, ColorRole.OnSubtle, 0, 1, 0, 0);

    // ButtonSmallTokens.OutlinedOutlineWidth of OutlineVariant. Compose draws it over the container (Modifier.border),
    // so it takes no room: the label sits where the other buttons' does (#712). The width is the small button's, and
    // MaterialTheme's ladder states each size's.
    private static ThemeBorder Outline { get; } = new ThemeBorder(1, ColorRole.Border) { Overlay = true };

    /// <summary>
    /// Outlined: no container, a label of <c>OnSurfaceVariant</c> and an outline of <c>OutlineVariant</c>, 1dp wide up to
    /// the medium button (<c>ButtonSmallTokens.OutlinedOutlineWidth</c>), with the label's colour at 0.08, 0.1 and 0.1 as the state layer.
    /// Disabled keeps the outline and dims the label to 0.38.
    /// </summary>
    internal static PartStyle Outlined { get; } = new()
    {
        Foreground = ColorRole.TextSecondary,
        Border = Outline,
        Hover = new PartDiff { Background = ColorRole.TextSecondary.WithOpacity(Hover), Transition = IntoHover },
        Focus = new PartDiff { Background = ColorRole.TextSecondary.WithOpacity(Focus), Transition = IntoFocus },
        Pressed = new PartDiff { Background = ColorRole.TextSecondary.WithOpacity(Pressed) },
        Disabled = new PartDiff
        {
            Foreground = ColorRole.TextSecondary.WithOpacity(DisabledLabel),
            Border = Outline,
            Transition = TransitionSpec.Snap(),
        },
    };

    /// <summary>
    /// Text: no container, no outline, a label of <c>Primary</c>, with the label's colour as the state layer. Its padding is
    /// its size's, as Compose's overloads that take <c>shapes</c> pad every kind (<c>contentPaddingFor</c>). Disabled dims the
    /// label to 0.38 (<c>OnSurfaceVariant</c>, which the token file names).
    /// </summary>
    internal static PartStyle Text { get; } = new()
    {
        Foreground = ThemeColor.Of(ColorRole.Base, Variant.Primary),
        Hover = new PartDiff { Background = ThemeColor.Of(ColorRole.Base, Variant.Primary).WithOpacity(Hover), Transition = IntoHover },
        Focus = new PartDiff { Background = ThemeColor.Of(ColorRole.Base, Variant.Primary).WithOpacity(Focus), Transition = IntoFocus },
        Pressed = new PartDiff { Background = ThemeColor.Of(ColorRole.Base, Variant.Primary).WithOpacity(Pressed) },
        Disabled = new PartDiff
        {
            Foreground = ColorRole.TextSecondary.WithOpacity(DisabledLabel),
            Transition = TransitionSpec.Snap(),
        },
    };

    /// <summary>
    /// The elevated button: <c>SurfaceContainerLow</c> under a <c>Primary</c> label, level 1 at rest, 2 hovered, 1 focused and
    /// pressed, 0 disabled, with the layer of the label over the container as the other filled buttons have it. It states a
    /// whole look in every variant (<see cref="VariantStyles.Every"/>), so it draws the same whatever variant the button
    /// names, and it states the outline too, since a look cannot take a member back from the kind it is laid over. It states
    /// each size's padding and pressed shape on its own ladder, so no kind's padding leaks into it and it takes its pressed
    /// shape under any theme it is laid over.
    /// </summary>
    public static ButtonTheme Elevated { get; } = new()
    {
        Icon = new VariantStyles { All = Icon },
        Controls = new ControlsTheme { Container = ElevatedSizes() },
        Container = VariantStyles.Every(Contained(ColorRole.Surface, ThemeColor.Of(ColorRole.Base, Variant.Primary), 1, 2, 1, 1) with
        {
            Border = new ThemeBorder(0, ThemeColor.None),
            // Its own, so it takes its pressed shape under any theme it is laid over.
            Transition = Rest,
            Pressed = Layer(ThemeColor.Of(ColorRole.Base, Variant.Primary), ColorRole.Surface, Pressed, 1),
            Disabled = new PartDiff
            {
                Background = ColorRole.TextPrimary.WithOpacity(DisabledContainer),
                Foreground = ColorRole.TextSecondary.WithOpacity(DisabledLabel),
                // The outlined recipe's disabled state states its outline, so the elevated one states none.
                Border = new ThemeBorder(0, ThemeColor.None),
                Elevation = 0,
                Transition = TransitionSpec.Snap(),
            },
        }),
    };

    /// <summary>
    /// The square shape of each size (<c>ContainerShapeSquare</c>: the medium step, 12, at the extra small and the small, the
    /// large one, 16, at the medium, and the extra large one, 28, at the large and the extra large), a style a button is
    /// handed: <c>Button("Save", style: MaterialButtons.Square)</c>. Its pressed shape is its size's, as a round button's is.
    /// </summary>
    public static ButtonTheme Square { get; } = new()
    {
        Controls = new ControlsTheme
        {
            Container = new SizeStyles
            {
                XSmall = new PartStyle { Shape = ShapeScale.Medium },
                Small = new PartStyle { Shape = ShapeScale.Medium },
                Medium = new PartStyle { Shape = ShapeScale.Large },
                Large = new PartStyle { Shape = ShapeScale.ExtraLarge },
                XLarge = new PartStyle { Shape = ShapeScale.ExtraLarge },
            },
        },
    };

    // Each size's padding and pressed shape, which the elevated button states itself: it draws the same whatever variant it
    // is handed to, a link's padding included, and takes its pressed shape under any theme it is laid over.
    private static SizeStyles ElevatedSizes() => new()
    {
        XSmall = ElevatedSize(12, ShapeScale.Small),
        Small = ElevatedSize(16, ShapeScale.Small),
        Medium = ElevatedSize(24, ShapeScale.Medium),
        Large = ElevatedSize(48, ShapeScale.Large),
        XLarge = ElevatedSize(64, ShapeScale.Large),
    };

    private static PartStyle ElevatedSize(float padding, ShapeScale pressed) =>
        new() { Padding = EdgeInsets.Symmetric(padding, 0), Pressed = new PartDiff { Shape = pressed } };
}
