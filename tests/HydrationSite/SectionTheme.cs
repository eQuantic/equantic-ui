using eQuantic.UI.Primitives;

namespace HydrationSite;

/// <summary>
/// Photon with an ink, a focus ring, a hint, a selection and scrollbars of its own, each another at More: the theme
/// <see cref="Pages.ColoursPage"/>'s sections stand in (#2310, #2311).
/// </summary>
public sealed class SectionTheme : IAppTheme
{
    private static readonly IAppTheme Photon = PhotonTheme.Instance;

    public ColorToken TextPrimary { get; } = new ColorToken(new Color(0x7A, 0x10, 0x20, 255), new Color(0xFF, 0xB0, 0xB8, 255))
        .WithMore(new Color(0x4A, 0x00, 0x0C, 255), new Color(0xFF, 0xDD, 0xE0, 255));
    public ColorToken FocusRing { get; } = new ColorToken(new Color(0xB0, 0x00, 0x60, 255), new Color(0xFF, 0x90, 0xD0, 255))
        .WithMore(new Color(0x70, 0x00, 0x40, 255), new Color(0xFF, 0xD0, 0xEE, 255));
    public ColorToken Placeholder { get; } = new ColorToken(new Color(0x10, 0x5A, 0x7A, 255), new Color(0xA0, 0xD8, 0xF0, 255))
        .WithMore(new Color(0x00, 0x30, 0x46, 255), new Color(0xD8, 0xF2, 0xFF, 255));
    public ColorToken Selection { get; } = new(new Color(0x20, 0x60, 0x20, 255));
    public ColorToken? OnSelection { get; } = new ColorToken(new Color(0xF0, 0xF0, 0x10, 255));
    public ColorToken ScrollbarThumb { get; } = new(new Color(0x7A, 0x10, 0x20, 255));

    public ColorToken Background => Photon.Background;
    public ColorToken Surface => Photon.Surface;
    public ColorToken SurfaceSubtle => Photon.SurfaceSubtle;
    public ColorToken SurfaceHighlight => Photon.SurfaceHighlight;
    public ColorToken Border => Photon.Border;
    public ColorToken BorderStrong => Photon.BorderStrong;
    public ColorToken TextSecondary => Photon.TextSecondary;
    public ColorToken TextMuted => Photon.TextMuted;
    public ColorToken TextInverse => Photon.TextInverse;
    public ColorToken LinkColor => Photon.LinkColor;
    public ColorToken Scrim => Photon.Scrim;
    public float DisabledOpacity => Photon.DisabledOpacity;
    public VariantColors Colors(Variant variant) => Photon.Colors(variant);
    public TypeStyle Type(TypeRole role) => Photon.Type(role);
    public IReadOnlyList<ShadowSpec> Elevation(int level) => Photon.Elevation(level);
    public float Shape(ShapeScale scale) => Photon.Shape(scale);
}
