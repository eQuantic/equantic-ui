using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The entries of a <see cref="TransitionSpec"/> (#2728): which one a channel glides on, how two transitions merge, and
/// what a state's diff and a part look do with one (#3012).
/// </summary>
public class TransitionSpecTests
{
    private static readonly TransitionSpec Three =
        TransitionSpec.All(400).And(TransitionSpec.Colors(15)).And(new TransitionSpec(StyleChannels.Corners, 100));

    [Theory]
    [InlineData(StyleChannels.Colors, 15f)]
    [InlineData(StyleChannels.Opacity, 400f)]
    [InlineData(StyleChannels.Transform, 400f)]
    [InlineData(StyleChannels.Shadow, 400f)]
    [InlineData(StyleChannels.Filters, 400f)]
    [InlineData(StyleChannels.Size, 400f)]
    [InlineData(StyleChannels.Corners, 100f)]
    public void AChannel_GlidesOnTheLastEntryThatCoversIt(StyleChannels channel, float ms)
    {
        var entry = Three.MotionOf(channel);

        entry.Should().NotBeNull();
        entry!.Value.DurationMs.Should().Be(ms);
        entry.Value.Others.Should().BeNull("the answer is one entry");
    }

    [Fact]
    public void TheCorners_AreCoveredBySizeAndByAll_AndCoverNothingElse()
    {
        TransitionSpec.Of(StyleChannels.Size, Motion.Press).MotionOf(StyleChannels.Corners).Should().NotBeNull();
        TransitionSpec.All().MotionOf(StyleChannels.Corners).Should().NotBeNull();
        var corners = new TransitionSpec(StyleChannels.Corners);
        corners.MotionOf(StyleChannels.Corners).Should().NotBeNull();
        corners.MotionOf(StyleChannels.Size).Should().BeNull();
        TransitionSpec.Colors().MotionOf(StyleChannels.Corners).Should().BeNull();
        TransitionSpec.Colors().MotionOf(StyleChannels.Opacity).Should().BeNull("a channel no entry names changes at once");
    }

    [Fact]
    public void TheLaterEntry_Wins()
    {
        TransitionSpec.Colors(100).And(TransitionSpec.All(400)).MotionOf(StyleChannels.Colors)!.Value.DurationMs
            .Should().Be(400);
        TransitionSpec.Colors(1).And(TransitionSpec.Colors(100)).And(TransitionSpec.All(400)).MotionOf(StyleChannels.Colors)!
            .Value.DurationMs.Should().Be(400, "the last of several that cover a channel");
    }

    [Fact]
    public void And_FollowsOnesEntriesWithTheOthers_AndNoEntryHoldsAList()
    {
        var both = TransitionSpec.Colors(1).And(TransitionSpec.Colors(2))
            .And(TransitionSpec.Colors(3).And(TransitionSpec.Colors(4)));

        both.DurationMs.Should().Be(1);
        both.Others!.Select(entry => entry.DurationMs).Should().Equal(2f, 3f, 4f);
        both.Others!.Should().OnlyContain(entry => entry.Others == null);
        (TransitionSpec.Colors(1) with { Others = [TransitionSpec.Colors(2).And(TransitionSpec.Colors(3))] })
            .Others!.Select(entry => entry.DurationMs).Should().Equal(2f, 3f);
        (TransitionSpec.Colors(1) with { Others = [] }).Others.Should().BeNull();
    }

    [Fact]
    public void Merge_LaysTheUpperEntriesAfterTheLowerOnes()
    {
        var under = TransitionSpec.Of(StyleChannels.Corners, Motion.State);

        TransitionSpec.Merge(null, null).Should().BeNull();
        TransitionSpec.Merge(under, null).Should().Be(under);
        TransitionSpec.Merge(null, under).Should().Be(under);
        TransitionSpec.Merge(under, TransitionSpec.Colors(15)).Should().Be(under.And(TransitionSpec.Colors(15)));
    }

    [Fact]
    public void Snap_IsAnEntryOfNoTime()
    {
        var snap = TransitionSpec.All(400).And(TransitionSpec.Snap(StyleChannels.Colors));

        snap.MotionOf(StyleChannels.Colors)!.Value.DurationMs.Should().Be(0);
        snap.MotionOf(StyleChannels.Opacity)!.Value.DurationMs.Should().Be(400);
        TransitionSpec.Snap().Channels.Should().Be(StyleChannels.All);
    }

    [Fact]
    public void TwoTransitions_AreEqualByTheirEntriesInTheirOrder()
    {
        var one = TransitionSpec.Colors(15).And(TransitionSpec.Snap(StyleChannels.Size));
        var same = TransitionSpec.Colors(15).And(TransitionSpec.Snap(StyleChannels.Size));

        one.Should().Be(same);
        one.GetHashCode().Should().Be(same.GetHashCode());
        one.Should().NotBe(TransitionSpec.Snap(StyleChannels.Size).And(TransitionSpec.Colors(15)));
        one.Should().NotBe(TransitionSpec.Colors(15));
    }

    [Fact]
    public void AStateThatStatesOnlyAMotion_StatesSomething_AndACollapsedLookRefusesOne()
    {
        var diff = new StyleDiff { Transition = TransitionSpec.Colors(45) };

        diff.IsEmpty.Should().BeFalse();
        var collapse = () => new BoxStyle { Collapsed = new StyleDiff { Opacity = 0, Transition = TransitionSpec.Colors() } };
        collapse.Should().Throw<ArgumentException>().Which.ParamName.Should().Be(nameof(BoxStyle.Collapsed));
        collapse.Should().Throw<ArgumentException>().WithMessage("*Transition*");
    }

    [Fact]
    public void AThemeThatStatesTheColours_KeepsTheCornersMotionBeneathIt()
    {
        var under = new PartStyle
        {
            Transition = TransitionSpec.Of(StyleChannels.Corners, Motion.State),
            Focus = new PartDiff { Transition = TransitionSpec.Of(StyleChannels.Corners, Motion.State) },
            Disabled = new PartDiff { Transition = TransitionSpec.Of(StyleChannels.Corners, Motion.State) },
        };
        var over = new PartStyle
        {
            Transition = TransitionSpec.Colors(15),
            Focus = new PartDiff { Transition = TransitionSpec.Colors(45) },
            Disabled = new PartDiff { Transition = TransitionSpec.Colors(45) },
        };

        var merged = PartStyle.Merge(under, over)!;

        foreach (var (transition, colors) in new[] { (merged.Transition, 15f), (merged.Focus!.Transition, 45f), (merged.Disabled!.Transition, 45f) })
        {
            transition!.Value.MotionOf(StyleChannels.Colors)!.Value.DurationMs.Should().Be(colors);
            transition.Value.MotionOf(StyleChannels.Corners)!.Value.DurationMs.Should().Be(Motion.State.DurationMs);
        }
        PartStyle.Merge(under, new PartStyle { Transition = TransitionSpec.All(300) })!.Transition!.Value
            .MotionOf(StyleChannels.Corners)!.Value.DurationMs.Should().Be(300);
    }

    [Fact]
    public void ALookLaidOverABoxThatGlides_AddsByChannel_UnlessItSnapsFirst()
    {
        var box = new BoxStyle { Transition = TransitionSpec.Of(StyleChannels.Colors | StyleChannels.Shadow, Motion.Press) };

        var added = new PartStyle { Transition = TransitionSpec.Colors(15) }.ApplyTo(box, PhotonTheme.Instance).Transition!.Value;
        added.MotionOf(StyleChannels.Colors)!.Value.DurationMs.Should().Be(15);
        added.MotionOf(StyleChannels.Shadow)!.Value.DurationMs.Should().Be(Motion.Press.DurationMs);

        var replaced = new PartStyle { Transition = TransitionSpec.Snap().And(TransitionSpec.Colors(15)) }
            .ApplyTo(box, PhotonTheme.Instance).Transition!.Value;
        replaced.MotionOf(StyleChannels.Colors)!.Value.DurationMs.Should().Be(15);
        replaced.MotionOf(StyleChannels.Shadow)!.Value.DurationMs.Should().Be(0);
    }

    [Fact]
    public void APartsDiff_HandsItsMotionToTheStyleDiff_AndADisabledOneLaysItOverTheLooks()
    {
        var motion = TransitionSpec.Colors(45);
        var look = new PartStyle
        {
            Transition = TransitionSpec.Colors(15),
            Hover = new PartDiff { Transition = motion },
            Focus = new PartDiff { Transition = motion },
            Pressed = new PartDiff { Transition = motion },
            Populated = new PartDiff { Transition = motion },
            Disabled = new PartDiff { Opacity = 0.38f, Transition = TransitionSpec.Snap() },
        };

        var box = look.ApplyTo(default, PhotonTheme.Instance);
        new[] { box.Hover, box.Focus, box.Pressed, box.Populated }.Select(diff => diff!.Transition).Should().Equal(motion, motion, motion, motion);

        var disabled = look.ApplyTo(default, PhotonTheme.Instance, disabled: true);
        disabled.Transition!.Value.MotionOf(StyleChannels.Colors)!.Value.DurationMs.Should().Be(0);
        disabled.Populated!.Transition.Should().Be(motion);
    }

    [Fact]
    public void ALookThatStatesOnlyAStatesMotion_KeepsWhatTheBoxsStateChanges()
    {
        var own = new StyleDiff { Opacity = 0.5f, Transition = TransitionSpec.Of(StyleChannels.Opacity, Motion.State) };
        var box = new BoxStyle { Focus = own };

        var focus = new PartStyle { Focus = new PartDiff { Transition = TransitionSpec.Colors(45) } }
            .ApplyTo(box, PhotonTheme.Instance).Focus!;

        focus.Opacity.Should().Be(0.5f);
        focus.Transition!.Value.MotionOf(StyleChannels.Colors)!.Value.DurationMs.Should().Be(45);
        focus.Transition.Value.MotionOf(StyleChannels.Opacity)!.Value.DurationMs.Should().Be(Motion.State.DurationMs);
    }
}
