using eQuantic.Samples;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// CURA'S FIELD, FROM A THEME ALONE (#815, task 9.2): the sample's <c>/fields</c> screen draws Cura's label 16 on 22, bold,
/// in the text colour, read from a Photon frame. The browser reads the same from the computed style
/// (<c>fields.spec.ts</c>).
/// </summary>
public class CurasFieldDrawsItsBrandsLabelTests
{
    private sealed class Remembering : ITextRasterizer
    {
        private readonly FixedWidthRasterizer _inner = new();

        public List<(string Content, TypeStyle Style)> Drawn { get; } = [];

        public TextRaster? Rasterize(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines,
            float scale, TextAlignment align)
        {
            Drawn.Add((content, style));
            return _inner.Rasterize(content, style, typeScale, maxWidth, maxLines, scale, align);
        }
    }

    [Theory]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.Dark)]
    public void CurasLabelIsSixteenOnTwentyTwo_Bold_InTheTextColour(ThemeMode mode)
    {
        var words = new Remembering();
        var host = new PhotonHost(new FieldsScreen(), PhotonTheme.Instance, TestSettings.In(mode), 800, 3000)
        {
            TextRasterizer = words,
        };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        var commands = builder.Build().Commands.ToArray();

        var style = words.Drawn.Should().Contain(run => run.Content == "Full name").Subject.Style;
        style.Size.Should().Be(16);
        style.LineHeight.Should().Be(22);
        style.Weight.Should().Be(FontWeight.Bold);

        var ink = FieldsScreen.Cura.TextPrimary.Resolve(mode, ContrastLevel.Standard);
        commands.Should().Contain(c => c.Glyphs && c.Shape.Rect.Width == "Full name".Length * 8 && c.Shape.Rect.Height == 22
            && c.Paint.Color == ink, "the label is drawn in the text colour");
    }
}
