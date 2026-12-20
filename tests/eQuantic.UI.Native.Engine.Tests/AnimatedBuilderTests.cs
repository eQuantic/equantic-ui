using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// An <see cref="AnimatedBuilder"/> on Photon (#1559): its builder is handed a value that moves toward the node's
/// target, frame by frame, on the curve and duration of its motion. Driven through a real
/// <see cref="PhotonHost"/> stepped in time (<c>RenderFrame(builder, timeMs)</c>), and read where the builder is
/// handed the value, not only in a pixel. Every scenario of the <c>motion</c> spec is held here: the run on its
/// curve, an arrival without <c>from</c>, a retarget, the same target again, a repeat, <c>onEnd</c>, Reduce Motion,
/// the frame that builds no component, and the layout of a node that takes the size of what it built.
/// </summary>
public class AnimatedBuilderTests
{
    private static readonly MotionSpec TwoHundred = new(200, Curve.Standard);

    /// <summary>The value a run on <see cref="TwoHundred"/> has at <paramref name="timeMs"/> from 0 to 1.</summary>
    private static double Eased(double timeMs) => Curve.Standard.Ease((float)(timeMs / 200));

    /// <summary>
    /// A page that holds one node, as a component holds it: <see cref="Target"/> is what it hands the node, changed
    /// with <see cref="Retarget"/>, which builds the page again. It counts its own builds and what its builder was
    /// handed, and what <c>onEnd</c> was told.
    /// </summary>
    private sealed class Page(double target, double? from, MotionSpec? motion = null,
        AnimationRepeat repeat = AnimationRepeat.None) : StatefulComponent
    {
        public double Target { get; private set; } = target;
        public int Builds { get; private set; }
        public int Ends { get; private set; }
        public string Label { get; private set; } = "a";
        public List<double> Handed { get; } = [];

        public void Retarget(double value) => SetState(() => Target = value);
        public void Relabel(string label) => SetState(() => Label = label);

        public override VisualNode Build(ComponentContext context)
        {
            Builds++;
            var label = Label;
            return new AnimatedBuilder(Target, value =>
            {
                Handed.Add(value);
                var child = new Column(gap: 0);
                child.Add(new Text(label, TypeRole.BodyM));
                return child;
            }, motion ?? TwoHundred, from, repeat, () => Ends++);
        }
    }

    private static PhotonHost OpenPage(Page page, bool reduced = false)
    {
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light with { ReducedMotion = reduced }, 400, 300);
        return host;
    }

    /// <summary>Draws a frame at <paramref name="timeMs"/> and answers the last value the builder was handed.</summary>
    private static double Frame(PhotonHost host, Page page, float timeMs)
    {
        host.RenderFrame(new DisplayListBuilder(), timeMs);
        return page.Handed[^1];
    }

    // ---- The value moves on its curve --------------------------------------------------------------

    [Fact]
    public void AValueFromZeroToOne_IsHandedTheCurvesEasedValueAt0_100_And200Ms()
    {
        var page = new Page(1, from: 0);
        var host = OpenPage(page);

        Frame(host, page, 0).Should().Be(0);
        Frame(host, page, 100).Should().Be(Curve.Standard.Ease(0.5f),
            "the builder reads the curve's eased value at one half, not the straight line");
        Frame(host, page, 200).Should().Be(1);

        Curve.Standard.Ease(0.5f).Should().NotBeApproximately(0.5f, 0.01f,
            "the probe would prove nothing on a curve that is a line at its midpoint");
    }

    [Fact]
    public void AValueWithNoFrom_AppearsAtItsTarget_AndNoFrameIsAskedForAfterIt()
    {
        var page = new Page(0.4, from: null);
        var host = OpenPage(page);

        Frame(host, page, 0).Should().Be(0.4);
        var settled = host.RenderFrame(new DisplayListBuilder(), 16);

        page.Handed.Should().OnlyContain(v => v == 0.4);
        settled.HasActiveMotion.Should().BeFalse("nothing moves when no from was asked for");
        host.NeedsRender.Should().BeFalse("the host asks for no frame once nothing else moves");
    }

    [Fact]
    public void ARunKeepsTheFramesComing_UntilItsFrameAtItsEnd()
    {
        var page = new Page(1, from: 0);
        var host = OpenPage(page);

        host.RenderFrame(new DisplayListBuilder(), 0);
        var mid = host.RenderFrame(new DisplayListBuilder(), 100);
        mid.HasActiveMotion.Should().BeTrue();
        host.NeedsRender.Should().BeTrue("a run in flight asks for the next frame, as a transition does");

        var end = host.RenderFrame(new DisplayListBuilder(), 200);
        end.HasActiveMotion.Should().BeFalse("the run came to rest in that frame");
        host.NeedsRender.Should().BeFalse();
    }

    // ---- A new target starts from where the value is ------------------------------------------------

    [Fact]
    public void ARetargetMidRun_MovesFromWhereTheValueIs_OverTheFullDuration()
    {
        var page = new Page(1, from: 0);
        var host = OpenPage(page);
        Frame(host, page, 0);
        var atHalf = Frame(host, page, 100);
        atHalf.Should().Be(Curve.Standard.Ease(0.5f));

        page.Retarget(0);
        var buildsBefore = page.Builds;

        Frame(host, page, 100).Should().Be(atHalf, "the frame that took the new target is still where the value was");
        page.Builds.Should().Be(buildsBefore + 1, "the page built again and handed the new target");

        var at150 = Frame(host, page, 150);
        var at200 = Frame(host, page, 200);
        var at250 = Frame(host, page, 250);
        var at299 = Frame(host, page, 299);
        new[] { atHalf, at150, at200, at250, at299 }.Should().BeInDescendingOrder(
            "it moves toward 0 and never goes back or jumps to 1");
        at150.Should().BeApproximately(atHalf * (1 - Eased(50)), 1e-6);
        at200.Should().BeApproximately(atHalf * (1 - Eased(100)), 1e-6,
            "half the new run's duration, from the value it was at, to 0");
        at299.Should().BeGreaterThan(0, "the new run takes its full 200 ms, not what was left of the first");
        Frame(host, page, 300).Should().Be(0);
    }

    [Fact]
    public void TheSameTargetHandedAgain_LeavesTheRunAsItIs()
    {
        var page = new Page(1, from: 0);
        var host = OpenPage(page);
        Frame(host, page, 0);
        Frame(host, page, 100);

        page.Retarget(1);
        var buildsBefore = page.Builds;
        Frame(host, page, 100);
        page.Builds.Should().Be(buildsBefore + 1, "the page built again, with the same target");

        Frame(host, page, 150).Should().Be(Curve.Standard.Ease(0.75f), "the run goes on as it was");
        Frame(host, page, 200).Should().Be(1, "and reaches its target when the first run would have");
    }

    // ---- Repeat and end -----------------------------------------------------------------------------

    [Fact]
    public void ARestartingRun_IsHandedTheSameValueAtTheSamePointOfEachRun()
    {
        var page = new Page(1, from: 0, new MotionSpec(100, Curve.Standard), AnimationRepeat.Restart);
        var host = OpenPage(page);
        Frame(host, page, 0);

        var first = Frame(host, page, 50);
        var second = Frame(host, page, 150);

        second.Should().BeApproximately(first, 1e-6);
        first.Should().BeApproximately(Curve.Standard.Ease(0.5f), 1e-6, "and it is the midpoint of the curve, not a rest");
        host.NeedsRender.Should().BeTrue("a repeating run never comes to rest");
    }

    [Fact]
    public void OnEnd_IsToldOnce_AfterTheFrameAt200Ms()
    {
        var page = new Page(1, from: 0);
        var host = OpenPage(page);
        Frame(host, page, 0);

        Frame(host, page, 100);
        page.Ends.Should().Be(0);
        Frame(host, page, 200).Should().Be(1);
        page.Ends.Should().Be(1, "the frame that drew the resting value tells it");
        Frame(host, page, 300);
        page.Ends.Should().Be(1, "and it is told once");
    }

    [Fact]
    public void ARepeatingRun_NeverTellsItsEnd()
    {
        var page = new Page(1, from: 0, new MotionSpec(100, Curve.Standard), AnimationRepeat.Restart);
        var host = OpenPage(page);
        foreach (var t in new[] { 0, 100, 200, 300, 1000 }) Frame(host, page, t);

        page.Ends.Should().Be(0);
    }

    // ---- Reduce Motion ------------------------------------------------------------------------------

    [Fact]
    public void UnderReduceMotion_TheFirstFrameIsHandedTheTarget_AndOnEndFollows()
    {
        var page = new Page(1, from: 0);
        var host = OpenPage(page, reduced: true);

        Frame(host, page, 0).Should().Be(1, "from is ignored, and the run is at its target at once");
        page.Ends.Should().Be(1, "onEnd is told on that frame");
        host.NeedsRender.Should().BeFalse("nothing is left to move");
        Frame(host, page, 100);
        page.Ends.Should().Be(1);
        page.Handed.Should().OnlyContain(v => v == 1);
    }

    [Fact]
    public void UnderReduceMotion_ARepeatingRunHoldsAtItsTarget()
    {
        var page = new Page(1, from: 0, new MotionSpec(100, Curve.Standard), AnimationRepeat.Restart);
        var host = OpenPage(page, reduced: true);
        foreach (var t in new[] { 0, 30, 60, 90 }) Frame(host, page, t);

        page.Handed.Should().OnlyContain(v => v == 1);
        host.NeedsRender.Should().BeFalse();
        page.Ends.Should().Be(0, "a repeat holds, and has no end to tell");
    }

    /// <summary>
    /// Reduce Motion turned on while the value moves brings it to its target at the next frame, and a run that would
    /// have ended tells its end: the build hands the same target, which used to leave the run as it was, so the
    /// value went on moving for a reader who had just asked it not to (found in the review of #1559).
    /// </summary>
    [Fact]
    public void ReduceMotionTurnedOnMidRun_BringsTheValueToItsTarget()
    {
        var page = new Page(1, from: 0);
        var host = OpenPage(page);
        Frame(host, page, 0);
        Frame(host, page, 50).Should().BeLessThan(1);

        host.Settings = host.Settings with { ReducedMotion = true };
        Frame(host, page, 60).Should().Be(1, "the reader asked for less motion while the value moved");
        Frame(host, page, 70);
        host.NeedsRender.Should().BeFalse("nothing moves any more");
        page.Ends.Should().Be(1, "the run that would have ended still tells its end");
    }

    /// <summary>
    /// …and a repeating run holds at its target from that frame, with no frame asked for after it, and no end, since a
    /// repeat has none.
    /// </summary>
    [Fact]
    public void ReduceMotionTurnedOnMidRepeat_HoldsTheValueAtItsTarget()
    {
        var page = new Page(1, from: 0, new MotionSpec(100, Curve.Standard), AnimationRepeat.Restart);
        var host = OpenPage(page);
        Frame(host, page, 0);
        Frame(host, page, 50);

        host.Settings = host.Settings with { ReducedMotion = true };
        Frame(host, page, 60).Should().Be(1);
        Frame(host, page, 160).Should().Be(1, "a repeat holds where Reduce Motion put it");
        host.NeedsRender.Should().BeFalse();
        page.Ends.Should().Be(0);
    }

    /// <summary>
    /// A repeat needs somewhere to start each run, and without a <c>from</c> it had none: the node sat at its value,
    /// with no word, for a developer who had asked it to loop (found in the review of #1559).
    /// </summary>
    [Fact]
    public void ARepeatWithNoFrom_IsRefused()
    {
        var made = () => new AnimatedBuilder(1, _ => new Spacer(), repeat: AnimationRepeat.Reverse);

        made.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("from");
    }

    /// <summary>
    /// A repeat with nothing to move, a <c>from</c> already at the value or a motion of no duration, asks for no
    /// frame: its run never ends, and it asked for a frame forever to draw the same value in each.
    /// </summary>
    [Theory]
    [InlineData(1.0, 200)]
    [InlineData(0.0, 0)]
    public void ARepeatWithNothingToMove_AsksForNoFrame(double from, int durationMs)
    {
        var page = new Page(1, from, new MotionSpec(durationMs, Curve.Standard), AnimationRepeat.Restart);
        var host = OpenPage(page);
        Frame(host, page, 0);
        Frame(host, page, 50).Should().Be(1);

        host.NeedsRender.Should().BeFalse("a value that cannot move asks for no frame");
        page.Ends.Should().Be(0);
    }

    // ---- What a frame builds ------------------------------------------------------------------------

    [Fact]
    public void AFrameInWhichOnlyTheValueMoves_BuildsNoComponent()
    {
        var page = new Page(1, from: 0);
        var host = OpenPage(page);

        foreach (var t in new[] { 0, 50, 100, 150, 200, 250 }) Frame(host, page, t);

        page.Builds.Should().Be(1, "the page built once; the run's frames rebuilt the builder's child alone");
        page.Handed.Distinct().Count().Should().BeGreaterThan(3, "and the value did move in those frames");
    }

    [Fact]
    public void TheBuilderIsNotCalledAgain_OnAFrameWhereTheValueDidNotMove()
    {
        var page = new Page(0.4, from: null);
        var host = OpenPage(page);
        Frame(host, page, 0);
        var called = page.Handed.Count;

        Frame(host, page, 16);
        Frame(host, page, 32);

        page.Handed.Count.Should().Be(called, "no frame moved the value, so none asked the builder again");
    }

    [Fact]
    public void TheBuilderIsNotCalledAgain_OnceTheRunIsAtRest_OrOnTheSameFrameTime()
    {
        var page = new Page(1, from: 0);
        var host = OpenPage(page);
        Frame(host, page, 0);
        Frame(host, page, 100);
        var inFlight = page.Handed.Count;

        Frame(host, page, 100);
        page.Handed.Count.Should().Be(inFlight, "the same time is the same value");

        Frame(host, page, 200);
        var atRest = page.Handed.Count;
        Frame(host, page, 300);
        Frame(host, page, 400);
        page.Handed.Count.Should().Be(atRest);
    }

    [Fact]
    public void ABuildThatHandsAnotherBuilder_IsDrawnAtOnce_EvenWhereTheValueDidNotMove()
    {
        var page = new Page(0.4, from: null);
        var host = OpenPage(page);
        Frame(host, page, 0);
        Texts(host.RenderFrame(new DisplayListBuilder(), 16).Root).Should().Equal("a");

        page.Relabel("b");
        Texts(host.RenderFrame(new DisplayListBuilder(), 32).Root).Should().Equal(["b"],
            "a build handed another node, whose builder may draw something else for the same value");
    }

    // ---- Layout: the node takes the size of what it built -------------------------------------------

    private static PhotonHost Open(VisualNode root, float width = 400, float height = 300)
    {
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, width, height);
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    private static LayoutNode Laid(VisualNode root, float width = 400, float height = 300) =>
        Open(root, width, height).RenderFrame(new DisplayListBuilder(), 16).Root;

    private static List<string> Texts(LayoutNode node)
    {
        var found = new List<string>();
        Walk(node);
        return found;

        void Walk(LayoutNode at)
        {
            if (at.Source is Text text) found.Add(text.Content);
            foreach (var child in at.Children) Walk(child);
        }
    }

    private static LayoutNode Find(LayoutNode node, Func<VisualNode, bool> match)
    {
        if (match(node.Source)) return node;
        foreach (var child in node.Children)
            if (Find(child, match) is { } found) return found;
        return null!;
    }

    private static Box Fixed(float width, float height) => new(new BoxStyle { Width = width, Height = height });

    private static AnimatedBuilder Wrapping(Func<VisualNode> child) => new(0, _ => child());

    [Fact]
    public void ARowHoldingAFixedChild_LaysTheNodeOutAtTheChildsWidth()
    {
        var row = new Row(gap: 0) { Width = SizeValue.Fill };
        row.Add(Wrapping(() => Fixed(120, 20)));
        row.Add(Fixed(30, 20));

        var root = Laid(row);

        var item = Find(root, node => node is AnimatedBuilder);
        item.Bounds.Width.Should().Be(120, "the node takes the size of what it built, as a component does");
        item.Bounds.Height.Should().Be(20);
        item.Children.Single().Bounds.Width.Should().Be(120);
    }

    /// <summary>The node is its child to a line that stretches: a child that declares its height keeps it, as the
    /// same box written without the node does.</summary>
    [Fact]
    public void AStretchingRow_KeepsTheHeightTheChildDeclares_AsWithoutTheNode()
    {
        static LayoutNode Item(Func<VisualNode> make)
        {
            var row = new Row(gap: 0) { Width = SizeValue.Fill, Height = 100, Cross = CrossAlign.Stretch };
            row.Add(make());
            return Laid(row).Children[0];
        }

        var bare = Item(() => Fixed(120, 20));
        var wrapped = Item(() => Wrapping(() => Fixed(120, 20)));

        bare.Bounds.Height.Should().Be(20, "the control: a box of 20 is not stretched");
        wrapped.Bounds.Height.Should().Be(bare.Bounds.Height);
        wrapped.Bounds.Width.Should().Be(bare.Bounds.Width);
    }

    [Fact]
    public void AFlexibleItem_KeepsTheWidthTheChildDeclares_AsWithoutTheNode()
    {
        static LayoutNode Item(Func<VisualNode> make)
        {
            var row = new Row(gap: 0) { Width = SizeValue.Fill };
            row.Add(new Flexible(make()));
            return Find(Laid(row), node => node is Box { Style.Width.Value: 120 } || node is AnimatedBuilder);
        }

        var bare = Item(() => Fixed(120, 20));
        var wrapped = Item(() => Wrapping(() => Fixed(120, 20)));

        bare.Bounds.Width.Should().Be(120, "the control: a Flexible's child keeps the size it declares");
        wrapped.Bounds.Width.Should().Be(120, "the node is its child to the slot, as a component is");
    }

    [Fact]
    public void APositionedChild_IsPlacedThroughTheNode_AsWithoutIt()
    {
        static LayoutNode Item(Func<VisualNode> make)
        {
            var stack = new Stack { Width = SizeValue.Fixed(300), Height = SizeValue.Fixed(200) };
            stack.Add(make());
            return Laid(stack).Children[0];
        }

        var bare = Item(() => new Positioned(Fixed(50, 40), top: 30, start: 20));
        var wrapped = Item(() => Wrapping(() => new Positioned(Fixed(50, 40), top: 30, start: 20)));

        bare.Bounds.X.Should().Be(20, "the control");
        wrapped.Bounds.X.Should().Be(bare.Bounds.X);
        wrapped.Bounds.Y.Should().Be(bare.Bounds.Y);
        wrapped.Bounds.Width.Should().Be(bare.Bounds.Width);
    }

    /// <summary>The floor of a line's item is its child's: a squeezed row takes width from the space between two
    /// buttons and never from the word inside one, whether or not a node sits around the button.</summary>
    [Fact]
    public void TheFloorOfTheNode_IsTheFloorOfWhatItBuilt()
    {
        static float WidthOfSecond(Func<VisualNode> second)
        {
            var row = new Row(gap: 8) { Width = SizeValue.Fixed(190) };
            row.Add(Fixed(120, 20));
            row.Add(second());
            return Laid(row, 190).Children[1].Bounds.Width;
        }

        static Box Labelled() => new(new BoxStyle { Padding = EdgeInsets.All(8), Height = 20 },
            new Text("Continue", TypeRole.BodyM));

        var bare = WidthOfSecond(Labelled);
        var wrapped = WidthOfSecond(() => Wrapping(Labelled));

        bare.Should().BeGreaterThan(16, "the control: the row squeezes the button, and stops at its word");
        wrapped.Should().BeApproximately(bare, 0.01f,
            "with the floor answering zero instead, the wrapped button collapses and the bare one does not");
    }
}
