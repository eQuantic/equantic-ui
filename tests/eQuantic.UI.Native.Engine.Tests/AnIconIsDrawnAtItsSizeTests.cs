using System.Text;
using System.Text.RegularExpressions;
using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// AN ICON IS DRAWN AT THE SIZE ITS LANGUAGE STATES (#2571): Material's 18 dp beside Photon's 20 and Material's 40, any
/// size above zero. Photon rasterizes the glyph on the device pixels the icon's box covers and keeps the raster by those
/// pixels, so a size is rasterized once; the web lowers an <c>&lt;svg&gt;</c> of the size asked. The golden is the
/// picture on both targets, and the assertions beside it are the sizes themselves (<c>docs/PROVING.md</c>, 8).
/// </summary>
public class AnIconIsDrawnAtItsSizeTests
{
    private static readonly float[] Sizes = [18, 20, 40];

    /// <summary>The icons of 18, 20 and 40 dp beside each other, then a spinner of 18.</summary>
    private static VisualNode Scene()
    {
        var row = new Row(gap: Space.S3) { Cross = CrossAlign.Center, Padding = EdgeInsets.All(Space.S3) };
        foreach (var size in Sizes) row.Add(new Icon(Icons.CheckCircle, size));
        row.Add(new Spinner(18));
        return row;
    }

    private const float Width = 160;
    private const float Height = 64;

    private static DisplayList Realize(VisualNode root, float scale, IIconRasterizer rasterizer, IAppTheme? theme = null,
        float width = Width, float height = Height)
    {
        var host = new PhotonHost(root, theme ?? PhotonTheme.Instance, TestSettings.Light, width, height)
        {
            IconRasterizer = rasterizer,
            RenderScale = scale,
        };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        return builder.Build();
    }

    /// <summary>The pixels each icon is asked for: its size in dp at the render scale, a fraction rounded to the whole
    /// device pixels its box covers, as a fill's is.</summary>
    [Theory]
    [InlineData(1f, 18f, 18)]
    [InlineData(1f, 20f, 20)]
    [InlineData(1f, 40f, 40)]
    [InlineData(1f, 7f, 7)]
    [InlineData(2f, 18f, 36)]
    [InlineData(2f, 18.5f, 37)]
    [InlineData(3f, 18f, 54)]
    public void TheGlyphIsRasterized_OnThePixelsItsSizeCovers(float scale, float size, int pixels)
    {
        var rasterizer = new Recorder();

        var list = Realize(new Icon(Icons.Search, size), scale, rasterizer);

        rasterizer.Asked.Should().Equal((pixels, pixels));
        var drawn = list.Commands.ToArray().Single(command => command.Kind == DrawCommandKind.Texture);
        (drawn.Shape.Rect.Width * scale).Should().BeApproximately(pixels, 0.01f, "a texel is one device pixel");
        list.Textures.Should().ContainSingle().Which.Width.Should().Be(pixels);
    }

    /// <summary>The raster is kept by the pixels it was made on: two icons of a size share it, and another size has its
    /// own, in the same frame and in the next.</summary>
    [Fact]
    public void EachSizeIsRasterizedOnce_AndSizesDoNotShareARaster()
    {
        var rasterizer = new Recorder();
        var row = new Row(gap: 4);
        foreach (var size in (float[])[18, 18, 20, 40, 20]) row.Add(new Icon(Icons.Search, size));
        var host = new PhotonHost(row, PhotonTheme.Instance, TestSettings.Light, 200, 60) { IconRasterizer = rasterizer };

        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        host.RenderFrame(new DisplayListBuilder());

        rasterizer.Asked.Should().Equal((18, 18), (20, 20), (40, 40));
        builder.Build().Commands.ToArray().Where(command => command.Kind == DrawCommandKind.Texture)
            .Select(command => (int)command.Shape.Rect.Width).Should().Equal(18, 18, 20, 40, 20);
        builder.Build().Textures.Select(texture => texture.Width).Should().Equal(18, 20, 40);
    }

    [Fact]
    public void EighteenBesideTwentyAndForty_OnPhoton()
    {
        var list = Realize(Scene(), 2, new PortableIconRasterizer());

        var glyphs = list.Commands.ToArray().Where(command => command.Kind == DrawCommandKind.Texture).ToList();
        glyphs.Select(glyph => glyph.Shape.Rect.Width).Should().Equal(Sizes);
        glyphs.Select(glyph => glyph.Shape.Rect.Height).Should().Equal(Sizes);

        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface((int)Width * 2, (int)Height * 2);
        backend.Render(list, surface);
        GoldenImage.Match(surface, "icon-sizes");
    }

    [Fact]
    public void EighteenBesideTwentyAndForty_OnTheWeb()
    {
        using var tester = new ComponentTester(PhotonTheme.Instance, width: Width);
        tester.Pump(Scene());

        // The three icons and the spinner's own <svg>.
        SvgSizes(tester).Should().Equal(("18px", "18px"), ("20px", "20px"), ("40px", "40px"), ("18px", "18px"));
        var text = new StringBuilder("### web\n").Append(tester.Html.Replace("><", ">\n<", StringComparison.Ordinal))
            .Append("\n### css\n").Append(tester.Css.Replace("}", "}\n", StringComparison.Ordinal));
        GoldenImage.MatchText(text.ToString(), "icon-sizes-web");
    }

    /// <summary>A button's leading icon that names no size is drawn at the size its language states for the button's size
    /// (#2570): Material's 20 at its default, the small, and 24 at the medium, and Photon's own 20.</summary>
    [Fact]
    public void AButtonsIcon_IsTheSizeItsLanguageStates_OnBothTargets()
    {
        foreach (var (theme, stated, size) in new (IAppTheme, SizeVariant?, int)[]
                 {
                     (MaterialTheme.Instance, null, 20), (MaterialTheme.Instance, SizeVariant.Medium, 24),
                     (PhotonTheme.Instance, null, 20),
                 })
        {
            var button = new Button("Search", size: stated, leading: new Icon(Icons.Search));
            var rasterizer = new Recorder();
            Realize(button, 1, rasterizer, theme, width: 240);
            rasterizer.Asked.Should().Equal([(size, size)], $"{theme.GetType().Name} draws the icon at {size}");

            using var tester = new ComponentTester(theme, width: 240);
            tester.Pump(button);
            SvgSizes(tester).Should().Equal([($"{size}px", $"{size}px")], $"the web draws it at {size} too");
        }
    }

    /// <summary>A chip's check, its remove glyph and the stepper's glyphs, which Material states at 18.</summary>
    [Fact]
    public void MaterialsChipAndStepperGlyphs_AreEighteen()
    {
        VisualNode[] controls =
        [
            new Chip("All", ChipKind.Filter, selected: true, onPressed: () => { }),
            new Chip("Ana", ChipKind.Input, onRemove: () => { }),
            new Stepper(2, _ => { }),
        ];

        foreach (var control in controls)
        {
            var rasterizer = new Recorder();
            Realize(control, 1, rasterizer, MaterialTheme.Instance, width: 240);

            rasterizer.Asked.Should().NotBeEmpty().And.OnlyContain(asked => asked.Width == 18 && asked.Height == 18, control.GetType().Name);
        }
    }

    /// <summary>The width and height of each <c>&lt;svg&gt;</c> of the frame, as the atomic rules its classes name write
    /// them.</summary>
    private static List<(string Width, string Height)> SvgSizes(ComponentTester tester)
    {
        var css = tester.Css;
        return Svgs(tester.Root).Select(svg => (Rule(svg, "width"), Rule(svg, "height"))).ToList();

        static IEnumerable<HtmlNode> Svgs(HtmlNode node) =>
            (node.Tag == "svg" ? [node] : Array.Empty<HtmlNode>()).Concat(node.Children.SelectMany(Svgs));

        string Rule(HtmlNode node, string property) => node.Attributes["class"]!.Split(' ')
            .Select(name => Regex.Match(css, $@"\.{name}\{{{property}:([^;}}]+)\}}"))
            .Single(match => match.Success).Groups[1].Value;
    }

    /// <summary>Remembers the pixels every raster was asked for, and answers them blank.</summary>
    private sealed class Recorder : IIconRasterizer
    {
        public List<(int Width, int Height)> Asked { get; } = [];

        public TextRaster? Rasterize(IconGlyph glyph, float widthDp, float heightDp, float scale)
        {
            var (width, height) = ((int)MathF.Ceiling(widthDp * scale), (int)MathF.Ceiling(heightDp * scale));
            Asked.Add((width, height));
            return new TextRaster(width, height, new byte[width * height]);
        }
    }
}
