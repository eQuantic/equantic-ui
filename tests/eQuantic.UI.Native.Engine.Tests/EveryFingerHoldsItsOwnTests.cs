using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Several fingers at once on Photon (#3223), driven through the host as a shell drives it, each by its own id: what one
/// finger does changes nothing of what another holds, and what only one may have says which one has it.
/// </summary>
public class EveryFingerHoldsItsOwnTests
{
    private static readonly ColorToken Rest = new(Color.FromRgb(0x10, 0x20, 0x30));
    private static readonly ColorToken Held = new(Color.FromRgb(0xE0, 0x20, 0x30));

    private readonly List<string> _said = [];

    private Pressable Key(string name, float size = 80) => new(
        new Box(new BoxStyle { Width = size, Height = size, Background = Rest, Pressed = new StyleDiff { Background = Held } }),
        () => _said.Add(name));

    private static Box Tall(float height) => new(new BoxStyle { Width = 200, Height = height, Background = Rest });

    private static PhotonHost Open(VisualNode root, bool glides = false, KeyboardConvention convention = KeyboardConvention.Standard)
    {
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 600, 400)
        {
            SmoothScroll = glides, KeyboardConvention = convention,
        };
        Draw(host, 0);
        Draw(host, 16);
        return host;
    }

    private static DrawCommand[] Draw(PhotonHost host, double at)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, at);
        return builder.Build().Commands.ToArray();
    }

    private static int DrawnPressed(DrawCommand[] drawn) =>
        drawn.Count(c => c.Paint.Color == Held.Resolve(ThemeMode.Light, ContrastLevel.Standard));

    private static float Offset(PhotonHost host) => host.LastFrame!.ScrollRegions.Single() is var view
        ? host.ScrollOffsetOf(view.Element) : 0;

    private static void Down(PhotonHost host, int finger, float x, float y) =>
        host.PressDown(x, y, kind: PointerKind.Touch, pointer: finger);

    private static void Move(PhotonHost host, int finger, float x, float y) =>
        host.PointerMove(x, y, PointerKind.Touch, pointer: finger);

    private static bool Up(PhotonHost host, int finger, float x, float y) =>
        host.PressUp(x, y, PointerKind.Touch, pointer: finger);

    [Fact]
    public void FiveFingers_HoldFiveButtons_AndEachLiftPressesItsOwn()
    {
        var row = new Row(gap: Space.S2);
        for (var i = 0; i < 5; i++) row.Add(Key($"{i}"));
        var host = Open(row);

        for (var i = 0; i < 5; i++) Down(host, 10 + i, 40 + i * 88, 40);

        host.Pressed.Should().HaveCount(5);
        DrawnPressed(Draw(host, 32)).Should().Be(5, "each is drawn held, after a rebuild too");

        Up(host, 12, 40 + 2 * 88, 40).Should().BeTrue();
        _said.Should().Equal("2");
        DrawnPressed(Draw(host, 48)).Should().Be(4, "the other four are held still");

        foreach (var i in new[] { 4, 0, 3, 1 }) Up(host, 10 + i, 40 + i * 88, 40);
        _said.Should().Equal("2", "4", "0", "3", "1");
        host.Pressed.Should().BeEmpty();
        DrawnPressed(Draw(host, 64)).Should().Be(0);
    }

    [Fact]
    public void OneFingerTakenAway_LeavesTheOtherHolding()
    {
        var host = Open(new Row(gap: Space.S2) { Key("left"), Key("right") });

        Down(host, 11, 40, 40);
        Down(host, 12, 128, 40);
        host.PointerCancel(PointerKind.Touch, pointer: 11);

        host.Pressed.Should().ContainSingle();
        Up(host, 12, 128, 40).Should().BeTrue();
        _said.Should().Equal("right");
    }

    [Fact]
    public void AListenerHearsEachFinger_ByItsId_AndEachMeasuresItsOwnTravel()
    {
        var heard = new List<(PointerPhase Phase, int Pointer, Point Delta)>();
        void Hear(PointerEvent e) => heard.Add((e.Phase, e.Pointer, e.Delta));
        var host = Open(new Listener(Tall(200),
            onPointerDown: Hear,
            onPointerMove: Hear,
            onPointerUp: Hear,
            onPointerCancel: Hear));

        Down(host, 5, 10, 10);
        Down(host, 9, 100, 100);
        Move(host, 5, 14, 10);
        Move(host, 9, 100, 107);
        Up(host, 5, 14, 10);
        Move(host, 9, 100, 110);
        host.PointerCancel(PointerKind.Touch, pointer: 9);

        heard.Should().Equal(
            (PointerPhase.Down, 5, new Point(0, 0)),
            (PointerPhase.Down, 9, new Point(0, 0)),
            (PointerPhase.Move, 5, new Point(4, 0)),
            (PointerPhase.Move, 9, new Point(0, 7)),
            (PointerPhase.Up, 5, new Point(0, 0)),
            (PointerPhase.Move, 9, new Point(0, 3)),
            (PointerPhase.Cancel, 9, new Point(0, 0)));
    }

    [Fact]
    public void ASecondFingerOnAHeldButton_PressesNothingMore()
    {
        var host = Open(Key("key"));

        Down(host, 11, 20, 20);
        Down(host, 12, 60, 60);
        Up(host, 12, 60, 60);
        _said.Should().BeEmpty("the button is the first finger's");
        host.Pressed.Should().ContainSingle();

        Up(host, 11, 20, 20);
        _said.Should().Equal("key");
    }

    public enum Pressed { ALink, APressableAroundALink, APressableWithRoomAroundALink, APressableWithRoomAroundAButton }

    /// <summary>A link is one control as a button is, and a pressable that holds one of them and nothing else is that one, so
    /// a finger on each part of the pair is two on one control. The first one's press runs alone: on the link or the button it
    /// is both of them, and on the room around it the pressable's own (#2747).</summary>
    [Theory]
    [InlineData(Pressed.ALink, 50, 60, "/orders")]
    [InlineData(Pressed.APressableAroundALink, 50, 60, "close /orders")]
    [InlineData(Pressed.APressableWithRoomAroundALink, 10, 60, "close")]
    [InlineData(Pressed.APressableWithRoomAroundALink, 60, 10, "close /orders")]
    [InlineData(Pressed.APressableWithRoomAroundAButton, 10, 60, "close")]
    [InlineData(Pressed.APressableWithRoomAroundAButton, 60, 10, "pin close")]
    public void ASecondFingerOnAHeldLink_OrOnThePressableThatIsIt_RunsNothingMore(Pressed pressed, float x, float other, string heard)
    {
        var link = new Link("/orders", Tall(100));
        void Close() => _said.Add("close");
        VisualNode Roomy(VisualNode child) => new Box(new BoxStyle { Padding = EdgeInsets.All(20) }, child);
        var host = Open(new Row(cross: CrossAlign.Start)
        {
            pressed switch
            {
                Pressed.ALink => link,
                Pressed.APressableAroundALink => new Pressable(link, Close),
                Pressed.APressableWithRoomAroundALink => new Pressable(Roomy(link), Close),
                _ => new Pressable(Roomy(Key("pin")), Close),
            },
        });
        host.NavigationRequested = _said.Add;

        Down(host, 11, x, 50);
        Down(host, 12, other, 50);
        Up(host, 12, other, 50);
        _said.Should().BeEmpty("the control is the first finger's");

        Up(host, 11, x, 50);
        _said.Should().Equal(heard.Split(' '));

        // The control is free again once the first finger lifts.
        _said.Clear();
        Down(host, 13, x, 50);
        Up(host, 13, x, 50);
        _said.Should().Equal(heard.Split(' '));
    }

    /// <summary>The links of one paragraph share its position, and each is a control of its own.</summary>
    [Fact]
    public void TwoFingersOnTwoLinksOfAParagraph_FollowEachItsOwn()
    {
        var host = Open(new Text("", spans: [new TextRun("Terms") { Destination = "/terms" }, new TextRun(" and "),
            new TextRun("privacy") { Destination = "/privacy" }]));
        host.NavigationRequested = _said.Add;
        var terms = host.LastFrame!.LinkRegions[0].Bounds.Center;
        var privacy = host.LastFrame!.LinkRegions[^1].Bounds.Center;

        Down(host, 11, terms.X, terms.Y);
        Down(host, 12, privacy.X, privacy.Y);
        Up(host, 12, privacy.X, privacy.Y);
        Up(host, 11, terms.X, terms.Y);

        _said.Should().Equal("/privacy", "/terms");
    }

    [Fact]
    public void AListScrollsUnderOneFinger_WhileAnotherHoldsAButton()
    {
        var host = Open(new Row { Key("held"), new ScrollView(Tall(2000)) { Width = 200, Height = 400 } });

        Down(host, 11, 40, 200);
        Down(host, 12, 180, 300);
        Move(host, 12, 180, 280);
        Move(host, 12, 180, 200);

        Offset(host).Should().BeApproximately(100, 0.5f);
        host.Pressed.Should().ContainSingle("the finger on the list took nothing of the other's");
        Up(host, 11, 40, 200);
        _said.Should().Equal("held");
    }

    [Fact]
    public void AListFollowsTheLastFinger_AndGoesBackToTheOneBefore()
    {
        var host = Open(new ScrollView(Tall(4000)) { Width = 200, Height = 400 });

        Down(host, 11, 50, 300);
        Move(host, 11, 50, 250);
        Offset(host).Should().BeApproximately(50, 0.5f);

        // A second finger that only rests on the list takes nothing: the first pans on.
        Down(host, 12, 150, 300);
        Move(host, 11, 50, 240);
        Offset(host).Should().BeApproximately(60, 0.5f);

        Move(host, 12, 150, 260);
        var taken = Offset(host);
        taken.Should().BeApproximately(100, 0.5f, "the last finger to pan leads, from where the list stands");
        Move(host, 11, 50, 100);
        Offset(host).Should().Be(taken, "the first follows no more while the second pans");

        Move(host, 12, 150, 230);
        Up(host, 12, 150, 230);
        Draw(host, 600);
        Offset(host).Should().BeApproximately(taken + 30, 0.5f, "a finger is still on the list, so it is not flicked");
        Move(host, 11, 50, 90);
        Offset(host).Should().BeApproximately(taken + 40, 0.5f, "the first goes on from where the list is, with no jump");
    }

    /// <summary>A list glides on from a flick once no finger is on it: not while another one still pans it, and not from the
    /// speed of a finger that rested while another took the list.</summary>
    [Fact]
    public void AListIsFlicked_OnlyByTheFingerThatMovedItLast_AndWithNoOtherOnIt()
    {
        var host = Open(new ScrollView(Tall(4000)) { Width = 200, Height = 400 }, glides: true);
        float AfterAWhile(double at)
        {
            Draw(host, at);
            Draw(host, at + 1000);
            return Offset(host);
        }

        Down(host, 11, 50, 300);
        Draw(host, 32);
        Move(host, 11, 50, 200);
        Down(host, 12, 150, 300);
        Draw(host, 48);
        Move(host, 12, 150, 260);
        var left = Offset(host);

        Up(host, 12, 150, 260);
        AfterAWhile(64).Should().Be(left, "the first finger is still on the list");
        Up(host, 11, 50, 200);
        AfterAWhile(1100).Should().Be(left, "it rested since the other took the list");

        Down(host, 11, 50, 300);
        Draw(host, 2200);
        Move(host, 11, 50, 200);
        Up(host, 11, 50, 200);
        AfterAWhile(2216).Should().BeGreaterThan(left + 110, "a finger alone flicks it on");
    }

    /// <summary>A finger that lifts is over nothing any more, so the canvas it drew on hears it leave, as a browser tells it;
    /// the one beside it goes on.</summary>
    [Fact]
    public void ACanvasHearsEachFinger_AndThatItLeft_AsItLifts()
    {
        Canvas Pad(string name) => new(_ => { }, width: 200, height: 200,
            onPointerDown: _ => _said.Add($"{name} down"),
            onPointerMove: _ => _said.Add($"{name} move"),
            onPointerUp: _ => _said.Add($"{name} up"),
            onPointerLeave: () => _said.Add($"{name} leave"));
        var host = Open(new Row { Pad("left"), Pad("right") });

        Down(host, 11, 50, 100);
        Down(host, 12, 250, 100);
        Move(host, 11, 60, 100);
        Move(host, 12, 260, 100);
        Up(host, 11, 60, 100);
        Move(host, 12, 270, 100);

        _said.Should().Equal("left down", "right down", "left move", "right move", "left up", "left leave", "right move");
    }

    [Fact]
    public void ADragSurfaceIsTheFirstFingers()
    {
        var moved = new List<float>();
        var host = Open(new Draggable(Tall(80), at => moved.Add(-at), DragAxis.Horizontal, 0, 200, onMoved: moved.Add));

        Down(host, 11, 20, 40);
        Move(host, 11, 60, 40);
        Down(host, 12, 150, 40);
        Move(host, 12, 190, 40);
        Up(host, 12, 190, 40);
        moved.Should().Equal([40f], "the second finger moved nothing");

        Move(host, 11, 70, 40);
        Up(host, 11, 70, 40);
        moved.Should().Equal(40f, 50f, -50f);
    }

    [Fact]
    public void AHoldAsksForItsMenu_WhileAnotherFingerHoldsAButton()
    {
        var host = Open(new Row { Key("held"), new ContextTarget(Tall(80), _ => _said.Add("menu")) });

        Down(host, 11, 180, 40);
        Down(host, 12, 40, 40);
        for (var at = 32; at < 700; at += 16) Draw(host, at);

        _said.Should().Equal("menu");
        host.Pressed.Should().ContainSingle();
        Up(host, 11, 180, 40);
        Up(host, 12, 40, 40);
        _said.Should().Equal("menu", "held");
    }

    /// <summary>A recognizer of two fingers, as a scale is (#1663): it takes both once the second is down.</summary>
    private sealed class TwoFingers : GestureRecognizer
    {
        private readonly List<int> _down = [];

        public List<int> Accepted { get; } = [];

        protected override void AddAllowedPointer(PointerEvent down)
        {
            _down.Add(down.Pointer);
            if (_down.Count == 2) Resolve(GestureDisposition.Accepted);
        }

        protected override void HandleEvent(PointerEvent ev) { }

        public override void AcceptGesture(int pointer) => Accepted.Add(pointer);
    }

    [Fact]
    public void ARecognizerOfTwoFingers_TakesBoth_FromWhatEachOfThemPressed_AndNoOther()
    {
        var both = new TwoFingers();
        var host = Open(new Row
        {
            new RawGestureDetector(new Row { Key("left"), Key("right") },
                [new GestureRecognizerFactoryWithHandlers<TwoFingers>(() => both, _ => { })]),
            Key("outside"),
        });

        Down(host, 11, 40, 40);
        Down(host, 13, 200, 40);
        host.Pressed.Should().HaveCount(2);
        Down(host, 12, 120, 40);

        both.Accepted.Should().BeEquivalentTo([11, 12]);
        host.Pressed.Should().ContainSingle("both buttons under the recognizer let go, and the one outside is held");
        Up(host, 11, 40, 40);
        Up(host, 12, 120, 40);
        _said.Should().BeEmpty();
        Up(host, 13, 200, 40);
        _said.Should().Equal("outside");
    }

    [Theory]
    [InlineData(KeyboardConvention.Apple)]
    [InlineData(KeyboardConvention.Standard)]
    public void AFieldASecondFingerTakes_IsNoLongerTheFirstOnesSelection(KeyboardConvention convention)
    {
        var first = new TextEntry("hello world", _ => { });
        var second = new TextEntry("another one", _ => { });
        // Apart, so that the handles of the first field hang over no text of the second.
        var host = Open(new Column(gap: 48)
        {
            new Box(new BoxStyle { Width = 300, Height = 40 }, first), new Box(new BoxStyle { Width = 300, Height = 40 }, second),
        }, convention: convention);
        var fields = host.LastFrame!.TextRegions.Select(f => f.Bounds).ToArray();

        // A finger selects from the word it held (#3432).
        Down(host, 11, fields[0].X + 2, fields[0].Y + 5);
        Draw(host, 32);
        Draw(host, 600);
        host.Selection.Should().Be((0, 5));
        Down(host, 12, fields[1].X + 2, fields[1].Y + 5);
        Draw(host, 632);
        Draw(host, 1200);
        host.Selection.Should().Be((0, 7), "the second finger holds the first word of its own field");
        Move(host, 11, fields[0].X + 200, fields[0].Y + 5);

        host.Selection.Should().Be((0, 7), "what the first finger was selecting is over");
        Move(host, 12, fields[1].X + 200, fields[1].Y + 5);
        host.Selection.Should().Be((0, 11), "the second finger goes on in its own");
    }

    /// <summary>A finger that rested while another scrolled the list, and moves once that one lifted: the list goes on from
    /// where it stands.</summary>
    [Fact]
    public void AFingerThatRestedWhileAnotherScrolled_PansFromWhereTheListIs()
    {
        var host = Open(new ScrollView(Tall(4000)) { Width = 200, Height = 400 });

        Down(host, 11, 50, 300);
        Down(host, 12, 150, 300);
        Move(host, 11, 50, 100);
        Up(host, 11, 50, 100);
        Offset(host).Should().BeApproximately(200, 0.5f);
        Move(host, 12, 150, 280);

        Offset(host).Should().BeApproximately(220, 0.5f);
    }

    /// <summary>Two fingers land on one wide row and one flicks the list it is in: that it pressed no second time the row
    /// the other holds changes nothing of its flick.</summary>
    [Fact]
    public void AFingerOnARowAnotherHolds_StillFlicksTheList()
    {
        var row = new Pressable(Tall(4000), () => _said.Add("row"));
        var host = Open(new ScrollView(row) { Width = 200, Height = 400 }, glides: true);

        Down(host, 11, 50, 300);
        Down(host, 12, 150, 300);
        Up(host, 11, 50, 300);
        Draw(host, 32);
        Move(host, 12, 150, 200);
        Up(host, 12, 150, 200);
        Draw(host, 48);
        Draw(host, 1048);

        _said.Should().Equal("row");
        Offset(host).Should().BeGreaterThan(110, "the list glides on from the flick");
    }

    /// <summary>A second finger on a slider another holds does not move the page along the slider's axis, as the first would
    /// not; along the other, a finger pans the page.</summary>
    [Theory]
    [InlineData(DragAxis.Vertical, 0)]
    [InlineData(DragAxis.Horizontal, 60)]
    public void ASecondFingerOnAHeldDragSurface_PansOnlyAcrossIt(DragAxis axis, float expected)
    {
        var page = new Column(gap: 0) { new Draggable(Tall(300), _ => { }, axis, min: -200, max: 200), Tall(2000) };
        var host = Open(new ScrollView(page) { Width = 200, Height = 400 });

        Down(host, 11, 50, 200);
        Down(host, 12, 150, 200);
        Move(host, 12, 150, 140);

        Offset(host).Should().BeApproximately(expected, 0.5f);
    }

    /// <summary>The mouse draws a range past the edge of a sheet, which scrolls under it, and a finger taps empty space: the
    /// editing ends, and the sheet's drag with it.</summary>
    [Fact]
    public void ASheetsDrag_Ends_WhenAnotherPointerPressesEmptySpace()
    {
        var sheet = new SheetController(rows: 50, cols: 8);
        SheetScrolls.Place(sheet, down: 0);
        var host = Open(new Column(gap: 0) { new SheetSurface(Tall(100), sheet), Tall(100) });
        static Point Cell(int row) => new(SheetScrolls.HeaderWidth + 48, SheetScrolls.HeaderHeight + row * 28 + 14);
        host.PressDown(Cell(0).X, Cell(0).Y);
        host.PointerMove(Cell(1).X, Cell(1).Y);
        sheet.Selecting.Should().BeTrue();

        Down(host, 12, 100, 150);

        sheet.Selecting.Should().BeFalse("nothing edits the sheet any more, so its drag can hear no up");
    }

    /// <summary>The hover a mouse left behind goes as a finger lifts, the canvas's with the rest of it: a finger that lands
    /// beside them says nothing of where the mouse is.</summary>
    [Fact]
    public void AFingerThatLands_LeavesTheMouseOverItsCanvas_UntilItLifts()
    {
        var pad = new Canvas(_ => { }, width: 200, height: 200, onPointerLeave: () => _said.Add("left the canvas"));
        var host = Open(new Row { new Hoverable(pad, over => _said.Add(over ? "over" : "out")), Key("beside") });
        host.PointerMove(50, 100);

        Down(host, 12, 240, 100);
        _said.Should().Equal("over");

        Up(host, 12, 240, 100);
        _said.Should().BeEquivalentTo("over", "beside", "left the canvas", "out");
    }

    /// <summary>What a finger or a pen that leaves was over is its own: a mouse held on a canvas and over a control keeps
    /// both.</summary>
    [Theory]
    [InlineData(PointerKind.Touch)]
    [InlineData(PointerKind.Stylus)]
    public void APointerThatLeaves_TakesNothingFromTheMousesDrag(PointerKind kind)
    {
        var pad = new Canvas(_ => { }, width: 200, height: 200, onPointerLeave: () => _said.Add("left the canvas"));
        var host = Open(new Row { new Hoverable(pad, over => _said.Add(over ? "over" : "out")), Tall(200) });
        host.PointerMove(50, 100);
        host.PressDown(50, 100);

        if (kind == PointerKind.Touch)
        {
            Down(host, 12, 300, 100);
            Up(host, 12, 300, 100);
        }
        else
        {
            host.PointerMove(300, 100, kind, pointer: 12);
            host.PointerLeave(12);
        }

        _said.Should().Equal("over");
    }
}
