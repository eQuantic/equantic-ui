using eQuantic.UI.Primitives;

namespace HydrationSite;

/// <summary>
/// The theme the section of <see cref="Pages.BrandedPage"/> wraps itself in (#2300): Photon's, with a text face that
/// ships its file, the site's own, and a code face of its own.
/// </summary>
public sealed class BrandTheme : IAppTheme
{
    private static readonly IAppTheme Photon = PhotonTheme.Instance;

    private static readonly FontFamily Code = new("Victor Mono");

    public FontFamily? TextFamily => Fonts.EQuanticTestFace;
    public FontFamily? MonoFamily => Code;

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
    public VariantColors Colors(Variant variant) => Photon.Colors(variant);
    public TypeStyle Type(TypeRole role) => Photon.Type(role);
    public IReadOnlyList<ShadowSpec> Elevation(int level) => Photon.Elevation(level);
    public float Shape(ShapeScale scale) => Photon.Shape(scale);
}
