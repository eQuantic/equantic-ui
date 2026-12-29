using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>
/// The shadow lists design languages state, written from their values (#2482): Polaris's buttons, Ant Design's drawer,
/// Fluent's <c>shadow16</c>, Material's level 3 and Cura's stamp, and the definition's own cases, each at its own size.
/// <para>
/// One file, compiled into both samples, as <see cref="Azulejo"/> is: the dashboard serves it at <c>/shadows</c> and
/// PhotonDesktop links it, so the native tests draw each scene through Photon's Reference backend into the golden both
/// targets are compared with (<c>scripts/check-cross-target-goldens.cs</c>).
/// </para>
/// </summary>
public static class ShadowScenes
{
    private static readonly ColorToken White = new(Color.White);
    private static readonly ColorToken Black = new(Color.Black);

    /// <summary>
    /// The definition: a box with a red ring of 10 and a blue one of 20, the first on top, and a square box with no fill
    /// and a spread of 10, whose shadow is cut under it and keeps its square corners. 172 × 88 dp on white.
    /// </summary>
    public static VisualNode Definition() => Scene(172, 88, White,
        Place(24, 24, Box(new BoxStyle
        {
            Width = 40,
            Height = 40,
            Background = White,
            Shadows =
            [
                new ShadowSpec(0, 0, 0, 10, new ColorToken(Color.FromRgb(0xFF, 0, 0))),
                new ShadowSpec(0, 0, 0, 20, new ColorToken(Color.FromRgb(0, 0, 0xFF))),
            ],
        })),
        Place(108, 24, Box(new BoxStyle { Width = 40, Height = 40, Shadows = [new ShadowSpec(0, 0, 0, 10, Black)] })));

    /// <summary>Polaris's <c>shadow-button</c>: three shadows inside the box.</summary>
    public static readonly IReadOnlyList<ShadowSpec> PolarisButton =
    [
        new ShadowSpec(0, -1, 0, 0, new ColorToken(Color.FromRgb(0xB5, 0xB5, 0xB5))) { Inner = true },
        new ShadowSpec(0, 0, 0, 1, Rgba(0, 0, 0, 0.1f)) { Inner = true },
        new ShadowSpec(0, 0.5f, 0, 1.5f, White) { Inner = true },
    ];

    /// <summary>Polaris's <c>shadow-button-primary</c>: three inside the box.</summary>
    public static readonly IReadOnlyList<ShadowSpec> PolarisPrimary =
    [
        new ShadowSpec(0, -1, 0, 1, Rgba(0, 0, 0, 0.8f)) { Inner = true },
        new ShadowSpec(0, 0, 0, 1, Rgba(48, 48, 48, 1)) { Inner = true },
        new ShadowSpec(0, 0.5f, 0, 1.5f, Rgba(255, 255, 255, 0.25f)) { Inner = true },
    ];

    /// <summary>Polaris's <c>shadow-button-primary-hover</c>: four inside the box and one outside it, in one list.</summary>
    public static readonly IReadOnlyList<ShadowSpec> PolarisPrimaryHover =
    [
        new ShadowSpec(0, 1, 0, 0, Rgba(255, 255, 255, 0.24f)) { Inner = true },
        new ShadowSpec(1, 0, 0, 0, Rgba(255, 255, 255, 0.2f)) { Inner = true },
        new ShadowSpec(-1, 0, 0, 0, Rgba(255, 255, 255, 0.2f)) { Inner = true },
        new ShadowSpec(0, -1, 0, 0, Black) { Inner = true },
        new ShadowSpec(0, -1, 0, 1, new ColorToken(Color.FromRgb(0x1A, 0x1A, 0x1A))),
    ];

    /// <summary>Polaris's button at rest and its primary button hovered, 80 × 28 dp each on 240 × 72 dp of white.</summary>
    public static VisualNode Polaris() => Scene(240, 72, White,
        Place(20, 22, PolarisFace(PolarisButton, White)),
        Place(140, 22, PolarisFace(PolarisPrimaryHover, new ColorToken(Color.FromRgb(0x1A, 0x1A, 0x1A)))));

    /// <summary>A Polaris button's face: 80 × 28 dp with a corner of 8.</summary>
    public static VisualNode PolarisFace(IReadOnlyList<ShadowSpec> shadows, ColorToken fill, StyleDiff? hover = null,
        TransitionSpec? transition = null) =>
        Box(new BoxStyle
        {
            Width = 80,
            Height = 28,
            CornerRadius = new CornerRadii(8),
            Background = fill,
            Shadows = shadows,
            Hover = hover,
            Transition = transition,
        });

    /// <summary>Ant Design's <c>boxShadowDrawerRight</c>: the light a panel at the end of a window casts sideways.</summary>
    public static readonly IReadOnlyList<ShadowSpec> AntDrawerRight =
    [
        new ShadowSpec(-6, 0, 16, 0, Rgba(0, 0, 0, 0.08f)),
        new ShadowSpec(-3, 0, 6, -4, Rgba(0, 0, 0, 0.12f)),
        new ShadowSpec(-9, 0, 28, 8, Rgba(0, 0, 0, 0.05f)),
    ];

    /// <summary>A drawer 120 dp wide at the end of a window of 240 × 160 dp.</summary>
    public static VisualNode Drawer() => Scene(240, 160, White,
        Place(120, 0, Box(new BoxStyle { Width = 120, Height = 160, Background = White, Shadows = AntDrawerRight })));

    /// <summary>Fluent 2's <c>shadow16</c> in its light theme: an ambient and a key layer.</summary>
    public static readonly IReadOnlyList<ShadowSpec> FluentShadow16 =
    [
        new ShadowSpec(0, 0, 2, 0, Rgba(0, 0, 0, 0.12f)),
        new ShadowSpec(0, 8, 16, 0, Rgba(0, 0, 0, 0.14f)),
    ];

    /// <summary>Material's level 3 as Material Web states it: the ambient layer over the key one.</summary>
    public static readonly IReadOnlyList<ShadowSpec> MaterialLevel3 =
    [
        new ShadowSpec(0, 4, 8, 3, Rgba(0, 0, 0, 0.15f)),
        new ShadowSpec(0, 1, 3, 0, Rgba(0, 0, 0, 0.3f)),
    ];

    /// <summary>A card of 120 × 80 dp under Fluent's <c>shadow16</c>, on 180 × 130 dp of white.</summary>
    public static VisualNode Fluent() => Card(FluentShadow16, 4);

    /// <summary>A card of 120 × 80 dp at Material's level 3, on 180 × 130 dp of white.</summary>
    public static VisualNode Material() => Card(MaterialLevel3, 12);

    /// <summary>Cura's stamp: inside the edge, 5 dp of white and then a ring of green a dp and a half wide.</summary>
    public static readonly IReadOnlyList<ShadowSpec> CuraStamp =
    [
        new ShadowSpec(0, 0, 0, 5, White) { Inner = true },
        new ShadowSpec(0, 0, 0, 6.5f, new ColorToken(Color.FromRgb(0x1B, 0x5E, 0x4B))) { Inner = true },
    ];

    /// <summary>The stamp, 80 dp square with a corner of 12, on 120 × 120 dp of white.</summary>
    public static VisualNode Stamp() => Scene(120, 120, White,
        Place(20, 20, Box(new BoxStyle
        {
            Width = 80,
            Height = 80,
            CornerRadius = new CornerRadii(12),
            Background = new ColorToken(Color.FromRgb(0xE6, 0xEF, 0xEA)),
            Shadows = CuraStamp,
        })));

    private static VisualNode Card(IReadOnlyList<ShadowSpec> shadows, float corner) => Scene(180, 130, White,
        Place(30, 20, Box(new BoxStyle
        {
            Width = 120,
            Height = 80,
            CornerRadius = new CornerRadii(corner),
            Background = White,
            Shadows = shadows,
        })));

    /// <summary>A scene: its ground, clipped to its size, and each part placed on it.</summary>
    private static VisualNode Scene(float width, float height, ColorToken ground, params Positioned[] parts) =>
        Box(new BoxStyle { Width = width, Height = height, Background = ground, Clip = true },
            Stack(width: SizeValue.Fill, height: SizeValue.Fill, children: [.. parts]));

    /// <summary>A part placed from the scene's top start corner.</summary>
    private static Positioned Place(float start, float top, VisualNode part) => Positioned(part, top: top, start: start);

    /// <summary>A CSS <c>rgba()</c> as a token, the same in light and in dark.</summary>
    private static ColorToken Rgba(byte r, byte g, byte b, float alpha) =>
        new(Color.FromRgba(r, g, b, (byte)MathF.Round(alpha * 255)));
}
