using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What takes the keyboard follows a component that changes what it draws (#3383): a scroll view is a stop of its own
/// while nothing in it is one. The browser lowers that component alone and kept the first answer. Photon lays the whole
/// tree out each frame, and this holds it to the same stops (<c>tests/e2e/tests/stops-follow-a-change.spec.ts</c>).
/// </summary>
public class AStopFollowsWhatAComponentDrawsTests
{
    /// <summary>A component that draws one thing, and the other at the next change.</summary>
    private sealed class Changes(Func<VisualNode> first, Func<VisualNode> second) : StatefulComponent
    {
        private bool _changed;

        public void Change() => SetState(() => _changed = !_changed);

        public override VisualNode Build(ComponentContext context) => _changed ? second() : first();
    }

    private static VisualNode Words() => new Text("Words");
    private static VisualNode Press() => new Pressable(new Text("Inside"), () => { });

    [Fact]
    public void AScrollView_IsAStop_WhileWhatAComponentDrawsInItIsNone()
    {
        var held = new Changes(Words, Press);
        var host = new PhotonHost(
            new ScrollView(new Box(new BoxStyle(), held)) { Width = SizeValue.Fill, Height = 200 },
            PhotonTheme.Instance, TestSettings.Light, 300, 200);
        bool[] Scrollers()
        {
            host.RenderFrame(new DisplayListBuilder());
            return host.LastFrame!.FocusStops.Select(stop => stop.Scroller is not null).ToArray();
        }

        Scrollers().Should().Equal([true], "words alone: the scroll view is the way in");
        held.Change();
        Scrollers().Should().Equal([false], "the button in it is the one stop");
        held.Change();
        Scrollers().Should().Equal([true], "words alone again");
    }
}
