using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A rasterizer as wide as <see cref="ApproximateTextMeasurer"/> measures, so what is drawn and what is measured agree as a
/// platform's own service makes them, and which remembers the words of each raster: a test names the text a frame drew
/// rather than guessing it from a width.
/// </summary>
internal sealed class NamedLinesRasterizer : ITextRasterizer
{
    private readonly Dictionary<byte[], string> _words = new(ReferenceEqualityComparer.Instance);

    public TextRaster? Rasterize(string content, TypeStyle style, TypeScale typeScale,
        float maxWidth, int maxLines, float scale, TextAlignment align)
    {
        if (string.IsNullOrEmpty(content)) return null;
        var measured = ApproximateTextMeasurer.Instance.Measure(content, style, typeScale, maxWidth, maxLines);
        var width = Math.Max(1, (int)MathF.Round(measured.Width * scale));
        var height = Math.Max(1, (int)(measured.Height * scale));
        var alpha = new byte[width * height];
        _words[alpha] = content;
        return new TextRaster(width, height, alpha);
    }

    /// <summary>The texts a frame drew, each with the place of its raster, in the order they were drawn.</summary>
    public IReadOnlyList<(string Text, Rect At, RRect? Clip)> Drawn(DisplayList frame)
    {
        var drawn = new List<(string, Rect, RRect?)>();
        foreach (var command in frame.Commands)
            if (command.Kind == DrawCommandKind.Texture && _words.TryGetValue(frame.Textures[command.TextureId].Alpha, out var words))
                drawn.Add((words, command.Shape.Rect, command.Clip));
        return drawn;
    }
}
