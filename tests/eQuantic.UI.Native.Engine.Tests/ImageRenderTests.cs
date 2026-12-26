using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>W4 images: the Rgba8 texture path — platform decode via IImageLoader, fit math in the
/// realizer, texel color (not tint) on the NORMATIVE Reference. No loader → placeholder box.</summary>
public class ImageRenderTests
{
    private sealed class FakeLoader : IImageLoader
    {
        // 2×1: left red, right transparent — enough to prove color and alpha survive.
        public RgbaImage? Load(string source) => source == "ok"
            ? new RgbaImage(2, 1, new byte[] { 255, 0, 0, 255, 0, 0, 0, 0 })
            : null;
    }

    [Fact]
    public void RgbaTexture_DrawsTexelColor_OnTheReference()
    {
        var texture = TextureData.Rgba(2, 1, new byte[] { 255, 0, 0, 255, 0, 0, 0, 0 });
        var builder = new DisplayListBuilder();
        builder.Clear(new Color(0, 0, 0, 255));
        builder.Texture(new Rect(0, 0, 2, 1), new Color(255, 255, 255, 255), texture);

        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(2, 1);
        backend.Render(builder.Build(), surface);
        var rgba = new byte[8];
        surface.ReadPixelsSrgb(rgba);
        rgba[0].Should().BeGreaterThan(200, "the texel's RED draws, not the tint");
        rgba[1].Should().BeLessThan(30);
        rgba[4].Should().Be(0, "the transparent texel leaves the clear");
    }

    [Fact]
    public void Image_ContainFits_AndFailedDecodeFallsBack()
    {
        var row = new Row(gap: 0) { Width = SizeValue.Fill };
        row.Add(new Image("ok", 100, 100, ImageFit.Contain));
        row.Add(new Image("missing", 40, 40));

        var host = new PhotonHost(row, PhotonTheme.Instance, TestSettings.Light, 360, 200)
        {
            ImageLoader = new FakeLoader(),
        };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        var list = builder.Build();

        list.Textures.Should().HaveCount(1, "one decoded image; the failed one draws the placeholder");
        var command = default(DrawCommand);
        foreach (var c in list.Commands) if (c.Kind == DrawCommandKind.Texture) command = c;
        // Contain on a 2×1 source in a 100×100 slot: full width, height 50, centered vertically.
        command.Shape.Rect.Width.Should().Be(100);
        command.Shape.Rect.Height.Should().Be(50);
        command.Shape.Rect.Y.Should().Be(25);
    }

    /// <summary>The destination of the one texture a frame with <paramref name="image"/> draws.</summary>
    private static Rect DrawnAt(Image image)
    {
        var row = new Row(gap: 0) { Width = SizeValue.Fill };
        row.Add(image);
        var host = new PhotonHost(row, PhotonTheme.Instance, TestSettings.Light, 400, 400) { ImageLoader = new FakeLoader() };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        var list = builder.Build();
        foreach (var command in list.Commands)
            if (command.Kind == DrawCommandKind.Texture) return command.Shape.Rect;
        throw new InvalidOperationException("no texture drawn");
    }

    [Fact]
    public void AFocalPoint_HoldsThePicturesPointAtTheSameFractionOfTheBox()
    {
        // A 2x1 picture covering a round 220 frame is 440 wide: 220 of overflow. Centred, it starts at
        // -110; held at 0.3 its point at 30% stands at 30% of the box, so it starts at -66 (#1785).
        DrawnAt(new Image("ok", 220, 220, cornerRadius: new CornerRadii(110))).X.Should().Be(-110);
        var held = DrawnAt(new Image("ok", 220, 220,
            focalPoint: new Point(0.3f, 0.7f),
            cornerRadius: new CornerRadii(110)));

        held.X.Should().BeApproximately(-66f, 0.01f);
        held.Width.Should().Be(440);
        (0.3f * held.Width + held.X).Should().BeApproximately(0.3f * 220, 0.01f, "the picture's 30% stands at the box's 30%");
    }

    [Fact]
    public void AZoom_DrawsCloserAroundTheFocalPoint_AndStillCoversTheBox()
    {
        var drawn = DrawnAt(new Image("ok", 220, 220, focalPoint: new Point(0.3f, 0.7f), zoom: 1.5f));

        drawn.Width.Should().BeApproximately(660f, 0.01f, "the 440 of the fit, half as large again");
        drawn.Height.Should().BeApproximately(330f, 0.01f);
        (0.3f * drawn.Width + drawn.X).Should().BeApproximately(0.3f * 220, 0.01f, "the focal point keeps its place");
        (0.7f * drawn.Height + drawn.Y).Should().BeApproximately(0.7f * 220, 0.01f);
        drawn.X.Should().BeLessThanOrEqualTo(0);
        drawn.Right.Should().BeGreaterThanOrEqualTo(220, "the frame never shows past the picture's edge");
        drawn.Y.Should().BeLessThanOrEqualTo(0);
        drawn.Bottom.Should().BeGreaterThanOrEqualTo(220);
    }

    [Theory]
    [InlineData(-0.1f, 0.5f, 1f)]
    [InlineData(0.5f, 1.1f, 1f)]
    [InlineData(0.5f, 0.5f, 0.9f)]
    [InlineData(0.5f, 0.5f, float.PositiveInfinity)]
    public void AFocalPointOffThePicture_OrAZoomBelowItsFit_IsRefused(float x, float y, float zoom)
    {
        var build = () => new Image("ok", 220, 220, focalPoint: new Point(x, y), zoom: zoom);

        build.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void FixedImage_RefusesColumnStretch()
    {
        // The layout contract: stretch fills AUTO cross sizes only — an Image's size is always
        // explicit (the constructor demands it), so a stretching Column must not widen it.
        var column = new Column(gap: 0) { Width = SizeValue.Fill }; // Cross defaults to Stretch
        column.Add(new Image("x", 240, 160));

        var host = new PhotonHost(column, PhotonTheme.Instance, TestSettings.Light, 800, 600);
        var frame = host.RenderFrame(new DisplayListBuilder());
        frame.Root.Children[0].Bounds.Width.Should().Be(240, "explicit sizes hug under Stretch");
        frame.Root.Children[0].Bounds.Height.Should().Be(160);
    }

    // -- The box, measured in the room it is given (#682) ---------------------------------------------

    /// <summary>The picture of design.md's cases: 1200 by 900.</summary>
    private static ImageSource Wide => new("wide.png", 1200, 900);

    private static Image Filling(float ratio = 4f / 5) => new(Wide, SizeValue.Fill, aspectRatio: ratio);

    /// <summary>The frame's bounds of <paramref name="root"/>, measured with no loader anywhere.</summary>
    private static LayoutNode Measure(VisualNode root) =>
        LayoutEngine.Layout(root, 1000, 2000, new LayoutContext(PhotonTheme.Instance, ApproximateTextMeasurer.Instance));

    /// <summary>The node of the one image under <paramref name="node"/>.</summary>
    private static LayoutNode ImageIn(LayoutNode node) =>
        Find(node) ?? throw new InvalidOperationException("no image laid out");

    private static LayoutNode? Find(LayoutNode node) =>
        node.Source is Image ? node : node.Children.Select(Find).FirstOrDefault(found => found is not null);

    private static (float Width, float Height) SizeOf(LayoutNode node) => (node.Bounds.Width, node.Bounds.Height);

    private static Box Column600(params VisualNode[] children) => new(new BoxStyle { Width = 600 }, ColumnOf(children));

    private static Column ColumnOf(params VisualNode[] children) => ColumnOf(CrossAlign.Stretch, children);

    private static Column ColumnOf(CrossAlign cross, params VisualNode[] children)
    {
        var column = new Column(gap: 0) { Cross = cross };
        foreach (var child in children) column.Add(child);
        return column;
    }

    private static Row RowOf(params VisualNode[] children) => RowOf(CrossAlign.Center, children);

    private static Row RowOf(CrossAlign cross, params VisualNode[] children)
    {
        var row = new Row(gap: 0) { Cross = cross };
        foreach (var child in children) row.Add(child);
        return row;
    }

    public static TheoryData<string, Image, float, float> Boxes => new()
    {
        { "both given", new Image(Wide, 320, 200), 320, 200 },
        { "a width, the source's aspect", new Image(new ImageSource("a.png", 1080, 1447), 540), 540, 540 / (1080f / 1447) },
        { "a height, the source's aspect", new Image(new ImageSource("logo.png", 132, 35), height: 35), 132, 35 },
        { "neither", new Image(new ImageSource("a.png", 240, 160)), 240, 160 },
        { "a fill in a column", Filling(), 600, 750 },
        { "a fill on both, the column hugs the height", new Image(Wide, SizeValue.Fill, SizeValue.Fill), 600, 450 },
        { "the window less an inset", new Image(Wide, SizeValue.WindowMinus(400), aspectRatio: 4f / 5), 600, 750 },
    };

    [Theory]
    [MemberData(nameof(Boxes))]
    public void TheBox_FollowsFromItsSizesAndItsAspect(string _, Image image, float width, float height)
    {
        var box = ImageIn(Measure(Column600(image)));

        box.Bounds.Width.Should().BeApproximately(width, 0.01f);
        box.Bounds.Height.Should().BeApproximately(height, 0.01f);
    }

    [Fact]
    public void AFillOnBothAxes_InABoxOfBothSizes_IsTheBox() =>
        SizeOf(ImageIn(Measure(new Box(new BoxStyle { Width = 600, Height = 400 },
            new Image(Wide, SizeValue.Fill, SizeValue.Fill))))).Should().Be((600f, 400f));

    [Fact]
    public void AFillWithNothingToFill_AndNoAspect_HasNoExtentThere() =>
        SizeOf(ImageIn(Measure(Column600(new Image("a.png", SizeValue.Fill, SizeValue.Fill))))).Should().Be((600f, 0f));

    [Fact]
    public void AFill_BesideAFixedSibling_TakesWhatIsLeft()
    {
        var row = new Box(new BoxStyle { Width = 600 }, RowOf(Filling(), new Box(new BoxStyle { Width = 200, Height = 100 })));

        SizeOf(ImageIn(Measure(row))).Should().Be((400f, 500f));
    }

    /// <summary>A number holds an image rigid on the line's axis alone (the web's <c>flex-shrink: 0</c>): in a row, a
    /// height that is a number leaves a filling width free to give room back.</summary>
    [Fact]
    public void AFill_BesideAFixedSibling_GivesRoomBack_WhateverItsOtherSide()
    {
        var sibling = () => new Box(new BoxStyle { Width = 200, Height = 10 });

        SizeOf(ImageIn(Measure(new Box(new BoxStyle { Width = 600 }, RowOf(new Image(Wide, SizeValue.Fill, 200), sibling())))))
            .Should().Be((400f, 200f));
        SizeOf(ImageIn(Measure(new Box(new BoxStyle { Width = 600, Height = 400 },
            RowOf(new Image(Wide, SizeValue.Fill, SizeValue.Fill), sibling()))))).Should().Be((400f, 400f));
    }

    /// <summary>The same down a column: a width that is a number leaves a filling height free to give room back, and a
    /// height that is a number keeps a filling width's image as tall as it says.</summary>
    [Fact]
    public void InAColumn_AFilledHeightGivesRoomBack_AndAStatedOneDoesNot()
    {
        var below = () => new Box(new BoxStyle { Width = 10, Height = 200 });
        var frame = (Image image) => new Box(new BoxStyle { Width = 600, Height = 600 },
            ColumnOf(CrossAlign.Start, image, below()));

        SizeOf(ImageIn(Measure(frame(new Image(Wide, 200, SizeValue.Fill))))).Should().Be((200f, 400f));
        SizeOf(ImageIn(Measure(frame(new Image(Wide, SizeValue.Fill, 500))))).Should().Be((600f, 500f));
    }

    [Fact]
    public void ALineThatStretches_DoesNotStretchTheDerivedAxis()
    {
        var row = new Box(new BoxStyle { Width = 600 }, RowOf(CrossAlign.Stretch, Filling(), new Box(new BoxStyle { Width = 200, Height = 900 })));

        SizeOf(ImageIn(Measure(row))).Should().Be((400f, 500f));
    }

    [Fact]
    public void AStretchingColumn_DoesNotStretchAHeightAlone()
    {
        var column = new Box(new BoxStyle { Width = 600 }, ColumnOf(CrossAlign.Stretch, new Image(new ImageSource("logo.png", 132, 35), height: 35)));

        SizeOf(ImageIn(Measure(column))).Should().Be((132f, 35f));
    }

    [Fact]
    public void AHeightThatFills_TakesItsWidthFromTheAspect()
    {
        var row = new Box(new BoxStyle { Width = 600, Height = 400 }, RowOf(CrossAlign.Stretch,
            new Image(Wide, height: SizeValue.Fill)));

        var box = ImageIn(Measure(row));
        box.Bounds.Width.Should().BeApproximately(533.33f, 0.01f);
        box.Bounds.Height.Should().Be(400);
    }

    /// <summary>A height that fills a column that takes its height from its content has nothing to fill: the box is the
    /// source's own size, which the web states in the picture's place (<c>contain-intrinsic-size</c>), and none where the
    /// source states none.</summary>
    [Fact]
    public void AHeightThatFillsNothing_IsTheSourcesOwnSize_OrNothing()
    {
        SizeOf(ImageIn(Measure(Column600(ColumnOf(CrossAlign.Start, new Image(Wide, height: SizeValue.Fill))))))
            .Should().Be((1200f, 900f));
        SizeOf(ImageIn(Measure(Column600(ColumnOf(CrossAlign.Start,
            new Image(Wide, height: SizeValue.Fill, aspectRatio: 4f / 5)))))).Should().Be((1200f, 1500f));
        SizeOf(ImageIn(Measure(Column600(ColumnOf(CrossAlign.Start,
            new Image("a.png", height: SizeValue.Fill, aspectRatio: 4f / 5)))))).Should().Be((0f, 0f));
    }

    [Fact]
    public void AFill_InAVerticalScroller_KeepsItsAspectAndScrolls()
    {
        var scroller = new Box(new BoxStyle { Width = 600, Height = 300 }, new ScrollView(Filling()));

        SizeOf(ImageIn(Measure(scroller))).Should().Be((600f, 750f));
    }

    [Fact]
    public void InAHorizontalScroller_AHeightGivesTheWidth_AndAFillDerivesFromTheSource()
    {
        var bounded = new Box(new BoxStyle { Width = 600 }, new ScrollView(
            new Image(Wide, height: 200, aspectRatio: 4f / 5), ScrollAxis.Horizontal));
        SizeOf(ImageIn(Measure(bounded))).Should().Be((160f, 200f));

        var unbounded = new Box(new BoxStyle { Width = 600 }, new ScrollView(
            new Image(new ImageSource("a.png", 240, 160), SizeValue.Fill, aspectRatio: 2), ScrollAxis.Horizontal));
        SizeOf(ImageIn(Measure(unbounded))).Should().Be((240f, 120f), "a fill with nothing to fill derives");
    }

    [Fact]
    public void ACapAroundAFillingImage_CapsTheBox_NotTheImage()
    {
        var capped = Measure(new Box(new BoxStyle { Width = 600, MaxHeight = 300 }, Filling()));

        SizeOf(ImageIn(capped)).Should().Be((600f, 750f));
        capped.Bounds.Height.Should().Be(300);
    }

    [Fact]
    public void AFixedImage_InAnOverflowingRow_KeepsItsSize()
    {
        var row = new Box(new BoxStyle { Width = 300 }, RowOf(new Image(Wide, 200, 100), new Box(new BoxStyle { Width = 200, Height = 10 })));

        SizeOf(ImageIn(Measure(row))).Should().Be((200f, 100f));
    }

    [Fact]
    public void ADerivedWidth_InAnOverflowingRow_IsKept()
    {
        var row = new Box(new BoxStyle { Width = 300 }, RowOf(new Image(Wide, height: 150), new Box(new BoxStyle { Width = 200, Height = 10 })));

        SizeOf(ImageIn(Measure(row))).Should().Be((200f, 150f));
    }

    [Fact]
    public void AFillingImage_WithNoLoader_DrawsThePlaceholderInItsAspectsBox()
    {
        var host = new PhotonHost(Column600(Filling()), PhotonTheme.Instance, TestSettings.Light, 800, 900);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);

        builder.Build().Commands.ToArray().Should().Contain(command =>
            command.Kind == DrawCommandKind.FillRRect && command.Shape.Rect.Width == 600 && command.Shape.Rect.Height == 750);
    }
}
