using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// BoxStyle's 2-stop gradient (the engine fence's exact primitive, animation slice 2) and its first
/// consumer, the Skeleton shimmer: a split-gradient glint sweeping -100%→100% on the 1.4s clock
/// inside the placeholder's clipping rrect. Reduce Motion HIDES the decorative layer entirely
/// (LoopMotion.HideAtRest) — the spec's plain-SurfaceSubtle behavior — and stops the frame loop.
/// </summary>
public class GradientShimmerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static DrawCommand[] Render(VisualNode root, float timeMs = 0, bool reducedMotion = false)
    {
        var builder = new DisplayListBuilder();
        PhotonRealizer.Realize(root, 200, 40, Theme, TestSettings.Light with { ReducedMotion = reducedMotion }, builder,
            timeMs: timeMs);
        return builder.Build().Commands.ToArray();
    }

    [Fact]
    public void GradientBox_EmitsPaintLinearAcrossTheBounds_ToRight()
    {
        var box = new Box(new BoxStyle
        {
            Width = 120,
            Height = 40,
            Background = Brush.Linear(GradientDirection.ToRight, Theme.SurfaceHighlight, new ColorToken(Color.Transparent)),
        });

        var fill = Render(box).Single(c => c.Kind == DrawCommandKind.FillRRect);

        fill.Paint.Kind.Should().Be(PaintKind.LinearGradient);
        fill.Paint.GradientStart.Should().Be(new Point(0, 0));
        fill.Paint.GradientEnd.Should().Be(new Point(120, 0), "ToRight spans the box width");
        fill.Paint.Color.Should().Be(Theme.SurfaceHighlight.Resolve(ThemeMode.Light, ContrastLevel.Standard));
        fill.Paint.EndColor.Should().Be(Color.Transparent);
    }

    [Fact]
    public void GradientBox_ToBottom_SpansTheHeight()
    {
        var box = new Box(new BoxStyle
        {
            Width = 120,
            Height = 40,
            Background = Brush.Linear(GradientDirection.ToBottom, Theme.Scrim, new ColorToken(Color.Transparent)),
        });

        var fill = Render(box).Single(c => c.Kind == DrawCommandKind.FillRRect);
        fill.Paint.GradientEnd.Should().Be(new Point(0, 40));
    }

    /// <summary>
    /// The DIAGONAL axes run as CSS places a corner's gradient line (#1955): perpendicular to the
    /// diagonal through the other two corners, so the middle of the gradient passes through them, and
    /// <c>ToBottomLeft</c> is the same line mirrored. No engine change was needed: the axis was always
    /// a pair of arbitrary points, so the diagonals are pure realizer work.
    /// </summary>
    [Fact]
    public void GradientBox_Diagonals_RunAsCssPlacesThem()
    {
        Point Start(GradientDirection direction) => Fill(direction).Paint.GradientStart;
        Point End(GradientDirection direction) => Fill(direction).Paint.GradientEnd;

        // On the 120 x 40 box the line runs through the centre (60, 20) along (40, 120), and half of it
        // is the half-diagonal's projection on it: the end is the centre plus (12, 36). Corner to corner,
        // as it ran before #1955, put the top-right corner 90% of the way along; this line puts it at 50%.
        Start(GradientDirection.ToBottomRight).Should().Be(new Point(48, -16));
        End(GradientDirection.ToBottomRight).Should().Be(new Point(72, 56));

        Start(GradientDirection.ToBottomLeft).Should().Be(new Point(72, -16), "the same line, mirrored");
        End(GradientDirection.ToBottomLeft).Should().Be(new Point(48, 56));

        var right = Fill(GradientDirection.ToBottomRight).Paint;
        var axis = right.GradientEnd - right.GradientStart;
        (new Point(120, 0) - right.GradientStart).Dot(axis).Should().Be(axis.Dot(axis) / 2,
            "the top-right corner sits at the middle of the line, as CSS's magic corners put it");
    }

    /// <summary>
    /// The GRID pattern on native: hairlines as ordinary fills, in the SAME phase as the CSS
    /// <c>background-size</c> tiling (rules start at the box origin and repeat every cell), drawn
    /// above the solid background and below the gradient — the web layer order.
    /// </summary>
    [Fact]
    public void GridPattern_EmitsHairlines_InTilePhase_AboveTheBackground()
    {
        var commands = Render(new Box(new BoxStyle
        {
            Width = 120,
            Height = 100,
            Background = Brush.Layered(Theme.Surface, new GridPattern(50, Theme.Border)),
        })).Where(c => c.Kind == DrawCommandKind.FillRRect).ToList();

        // 1 background + 3 vertical rules (x = 0, 50, 100) + 2 horizontal rules (y = 0, 50).
        commands.Should().HaveCount(6);
        commands[0].Paint.Color.Should().Be(Theme.Surface.Resolve(ThemeMode.Light, ContrastLevel.Standard),
            "the solid background paints first, with the grid over it");

        var vertical = commands.Skip(1).Take(3).Select(c => c.Shape.Rect.X).ToList();
        vertical.Should().Equal(0f, 50f, 100f);
        commands[1].Shape.Rect.Width.Should().Be(1);
        commands[1].Shape.Rect.Height.Should().Be(100, "a vertical rule spans the box height");

        var horizontal = commands.Skip(4).Select(c => c.Shape.Rect.Y).ToList();
        horizontal.Should().Equal(0f, 50f);
        commands[4].Shape.Rect.Width.Should().Be(120, "a horizontal rule spans the box width");
    }

    /// <summary>
    /// A rule wider than its cell fills the cell, as the web's hard-stop gradient does, so each axis is
    /// one fill over the box. The painter counted its rules from a start the rule's width pushed far
    /// before the box, one fill per period, so a wide rule cost a fill per dp of its width, and a
    /// width past a float's integers never reached the box at all (security review P1, #1937).
    /// </summary>
    [Fact]
    public void GridPattern_ARuleWiderThanItsCell_IsOneFillPerAxis()
    {
        var commands = Render(new Box(new BoxStyle
        {
            Width = 120,
            Height = 100,
            Background = new GridPattern(1, Theme.Border, 100_000),
        })).Where(c => c.Kind == DrawCommandKind.FillRRect).ToList();

        commands.Should().HaveCount(2, "the vertical rules fill the box, and so do the horizontal ones");
        commands.Select(c => c.Shape.Rect).Should().AllBeEquivalentTo(new Rect(0, 0, 120, 100));
        commands[0].Paint.Color.Should().Be(Theme.Border.Resolve(ThemeMode.Light, ContrastLevel.Standard));
    }

    /// <summary>
    /// A cell so small that its rules outnumber what any screen tells apart is drawn as what they average
    /// to: one fill per axis, at the share of each cell its rule covers. The painter drew every rule, a
    /// fill each, however many the box held.
    /// </summary>
    [Fact]
    public void GridPattern_RulesPastTheCap_AreOneFillPerAxis_AtTheShareTheyCover()
    {
        var commands = Render(new Box(new BoxStyle
        {
            Width = 120,
            Height = 100,
            Background = new GridPattern(0.004f, Theme.Border, 0.001f),
        })).Where(c => c.Kind == DrawCommandKind.FillRRect).ToList();

        commands.Should().HaveCount(2, "120 dp hold 30,000 rules of a 0.004 dp cell, past the painter's cap of 4,096");
        var border = Theme.Border.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        commands[0].Paint.Color.Should().Be(border.WithOpacity(0.25f), "each rule covers a quarter of its cell");
        commands[0].Shape.Rect.Should().Be(new Rect(0, 0, 120, 100));
    }

    private DrawCommand Fill(GradientDirection direction) => Render(new Box(new BoxStyle
    {
        Width = 120,
        Height = 40,
        Background = Brush.Linear(direction, Theme.Scrim, new ColorToken(Color.Transparent)),
    })).Single(c => c.Kind == DrawCommandKind.FillRRect);

    [Fact]
    public void GradientOverSolid_DrawsBothFills_SolidFirst()
    {
        var box = new Box(new BoxStyle
        {
            Width = 120,
            Height = 40,
            Background = Brush.Layered(Theme.SurfaceSubtle,
                Brush.Linear(GradientDirection.ToRight, new ColorToken(Color.Transparent), Theme.SurfaceHighlight)),
        });

        var fills = Render(box).Where(c => c.Kind == DrawCommandKind.FillRRect).ToList();

        fills.Should().HaveCount(2, "the gradient composes OVER the solid (CSS background parity)");
        fills[0].Paint.Kind.Should().Be(PaintKind.Solid);
        fills[1].Paint.Kind.Should().Be(PaintKind.LinearGradient);
    }

    [Fact]
    public void SkeletonShimmer_SweepsTheSplitGlint_InsideTheClippingRRect()
    {
        // t=700 (half of 1400): the glint layer sits at translateX(0) — centered over the base.
        var commands = Render(new Skeleton(SkeletonShape.Line, 160), timeMs: 700);

        var fills = commands.Where(c => c.Kind == DrawCommandKind.FillRRect).ToList();
        fills.Should().HaveCount(3, "base + the two mirrored gradient halves");
        fills[0].Paint.Kind.Should().Be(PaintKind.Solid);
        fills[0].Clip.Should().BeNull("the base IS the clip shape");

        var halves = fills.Skip(1).ToList();
        halves.Should().AllSatisfy(half =>
        {
            half.Paint.Kind.Should().Be(PaintKind.LinearGradient);
            half.Clip.Should().NotBeNull("the glint confines to the placeholder rrect");
            half.Transform.M31.Should().Be(0, "half period = layer at rest position");
        });
        // Mirrored: first half fades IN (transparent → highlight), second fades OUT.
        halves[0].Paint.Color.A.Should().Be(0);
        halves[0].Paint.EndColor.A.Should().BeGreaterThan(0);
        halves[1].Paint.Color.A.Should().BeGreaterThan(0);
        halves[1].Paint.EndColor.A.Should().Be(0);
    }

    [Fact]
    public void SkeletonUnderReduceMotion_IsThePlainPlaceholder_AndStopsTheLoop()
    {
        var builder = new DisplayListBuilder();
        var frame = PhotonRealizer.Realize(new Skeleton(SkeletonShape.Line, 160), 200, 40, Theme,
            TestSettings.Light with { ReducedMotion = true }, builder, timeMs: 700);

        frame.HasActiveMotion.Should().BeFalse("a hidden decorative loop must not keep frames hot");
        var fills = builder.Build().Commands.ToArray().Where(c => c.Kind == DrawCommandKind.FillRRect).ToList();
        fills.Should().HaveCount(1, "HideAtRest removes the glint entirely — spec B16's static SurfaceSubtle");
        fills[0].Paint.Kind.Should().Be(PaintKind.Solid);
    }

    [Theory]
    [InlineData(ThemeMode.Light, "skeleton-shimmer-light")]
    [InlineData(ThemeMode.Dark, "skeleton-shimmer-dark")]
    public void SkeletonShimmer_GoldenAtHalfPeriod(ThemeMode mode, string golden)
    {
        var column = new Column(gap: Space.S2) { Padding = EdgeInsets.All(Space.S2) };
        column.Add(new Skeleton(SkeletonShape.Line, 208));
        var row = new Row(gap: Space.S2);
        row.Add(new Skeleton(SkeletonShape.Circle, 32));
        row.Add(new Skeleton(SkeletonShape.Block, 168, 32));
        column.Add(row);

        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(240, 76);
        var host = new PhotonHost(column, PhotonTheme.Instance, TestSettings.In(mode), 240, 76);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, timeMs: 700);
        backend.Render(builder.Build(), surface);

        GoldenImage.Match(surface, golden);
    }
}
