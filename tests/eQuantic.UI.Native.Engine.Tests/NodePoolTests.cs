using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The RealizeResult LIFETIME that unlocks node pooling — the exact ownership story whose absence
/// once rewrote trees under 155 retained results. Opt-in (`RecycleFrames`): a production shell
/// owns every frame it replaces and feeds it to the next; everything else keeps immutable trees.
/// </summary>
public class NodePoolTests
{
    private readonly ITestOutputHelper _output;
    public NodePoolTests(ITestOutputHelper output) => _output = output;

    private sealed class Page : Primitives.StatefulComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column(gap: Space.S2) { Padding = EdgeInsets.All(Space.S3) };
            for (var i = 0; i < 12; i++)
            {
                var row = new Row(gap: Space.S2);
                row.Add(new Box(new BoxStyle { Width = 24, Height = 24, Background = context.Theme.SurfaceSubtle }));
                row.Add(new Text($"Row {i}", TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1));
                row.Add(new Pressable(new Text("Open", TypeRole.Label, context.Theme.TextPrimary), () => { }));
                column.Add(row);
            }
            return column;
        }
    }

    [Fact]
    public void RecyclingHost_FeedsTheReplacedFrame_IntoTheNext()
    {
        var host = new PhotonHost(new Page(), PhotonTheme.Instance, TestSettings.Light, 400, 500)
        {
            RecycleFrames = true,
        };

        var first = host.RenderFrame(new DisplayListBuilder());
        var retained = new HashSet<LayoutNode>(ReferenceEqualityComparer.Instance);
        Collect(first.Root, retained);

        host.RenderFrame(new DisplayListBuilder(), 16);   // replaces FIRST → its tree parks in the pool
        var third = host.RenderFrame(new DisplayListBuilder(), 32);

        var reused = 0;
        CountReused(third.Root, retained, ref reused);
        reused.Should().BeGreaterThan(0,
            "the third frame is built from the first frame's recycled nodes");
        _output.WriteLine($"third frame reused {reused} of {retained.Count} first-frame nodes");
    }

    /// <summary>
    /// A recycling host fills the region lists of the frame before last (#2008), never the live frame's: the frame
    /// input reads stays whole while the next one is drawn, and a frame allocates no list it already holds.
    /// </summary>
    [Fact]
    public void RecyclingHost_FillsTheFrameBeforeLastsRegionLists_NeverTheLiveOnes()
    {
        var host = new PhotonHost(new Page(), PhotonTheme.Instance, TestSettings.Light, 400, 500) { RecycleFrames = true };

        var first = host.RenderFrame(new DisplayListBuilder());
        var second = host.RenderFrame(new DisplayListBuilder(), 16);
        var third = host.RenderFrame(new DisplayListBuilder(), 32);
        var fourth = host.RenderFrame(new DisplayListBuilder(), 48);

        third.HitRegions.Should().BeSameAs(first.HitRegions, "the third frame fills the first frame's lists");
        third.FocusStops.Should().BeSameAs(first.FocusStops);
        fourth.HitRegions.Should().BeSameAs(second.HitRegions);
        third.HitRegions.Should().NotBeSameAs(second.HitRegions, "the frame before it was still the one input read");
        fourth.HitRegions.Should().NotBeSameAs(third.HitRegions);
        fourth.HitRegions.Should().HaveCount(12, "every row's button registers again in the reused list");
    }

    /// <summary>A host that keeps its frames never hands one frame's lists to another.</summary>
    [Fact]
    public void DefaultHost_NeverReusesARetainedFramesRegionLists()
    {
        var host = new PhotonHost(new Page(), PhotonTheme.Instance, TestSettings.Light, 400, 500);

        var first = host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder(), 16);
        var third = host.RenderFrame(new DisplayListBuilder(), 32);

        third.HitRegions.Should().NotBeSameAs(first.HitRegions);
        first.HitRegions.Should().HaveCount(12, "a retained frame keeps what it registered");
    }

    private sealed class Counters : Primitives.StatefulComponent
    {
        public readonly int[] Presses = new int[6];

        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column(gap: Space.S2) { Padding = EdgeInsets.All(Space.S3) };
            for (var i = 0; i < Presses.Length; i++)
            {
                var at = i;
                column.Add(new Pressable(new Text($"Count {i}: {Presses[i]}", TypeRole.Label, context.Theme.TextPrimary),
                    () => SetState(() => Presses[at]++)));
            }
            return column;
        }
    }

    /// <summary>A press on a recycling host, many frames in, runs the control it lands on, and only that one: the
    /// reused lists hold this frame's regions, in this frame's order (#2008).</summary>
    [Fact]
    public void RecyclingHost_APressManyFramesIn_RunsTheControlItLandsOn()
    {
        var counters = new Counters();
        var host = new PhotonHost(counters, PhotonTheme.Instance, TestSettings.Light, 400, 500) { RecycleFrames = true };
        host.RenderFrame(new DisplayListBuilder());

        var at = 0f;
        for (var press = 0; press < 30; press++)
        {
            var target = press * 5 % counters.Presses.Length;
            var centre = host.LastFrame!.HitRegions[target].Bounds.Center;
            host.Tap(centre.X, centre.Y);
            host.RenderFrame(new DisplayListBuilder(), at += 16f);
        }

        counters.Presses.Should().Equal([5, 5, 5, 5, 5, 5], "thirty presses, five on each of the six buttons, each where it was aimed");
    }

    private sealed class SometimesListening : Primitives.StatefulComponent
    {
        public bool Listening = true;

        public void Stop() => SetState(() => Listening = false);

        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column(gap: Space.S2) { Padding = EdgeInsets.All(Space.S3) };
            column.Add(new Box(new BoxStyle { Width = 40, Height = 40, Background = context.Theme.SurfaceSubtle }));
            if (Listening)
                column.Add(new Listener(new Box(new BoxStyle { Width = 40, Height = 40, Background = context.Theme.Border }))
                {
                    OnPointerDown = _ => { },
                });
            return column;
        }
    }

    /// <summary>A frame that fills the lists of a frame that had a listener records no pointer target before its own
    /// first listener, and none at all without one (#2008): the walk records from a frame's first listener, and a
    /// collector kept for reuse is not one it started.</summary>
    [Fact]
    public void RecyclingHost_AFrameWithNoListener_RecordsNoPointerTarget_AfterOneThatHadOne()
    {
        var page = new SometimesListening();
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 500) { RecycleFrames = true };

        var first = host.RenderFrame(new DisplayListBuilder());
        first.PointerTargets.Should().NotBeEmpty("the first frame has a listener");
        page.Stop();
        host.RenderFrame(new DisplayListBuilder(), 16);
        var third = host.RenderFrame(new DisplayListBuilder(), 32);

        third.HitRegions.Should().BeSameAs(first.HitRegions, "the third frame fills the first frame's lists");
        third.PointerTargets.Should().BeEmpty("a frame with no listener records no target");
    }

    [Fact]
    public void DefaultHost_NeverTouchesARetainedFrame()
    {
        var host = new PhotonHost(new Page(), PhotonTheme.Instance, TestSettings.Light, 400, 500);

        var retained = host.RenderFrame(new DisplayListBuilder());
        var rootChildren = retained.Root.Children.Count;
        var firstNodes = new HashSet<LayoutNode>(ReferenceEqualityComparer.Instance);
        Collect(retained.Root, firstNodes);

        RealizeResult last = retained;
        for (var frame = 1; frame <= 5; frame++)
            last = host.RenderFrame(new DisplayListBuilder(), frame * 16f);

        retained.Root.Children.Count.Should().Be(rootChildren, "a retained tree is immutable");
        var reused = 0;
        CountReused(last.Root, firstNodes, ref reused);
        reused.Should().Be(0, "without opt-in, no node is ever shared between frames");
    }

    private static void Collect(LayoutNode node, HashSet<LayoutNode> into)
    {
        into.Add(node);
        foreach (var child in node.Children) Collect(child, into);
    }

    private static void CountReused(LayoutNode node, HashSet<LayoutNode> pool, ref int reused)
    {
        if (pool.Contains(node)) reused++;
        foreach (var child in node.Children) CountReused(child, pool, ref reused);
    }
}
