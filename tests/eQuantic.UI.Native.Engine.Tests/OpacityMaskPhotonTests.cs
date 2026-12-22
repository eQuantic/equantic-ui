using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// An <see cref="OpacityMask"/> on Photon (#1938): the node lays out as its child, draws the child into one
/// masked layer whose geometry is the vocabulary's on the node's laid-out bounds, takes the stop texture from
/// the host's cache, and shows in the Reference backend's pixels as the mask says.
/// </summary>
public class OpacityMaskPhotonTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static readonly ColorToken Ink = new(Color.FromRgb(20, 20, 20));

    private static PhotonHost Host(VisualNode root, int width, int height, float scale = 1) =>
        new(root, Theme, TestSettings.Light, width, height) { RenderScale = scale, SmoothScroll = false };

    private static DisplayList Frame(PhotonHost host)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        return builder.Build();
    }

    private static VisualNode Block(float width, float height) =>
        new Primitives.Box(new BoxStyle { Width = width, Height = height, Background = Ink });

    [Fact]
    public void TheNode_TakesNoSpaceOfItsOwn_ItsParentSizesItAsTheChild()
    {
        var plain = new Row(gap: 0);
        plain.Add(Block(60, 30));
        plain.Add(Block(40, 30));
        var masked = new Row(gap: 0);
        masked.Add(new OpacityMask(new LinearOpacityGradient(90, [new(0, 1), new(1, 0)]), Block(60, 30)));
        masked.Add(Block(40, 30));

        var a = LayoutEngine.Layout(plain, 200, 100, new LayoutContext(Theme, new ApproximateTextMeasurer()));
        var b = LayoutEngine.Layout(masked, 200, 100, new LayoutContext(Theme, new ApproximateTextMeasurer()));

        b.Children[0].Bounds.Should().Be(a.Children[0].Bounds, "the mask is the child's size");
        b.Children[1].Bounds.Should().Be(a.Children[1].Bounds, "and moves nothing after it");
    }

    [Fact]
    public void TheLayer_HoldsTheChild_AndCarriesTheMasksGeometryOnTheLaidOutBounds()
    {
        var mask = new RadialOpacityGradient(new(0.7f, 0.35f), RadialExtent.Fraction(0.7f, 0.7f),
            [new(0.35f, 1), new(0.76f, 0)]);
        var root = new Primitives.Box(new BoxStyle { Padding = EdgeInsets.All(20) }, new OpacityMask(mask, Block(200, 100)));

        var commands = Frame(Host(root, 300, 200)).Commands.ToArray();

        var begin = commands.Single(c => c.Kind == DrawCommandKind.BeginLayer);
        var layer = begin.OpacityMask!.Value;
        layer.Local.Should().Be(new Rect(20, 20, 200, 100), "the node's bounds, where the padding put them");
        layer.Kind.Should().Be(PaintKind.RadialGradient);
        layer.Start.Should().Be(new Point(20 + 0.7f * 200, 20 + 0.35f * 100), "the centre as fractions of the box");
        layer.End.Should().Be(new Point(0.7f * 200, 0.7f * 100), "the radii");
        var at = Array.FindIndex(commands, c => c.Kind == DrawCommandKind.BeginLayer);
        var end = Array.FindIndex(commands, c => c.Kind == DrawCommandKind.EndLayer);
        commands[(at + 1)..end].Should().Contain(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == Ink.Light,
            "the child is drawn inside the layer");
    }

    [Fact]
    public void ALinearMask_CarriesItsAxisThroughTheBoundsCentre()
    {
        var root = new Primitives.Box(new BoxStyle { Padding = EdgeInsets.All(20) },
            new OpacityMask(new LinearOpacityGradient(180, [new(0, 1), new(1, 0)]), Block(200, 100)));

        var layer = Frame(Host(root, 300, 200)).Commands.ToArray()
            .Single(c => c.Kind == DrawCommandKind.BeginLayer).OpacityMask!.Value;

        layer.Kind.Should().Be(PaintKind.LinearGradient);
        layer.Start.X.Should().BeApproximately(120, 1e-3f);
        layer.Start.Y.Should().BeApproximately(20, 1e-3f, "180 degrees runs top to bottom, from the box's top edge");
        layer.End.Y.Should().BeApproximately(120, 1e-3f);
    }

    [Fact]
    public void TwoMasksOfEqualStops_AcrossFrames_HandTheRendererOneTexture()
    {
        var column = new Column(gap: 4);
        column.Add(new OpacityMask(new LinearOpacityGradient(90, [new(0.2f, 1), new(0.8f, 0)]), Block(80, 20)));
        column.Add(new OpacityMask(new RadialOpacityGradient(new(0.5f, 0.5f), RadialExtent.ClosestSide, [new(0.2f, 1), new(0.8f, 0)]), Block(80, 20)));
        var host = Host(column, 200, 100);

        var first = Frame(host);
        var second = Frame(host);

        var textures = first.Commands.ToArray().Where(c => c.OpacityMask is not null).Select(c => first.Textures[c.TextureId]).ToArray();
        textures.Should().HaveCount(2);
        textures[0].Should().BeSameAs(textures[1], "equal resolved stops share one texture");
        second.Commands.ToArray().Where(c => c.OpacityMask is not null).Select(c => second.Textures[c.TextureId])
            .Should().AllSatisfy(t => t.Should().BeSameAs(textures[0]), "and a frame later it is the same instance, which the renderer keeps uploaded");
    }

    [Fact]
    public void TheMask_FadesTheChildInThePixels_AtEveryScale()
    {
        foreach (var scale in new[] { 1f, 2.625f })
        {
            var root = new Primitives.Box(new BoxStyle { Padding = EdgeInsets.All(10) },
                new OpacityMask(new LinearOpacityGradient(90, [new(0, 1), new(1, 0)]), Block(100, 40)));
            var width = (int)(120 * scale);
            var height = (int)(60 * scale);
            var list = new DisplayListBuilder();
            var host = Host(root, 120, 60, scale);
            host.RenderFrame(list);
            using var backend = new ReferenceBackend();
            using var surface = backend.CreateSurface(width, height);
            backend.Render(list.Build(), surface);
            var pixels = new byte[width * height * 4];
            surface.ReadPixelsSrgb(pixels);

            int Green(float xDp) => pixels[((int)(30 * scale) * width + (int)(xDp * scale)) * 4 + 1];
            // The page is white and the block near-black: a fade lightens the block toward the page, left to right.
            Green(15).Should().BeLessThan(Green(60), $"at {scale}x the block fades toward the page as it goes right");
            Green(60).Should().BeLessThan(Green(105));
            Green(105).Should().BeGreaterThan(200, "almost gone at its end");
        }
    }
}
