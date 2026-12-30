using eQuantic.UI.Native.Shell.Android;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a screen reader is told an Android screen holds. It was the screen of the last time a reader listened: a form
/// read once and turned on its side was read again where it had stood upright (#3311).
/// </summary>
public class SemanticsSnapshotTests
{
    private IReadOnlyList<SemanticNode> _screen = Button(at: 668);
    private int _walks;
    private readonly SemanticsSnapshot _snapshot;

    public SemanticsSnapshotTests() => _snapshot = new SemanticsSnapshot(() =>
    {
        _walks++;
        return _screen;
    });

    private static IReadOnlyList<SemanticNode> Button(float at) =>
        [new SemanticNode(SemanticRole.Button, 7, new Rect(0, at, 168, 105), "Left", null, false)];

    [Fact]
    public void AScreenThatChangedWhileNobodyListened_IsReadAsItIs()
    {
        _snapshot.Current.Should().BeEquivalentTo(Button(at: 668));

        _screen = Button(at: 603);
        _snapshot.Drawn(heard: false);

        _snapshot.Current.Should().BeEquivalentTo(Button(at: 603));
    }

    [Fact]
    public void AFrameNobodyHears_WalksNothing()
    {
        for (var frame = 0; frame < 10; frame++) _snapshot.Drawn(heard: false).Should().BeNull();

        _walks.Should().Be(0);
    }

    [Fact]
    public void TheQuestionsBetweenTwoFrames_AreAnsweredFromOneWalk()
    {
        for (var question = 0; question < 10; question++) _ = _snapshot.Current;

        _walks.Should().Be(1);
    }

    [Fact]
    public void AScreenThatHoldsNothing_IsWalkedOnceToo()
    {
        _screen = [];

        for (var question = 0; question < 10; question++) _snapshot.Current.Should().BeEmpty();
        _walks.Should().Be(1);

        _snapshot.Drawn(heard: true).Should().BeNull("it held nothing before, and holds nothing now");
        _ = _snapshot.Current;
        _walks.Should().Be(2, "a frame that is heard walks the screen once, and the questions after it none");
    }

    [Fact]
    public void AFrameThatIsHeard_SaysWhatTheScreenHeldBefore_AndNothingWhenItHoldsTheSame()
    {
        _snapshot.Drawn(heard: true).Should().BeEmpty("nothing was read before the first frame");
        _snapshot.Drawn(heard: true).Should().BeNull();

        _screen = Button(at: 603);

        _snapshot.Drawn(heard: true).Should().BeEquivalentTo(Button(at: 668));
        _snapshot.Current.Should().BeEquivalentTo(Button(at: 603));
    }
}
