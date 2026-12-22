using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A decoration may reach past the surface it sits on (#1938): a <see cref="Positioned"/> at negative offsets,
/// the stack's FIRST child, takes no part in the stack's layout, paints past its edges, behind the stack's later
/// children and above the background of the box the stack sits in, and a surface that clips cuts it. Cura's
/// azulejo is one: it reaches 64 dp above and 80 dp past the end of its section. No new member does any of it;
/// this pins what the stack already is, through the Reference backend, beside the web's own pin of the same
/// tree.
/// </summary>
public class OverhangTests
{
    private const int Width = 500;
    private const int Height = 400;

    private static readonly Color Page = Color.FromRgb(240, 240, 240);
    private static readonly Color Surface = Color.FromRgb(20, 60, 200);
    private static readonly Color Field = Color.FromRgb(210, 40, 40);
    private static readonly Color Content = Color.FromRgb(30, 170, 60);

    // The surface is 300 × 200 at (100, 100). The field is 300 × 100, placed 64 dp above the stack's top and
    // 80 dp past its end: x from 180 to 480, y from 36 to 136. The content is 120 × 60 at the stack's origin:
    // x from 100 to 220, y from 100 to 160, over the field where they meet (x 180 to 220, y 100 to 136).
    private static readonly (int X, int Y) AboveTheSurface = (300, 60);
    private static readonly (int X, int Y) PastItsEnd = (450, 120);
    private static readonly (int X, int Y) OverTheSurfacesBackground = (300, 120);
    private static readonly (int X, int Y) WhereTheContentMeetsTheField = (200, 120);
    private static readonly (int X, int Y) OnlyTheSurface = (120, 180);
    private static readonly (int X, int Y) InTheCornerTheClipRounds = (395, 105);

    private static VisualNode FieldBox() => new Primitives.Box(new BoxStyle
    {
        Width = 300,
        Height = 100,
        Background = new ColorToken(Field),
    });

    private static VisualNode ContentBox() => new Primitives.Box(new BoxStyle
    {
        Width = 120,
        Height = 60,
        Background = new ColorToken(Content),
    });

    /// <summary>The surface, its stack, and the field before or after the content.</summary>
    private static VisualNode Tree(bool clip, bool fieldFirst)
    {
        var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        var field = new Positioned(FieldBox(), top: -64, end: -80);
        if (fieldFirst) stack.Add(field);
        stack.Add(new Positioned(ContentBox(), top: 0, start: 0));
        if (!fieldFirst) stack.Add(field);
        var surface = new Primitives.Box(new BoxStyle
        {
            Width = 300,
            Height = 200,
            Background = new ColorToken(Surface),
            CornerRadius = new CornerRadii(40),
            Clip = clip,
        }, stack);
        return new Primitives.Box(new BoxStyle { Padding = EdgeInsets.All(100), Background = new ColorToken(Page) }, surface);
    }

    private static byte[] Render(VisualNode root)
    {
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, Width, Height) { SmoothScroll = false };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(Width, Height);
        backend.Render(builder.Build(), surface);
        var pixels = new byte[Width * Height * 4];
        surface.ReadPixelsSrgb(pixels);
        return pixels;
    }

    private static Color At(byte[] pixels, (int X, int Y) point)
    {
        var i = (point.Y * Width + point.X) * 4;
        return new Color(pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]);
    }

    private static void ShouldBe(Color actual, Color expected, string because)
    {
        foreach (var (name, a, e) in new[] { ("R", actual.R, expected.R), ("G", actual.G, expected.G), ("B", actual.B, expected.B) })
            Math.Abs(a - e).Should().BeLessThanOrEqualTo(2, $"{name} of {actual} against {expected}: {because}");
    }

    [Fact]
    public void TheField_AsTheStacksFirstChild_PaintsPastTheSurface_64DpAboveAndPastItsEnd()
    {
        var pixels = Render(Tree(clip: false, fieldFirst: true));

        ShouldBe(At(pixels, AboveTheSurface), Field, "64 dp above the surface's top edge, the field reaches the page");
        ShouldBe(At(pixels, PastItsEnd), Field, "past the surface's end by 80 dp, the field reaches the page");
        ShouldBe(At(pixels, (300, 30)), Page, "above the field's own top edge, nothing");
        ShouldBe(At(pixels, (490, 120)), Page, "past the field's own end edge, nothing");
    }

    [Fact]
    public void TheField_PaintsAboveTheSurfacesBackground_AndBehindTheLaterChildren()
    {
        var pixels = Render(Tree(clip: false, fieldFirst: true));

        ShouldBe(At(pixels, OverTheSurfacesBackground), Field, "above the background of the box the stack sits in");
        ShouldBe(At(pixels, WhereTheContentMeetsTheField), Content, "behind the content, which is a later child");
        ShouldBe(At(pixels, OnlyTheSurface), Surface, "where nothing reaches, the surface");
    }

    [Fact]
    public void WithTheFieldLast_TheContentIsUnderIt_SoThePinHoldsTheOrder()
    {
        var pixels = Render(Tree(clip: false, fieldFirst: false));

        ShouldBe(At(pixels, WhereTheContentMeetsTheField), Field, "a later child paints over an earlier one: the order is the whole rule");
    }

    [Fact]
    public void ASurfaceThatClips_CutsTheOverhang_AtItsRoundedRectangle()
    {
        var pixels = Render(Tree(clip: true, fieldFirst: true));

        ShouldBe(At(pixels, AboveTheSurface), Page, "the clip cuts what reaches above the surface");
        ShouldBe(At(pixels, PastItsEnd), Page, "and what reaches past its end");
        ShouldBe(At(pixels, OverTheSurfacesBackground), Field, "inside the surface the field still shows above its background");
        ShouldBe(At(pixels, InTheCornerTheClipRounds), Page,
            "in the corner a 40 dp radius rounds off, the field is cut at the arc and not at the rectangle");
    }

    [Fact]
    public void WithoutTheClip_ThatCornerShowsTheField_SoTheClipIsWhatCutIt()
    {
        var pixels = Render(Tree(clip: false, fieldFirst: true));

        ShouldBe(At(pixels, InTheCornerTheClipRounds), Field, "an unclipped field is there");
    }

    [Fact]
    public void TheField_TakesNoPartInTheStacksLayout()
    {
        var withField = LayoutEngine.Layout(Tree(clip: false, fieldFirst: true), Width, Height,
            new LayoutContext(PhotonTheme.Instance, new ApproximateTextMeasurer()));
        var without = LayoutEngine.Layout(Tree(clip: false, fieldFirst: false), Width, Height,
            new LayoutContext(PhotonTheme.Instance, new ApproximateTextMeasurer()));

        withField.Children[0].Bounds.Should().Be(without.Children[0].Bounds, "the surface is where it was, whatever the field does");
    }
}
