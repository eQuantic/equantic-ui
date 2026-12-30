using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;

namespace eQuantic.UI.Native.Components;

/// <summary>A page of a text's color glyphs as the engine draws it (<see cref="ColorGlyphPage"/>, #1073), kept with the text's
/// raster so a frame uploads neither again.</summary>
public sealed class ColorGlyphTexture
{
    private TextureData? _outline;

    /// <param name="page">The page the platform's text service made.</param>
    public ColorGlyphTexture(ColorGlyphPage page)
    {
        X = page.X;
        Y = page.Y;
        Texture = TextureData.Rgba(page.Width, page.Height, page.Rgba);
    }

    /// <summary>The page's left edge, in device pixels from the raster's.</summary>
    public int X { get; }

    /// <summary>The page's top edge, in device pixels from the raster's.</summary>
    public int Y { get; }

    /// <summary>The glyphs in their own colours.</summary>
    public TextureData Texture { get; }

    /// <summary>The same glyphs as coverage alone, for a paint that goes through every glyph: a gradient. Made when one asks.</summary>
    internal TextureData Outline => _outline ??= Coverage(Texture);

    private static TextureData Coverage(TextureData color)
    {
        var alpha = new byte[color.Width * color.Height];
        for (var i = 0; i < alpha.Length; i++) alpha[i] = color.Alpha[i * 4 + 3];
        return new TextureData(color.Width, color.Height, alpha);
    }
}
