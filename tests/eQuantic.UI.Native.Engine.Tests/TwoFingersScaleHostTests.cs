using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using static System.FormattableString;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Two fingers over a node on Photon (#1663), driven through the host as a shell drives it: what they did reaches the app,
/// and what one finger presses, what a list scrolls and what a trackpad swipes stay what they were. What the gesture says for
/// each movement is <c>scale-gesture.fixture.json</c>'s, which both targets run.
/// </summary>
public class TwoFingersScaleHostTests
{
    /// <summary>A node of 200 by 100 that two fingers scale, with a button in its corner, in a list 200 by 200 that scrolls
    /// or in a box that does not.</summary>
    private sealed class Stage
    {
        private double _frame = 16;

        public Stage(bool scrolls = true, bool sideways = false, ZoomActions? actions = null, string label = "Map")
        {
            var scaled = new Scalable(new Box(new BoxStyle { Width = 200, Height = 100, Background = Fill },
                    new Pressable(new Box(new BoxStyle { Width = 40, Height = 40, Background = Fill }), () => Pressed++)),
                onUpdate: reading => Say("update", reading), onStart: reading => Say("start", reading),
                onEnd: reading => Say("end", reading), label: label, actions: actions);
            var page = new Column { scaled, new Box(new BoxStyle { Width = 200, Height = 5000 }) };
            VisualNode content = sideways
                ? new ScrollView(new Row { scaled, new Box(new BoxStyle { Width = 5000, Height = 100 }) }) { Axis = ScrollAxis.Horizontal }
                : scrolls ? new ScrollView(page) : scaled;
            Host = new PhotonHost(new Box(new BoxStyle { Width = 200, Height = 200 }, content), PhotonTheme.Instance,
                TestSettings.Light, 600, 600) { SmoothScroll = false };
            Host.RenderFrame(new DisplayListBuilder(), 0);
            Host.RenderFrame(new DisplayListBuilder(), _frame);
        }

        public PhotonHost Host { get; }
        public List<string> Heard { get; } = [];
        public int Pressed { get; private set; }

        /// <summary>What was heard since the last time this was asked.</summary>
        public string[] Said()
        {
            string[] said = [.. Heard];
            Heard.Clear();
            return said;
        }

        /// <summary>Where the list is at the next frame.</summary>
        public float Scrolled
        {
            get
            {
                Host.RenderFrame(new DisplayListBuilder(), _frame += 16);
                return Host.LastFrame!.ScrollRegions.Single().Drawn;
            }
        }

        public void Down(int finger, float x, float y) => Host.PressDown(x, y, kind: PointerKind.Touch, pointer: finger);
        public void Move(int finger, float x, float y) => Host.PointerMove(x, y, PointerKind.Touch, pointer: finger);
        public void Up(int finger, float x, float y) => Host.PressUp(x, y, PointerKind.Touch, pointer: finger);

        public bool Swipe(float down, float across = 0) =>
            Host.ScrollBy(50, 50, across, down, stepped: false, kind: PointerKind.Trackpad);

        private void Say(string what, ScaleReading now) =>
            Heard.Add(Invariant($"{what} {now.Focal.X:0.##},{now.Focal.Y:0.##} moved {now.Pan.X:0.##},{now.Pan.Y:0.##} x{now.Scale:0.##}"));
    }

    private static readonly ColorToken Fill = new(Color.FromRgb(0x10, 0x20, 0x30));

    [Fact]
    public void TwoFingersThatPart_ScaleTheNode_AndTheListAroundItStaysPut()
    {
        var stage = new Stage();

        stage.Down(1, 90, 50);
        stage.Down(2, 110, 50);
        stage.Move(2, 130, 50);
        stage.Move(2, 170, 50);

        stage.Said().Should().Equal("start 100,50 moved 0,0 x1", "update 110,50 moved 10,0 x2",
            "update 130,50 moved 30,0 x4");

        stage.Move(1, 90, 10);
        stage.Move(2, 170, 10);
        stage.Scrolled.Should().Be(0, "the list let both fingers go");
        stage.Up(1, 90, 10);
        stage.Said()[^1].Should().StartWith("end ");
        stage.Up(2, 170, 10);
        stage.Pressed.Should().Be(0);
    }

    [Fact]
    public void OneFinger_ScrollsTheListAroundIt_AndTellsNothing()
    {
        var stage = new Stage();

        stage.Down(1, 90, 90);
        stage.Move(1, 90, 60);
        stage.Move(1, 90, 30);
        stage.Scrolled.Should().BeGreaterThan(0);
        stage.Up(1, 90, 30);

        stage.Said().Should().BeEmpty();
    }

    [Fact]
    public void OneFinger_PressesWhatItIsOn()
    {
        var stage = new Stage();

        stage.Down(1, 20, 20);
        stage.Up(1, 20, 20);

        (stage.Pressed, stage.Heard.Count).Should().Be((1, 0));
    }

    [Fact]
    public void AFingerOnTheButton_IsOneOfTheTwo_AndPressesNothing()
    {
        var stage = new Stage();

        stage.Down(1, 20, 20);
        stage.Down(2, 60, 20);
        stage.Move(2, 100, 20);
        stage.Said().Should().Equal("start 40,20 moved 0,0 x1", "update 60,20 moved 20,0 x2");
        stage.Host.Pressed.Should().BeEmpty("the button let the finger go");

        stage.Up(1, 20, 20);
        stage.Up(2, 100, 20);
        stage.Pressed.Should().Be(0);
    }

    [Fact]
    public void AFingerThatAlreadyScrolls_StaysTheLists()
    {
        var stage = new Stage();

        stage.Down(1, 90, 90);
        stage.Move(1, 90, 60);
        stage.Down(2, 150, 60);
        stage.Move(2, 190, 60);

        stage.Said().Should().BeEmpty();
        stage.Scrolled.Should().BeGreaterThan(0);
    }

    [Fact]
    public void AFingerTheSystemTakes_EndsTheGesture()
    {
        var stage = new Stage();
        stage.Down(1, 90, 50);
        stage.Down(2, 110, 50);
        stage.Move(2, 130, 50);
        stage.Said();

        stage.Host.PointerCancel(PointerKind.Touch, pointer: 2);

        stage.Said().Should().Equal("end 110,50 moved 10,0 x2");
    }

    [Fact]
    public void ATrackpadsPinch_ScalesTheNodeAboutTheCursor_AndScrollsNothing_AFlicksRestIncluded()
    {
        var stage = new Stage();

        stage.Host.PanZoomStart(50, 50);
        stage.Host.PanZoomUpdate(1.5f, 0);
        stage.Host.PanZoomUpdate(2f, 0);
        stage.Said().Should().Equal("start 50,50 moved 0,0 x1", "update 50,50 moved 0,0 x1.5",
            "update 50,50 moved 0,0 x3");

        stage.Swipe(30).Should().BeTrue("the gesture has the pointer, so the shell has nothing to hand on");
        stage.Said().Should().Equal("update 50,20 moved 0,-30 x3");
        stage.Host.PanZoomEnd();
        stage.Said().Should().Equal("end 50,20 moved 0,-30 x3");

        stage.Swipe(40).Should().BeTrue();
        stage.Scrolled.Should().Be(0, "a flick's rest belongs to the gesture that made it");
        stage.Host.PanZoomStart(50, 50);
        stage.Swipe(40);
        stage.Scrolled.Should().Be(40, "the next gesture is the list's again");
        stage.Said().Should().BeEmpty();
    }

    [Fact]
    public void ATrackpadsSwipe_ScrollsTheListAroundIt_AndAPinchAfterItIsNotHeard()
    {
        var stage = new Stage();

        stage.Host.PanZoomStart(50, 50);
        stage.Swipe(30);
        stage.Host.PanZoomUpdate(2f, 0);
        stage.Host.PanZoomEnd();

        stage.Said().Should().BeEmpty();
        stage.Scrolled.Should().Be(30);
    }

    [Fact]
    public void ATrackpadsSwipeAcrossAListThatScrollsTheOtherWay_CarriesTheNode()
    {
        var stage = new Stage();

        stage.Host.PanZoomStart(50, 50);
        stage.Swipe(0, across: 20);
        stage.Swipe(0, across: 60);

        stage.Said().Should().Equal("start 50,50 moved 0,0 x1", "update 30,50 moved -20,0 x1",
            "update -30,50 moved -80,0 x1");
        stage.Scrolled.Should().Be(0);

        var sideways = new Stage(sideways: true);
        sideways.Host.PanZoomStart(50, 50);
        sideways.Swipe(0, across: 60);
        sideways.Said().Should().BeEmpty();
        sideways.Scrolled.Should().Be(60);
    }

    [Fact]
    public void AListStaysStill_UntilATrackpadsGestureIsDecided()
    {
        var stage = new Stage();

        stage.Host.PanZoomStart(50, 50);
        // Mostly across, and within the slop: whose it is is not known yet.
        stage.Swipe(3, across: 8);
        stage.Said().Should().BeEmpty();
        stage.Scrolled.Should().Be(0);

        // A movement along the list is the list's, and it scrolls by all of it from there.
        stage.Swipe(8, across: 1);
        stage.Said().Should().BeEmpty();
        stage.Scrolled.Should().Be(8);

        // One that ended undecided holds nothing: what a flick leaves scrolls the list.
        stage.Host.PanZoomEnd();
        stage.Host.PanZoomStart(50, 50);
        stage.Swipe(3, across: 8);
        stage.Host.PanZoomEnd();
        stage.Swipe(5);
        stage.Scrolled.Should().Be(13);
    }

    [Fact]
    public void ATrackpadsSwipeWhereNothingScrolls_CarriesTheNode()
    {
        var stage = new Stage(scrolls: false);

        stage.Host.PanZoomStart(50, 50);
        stage.Swipe(30);

        stage.Said().Should().Equal("start 50,50 moved 0,0 x1", "update 50,20 moved 0,-30 x1");
    }

    [Theory]
    [InlineData("+", KeyModifiers.Shift, 1.25f)]
    [InlineData("+", KeyModifiers.None, 1.25f)]
    [InlineData("=", KeyModifiers.None, 1.25f)]
    [InlineData("-", KeyModifiers.None, 0.8f)]
    public void AKeyOnTheFocusedNode_IsAStepOfTheZoomAboutItsMiddle(string key, KeyModifiers held, float by)
    {
        var stage = new Stage();
        stage.Host.FocusNext();

        stage.Host.KeyDown(key, held).Should().BeTrue();

        stage.Said().Should().Equal("start 100,50 moved 0,0 x1", Invariant($"update 100,50 moved 0,0 x{by:0.##}"),
            Invariant($"end 100,50 moved 0,0 x{by:0.##}"));
    }

    [Fact]
    public void AKeyWithACommand_OrOnTheButtonInside_ZoomsNothing()
    {
        var stage = new Stage();
        stage.Host.KeyDown("+").Should().BeFalse("nothing is focused");
        stage.Host.FocusNext();
        stage.Host.KeyDown("+", KeyModifiers.Control).Should().BeFalse();
        stage.Host.FocusNext();
        stage.Host.KeyDown("+").Should().BeFalse("the button is focused, and not the node");

        stage.Said().Should().BeEmpty();
    }

    [Fact]
    public void AReaderFindsAGroupThatZooms_AndItsStepsAreHeard()
    {
        var stage = new Stage(actions: new ZoomActions("Closer", "Farther"));

        var node = stage.Host.Semantics().Single(said => said.Label == "Map");
        (node.Role, node.Zoom).Should().Be((SemanticRole.Group, new ZoomActions("Closer", "Farther")));

        stage.Host.Adjust(node.Id, 1).Should().BeTrue();
        stage.Said()[1].Should().Be("update 100,50 moved 0,0 x1.25");
        stage.Host.Adjust(node.Id, -1).Should().BeTrue();
        stage.Said()[1].Should().Be("update 100,50 moved 0,0 x0.8");
    }

    [Fact]
    public void WithoutNamesForItsSteps_TheNodeStillSaysItZooms() =>
        new Stage().Host.Semantics().Single(said => said.Label == "Map").Zoom.Should().Be(new ZoomActions("", ""));
}
