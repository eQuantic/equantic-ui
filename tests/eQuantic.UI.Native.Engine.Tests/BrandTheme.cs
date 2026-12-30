using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A theme the way an app writes one (the three apps measured for #2568, Cura, the site and falei.pt, each did): the
/// whole <see cref="IAppTheme"/> and a palette of its own, and no slot. It forwards the type scale, the elevations and
/// the shape scale to <see cref="PhotonTheme"/> and states its own colours, its own outline, its own quiet surface and a
/// disabled opacity of 0.45 (falei.pt's), so a button drawn under it has no recipe of the theme's to follow, and is drawn
/// by the SDK's own from THIS palette.
/// </summary>
internal sealed class BrandTheme : IAppTheme
{
    private static readonly PhotonTheme Inner = PhotonTheme.Instance;

    private static ColorToken Pair(int light, int dark) => new(
        Color.FromRgb((byte)(light >> 16), (byte)(light >> 8), (byte)light),
        Color.FromRgb((byte)(dark >> 16), (byte)(dark >> 8), (byte)dark));

    public ColorToken Background => Pair(0xFAF7F0, 0x1A1713);
    public ColorToken Surface => Pair(0xFFFFFF, 0x24201A);
    public ColorToken SurfaceSubtle => Pair(0xEFE6D2, 0x332C22);
    public ColorToken SurfaceHighlight => Pair(0xE4D8BD, 0x40382B);
    public ColorToken Border => Pair(0xD9CFB8, 0x4A4130);
    public ColorToken BorderStrong => Pair(0x8C3B5E, 0xD58BAA);
    public ColorToken TextPrimary => Pair(0x231F16, 0xF3EEDF);
    public ColorToken TextSecondary => Pair(0x5B5340, 0xC9BFA4);
    public ColorToken TextMuted => Pair(0x857B63, 0x9C927A);
    public ColorToken TextInverse => Pair(0xFAF7F0, 0x1A1713);
    public ColorToken FocusRing => Pair(0x1F7A4D, 0x4FD08C);
    public ColorToken LinkColor => Pair(0x1F7A4D, 0x4FD08C);
    public ColorToken Scrim => new(Color.FromRgba(0, 0, 0, 120));

    public float DisabledOpacity => 0.45f;

    public VariantColors Colors(Variant variant)
    {
        var quiet = new ColorToken(Color.Transparent);
        return variant switch
        {
            Variant.Primary => new VariantColors(Pair(0x1F7A4D, 0x4FD08C), Pair(0xFFFFFF, 0x0B2A1A), Pair(0x185F3C, 0x6FE0A5),
                Pair(0xD3EBDD, 0x174A30), Pair(0x0F4A2B, 0xBEEFD3)),
            Variant.Secondary => new VariantColors(Pair(0x8C3B5E, 0xD58BAA), Pair(0xFFFFFF, 0x3A0F23), Pair(0x6F2E4A, 0xE3A6C0),
                Pair(0xF3DCE6, 0x4B2335), Pair(0x4A1C30, 0xF5D3E1)),
            Variant.Destructive => new VariantColors(Pair(0xB3261E, 0xF2766E), Pair(0xFFFFFF, 0x410E0B), Pair(0x8C1D18, 0xF9A39D),
                Pair(0xF9DEDC, 0x601410), Pair(0x410E0B, 0xFFDAD6)),
            Variant.Success => new VariantColors(Pair(0x2E7D32, 0x7BD17F), Pair(0xFFFFFF, 0x0B2A0D), Pair(0x225E25, 0x9BE09E),
                Pair(0xDCEFDD, 0x1B4D1E), Pair(0x0B2A0D, 0xCFF2D1)),
            Variant.Warning => new VariantColors(Pair(0xB26A00, 0xF0B34D), Pair(0xFFFFFF, 0x2E1B00), Pair(0x8A5200, 0xF6C97C),
                Pair(0xFBE9CC, 0x4A2E00), Pair(0x2E1B00, 0xFFE4B8)),
            Variant.Info => new VariantColors(Pair(0x1565C0, 0x7DB4F2), Pair(0xFFFFFF, 0x0A2A4D), Pair(0x0F4E96, 0xA3CBF7),
                Pair(0xD8E6F7, 0x123B6B), Pair(0x0A2A4D, 0xD2E4FA)),
            Variant.Tertiary => new VariantColors(Pair(0x6A4C93, 0xBCA3E0), Pair(0xFFFFFF, 0x2A1646), Pair(0x523A75, 0xD2BFEE),
                Pair(0xE6DCF3, 0x3E2A5C), Pair(0x2A1646, 0xEADFFA)),
            Variant.Outline or Variant.Ghost => new VariantColors(quiet, TextPrimary, SurfaceSubtle, quiet, TextPrimary),
            _ => new VariantColors(quiet, LinkColor, quiet, quiet, LinkColor),
        };
    }

    public TypeStyle Type(TypeRole role) => Inner.Type(role);
    public IReadOnlyList<ShadowSpec> Elevation(int level) => Inner.Elevation(level);
    public float Shape(ShapeScale scale) => Inner.Shape(scale);
}
