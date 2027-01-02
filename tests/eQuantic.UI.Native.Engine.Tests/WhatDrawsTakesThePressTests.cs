using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What draws under the pointer takes it from what is behind (#2923), by the one hit test the listeners have: a press, the
/// hover, the cursor and every gesture stop there, and an empty box or the gap of a row still lets them through. A panel's
/// own ground is the case that hurt: it is drawn over the scrim that closes the panel, and is no part of it.
/// </summary>
public class WhatDrawsTakesThePressTests
{
    private static readonly ColorToken Ink = new(Color.FromRgb(0x10, 0x20, 0x30));
    private readonly List<string> _heard = [];

    private static Box Filled(float width, float height) =>
        new(new BoxStyle { Width = width, Height = height, Background = Ink });

    private static PhotonHost Open(VisualNode page, Action<string>? navigate = null)
    {
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 300) { SmoothScroll = false };
        host.NavigationRequested = to => navigate?.Invoke(to);
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    private static void Press(PhotonHost host, Point at, PointerKind kind = PointerKind.Mouse)
    {
        host.PressDown(at.X, at.Y, kind: kind);
        host.PressUp(at.X, at.Y);
    }

    private static Stack Layers(params VisualNode[] layers)
    {
        var stack = new Stack();
        foreach (var layer in layers) stack.Add(layer);
        return stack;
    }

    private static Stack Over(VisualNode front, VisualNode behind) => Layers(behind, front);

    private Pressable Behind(float width = 200, float height = 100) =>
        new(Filled(width, height), () => _heard.Add("behind"), "Behind");

    private static VisualNode Front(string what) => what switch
    {
        "a word" => new Text("Closed for the holidays", TypeRole.BodyM),
        "a row with a background" => new Row(gap: 0) { Background = Ink, Width = 120, Height = 40 },
        "a box with a background" => Filled(120, 40),
        "a box with a border" => new Box(new BoxStyle { Width = 120, Height = 40, Border = new Border(1, Ink) }),
        "a canvas that hears nothing" => new Canvas(p => p.FillCircle(new Point(20, 20), 20, Ink), 120, 40),
        "a canvas that draws nothing yet" => new Canvas(_ => { }, 120, 40),
        "a picture" => new Image("orders.png", 120, 40, label: "Orders"),
        "an icon" => new Icon(Icons.Search, 40),
        "an empty box" => new Box(new BoxStyle { Width = 120, Height = 40 }),
        "the gap of a row" => new Row(gap: 100) { Filled(1, 40), Filled(1, 40) },
        _ => throw new ArgumentOutOfRangeException(nameof(what), what, null),
    };

    [Theory]
    [InlineData("a word", false)]
    [InlineData("a row with a background", false)]
    [InlineData("a box with a background", false)]
    [InlineData("a box with a border", false)]
    [InlineData("a canvas that hears nothing", false)]
    [InlineData("a canvas that draws nothing yet", false)]
    [InlineData("a picture", false)]
    [InlineData("an icon", false)]
    [InlineData("an empty box", true)]
    [InlineData("the gap of a row", true)]
    public void WhatIsDrawnOverAButton_TakesThePress_TheHover_AndTheCursor(string front, bool lets)
    {
        var page = Over(Front(front), Behind());
        var host = Open(page);
        var at = new Point(20, 10);

        host.PointerMove(at.X, at.Y);
        host.CursorAt(at.X, at.Y).Should().Be(lets ? CursorShape.Pointer : CursorShape.Default);
        Press(host, at);

        _heard.Should().Equal(lets ? ["behind"] : []);
    }

    /// <summary>A listener behind the same things heard nothing already: the press and the listeners answer alike.</summary>
    [Theory]
    [InlineData("a word")]
    [InlineData("a row with a background")]
    [InlineData("a box with a border")]
    [InlineData("a canvas that hears nothing")]
    [InlineData("an empty box")]
    [InlineData("the gap of a row")]
    public void APressAndAListener_AnswerAlike(string front)
    {
        var pressed = Open(Over(Front(front), Behind()));
        Press(pressed, new Point(20, 10));
        var byPress = _heard.Count;
        _heard.Clear();

        var listened = Open(Over(Front(front), new Listener(Filled(200, 100), _ => _heard.Add("heard"))));
        Press(listened, new Point(20, 10));

        _heard.Should().HaveCount(byPress);
    }

    /// <summary>What a control holds is a part of it, however deep and whatever it draws.</summary>
    [Fact]
    public void WhatDrawsInsideAControl_GivesThePressToIt()
    {
        var content = new Box(new BoxStyle { Width = 200, Height = 100, Background = Ink },
            Over(new Text("Send", TypeRole.BodyM), Filled(100, 40)));
        var host = Open(new Pressable(content, () => _heard.Add("the control"), "Send"));

        Press(host, new Point(10, 10));
        Press(host, new Point(150, 80));

        _heard.Should().Equal("the control", "the control");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADisabledControl_GivesThePressToWhatItIsIn_AndNotToWhatItIsOver(bool isIn)
    {
        var disabled = new Pressable(Filled(60, 40), () => _heard.Add("disabled"), "Off", disabled: true);
        var host = Open(isIn
            ? new Pressable(new Box(new BoxStyle { Width = 200, Height = 100 }, disabled), () => _heard.Add("around"), "Card")
            : Over(disabled, Behind()));

        Press(host, new Point(20, 10));

        _heard.Should().Equal(isIn ? ["around"] : []);
    }

    /// <summary>A control 20 tall keeps a target of 44 beyond its box: what is drawn beside it gives the press up, and what is
    /// drawn over a part of the control keeps it.</summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void TheTargetAControlKeepsBeyondItsBox_WinsOverWhatIsBesideIt_AndNotOverWhatIsOnIt(bool onIt, bool reaches)
    {
        var page = Layers(
            new Positioned(new Pressable(Filled(100, 20), () => _heard.Add("control"), "Small"), top: 50, start: 50),
            new Positioned(Filled(100, 60), top: onIt ? 65 : 70, start: 50));

        Press(Open(page), new Point(80, 75), PointerKind.Touch);

        _heard.Should().Equal(reaches ? ["control"] : []);
    }

    /// <summary>A link, a field and a canvas under what draws hear none of the press either.</summary>
    [Theory]
    [InlineData("a link")]
    [InlineData("a field")]
    [InlineData("a canvas")]
    [InlineData("a gesture")]
    [InlineData("a menu")]
    public void WhatIsDrawnOver_HidesEveryKindOfControl(string behind)
    {
        VisualNode under = behind switch
        {
            "a link" => new Link("/orders", Filled(200, 100)),
            "a field" => new Box(new BoxStyle { Width = 200, Height = 100 }, new TextInput("", _ => { }, "Name")),
            "a canvas" => new Canvas(_ => { }, 200, 100, onPointerDown: _ => _heard.Add("canvas")),
            "a gesture" => new Draggable(Filled(200, 100), _ => _heard.Add("dragged"), min: 0, max: 90),
            _ => new ContextTarget(Filled(200, 100), _ => _heard.Add("menu")),
        };
        var host = Open(Over(Filled(200, 100), under), to => _heard.Add(to));
        var at = new Point(20, 30);

        Press(host, at);
        host.PressDown(at.X, at.Y);
        host.PointerMove(at.X, at.Y + 40);
        host.PressUp(at.X, at.Y + 40);
        host.ContextRequest(at.X, at.Y);

        host.HasTextFocus.Should().BeFalse();
        _heard.Should().BeEmpty();
    }

    /// <summary>A wheel over a card that stands over a view turns nothing, and one over a part of the view still does: a
    /// floating button's ground included, which is written in the view and painted after it.</summary>
    [Fact]
    public void AWheel_TurnsTheViewUnderThePointer_AndNotTheOneBehindACard()
    {
        var host = Open(Layers(
            new Box(new BoxStyle { Width = 400, Height = 300 }, new ScrollView(Filled(400, 900))),
            new Positioned(Filled(100, 50), top: 200, start: 0)));

        host.ScrollBy(50, 220, 0, 30).Should().BeFalse("the card is in front of the view");
        host.ScrollBy(50, 100, 0, 30).Should().BeTrue();
    }

    /// <summary>A floating header is painted after the view it is written in, and is a part of it: a wheel over it turns the
    /// view, as it did.</summary>
    [Fact]
    public void AWheelOverAFloatingHeader_TurnsTheViewItIsWrittenIn()
    {
        var content = new Column(gap: 0);
        content.Add(new Pinned(Filled(200, 40)) { Float = true });
        content.Add(Filled(200, 900));
        var host = Open(new ScrollView(content) { Width = 200, Height = 200 });

        host.ScrollBy(50, 20, 0, 30).Should().BeTrue();
    }

    /// <summary>A control moved by the transform of its content is where it is drawn: it hides what is behind it there, and
    /// nothing where it was laid out.</summary>
    [Fact]
    public void AControlDrawnAwayFromItsPlace_HidesWhatIsBehindItThere_AndNotWhereItWasLaidOut()
    {
        var moved = new Pressable(new Box(new BoxStyle { Width = 60, Height = 40, Transform = Transform2D.Translate(100) }),
            () => _heard.Add("moved"), "Moved");
        var host = Open(Over(moved, new Listener(Behind(), _ => _heard.Add("listener"))));

        Press(host, new Point(20, 20));
        Press(host, new Point(120, 20));

        _heard.Should().Equal("listener", "behind", "moved");
    }

    /// <summary>A listener that says it is opaque keeps the press as it keeps the listeners behind it, and one that only hears
    /// what it holds lets it through where it holds nothing drawn.</summary>
    [Theory]
    [InlineData(HitTestBehavior.Opaque, false)]
    [InlineData(HitTestBehavior.Translucent, true)]
    [InlineData(HitTestBehavior.DeferToChild, true)]
    public void AListenerInFront_KeepsThePress_OnlyWhenItSaysItIsOpaque(HitTestBehavior behavior, bool lets)
    {
        var listener = new Listener(new Box(new BoxStyle { Width = 120, Height = 40 }), _ => { }, behavior: behavior);

        Press(Open(Over(listener, Behind())), new Point(20, 10));

        _heard.Should().Equal(lets ? ["behind"] : []);
    }

    /// <summary>A control half out of sight in a view that cuts it has a target that reaches past the edge. What stands over
    /// the edge there keeps the press, since nothing of the control is drawn beside it.</summary>
    [Fact]
    public void AControlScrolledOutOfSight_GivesNoPressToItsTarget_UnderWhatStandsAtTheEdge()
    {
        var rows = new Column(gap: 0);
        rows.Add(new Box(new BoxStyle { Width = 200, Height = 100 }));
        rows.Add(new Pressable(Filled(200, 20), () => _heard.Add("cut off"), "Row"));
        rows.Add(Filled(200, 400));
        var host = Open(Layers(
            new Positioned(new Box(new BoxStyle { Width = 200, Height = 100 }, new ScrollView(rows)), top: 0, start: 0),
            new Positioned(Filled(200, 60), top: 92, start: 0)));

        Press(host, new Point(50, 96), PointerKind.Touch);

        _heard.Should().BeEmpty();
    }

    /// <summary>What is under the pointer is asked again for another point, and for the same point of another frame.</summary>
    [Fact]
    public void ACardThatLeaves_GivesThePressBack()
    {
        var page = new Covered(this);
        var host = Open(page);
        Press(host, new Point(150, 80));
        Press(host, new Point(20, 10));
        _heard.Should().Equal("behind");

        page.Uncover();
        host.RenderFrame(new DisplayListBuilder(), 16);
        Press(host, new Point(20, 10));

        _heard.Should().Equal("behind", "behind");
    }

    private sealed class Covered(WhatDrawsTakesThePressTests test) : StatefulComponent
    {
        private bool _covered = true;

        public void Uncover() => SetState(() => _covered = false);

        public override VisualNode Build(ComponentContext context) =>
            _covered ? Over(Filled(120, 40), test.Behind()) : Layers(test.Behind());
    }

    /// <summary>A layer the page is used through, as a toast's, stops the pointer where a box of it paints, and not at its
    /// words; one that is modal stops it over the whole window, whatever it holds. As on the web.</summary>
    [Theory]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    public void ALayerOverThePage_StopsThePointer_WhereItSaysItDoes(bool modal, bool boxed, bool lets)
    {
        var words = new Text("Saved", TypeRole.BodyM);
        var layer = new Overlay(boxed ? new Box(new BoxStyle { Width = 120, Height = 40, Background = Ink }, words) : words, modal);

        var host = Open(Layers(Behind(), layer));
        Press(host, new Point(5, 10));
        Press(host, new Point(115, 30));

        _heard.Should().Equal(lets ? ["behind", "behind"] : []);
    }

    /// <summary>What an open menu puts under itself to hear a press outside it answers the whole window, so the page behind it
    /// neither turns under a wheel, nor lends its cursor, nor hears the pointer: only the press was kept from it.</summary>
    [Fact]
    public void AnOpenMenu_KeepsTheWheelAndTheHoverFromThePage()
    {
        var menu = new Anchored(Filled(60, 30), Filled(100, 60), AnchorPlacement.BottomStart, open: true,
            onDismiss: () => _heard.Add("dismissed"));
        var page = new Column(gap: 0) { menu, new Listener(Behind(), _ => { }, onPointerHover: _ => _heard.Add("hovered")), Filled(200, 900) };
        var host = Open(new ScrollView(page) { Width = 300, Height = 200 });
        var beside = new Point(180, 110);

        host.ScrollBy(beside.X, beside.Y, 0, 30).Should().BeFalse();
        host.PointerMove(beside.X, beside.Y);
        host.CursorAt(beside.X, beside.Y).Should().Be(CursorShape.Pointer, "the scrim is a control of its own");
        Press(host, beside);

        _heard.Should().Equal("dismissed");
    }

    /// <summary>A veil that only dims the page, under a panel that opens on hover or that no press outside closes, answers nothing
    /// and keeps nothing: the anchor under it is still hovered, which is what holds the panel open, and the page is pressed.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AVeilThatOnlyDims_KeepsNothingFromThePage(bool onHover)
    {
        var menu = new Anchored(new Hoverable(Filled(60, 30), over => _heard.Add(over ? "over" : "out")), Filled(100, 60),
            AnchorPlacement.BottomStart, open: !onHover, openOnHover: onHover,
            scrimStyle: new BoxStyle { Background = new ColorToken(Color.FromRgb(0, 0, 0).WithOpacity(0.3f)) });
        var host = Open(new Column(gap: 80) { menu, Behind() });

        for (var i = 0; i < 4; i++)
        {
            host.PointerMove(20 + i, 10);
            host.RenderFrame(new DisplayListBuilder(), 16 * i);
        }
        Press(host, new Point(180, 190));

        _heard.Should().Equal("over", "behind");
    }

    /// <summary>What an open panel holds stops the pointer as what the page holds does: a word drawn over a button of the panel takes
    /// its press. Only a toast's layer lets what it writes through.</summary>
    [Fact]
    public void AWordOverAButtonOfAnOpenPanel_TakesThePress()
    {
        var panel = Over(new Text("New orders today", TypeRole.BodyM), new Pressable(Filled(160, 60), () => _heard.Add("the panel's"), "New"));
        var host = Open(new Anchored(Filled(60, 30), panel, AnchorPlacement.BottomStart, open: true));
        var word = TextAt(host, "New orders today");

        Press(host, word.Center);
        _heard.Should().BeEmpty();
        Press(host, new Point(word.Center.X, word.Bottom + 15));
        _heard.Should().Equal("the panel's");
    }

    // ---- the panels -------------------------------------------------------------------------------------------

    private static readonly string[] Kinds = ["dialog", "sheet", "drawer"];

    public static TheoryData<string, string, PointerKind> Grounds()
    {
        var data = new TheoryData<string, string, PointerKind>();
        foreach (var kind in Kinds)
        foreach (var on in (string[])["its title", "its padding", "between two rows"])
        foreach (var with in (PointerKind[])[PointerKind.Mouse, PointerKind.Touch])
            data.Add(kind, on, with);
        return data;
    }

    private PhotonHost OpenPanel(string kind, bool dismissible = true)
    {
        Action close = () => _heard.Add("closed");
        var content = new Column(gap: 24)
        {
            new Text("Orders", TypeRole.Title), new Text("First", TypeRole.BodyM), new Text("Second", TypeRole.BodyM),
        };
        return Open(kind switch
        {
            "dialog" => new Dialog("Edit", content, [new DialogAction("Save", () => _heard.Add("saved"))], dismissible,
                dismissible ? close : null),
            "sheet" => new BottomSheet(content, dismissible ? close : null, dismissible),
            _ => new Drawer(content, true, dismissible ? close : null),
        });
    }

    private static Rect TextAt(PhotonHost host, string text) =>
        host.Semantics().First(node => node.Label == text).Bounds;

    [Theory]
    [MemberData(nameof(Grounds))]
    public void APressOnAPanelsOwnGround_LeavesItOpen(string kind, string on, PointerKind with)
    {
        var host = OpenPanel(kind);
        Rect title = TextAt(host, "Orders"), first = TextAt(host, "First"), second = TextAt(host, "Second");
        var at = on switch
        {
            "its title" => title.Center,
            "its padding" => new Point(title.X - 4, title.Center.Y),
            _ => new Point(first.X + 2, (first.Bottom + second.Y) / 2),
        };

        Press(host, at, with);

        _heard.Should().BeEmpty();
    }

    [Theory]
    [InlineData("dialog")]
    [InlineData("sheet")]
    [InlineData("drawer")]
    public void APressBesideAPanel_ClosesIt_AndSoDoesEscape(string kind)
    {
        var beside = new Point(395, 5);
        Press(OpenPanel(kind), beside);
        Press(OpenPanel(kind), beside, PointerKind.Touch);
        OpenPanel(kind).KeyDown("Escape");
        _heard.Should().Equal("closed", "closed", "closed");

        _heard.Clear();
        Press(OpenPanel(kind, dismissible: false), beside);
        _heard.Should().BeEmpty();
    }

    /// <summary>A screen reader activates by the node, and what it reads that answers nothing, a title or a line, gets the
    /// system's own tap at its centre: a real press, which fell on the scrim.</summary>
    [Theory]
    [InlineData("dialog")]
    [InlineData("sheet")]
    [InlineData("drawer")]
    public void WhatAReaderActivatesInAPanel_LeavesItOpen(string kind)
    {
        var host = OpenPanel(kind);
        var read = 0;
        foreach (var node in host.Semantics().Where(node => node.Label is "Orders" or "First" or "Second" or "Edit"))
        {
            read++;
            host.Activate(node.Id).Should().BeFalse($"{node.Label} answers nothing");
            Press(host, node.Bounds.Center, PointerKind.Touch);
        }

        read.Should().BeGreaterThan(2);
        _heard.Should().BeEmpty();
    }

    /// <summary>A node on its way in, and one that fades in a loop, are drawn through a layer of their own, which is nothing a
    /// pointer lands on.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AMotionAroundAnEmptyBox_StillLetsThePressThrough(bool loops)
    {
        var empty = new Box(new BoxStyle { Width = 120, Height = 40 });
        var host = Open(Over(loops ? new LoopMotion(empty, LoopEffect.Fade, 1f, 0.4f, 1000) : new Presence(empty, PresenceMotion.Fade),
            Behind()));
        host.RenderFrame(new DisplayListBuilder(), 300);

        Press(host, new Point(20, 10));

        _heard.Should().Equal("behind");
    }
}
