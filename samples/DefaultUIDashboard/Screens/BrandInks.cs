using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>
/// The samples' brand (#2464): values of the app's own, which no theme declares and every theme can carry. Each sample
/// lays it over Photon's theme in its <c>Program.cs</c>, <c>PhotonTheme.Instance.With(values: [new BrandInks()])</c>,
/// and <see cref="BrandSpecimen"/> reads it with <c>context.Theme.Value&lt;BrandInks&gt;()</c>.
/// <para>
/// A record and nothing else: C# gives it its copy and its equality, and a colour is a <see cref="ColorToken"/>, so it
/// follows the light and dark modes and the raised contrast on every target as the theme's own colours do. The web
/// receives it with the theme, and Photon reads it from the theme it draws with.
/// </para>
/// <para>
/// One file, compiled into both samples: the dashboard transpiles it, and PhotonDesktop links it
/// (<c>&lt;Compile Include … Link&gt;</c>).
/// </para>
/// </summary>
public sealed record BrandInks
{
    /// <summary>The brand's ink, the colour its marks and its display line are drawn in. Each of its six legs differs,
    /// so a page that resolved it by the wrong mode or the wrong contrast shows another colour. Its Medium pair, which
    /// Android's middle contrast setting selects, sits between its Standard and its More ones; a browser reports no
    /// middle level, so a page paints the Standard pair or the More one.</summary>
    public ColorToken Ink { get; init; } = new ColorToken(Color.FromRgb(0x9A, 0x3A, 0x12), Color.FromRgb(0xF4, 0xA2, 0x78))
        .WithMedium(Color.FromRgb(0x7C, 0x2D, 0x0B), Color.FromRgb(0xF9, 0xB9, 0x98))
        .WithMore(Color.FromRgb(0x5E, 0x1F, 0x04), Color.FromRgb(0xFF, 0xD2, 0xBA));

    /// <summary>The wash the ink is set on: a tint of the ink in light, a shade of it in dark, and further from the
    /// ink at each step of the raised contrast.</summary>
    public ColorToken Wash { get; init; } = new ColorToken(Color.FromRgb(0xFB, 0xEC, 0xE2), Color.FromRgb(0x3B, 0x21, 0x15))
        .WithMedium(Color.FromRgb(0xFD, 0xF3, 0xEC), Color.FromRgb(0x2A, 0x18, 0x0D))
        .WithMore(Color.FromRgb(0xFF, 0xFA, 0xF6), Color.FromRgb(0x1C, 0x0C, 0x05));

    /// <summary>The brand's display line: a serif face the platform supplies, set italic and bold.</summary>
    public TypeStyle Display { get; init; } =
        TypeStyle.OfSize(28, FontWeight.Bold, 0f, TypeScaling.Linear(1, 1.3f)) with { Italic = true, Family = new FontFamily("Georgia") };
}
