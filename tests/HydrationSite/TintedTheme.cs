using eQuantic.UI.Primitives;

namespace HydrationSite;

/// <summary>
/// Photon with a primary of its own: a theme the runtime does not carry, so its data crosses to the browser as a script
/// the page links (#2283), and a page hydrates as the server drew it only when that script ran before the boot.
/// The site takes it when its configuration says <c>HydrationSite:Theme</c> is <c>tinted</c>.
/// </summary>
public sealed class TintedTheme : IAppTheme
{
    private static readonly IAppTheme Photon = PhotonTheme.Instance;

    public ColorToken Background => Photon.Background;
    public ColorToken Surface => Photon.Surface;
    public ColorToken SurfaceSubtle => Photon.SurfaceSubtle;
    public ColorToken SurfaceHighlight => Photon.SurfaceHighlight;
    public ColorToken Border => Photon.Border;
    public ColorToken BorderStrong => Photon.BorderStrong;
    public ColorToken TextPrimary => Photon.TextPrimary;
    public ColorToken TextSecondary => Photon.TextSecondary;
    public ColorToken TextMuted => Photon.TextMuted;
    public ColorToken TextInverse => Photon.TextInverse;
    public ColorToken FocusRing => Photon.FocusRing;
    public ColorToken LinkColor => Photon.LinkColor;
    public ColorToken Scrim => Photon.Scrim;
    public float DisabledOpacity => Photon.DisabledOpacity;

    public VariantColors Colors(Variant variant) => variant == Variant.Primary
        ? new VariantColors(
            new ColorToken(new Color(0x1B, 0x5E, 0x4B, 255)),
            new ColorToken(new Color(0xFF, 0xFF, 0xFF, 255)),
            new ColorToken(new Color(0x12, 0x45, 0x37, 255)),
            new ColorToken(new Color(0xE3, 0xF1, 0xEC, 255)),
            new ColorToken(new Color(0x12, 0x45, 0x37, 255)))
        : Photon.Colors(variant);

    public TypeStyle Type(TypeRole role) => Photon.Type(role);
    public IReadOnlyList<ShadowSpec> Elevation(int level) => Photon.Elevation(level);
    public float Shape(ShapeScale scale) => Photon.Shape(scale);
}
