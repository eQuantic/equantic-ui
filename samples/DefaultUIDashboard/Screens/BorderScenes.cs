using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>
/// A box's borders as design languages state them (#712), written from their values, and the definition's own cases,
/// each at its own size.
/// <para>
/// One file, compiled into both samples, as <see cref="ShadowScenes"/> is: the dashboard serves it at <c>/borders</c>
/// and PhotonDesktop links it, so the native tests draw each scene through Photon's Reference backend into the golden
/// both targets are compared with (<c>scripts/check-cross-target-goldens.cs</c>).
/// </para>
/// </summary>
public static class BorderScenes
{
    private static readonly ColorToken White = new(Color.White);
    private static readonly ColorToken Black = new(Color.Black);

    /// <summary>A side of 6 alone on a box with a radius of 20, 140 × 100 dp on white: CSS tapers it around the corner.</summary>
    public static VisualNode SideAlone() => Scene(140, 100, White,
        Place(20, 20, Box(new BoxStyle
        {
            Width = 100,
            Height = 60,
            CornerRadius = new CornerRadii(20),
            BorderWidth = 6,
            BorderColor = Black,
            BorderSides = BorderSides.Bottom,
        })));

    /// <summary>A scene: its ground, clipped to its size, and each part placed on it.</summary>
    private static VisualNode Scene(float width, float height, ColorToken ground, params Positioned[] parts) =>
        Box(new BoxStyle { Width = width, Height = height, Background = ground, Clip = true },
            Stack(width: SizeValue.Fill, height: SizeValue.Fill, children: [.. parts]));

    /// <summary>A part placed from the scene's top start corner.</summary>
    private static Positioned Place(float start, float top, VisualNode part) => Positioned(part, top: top, start: start);
}
