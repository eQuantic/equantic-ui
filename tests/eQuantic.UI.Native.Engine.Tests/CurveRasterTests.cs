using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a raster made for a scale may cost, and where it stands (#2430): never a texture a GPU refuses, never a whole
/// artwork for each shape of it, and never beside the place its box has at rest.
/// </summary>
public class CurveRasterTests
{
    /// <summary>A turned curve has no pixel grid to line up with, and is made at the scale it is drawn at, up to the
    /// largest raster and no further.</summary>
    [Fact]
    public void ATurnedCurve_IsNeverLargerThanTheLargestRaster()
    {
        var builder = new DisplayListBuilder();
        builder.PushTransform(Matrix2D.Scale(3, 3));
        builder.PushTransform(Matrix2D.Rotation(0.02f) * Matrix2D.Scale(4, 4));

        var curve = CurveRaster.Of(builder, new Rect(0, 0, 1500, 900), deviceScale: 3, drawnScale: 12);

        // The device's own scale asks for 4500 pixels, which is past the largest raster by itself: what it always was.
        curve.Pixels.Width.Should().Be(4500);
        CurveRaster.Of(builder, new Rect(0, 0, 600, 300), 3, 12).Pixels.Width.Should().BeInRange(4095, 4097);
        CurveRaster.Of(builder, new Rect(0, 0, 100, 50), 3, 12).Pixels.Width.Should().Be(1200);
    }

    /// <summary>A loop that pulses scales the paint about the centre of the box where it landed on its pixels, so the
    /// curve keeps that centre at every size of the pulse.</summary>
    [Theory]
    [InlineData(1.001f)]
    [InlineData(1.37f)]
    public void ACurveThatPulses_KeepsTheCentreItHasAtRest(float pulse)
    {
        var box = new Rect(20.3f, 31.4f, 24, 24);
        var builder = new DisplayListBuilder();
        var centre = builder.OnDevicePixels(box).Center;
        builder.PushPaintTransform(Matrix2D.Translation(-centre.X, -centre.Y) * Matrix2D.Scale(pulse, pulse)
            * Matrix2D.Translation(centre.X, centre.Y));

        var curve = CurveRaster.Of(builder, box, 1, pulse);

        var corner = builder.CurrentTransform.Transform(new Point(curve.Quad.X, curve.Quad.Y));
        (corner.X + curve.Pixels.Left + curve.Pixels.BoxWidth / 2).Should().BeApproximately(centre.X, 0.02f);
        (corner.Y + curve.Pixels.Top + curve.Pixels.BoxHeight / 2).Should().BeApproximately(centre.Y, 0.02f);
    }

    /// <summary>The bytes of coverage one frame of <paramref name="drawing"/> asks for, scaled by <paramref name="scale"/>.</summary>
    private static (long Bytes, int Rasters, int Widest) Asked(VectorDrawing drawing, float side, float scale)
    {
        var page = new Box(new BoxStyle { Width = side, Height = side, Transform = Transform2D.Scale(scale) }, new Drawing(drawing, side));
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, side, side)
        {
            IconRasterizer = new BlankRasterizer(),
            RenderScale = 2,
        };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        var textures = builder.Build().Textures;
        return (textures.Sum(texture => (long)texture.Alpha.Length), textures.Count, textures.Max(texture => texture.Width));
    }

    /// <summary>A map of twenty shapes a side, magnified four times: each shape's raster is the part of the map it covers,
    /// and together they are about the map once.</summary>
    [Fact]
    public void AMagnifiedMap_RasterizesEachShapeWhereItIs()
    {
        var shapes = new List<VectorShape>();
        for (var row = 0; row < 20; row++)
            for (var column = 0; column < 20; column++)
                shapes.Add(new VectorShape($"M{column * 10} {row * 10}h10v10h-10Z", VectorPaint.Solid(Color.FromRgb((byte)column, (byte)row, 9)), VectorPaint.None));

        var (bytes, rasters, widest) = Asked(new VectorDrawing(0, 0, 200, 200, shapes), side: 400, scale: 4);

        rasters.Should().Be(400);
        widest.Should().BeInRange(160, 164, "a shape is a twentieth of 3200 pixels, and one more on each side");
        bytes.Should().BeLessThan(12_000_000, "the map is 10.2 million pixels, once");
    }

    /// <summary>An illustration whose shapes each cover all of it cannot be cut, and past a frame's budget it is drawn from
    /// the rasters it has at rest.</summary>
    [Fact]
    public void ShapesThatEachCoverTheWhole_KeepTheirRestingRasters()
    {
        var shapes = new List<VectorShape>();
        for (var at = 0; at < 40; at++)
            shapes.Add(new VectorShape($"M0 0H200V200H0V{at + 1}Z", VectorPaint.Solid(Color.FromRgb((byte)at, 0, 9)), VectorPaint.None));

        var (_, rasters, widest) = Asked(new VectorDrawing(0, 0, 200, 200, shapes), side: 400, scale: 4);

        rasters.Should().Be(40);
        widest.Should().Be(800, "forty rasters of 3200 pixels a side are 400 megabytes");
    }

    /// <summary>A stroke reaches half its width past its path, and its raster holds all of it.</summary>
    [Fact]
    public void AStrokesRaster_HoldsItsWholeWidth()
    {
        var line = new VectorShape("M50 100H150", VectorPaint.None, VectorPaint.Solid(Color.FromRgb(0, 0, 0)), StrokeWidth: 20);

        var (bytes, _, widest) = Asked(new VectorDrawing(0, 0, 200, 200, [line]), side: 200, scale: 1.5f);

        // Three device pixels a unit: 120 units across, and 20 down.
        widest.Should().BeInRange(360, 364);
        (bytes / widest).Should().BeInRange(60, 64);
    }

    /// <summary>A line being edited is as long as what was typed: under a scale its raster stops at the largest one.</summary>
    [Theory]
    [InlineData(20, 1920)]
    [InlineData(400, 9600)]
    public void AnEditedFieldsRaster_StopsAtTheLargest(int letters, int expected)
    {
        var words = new string('m', letters);
        var page = new Box(new BoxStyle { Width = 300, Height = 60, Transform = Transform2D.Scale(4) }, new TextEntry(words, _ => { }));
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 300, 60)
        {
            TextRasterizer = new EightWide(),
            RenderScale = 3,
        };
        host.RenderFrame(new DisplayListBuilder());
        var field = host.LastFrame!.TextRegions.Single().Bounds;
        host.PressDown(field.X + field.Width / 2, field.Y + field.Height / 2);
        host.PressUp(field.X + field.Width / 2, field.Y + field.Height / 2);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);

        builder.Build().Textures.Max(texture => texture.Width).Should().Be(expected);
    }

    /// <summary>
    /// The ink a rasterizer draws above the line box rises above a field's box, as it does above a <see cref="Text"/>'s: the
    /// words stand on the line the caret is on, whether the field is read, edited, or edited past its width, where it is a
    /// window along the line and cuts nothing of the ink above it.
    /// </summary>
    [Theory]
    [InlineData(4, false, 1f)]
    [InlineData(4, true, 1f)]
    [InlineData(200, true, 1f)]
    [InlineData(4, false, 2f)]
    [InlineData(200, true, 2f)]
    public void AFieldsInkAboveTheLine_RisesAboveItsBox(int letters, bool edited, float scale)
    {
        var page = new Box(new BoxStyle { Padding = EdgeInsets.All(60) },
            new Box(new BoxStyle { Width = 120, Transform = scale == 1 ? null : Transform2D.Scale(scale) },
                new TextEntry(new string('m', letters), _ => { })));
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 200)
        {
            TextRasterizer = new EightWide { Above = 3 },
            RenderScale = 2,
        };
        host.RenderFrame(new DisplayListBuilder());
        var field = host.LastFrame!.TextRegions.Single().Bounds;
        if (edited)
        {
            host.PressDown(field.X + field.Width / 2, field.Y + field.Height / 2);
            host.PressUp(field.X + field.Width / 2, field.Y + field.Height / 2);
        }
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);

        var words = builder.Build().Commands.ToArray().Last(command => command.Kind == DrawCommandKind.Texture);
        words.Shape.Rect.Y.Should().BeApproximately(60 - 3, 0.01f);
        // The cut is in device pixels, where the words' own rect is in the field's space.
        if (letters > 100) words.Clip!.Value.Rect.Y.Should().BeApproximately(words.Transform.M22 * words.Shape.Rect.Y + words.Transform.M32, 0.01f);
        else words.Clip.Should().BeNull();
    }

    private sealed class BlankRasterizer : IIconRasterizer
    {
        public TextRaster? Rasterize(IconGlyph glyph, float widthDp, float heightDp, float scale)
        {
            var (width, height) = ((int)MathF.Ceiling(widthDp * scale), (int)MathF.Ceiling(heightDp * scale));
            return new TextRaster(width, height, new byte[width * height]);
        }
    }

    /// <summary>Every letter eight dp wide, on one line, with <see cref="Above"/> dp of ink over the line box.</summary>
    private sealed class EightWide : ITextRasterizer
    {
        public int Above { get; init; }

        public TextRaster? Rasterize(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines, float scale, TextAlignment align)
        {
            var (width, height) = ((int)MathF.Ceiling(MathF.Min(content.Length * 8, maxWidth) * scale), (int)MathF.Ceiling((Above + style.LineHeight) * scale));
            return new TextRaster(width, height, new byte[width * height], (int)(Above * scale));
        }
    }
}
