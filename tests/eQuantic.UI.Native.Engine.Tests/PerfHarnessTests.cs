using System.Linq;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The performance harness (plan W7): the numbers the definition of done PROMISES — "120 Hz with
/// zero steady-state allocations, all frame budgets met" — measured instead of assumed. What runs
/// here is the C# half of a frame (realize: layout + token resolve + emit); the GPU half is the
/// backends' and is covered by parity, not by CI timing.
/// <para>
/// The ceilings are REGRESSION rulers, not aspirations: pinned a margin above what the engine does
/// TODAY, so a change that doubles per-frame allocation or command count fails loudly, while the
/// ratchet can tighten as pooling/arena work lands. The printed numbers are the baseline record.
/// No ruler is a time: CI machines are shared, a flaky perf test teaches everyone to ignore it, and a
/// test decides on what happened, never on the clock (#2085). The realize time's alarm went in #2511 for
/// what a frame measures and walks, counted.
/// </para>
/// </summary>
[Collection(PerfHarnessCollection.Name)]
public class PerfHarnessTests
{
    private readonly ITestOutputHelper _output;

    public PerfHarnessTests(ITestOutputHelper output) => _output = output;

    /// <summary>A dashboard-shaped scene: 24 cards of text + buttons over a moving strip — dense
    /// enough that a structural regression moves the numbers, small enough to stay fast.</summary>
    private static VisualNode DenseScene(IAppTheme theme, bool gliding = false, TransitionSpec? motion = null,
        StyleDiff? pressed = null)
    {
        var page = new Column(gap: Space.S3) { Width = SizeValue.Fill };

        // The motion strip is what keeps NeedsRender true — the steady state being measured.
        page.Add(new LoopMotion(
            new Box(new BoxStyle
            {
                Width = SizeValue.Fixed(120),
                Height = SizeValue.Fixed(8),
                Background = theme.SurfaceHighlight,
                CornerRadius = new CornerRadii(4),
            }),
            LoopEffect.SlideX, -0.35f, 1.05f, 1200));

        for (var r = 0; r < 6; r++)
        {
            var row = new Row(gap: Space.S3) { Width = SizeValue.Fill };
            for (var c = 0; c < 4; c++)
            {
                var card = new Column(gap: Space.S2);
                card.Add(new Text($"Card {r}-{c}", TypeRole.Title, theme.TextPrimary, maxLines: 1));
                card.Add(new Text("Two lines of body copy that wrap and truncate the way a real card's copy does.",
                    TypeRole.BodyM, theme.TextSecondary, maxLines: 2));
                card.Add(new Button($"Open {r}-{c}", Variant.Outline, SizeVariant.Small));
                row.Add(new Flexible(new Box(new BoxStyle
                {
                    Width = SizeValue.Fill,
                    Background = theme.Surface,
                    CornerRadius = new CornerRadii(8),
                    Padding = EdgeInsets.All(Space.S3),
                    Elevation = gliding ? 1 : 0,
                    Transition = gliding ? motion ?? TransitionSpec.All() : null,
                    Pressed = pressed,
                }, card), 1));
            }
            page.Add(row);
        }
        return page;
    }

    /// <summary>
    /// The dense scene's shape built by STATEFUL components: a stateful page whose 24 cards are
    /// stateful too, each holding a count it shows. <see cref="DenseScene"/> has none, so the frame
    /// budget said nothing about what retaining an instance costs per frame (#950, plan section 5),
    /// which until the element tree was an identity string, a store write and a reconcile per stateful
    /// component, every frame.
    /// </summary>
    private sealed class StatefulDashboard : Primitives.StatefulComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            var theme = context.Theme;
            var page = new Column(gap: Space.S3) { Width = SizeValue.Fill };
            page.Add(new LoopMotion(
                new Box(new BoxStyle
                {
                    Width = SizeValue.Fixed(120),
                    Height = SizeValue.Fixed(8),
                    Background = theme.SurfaceHighlight,
                    CornerRadius = new CornerRadii(4),
                }),
                LoopEffect.SlideX, -0.35f, 1.05f, 1200));
            for (var r = 0; r < 6; r++)
            {
                var row = new Row(gap: Space.S3) { Width = SizeValue.Fill };
                for (var c = 0; c < 4; c++)
                    row.Add(new Flexible(new StatefulCard($"Card {r}-{c}"), 1));
                page.Add(row);
            }
            return page;
        }
    }

    private sealed class StatefulCard : Primitives.StatefulComponent
    {
        private int _opened;

        public StatefulCard(string title) => Title = title;

        public string Title { get; private set; }

        public override void AdoptConfig(UiComponent next)
        {
            if (next is StatefulCard card) Title = card.Title;
        }

        public override VisualNode Build(ComponentContext context)
        {
            var theme = context.Theme;
            var card = new Column(gap: Space.S2);
            card.Add(new Text(Title, TypeRole.Title, theme.TextPrimary, maxLines: 1));
            card.Add(new Text($"Opened {_opened} times", TypeRole.BodyM, theme.TextSecondary, maxLines: 2));
            card.Add(new Button("Open", Variant.Outline, SizeVariant.Small)
            {
                OnPressed = () => SetState(() => _opened++),
            });
            return new Box(new BoxStyle
            {
                Width = SizeValue.Fill,
                Background = theme.Surface,
                CornerRadius = new CornerRadii(8),
                Padding = EdgeInsets.All(Space.S3),
            }, card);
        }
    }

    /// <summary>
    /// The dense scene in a scroll view, every card gliding its colours, its shadow, its opacity and
    /// its transform: a screen whose nodes keep state between frames, which <see cref="DenseScene"/>
    /// has none of. Every track resolves on every frame, settled or not (#975).
    /// </summary>
    private static VisualNode GlidingScene(IAppTheme theme, TransitionSpec? motion = null, StyleDiff? pressed = null) =>
        new ScrollView(DenseScene(theme, gliding: true, motion, pressed)) { Height = SizeValue.Fill };

    private const int OverlayLayers = 8;

    /// <summary>
    /// The dense scene with EIGHT overlay layers on it. A frame is not one layout call: the realizer
    /// lays the page out and then each Overlay against the viewport, so anything built per call is
    /// built per LAYER — and <see cref="DenseScene"/> has no overlay at all, which is why the pooled
    /// budget could stay green while a per-call cost was crossing it on any screen with a menu, a
    /// sheet and a tooltip open. Found in review of the S5 visitor, which was built per call before
    /// it was cached on the context.
    /// </summary>
    private static Stack OverlayHeavyScene(IAppTheme theme, int layers = OverlayLayers)
    {
        var page = new Stack();
        page.Add(DenseScene(theme));
        for (var i = 0; i < layers; i++)
            page.Add(new Overlay(new Box(new BoxStyle
            {
                Width = SizeValue.Fixed(240),
                Height = SizeValue.Fixed(160),
                Background = theme.Surface,
                CornerRadius = new CornerRadii(8),
            }, new Text($"Layer {i}", TypeRole.BodyM, theme.TextPrimary, maxLines: 1))));
        return page;
    }

    private static PhotonHost Open(bool recycleFrames = false) =>
        Open(DenseScene(PhotonTheme.Instance), recycleFrames);

    private static PhotonHost Open(VisualNode scene, bool recycleFrames)
    {
        var host = new PhotonHost(scene, PhotonTheme.Instance,
            TestSettings.Light, 1280, 900)
        {
            RecycleFrames = recycleFrames,
        };
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    // ---- the rulers ------------------------------------------------------------------------------

    /// <summary>Managed bytes allocated per steady-state frame (motion running, no interaction).
    /// Baselines: 183 KB on 2026-08-07 morning; 106 KB same day after the path-string cache and
    /// the reused-builder loop (the shells' real pattern, measured here). What remains is the
    /// LayoutNode tree — pooling it needs an explicit RealizeResult lifetime first (a double
    /// buffer quietly rewrote retained trees under 155 tests). The ratchet tightens as that
    /// lands; it never loosens casually. LOWERED to 100 KB on 2026-10-17 (#950): a frame the loop
    /// asks for builds nothing now, and the scene measured 90.9 KB, from 114.8 KB on main the same
    /// day, where every frame rebuilt its 24 buttons.</summary>
    private const long AllocationCeilingBytesPerFrame = 100 * 1024;

    /// <summary>Draw commands the dense scene emits — the batching ruler (M1 spoke of a static
    /// dashboard under 30 DRAW CALLS after batching; commands are the pre-batch upper bound).
    /// Baseline 2026-08-07: 146.</summary>
    private const int CommandCeiling = 200;

    /// <summary>
    /// The same steady state with the SHELLS' configuration (RecycleFrames on): the LayoutNode tree
    /// feeds itself forward, and what remains per frame is scratch. Measured 2026-08-08 at
    /// 67.5 KB/frame on landing (from 106 KB without the pool) — the frame's region lists and
    /// scratch, the pool's next candidates.
    /// <para>
    /// Raised to 74 KB on 2026-08-15, with the reason measured rather than assumed: 71.4 KB of it
    /// is the drift a week of features left behind, and 0.75 KB is `VisualNode.Origin` — the
    /// design-mode source span added by the VS Code preview. That field is one pointer on EVERY
    /// node of a tree rebuilt each frame, and it is null in production, so the bytes buy nothing
    /// there. Removing it locally measures 71.4; keeping it measures 72.2. If the budget ever needs
    /// them back, the field can move to a ConditionalWeakTable that only design mode populates —
    /// same authoring surface, zero bytes per node when nobody is inspecting.
    /// </para>
    /// <para>
    /// NOT raised on 2026-09-20, and the reason is the instrument working: it measured 75,754 of
    /// 75,776 — twenty-two bytes of headroom, which the very next object would have spent. Making
    /// a Pressable one Tab stop for its subtree wanted exactly one such object per frame (a sink
    /// with stops suppressed, 152 bytes), so the sink became a VALUE over a shared
    /// <c>FrameRegions</c> instead, and the fix landed at 75,730. A ruler this close to its mark is
    /// what a ruler is for; the answer is to make the change free, and the ConditionalWeakTable
    /// above is still the next kilobyte when one is genuinely needed.
    /// </para>
    /// <para>
    /// NOT raised on 2026-10-02 either (#507). Giving <c>StyleDiff</c> a transform and its own
    /// shadows measured 77,474: the diff was a struct, a <c>BoxStyle</c> carries two of them, and
    /// every box of a rebuilt tree carries a <c>BoxStyle</c>, so 36 bytes more per diff were 72 more
    /// per box whether the box declared a state or not. <c>StyleDiff</c> became a class instead —
    /// 16 bytes per box for the pair, paid in full only by a box that declares one — and the frame
    /// measured 73.2 KB, under the 74.0 it started from.
    /// </para>
    /// <para>
    /// LOWERED to 72 KB on 2026-10-07 (#630). A hit region now carries the box its pressable is drawn
    /// in beside the target its slop grows, 16 bytes more per region, and the frame paid for it by
    /// sizing its region lists like the frame before's (<c>FrameRegions</c>): each list used to grow
    /// from empty by doubling, the hit regions alone four arrays a frame of which three were thrown
    /// away. With both, the frame measured 71.2 KB.
    /// </para>
    /// <para>
    /// LOWERED to 42 KB on 2026-10-17 (#950), and by the most this ruler ever moved. The scene has no
    /// stateful component, but its 24 buttons are components, and while Build ran inside measure
    /// every frame the loop asked for built all 24 again: a fresh subtree each, every box with its
    /// style, which is what most of the paragraphs above were fighting over. A frame drawn only for
    /// motion builds nothing now (the element tree's build phase), and the scene measured 38.3 KB,
    /// from 64.2 KB on main the same day. The margin is the one the ruler has kept since it was
    /// pinned, about a tenth, because three runners measure it and this number was read on one.
    /// </para>
    /// <para>
    /// LOWERED to 39 KB on 2026-12-26 (#3021), when it began to read a steady frame
    /// (<see cref="SteadyBytesPerFrame(Action)"/>): 35.0 KB, where it had read 36.2 because it counted the frame in
    /// which a new builder grows.
    /// </para>
    /// </summary>
    private const long PooledAllocationCeilingBytesPerFrame = 39 * 1024;

    /// <summary>
    /// What an open LAYER costs a frame, with the shells' configuration (#290). <see cref="DenseScene"/>
    /// has no overlay, so the pooled ceiling above says nothing about a screen with a menu, a sheet
    /// and a tooltip open, and the eight-layer scene's 78.1 KB/frame sat over it with nothing to say
    /// whether that was a regression or the price of eight layers.
    /// <para>
    /// The ruler is the DIFFERENCE between two scenes over the layers between them, not a frame: the
    /// dense part is the same bytes in both, so what remains is what a layer adds. The scenes have 24
    /// and 32 layers, for two reasons measured on the way. The realizer's per-frame lists keep one
    /// capacity from 25 to 32 items, where from 8 to 16 or from 16 to 24 they double, which is a
    /// list's cost and not a layer's. And both are past the realizer's first table of layer paths,
    /// where a path built every frame hid in an average over eight layers inside it.
    /// </para>
    /// <para>
    /// Measured 2026-09-23 after ten frames of warm-up: 506 bytes a layer, under a ceiling of 528. By 2026-12-26 it
    /// read 523 on a Mac and 531 on the queue's Windows runner, over it, for a pull request that touched no layer
    /// (#3021). Of those, 75 were the warm-up's in both months, the lists of the recycled nodes still growing, and a
    /// steady frame said 432 in September and 448 in December: a layer's <see cref="PressScope"/> had gone from 144 bytes to 192 and its look took 8, less
    /// the 40 of a path it no longer builds. Most of the scope was the frame's and not the layer's, so it is one
    /// <see cref="FrameInput"/> a frame now, and a layer adds 336 bytes, on Windows, on Linux and on a Mac. The ceiling
    /// leaves less than the smallest object .NET allocates (24 bytes): one more in every layer reads 360.
    /// </para>
    /// </summary>
    private const long PooledLayerCeilingBytesPerFrame = 352;

    /// <summary>Managed bytes a steady frame of <paramref name="scene"/> allocates with RecycleFrames
    /// on, the way the shells run, with one builder reset per frame.</summary>
    private static long PooledBytesPerFrame(VisualNode scene) => SteadyBytesPerFrame(PooledFrames(scene));

    private static Action PooledFrames(VisualNode scene)
    {
        var host = Open(scene, recycleFrames: true);
        host.LastFrame!.HasActiveMotion.Should().BeTrue("the loop strip is what makes this steady state");
        var at = 0f;
        var builder = new DisplayListBuilder();
        return () =>
        {
            builder.Reset();
            host.RenderFrame(builder, at += 8f);
        };
    }

    [Fact]
    public void SteadyMotion_WithRecycledFrames_AllocatesFarLess()
    {
        var perFrame = PooledBytesPerFrame(DenseScene(PhotonTheme.Instance));

        _output.WriteLine($"pooled steady-state allocation: {perFrame / 1024.0:F1} KB/frame " +
                          $"(ceiling {PooledAllocationCeilingBytesPerFrame / 1024.0:F0} KB)");
        perFrame.Should().BeLessThan(PooledAllocationCeilingBytesPerFrame,
            "the shells run with RecycleFrames on — this is the allocation profile production sees");
    }

    /// <summary>
    /// The stateful scene's steady frame, with the shells' configuration. Measured 2026-10-17 (#950):
    /// 98,480 bytes on main, where every frame rebuilt the page and its 24 cards and keyed each card
    /// by a string; 94,110 with the element tree building each once a frame; 28,742 once a frame drawn
    /// only for motion builds nothing. Read from a steady frame since 2026-12-26 (#3021), 24,080, and the ceiling is
    /// that number and about a tenth.
    /// </summary>
    private const long PooledStatefulCeilingBytesPerFrame = 26 * 1024;

    [Fact]
    public void AStatefulScene_ItsSteadyFrameStaysUnderItsCeiling()
    {
        var perFrame = PooledBytesPerFrame(new StatefulDashboard());

        _output.WriteLine($"pooled stateful steady-state allocation: {perFrame} bytes/frame "
                          + $"(ceiling {PooledStatefulCeilingBytesPerFrame})");
        perFrame.Should().BeLessThan(PooledStatefulCeilingBytesPerFrame,
            "a frame the loop asks for moves a strip and builds no component, stateful or not");
    }

    /// <summary>
    /// The gliding scene's steady frame, with the shells' configuration. Measured 2026-10-18 (#975):
    /// 73,669 bytes on main, where every track of every card was found by a string formed that frame
    /// (the node's path and a channel, about twenty-five a card), and 39,133 once the tracks live on
    /// each card's position under a key that is a value. Read from a steady frame since 2026-12-26 (#3021), 35,744,
    /// and the ceiling is that number and about a tenth.
    /// </summary>
    private const long PooledGlidingCeilingBytesPerFrame = 39 * 1024;

    [Fact]
    public void AGlidingScene_ItsSteadyFrameStaysUnderItsCeiling()
    {
        var perFrame = PooledBytesPerFrame(GlidingScene(PhotonTheme.Instance));

        _output.WriteLine($"pooled gliding steady-state allocation: {perFrame} bytes/frame "
                          + $"(ceiling {PooledGlidingCeilingBytesPerFrame})");
        perFrame.Should().BeLessThan(PooledGlidingCeilingBytesPerFrame,
            "a settled glide resolves its tracks every frame and should form nothing to find them");
    }

    /// <summary>Three entries on each of the cards, under the ceiling of one (#2728): which entry a channel takes is
    /// read off the box's specs each frame, and nothing is formed to read it.</summary>
    [Fact]
    public void AGlidingSceneOfThreeEntries_ItsSteadyFrameStaysUnderTheSameCeiling()
    {
        var motion = TransitionSpec.All()
            .And(new TransitionSpec(StyleChannels.Colors, 100))
            .And(new TransitionSpec(StyleChannels.Shadow, 400));
        var perFrame = PooledBytesPerFrame(GlidingScene(PhotonTheme.Instance, motion));

        _output.WriteLine($"pooled gliding, three entries: {perFrame} bytes/frame "
                          + $"(ceiling {PooledGlidingCeilingBytesPerFrame})");
        perFrame.Should().BeLessThan(PooledGlidingCeilingBytesPerFrame);
    }

    /// <summary>
    /// Every card held pressed, its press stating a motion of its own over the box's (#3012): a box in a state reads a
    /// channel through its layers (<c>BoxMotion</c>) and builds no merged transition, so the frame allocates what it
    /// allocates where the press states none.
    /// </summary>
    [Fact]
    public void APressedBoxWhosePressStatesAMotion_AllocatesNothingMoreAFrame()
    {
        long PerFrame(TransitionSpec? into) => PooledBytesPerFrame(new Simulated(SimulatedState.Pressed,
            GlidingScene(PhotonTheme.Instance, new TransitionSpec(StyleChannels.Colors, 100),
                new StyleDiff { Opacity = 0.9f, Transition = into })));

        var without = PerFrame(null);
        var with = PerFrame(new TransitionSpec(StyleChannels.Opacity, 400));

        _output.WriteLine($"pooled pressed, the press stating a motion: {with} bytes/frame; stating none: {without}");
        (with - without).Should().BeLessThan(24, "not one object more for any of the 24 cards");
    }

    /// <summary>
    /// A frame after INPUT, with the shells' configuration: a press on one card's button, whose
    /// handler sets that card's state, and the frame that shows it. The steady scenes above are drawn
    /// for motion and build nothing; this one is the frame a person causes, the one that was left
    /// rebuilding every component while the host addressed what it routes input to by path (#976).
    /// </summary>
    private static long PooledBytesPerPressedFrame()
    {
        var host = Open(new StatefulDashboard(), recycleFrames: true);
        var pressed = 0;
        var at = 0f;
        var builder = new DisplayListBuilder();
        return SteadyBytesPerFrame(() =>
        {
            builder.Reset();
            var buttons = host.LastFrame!.HitRegions;
            var centre = buttons[pressed++ % buttons.Count].Bounds.Center;
            host.PressDown(centre.X, centre.Y);
            host.PressUp(centre.X, centre.Y);
            host.RenderFrame(builder, at += 8f);
        });
    }

    /// <summary>What one <paramref name="frame"/> allocates once it is steady.</summary>
    private static long SteadyBytesPerFrame(Action frame) => SteadyBytesPerFrame([frame])[0];

    /// <summary>
    /// What each of the <paramref name="frames"/> allocates once it is steady, read the way a guard can trust (#2008):
    /// the least of rounds with a pause between them, until three in a row read no less than those before. Two things
    /// make a scene's first frames read more. A recycled node keeps its list of children as long as it ever grew, so
    /// lists grow until every node has held the longest one it will be given: with 24 layers the last grows in frame
    /// 332 (#3021). And the JIT allocates on the heap, at its first tiers, some of what its last one keeps on the stack,
    /// and promotes on a background thread after a pause, so a measurement taken while that work is under way read more on
    /// a slower runner: the pressed frame read 34,849 bytes on the queue's Linux runner, over its ceiling, where this
    /// Mac read 34,719 every time.
    /// <para>
    /// Scenes that are compared are read in the same rounds, so what a late tier takes off comes off both. Read one
    /// after the other, 24 layers without that tier and 32 with it gave 305 bytes a layer for 336, and one more object
    /// in every layer passed.
    /// </para>
    /// </summary>
    private static long[] SteadyBytesPerFrame(Action[] frames)
    {
        const int perRound = 200, settled = 3, most = 20;
        var least = new long[frames.Length];
        Array.Fill(least, long.MaxValue);
        for (int round = 0, unchanged = 0; round < most && unchanged < settled; round++)
        {
            unchanged++;
            for (var scene = 0; scene < frames.Length; scene++)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var i = 0; i < perRound; i++) frames[scene]();
                var read = (GC.GetAllocatedBytesForCurrentThread() - before) / perRound;
                if (read >= least[scene]) continue;
                least[scene] = read;
                unchanged = 0;
            }
            // The tier-up these frames asked for is compiled behind a call-counting delay of 100 ms.
            Thread.Sleep(300);
        }
        return least;
    }

    /// <summary>
    /// Measured 2026-10-18 (#976): 94,190 bytes on main, where every frame after input rebuilt the
    /// page and its 24 cards, and 31,246 once it builds the one card the handler's SetState marked.
    /// By 2026-11-28 it read 34,719, and 34,849 on the queue's Linux runner (#2008). A bisection of main found two
    /// steps, #1211 (+1,344 bytes, a hit region's id and shape) and #1884 (+928, the gesture arena), and every frame
    /// allocated its thirteen region lists afresh, sized like the last frame's, so a frame cost more each time a
    /// region grew. A recycled frame now fills the lists of the frame before last, which took 6,024 bytes off, and
    /// the steady frame read 28,312 bytes here, and 29,789 by 2026-12-26. The ceiling is 31 KiB, and a frame that
    /// rebuilds every card reads 109,540.
    /// </summary>
    private const long PooledPressedCeilingBytesPerFrame = 31 * 1024;

    [Fact]
    public void AFrameAfterAPress_StaysUnderItsCeiling()
    {
        var perFrame = PooledBytesPerPressedFrame();

        _output.WriteLine($"pooled frame after a press: {perFrame} bytes/frame "
                          + $"(ceiling {PooledPressedCeilingBytesPerFrame})");
        perFrame.Should().BeLessThan(PooledPressedCeilingBytesPerFrame,
            "a press builds what its handler's SetState marked, not every component on the screen");
    }

    /// <summary>A form that keeps its field's value without <c>SetState</c>, above the stateful
    /// dashboard: the field a person types into, beside 24 cards that have nothing to do with it.</summary>
    private sealed class QuietForm : Primitives.StatefulComponent
    {
        private string _name = "";

        public override VisualNode Build(ComponentContext context) =>
            new TextEntry(_name, value => _name = value, label: "Name");
    }

    private sealed class TypedDashboard : Primitives.StatefulComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            var page = new Column(gap: Space.S3) { Width = SizeValue.Fill };
            page.Add(new QuietForm());
            page.Add(new StatefulDashboard());
            return page;
        }
    }

    /// <summary>
    /// A frame after a KEY, with the shells' configuration: a character typed into a field whose
    /// handler keeps the value without <c>SetState</c>, and the frame that shows it. Until #996 the host
    /// could not see where such a value lives, so that frame rebuilt every component on the screen.
    /// </summary>
    private static long PooledBytesPerTypedFrame()
    {
        var host = Open(new TypedDashboard(), recycleFrames: true);
        var field = host.LastFrame!.TextRegions.Single().Bounds.Center;
        host.PressDown(field.X, field.Y);
        host.PressUp(field.X, field.Y);
        host.RenderFrame(new DisplayListBuilder(), 0f);

        for (var frame = 0; frame < 10; frame++)
        {
            host.TextInput("x");
            host.RenderFrame(new DisplayListBuilder(), 8f + frame * 8f);
        }

        const int measured = 60;
        var builder = new DisplayListBuilder();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < measured; frame++)
        {
            builder.Reset();
            host.TextInput("x");
            host.RenderFrame(builder, 96f + frame * 8f);
        }
        return (GC.GetAllocatedBytesForCurrentThread() - before) / measured;
    }

    /// <summary>
    /// Eight labels, each in a control with an entry, set small while the entry holds text and gliding there over
    /// 300 ms: a label is shaped again at every frame of the glide (#3010). The entry is typed into and emptied in
    /// turn, a glide each time, at 60 frames a second.
    /// </summary>
    private static VisualNode GlidingForm(IAppTheme theme)
    {
        var page = new Column(gap: Space.S2) { Width = SizeValue.Fill };
        for (var i = 0; i < 8; i++)
            page.Add(new Primitives.Control(new Box(new BoxStyle
            {
                Width = SizeValue.Fill,
                Content = new ContentStyle { Role = TypeRole.BodyL },
                Populated = new StyleDiff { Type = theme.Type(TypeRole.Caption) },
                Transition = new TransitionSpec(StyleChannels.Size, 300),
            }, new Column(gap: 0) { new Text($"Email address {i}"), new TextEntry("", _ => { }) })));
        return page;
    }

    /// <summary>
    /// Measured 2026-12-26 (#3010): 20,665 bytes a frame while its first label glides, and 0.11 ms with the headless
    /// measurer (a platform's shaping is not in it). The ceiling is 23 KiB, an eighth over.
    /// </summary>
    private const long PooledTypeGlideCeilingBytesPerFrame = 23 * 1024;

    [Fact]
    public void AFrameOfATypeGlide_StaysUnderItsCeiling()
    {
        var host = Open(GlidingForm(PhotonTheme.Instance), recycleFrames: true);
        var builder = new DisplayListBuilder();
        var at = 0d;
        var frames = 0;
        var typed = false;
        var field = host.LastFrame!.TextRegions[0].Bounds.Center;
        host.PressDown(field.X, field.Y);
        host.PressUp(field.X, field.Y);
        void Frame()
        {
            // A glide every 20 frames, 320 ms of them: the next starts as the last one lands.
            if (frames++ % 20 == 0)
            {
                if (typed) host.KeyDown("Backspace");
                else host.TextInput("a");
                typed = !typed;
            }
            builder.Reset();
            host.RenderFrame(builder, at += 1000d / 60);
        }

        var perFrame = SteadyBytesPerFrame(Frame);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < 600; i++) Frame();
        clock.Stop();

        _output.WriteLine($"pooled type-glide frame: {perFrame} bytes, {clock.Elapsed.TotalMilliseconds / 600:0.000} ms "
                          + $"(ceiling {PooledTypeGlideCeilingBytesPerFrame} bytes)");
        perFrame.Should().BeLessThan(PooledTypeGlideCeilingBytesPerFrame,
            "a type gliding shapes its own text again, and nothing else");
    }

    /// <summary>
    /// Measured 2026-11-09 (#996): 96,992 bytes on main, where the frame after each key rebuilt the
    /// page, the form and the 24 cards because the host could not see where the value lived, and
    /// 30,864 once the field keeps the key on its position and the frame builds nothing. The ceiling is
    /// that number and about a tenth.
    /// </summary>
    private const long PooledTypedCeilingBytesPerFrame = 33 * 1024;

    [Fact]
    public void AFrameAfterAKey_StaysUnderItsCeiling()
    {
        var perFrame = PooledBytesPerTypedFrame();

        _output.WriteLine($"pooled frame after a key: {perFrame} bytes/frame "
                          + $"(ceiling {PooledTypedCeilingBytesPerFrame})");
        perFrame.Should().BeLessThan(PooledTypedCeilingBytesPerFrame,
            "a key shows from the field's position, so a handler that kept the value without SetState "
            + "leaves nothing for the frame to build");
    }

    [Fact]
    public void AnOverlayLayer_CostsAFrameLessThanItsCeiling()
    {
        var read = SteadyBytesPerFrame(
        [
            PooledFrames(OverlayHeavyScene(PhotonTheme.Instance, 24)),
            PooledFrames(OverlayHeavyScene(PhotonTheme.Instance, 32)),
        ]);
        var (fewer, more) = (read[0], read[1]);
        var perLayer = (more - fewer) / 8;

        _output.WriteLine($"pooled: {fewer} bytes/frame with 24 layers, {more} with 32, "
                          + $"{perLayer} a layer (ceiling {PooledLayerCeilingBytesPerFrame})");
        perLayer.Should().BeLessThan(PooledLayerCeilingBytesPerFrame,
            "a layer is laid out against the viewport on its own root path, so anything built per "
            + "layer is built again for every menu, sheet and tooltip a screen has open");
    }

    [Fact]
    public void SteadyMotion_AllocationsPerFrame_StayUnderTheCeiling()
    {
        var host = Open();
        host.LastFrame!.HasActiveMotion.Should().BeTrue("the loop strip is what makes this steady state");

        // Warm-up: caches fill, tiered JIT settles the hot path.
        for (var frame = 0; frame < 10; frame++)
            host.RenderFrame(new DisplayListBuilder(), frame * 8f);

        const int measured = 60;
        // The shells reuse ONE builder and Reset it per frame — the harness measures that path.
        var builder = new DisplayListBuilder();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < measured; frame++)
        {
            builder.Reset();
            host.RenderFrame(builder, 80f + frame * 8f);
        }
        var perFrame = (GC.GetAllocatedBytesForCurrentThread() - before) / measured;

        _output.WriteLine($"steady-state allocation: {perFrame / 1024.0:F1} KB/frame " +
                          $"(ceiling {AllocationCeilingBytesPerFrame / 1024.0:F0} KB)");
        perFrame.Should().BeLessThan(AllocationCeilingBytesPerFrame,
            "a frame that allocates more than the pinned baseline has regressed — " +
            "tighten the ceiling as pooling lands, never loosen it casually");
    }

    [Fact]
    public void DenseScene_CommandCount_IsPinned()
    {
        var host = Open();
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 16f);
        var commands = builder.Build().Count;

        _output.WriteLine($"dense scene: {commands} draw commands (ceiling {CommandCeiling})");
        commands.Should().BeGreaterThan(0);
        commands.Should().BeLessThan(CommandCeiling,
            "the dense scene's command count is the batching ruler — a jump means something " +
            "started emitting per-node work it used to share");
    }

    /// <summary>
    /// What a steady frame of the dense scene does, counted (#2511): it measures each text it shows at most once, and
    /// walks the tree the frame before it walked. The p95 of thirty realize times stood here against a 33 ms alarm, an order of
    /// magnitude over the frame budget, and a test decides on what happened, never on the clock (#2085). A realize that
    /// measured a text twice, or walked a tree that grew from frame to frame, fails by its count on any machine.
    /// </summary>
    [Fact]
    public void DenseScene_ASteadyFrame_MeasuresEachTextAtMostOnce_AndWalksTheSameTree()
    {
        var measurer = new CountingMeasurer();
        var host = new PhotonHost(DenseScene(PhotonTheme.Instance), PhotonTheme.Instance, TestSettings.Light, 1280, 900, measurer);
        for (var frame = 0; frame < 10; frame++)
            host.RenderFrame(new DisplayListBuilder(), frame * 8f);
        var tree = Walked(host);

        const int measured = 30;
        for (var frame = 0; frame < measured; frame++)
        {
            var before = measurer.Count;
            host.RenderFrame(new DisplayListBuilder(), 80f + frame * 8f);
            (measurer.Count - before).Should().BeLessThanOrEqualTo(Texts(host), "a frame measures each text it shows at most once");
            Walked(host).Should().Be(tree, "a steady frame walks the tree the frame before it walked");
        }

        _output.WriteLine($"a steady dense frame: {Texts(host)} texts measured at most once each, {tree} layout nodes walked");
    }

    /// <summary>The layout nodes a frame walked: every node of the tree it laid out, overlays included.</summary>
    private static int Walked(PhotonHost host)
    {
        var frame = host.LastFrame!;
        return Count(frame.Root) + frame.OverlayRoots.Sum(Count);

        static int Count(LayoutNode node)
        {
            var count = 1;
            foreach (var child in node.Children) count += Count(child);
            return count;
        }
    }

    /// <summary>The texts a frame shows: the text nodes of the tree it laid out, overlays included.</summary>
    private static int Texts(PhotonHost host)
    {
        var frame = host.LastFrame!;
        return Count(frame.Root) + frame.OverlayRoots.Sum(Count);

        static int Count(LayoutNode node)
        {
            var count = node.Source is Text ? 1 : 0;
            foreach (var child in node.Children) count += Count(child);
            return count;
        }
    }

    private sealed class CountingMeasurer : ITextMeasurer
    {
        public int Count { get; private set; }

        public TextMeasurement Measure(string text, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines)
        {
            Count++;
            return ApproximateTextMeasurer.Instance.Measure(text, style, typeScale, maxWidth, maxLines);
        }
    }

    /// <summary>
    /// A LAYER IS NOT AN OBJECT. The realizer lays the page out and then each Overlay against the
    /// viewport, so anything built per <see cref="LayoutEngine.Layout"/> call is built per layer —
    /// and the measurement pass is built once for the context they share.
    /// <para>
    /// Asserted as an IDENTITY rather than as bytes on purpose. The per-layer cost this guards
    /// against is one small object, which is far below what an allocation ceiling can resolve: the
    /// eight-layer scene below allocates 78.1 KB/frame either way, so a byte test would have passed
    /// with the defect in place. It is also the honest shape of the claim — "one pass per context"
    /// is what the code promises, and bytes are a proxy for it.
    /// </para>
    /// <para>
    /// It lays out what the realizer lays out — the page, then each Overlay's CHILD against the
    /// viewport on its own root path — rather than the same tree nine times. The first version did
    /// the latter: it asserted the right invariant (one pass per context, whatever the calls) on a
    /// scene DRESSED as the production path, since `Layout` never extracts an Overlay into a root of
    /// its own. A guard that mimes the thing it guards is how the next reader learns the wrong shape.
    /// </para>
    /// <para>
    /// Mutation-verified: putting `new MeasureVisitor(context)` back at the call site in
    /// `LayoutEngine.Layout` fails this and nothing else in this file.
    /// </para>
    /// <para>
    /// WHAT IT CANNOT SEE: one context, so nothing about FRAMES. `PhotonRealizer.Realize` builds a
    /// new context per frame, which makes the pass per frame too — 32 bytes, measured against `main`
    /// byte for byte, and out of this test's reach by construction. Said here rather than left for a
    /// reader to assume the cost is zero.
    /// </para>
    /// </summary>
    [Fact]
    public void EveryOverlayLayer_SharesTheOneMeasurementPass()
    {
        var context = new LayoutContext(PhotonTheme.Instance, ApproximateTextMeasurer.Instance);
        var page = OverlayHeavyScene(PhotonTheme.Instance);

        // The shape PhotonRealizer.Realize lays out, rather than a scene that merely looks like it:
        // the page once, then each Overlay's CHILD against the viewport, all on the one context.
        // Nine calls, because the scene carries eight layers.
        LayoutEngine.Layout(page, 1280, 900, context);
        var overlays = page.Children.OfType<Overlay>().ToList();
        overlays.Should().HaveCount(OverlayLayers, "the scene is built with eight layers, and this test counts on it");
        for (var i = 0; i < overlays.Count; i++)
            LayoutEngine.Layout(overlays[i].Child, 1280, 900, context);

        context.PassesBuilt.Should().Be(1,
            "a layer is a tree to lay out, not a per-frame allocation — the pass belongs to the "
            + "context every layer shares, and building it per call put one object on each");
    }

}
