using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A press belongs to the innermost control under it (#2747): a pressable, a link or a field drawn beside other things in a
/// pressable or a link takes its own press and nothing around it hears it, and one that takes none, disabled or with nothing
/// to run, leaves it to what is around it. The browser's answers are press-inside-a-press.spec.ts's.
/// </summary>
public class APressIsTheInnermostControlsTests
{
    private readonly List<string> _heard = [];

    private static Box Filled(float width, float height) => new(new BoxStyle
    {
        Width = width, Height = height, Background = new ColorToken(Color.FromRgb(0x10, 0x20, 0x30)),
    });

    /// <summary>A line of a filled box 100 wide, which is no control, and <paramref name="control"/> after it.</summary>
    private static Row Beside(VisualNode control)
    {
        var row = new Row(gap: 0);
        row.Add(Filled(100, 60));
        row.Add(control);
        return row;
    }

    private Pressable Card(VisualNode content, Action? onPressed) => new(content, onPressed);

    private PhotonHost Open(VisualNode page)
    {
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 300) { SmoothScroll = false };
        host.NavigationRequested = to => _heard.Add(to);
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    private static void Press(PhotonHost host, float x, float y = 20)
    {
        host.PressDown(x, y);
        host.PressUp(x, y);
    }

    private Pressable Pin(Action? onPressed, bool disabled = false) =>
        new(Filled(60, 40), onPressed, "Pin", disabled: disabled);

    /// <summary>A button that takes no press: disabled, or with nothing to run.</summary>
    private Pressable Inert(bool disabled) => Pin(disabled ? () => _heard.Add("pin") : null, disabled);

    /// <summary>A press that a code editor, a sheet or an open panel keeps from the card is not drawn as the card's either.</summary>
    [Theory]
    [InlineData("the card", true)]
    [InlineData("a code editor", false)]
    [InlineData("a sheet", false)]
    [InlineData("an open panel", false)]
    public void ACard_LooksPressed_UnderItsOwnPressAlone(string pressed, bool looks)
    {
        var held = new ColorToken(Color.FromRgb(0x77, 0x40, 0x60));
        VisualNode inner = pressed switch
        {
            "an open panel" => new Anchored(Filled(60, 40), Filled(120, 60), AnchorPlacement.BottomStart, open: true),
            "a sheet" => new SheetSurface(Filled(160, 60), new SheetController(rows: 5, cols: 3)),
            _ => new Box(new BoxStyle { Width = 160 }, new CodeEditor("total = 1;", "csharp") { Height = SizeValue.Fixed(60) }),
        };
        var card = new Box(new BoxStyle { Height = 200, Pressed = new StyleDiff { Background = held } }, Beside(inner));
        var host = Open(Card(card, () => _heard.Add("card")));

        // The line stands in the middle of the card, 200 tall: a surface from 70 to 130, the panel under what it hangs from.
        var (x, y) = pressed switch { "the card" => (20, 100), "an open panel" => (130, 150), _ => (180, 100) };
        host.PressDown(x, y);
        var frame = new DisplayListBuilder();
        host.RenderFrame(frame);
        var drawn = held.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        frame.Build().Commands.ToArray().Any(command => command.Kind == DrawCommandKind.FillRRect && command.Paint.Color == drawn).Should().Be(looks);

        host.PressUp(x, y);
        _heard.Should().Equal(looks ? ["card"] : Array.Empty<string>());
    }

    [Fact]
    public void ALinkInACard_IsFollowed_AndTheCardIsNotPressed()
    {
        var host = Open(Card(Beside(new Link("/orders", Filled(60, 40))), () => _heard.Add("card")));

        Press(host, 120);
        _heard.Should().Equal("/orders");
        host.CursorAt(120, 20).Should().Be(CursorShape.Pointer);

        Press(host, 50);
        _heard.Should().Equal("/orders", "card");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFieldInACard_TakesTheCaret_AndTheCardIsNotPressed(bool cardPresses)
    {
        var host = Open(Card(Beside(new TextInput("", _ => { }, title: "Name")),
            cardPresses ? () => _heard.Add("card") : null));
        var field = host.LastFrame!.TextRegions[0].Bounds.Center;

        Press(host, field.X, field.Y);

        host.HasTextFocus.Should().BeTrue();
        _heard.Should().BeEmpty();
        host.CursorAt(field.X, field.Y).Should().Be(CursorShape.Text);

        Press(host, 50);
        _heard.Should().Equal(cardPresses ? ["card"] : []);
    }

    [Fact]
    public void ASheetInACard_TakesThePress_AndTheCardDoesNot()
    {
        var sheet = new SheetController(rows: 5, cols: 3);
        var host = Open(Card(Beside(new SheetSurface(Filled(200, 100), sheet)), () => _heard.Add("card")));

        Press(host, 250, 50);

        _heard.Should().BeEmpty();
        host.SheetTarget.Should().NotBeNull();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AButtonThatTakesNoPress_LeavesItToTheLinkAroundIt(bool disabled)
    {
        var host = Open(new Link("/orders", Beside(Inert(disabled))));

        Press(host, 120);

        _heard.Should().Equal("/orders");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AButtonThatTakesNoPress_InALinkInACard_LeavesItToTheLink(bool disabled)
    {
        var host = Open(Card(Beside(new Link("/orders", Beside(Inert(disabled)))), () => _heard.Add("card")));

        Press(host, 220);

        _heard.Should().Equal("/orders");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AButtonOverALinkItIsNotIn_KeepsThePressFromIt(bool disabled)
    {
        var stack = new Stack();
        stack.Add(new Link("/orders", Filled(200, 100)));
        stack.Add(Inert(disabled));
        var host = Open(stack);

        Press(host, 20);
        _heard.Should().BeEmpty();

        Press(host, 120);
        _heard.Should().Equal("/orders");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AButtonOverALink_InACardThatHoldsBoth_LeavesItsPressToTheCard(bool disabled)
    {
        var stack = new Stack();
        stack.Add(new Link("/orders", Filled(200, 100)));
        stack.Add(Inert(disabled));
        var host = Open(Card(Beside(stack), () => _heard.Add("card")));

        Press(host, 120);
        _heard.Should().Equal("card");

        Press(host, 220);
        _heard.Should().Equal("card", "/orders");
    }

    [Fact]
    public void AFieldInALink_TakesTheCaret_AndTheLinkIsNotFollowed()
    {
        var host = Open(new Link("/orders", Beside(new TextInput("", _ => { }, title: "Quantity"))));
        var field = host.LastFrame!.TextRegions[0].Bounds.Center;

        Press(host, field.X, field.Y);
        host.HasTextFocus.Should().BeTrue();
        _heard.Should().BeEmpty();

        Press(host, 50);
        _heard.Should().Equal("/orders");
    }

    [Fact]
    public void ACardInALink_TakesThePress_AndALinkInTheCardTakesItsOwn()
    {
        var host = Open(new Link("/orders",
            Beside(Card(Beside(new Link("/help", Filled(60, 40))), () => _heard.Add("card")))));

        Press(host, 50);
        Press(host, 150);
        Press(host, 220);

        _heard.Should().Equal("/orders", "card", "/help");
    }

    /// <summary>A menu's item keeps the keyboard on its trigger, whatever stands in the item: the item's button runs alone,
    /// a link is followed, and only a field, which is typed into, takes the keyboard (#1812).</summary>
    [Fact]
    public void WhatStandsInAPressableThatMayNotTakeTheKeyboard_LeavesItWhereItWas()
    {
        var column = new Column(gap: 0);
        column.Add(new Pressable(Filled(200, 40), () => { }, label: "Trigger"));
        VisualNode Item(VisualNode content) =>
            new Pressable(Beside(content), () => _heard.Add("item"), role: PressableRole.MenuItem, canRequestFocus: false);
        column.Add(Item(Pin(() => _heard.Add("pin"))));
        column.Add(Item(new Link("/help", Filled(60, 40))));
        column.Add(Item(new TextInput("", _ => { }, title: "Name")));
        var host = Open(column);
        host.FocusNext().Should().BeTrue();
        var trigger = host.FocusedId;

        Press(host, 120, 60);
        _heard.Should().Equal("pin");
        host.FocusedId.Should().Be(trigger);

        Press(host, 120, 120);
        _heard.Should().Equal("pin", "/help");
        host.FocusedId.Should().Be(trigger);

        var field = host.LastFrame!.TextRegions[0].Bounds.Center;
        Press(host, field.X, field.Y);
        host.HasTextFocus.Should().BeTrue();
        _heard.Should().Equal("pin", "/help");
    }

    /// <summary>A pressable around one control is that control, and a press on it still runs both, whatever is around the
    /// two.</summary>
    [Fact]
    public void ACardAroundOneControl_StillRunsBoth_AndTheCardAroundTheTwoDoesNot()
    {
        var pair = new Pressable(new Box(new BoxStyle { Padding = EdgeInsets.All(10) }, Pin(() => _heard.Add("pin"))),
            () => _heard.Add("around"), label: "Open");
        var host = Open(Card(Beside(pair), () => _heard.Add("card")));

        Press(host, 130, 30);

        _heard.Should().Equal("pin", "around");
    }

    /// <summary>What a panel hangs from is no box that only holds its trigger, whether the panel is open or not.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ATriggerThatIsAllAPressableHolds_IsPressedAlone(bool open)
    {
        var trigger = new Anchored(Pin(() => _heard.Add("pin")), Filled(100, 40), open: open);
        var host = Open(new Pressable(trigger, () => _heard.Add("row")));

        Press(host, 30);

        _heard.Should().Equal("pin");
    }

    /// <summary>B2: "an interactive trailing control splits: row activates on the row area, Switch on its own rect".</summary>
    [Fact]
    public void TheSwitchAtTheEndOfAListsRow_AndTheRow_EachAnswerForTheirOwn()
    {
        var host = Open(new ListItem("Alerts", onPressed: () => _heard.Add("row"),
            trailing: new Switch(on: true, onChanged: () => _heard.Add("switch"))));
        var control = host.LastFrame!.HitRegions.Single(region => region.Node.Role == PressableRole.Switch).Drawn.Center;

        Press(host, control.X, control.Y);
        _heard.Should().Equal("switch");
        Press(host, 30, control.Y);
        _heard.Should().Equal("switch", "row");
    }

    /// <summary>A pressable that holds one link and nothing else runs when the link is followed: a menu closes with the link a
    /// person follows in it. Around the two, a card that holds more is not pressed.</summary>
    [Theory]
    [InlineData("a press")]
    [InlineData("a tap")]
    [InlineData("Enter")]
    [InlineData("a reader")]
    public void APressableAroundOneLink_RunsAndFollowsIt(string how)
    {
        var closing = new Pressable(new Box(new BoxStyle { Padding = EdgeInsets.All(10) }, new Link("/orders", Filled(60, 40))),
            () => _heard.Add("close"), label: "Orders");
        var beside = Beside(new Pressable(closing, () => _heard.Add("outer")));
        // A card is one stop, and what stands in it none of its own on Photon.
        var host = Open(how is "a press" or "a tap" ? Card(beside, () => _heard.Add("card")) : beside);

        switch (how)
        {
            case "a press": Press(host, 130, 30); break;
            case "a tap": host.Tap(130, 30).Should().BeTrue(); break;
            case "a reader": host.Activate(host.Semantics().Single(node => node.Label == "Orders").Id).Should().BeTrue(); break;
            default:
                while (host.Semantics().Single(node => node.Label == "Orders").Id != host.FocusedId) host.KeyDown("Tab").Should().BeTrue();
                host.ActivateFocused().Should().BeTrue();
                break;
        }

        _heard.Should().Equal("close", "outer", "/orders");
    }

    [Fact]
    public void ThePaddingAroundOneLink_IsThePressables_AndTheLinkIsNotFollowed()
    {
        var host = Open(new Pressable(new Box(new BoxStyle { Padding = EdgeInsets.All(10) }, new Link("/orders", Filled(60, 40))),
            () => _heard.Add("close")));

        Press(host, 5, 5);
        _heard.Should().Equal("close");
    }

    [Fact]
    public void AControlInTheOneLinkAPressableHolds_IsPressedAlone()
    {
        var host = Open(new Pressable(new Link("/orders", Beside(Pin(() => _heard.Add("pin")))), () => _heard.Add("close")));

        Press(host, 130);
        _heard.Should().Equal("pin");
        Press(host, 50);
        _heard.Should().Equal("pin", "close", "/orders");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EveryPressableWhoseContentIsTheOneLink_Runs_AndTheLinkIsFollowed(bool byEnter)
    {
        var entry = new Pressable(new Link("/orders", Filled(60, 40)), () => _heard.Add("track"));
        var row = new Row();
        row.Add(entry);
        var host = Open(new Pressable(row, () => _heard.Add("close")));

        if (byEnter)
        {
            host.FocusNext().Should().BeTrue();
            host.KeyDown("Enter").Should().BeTrue();
        }
        else Press(host, 30);

        _heard.Should().Equal("track", "close", "/orders");
    }

    [Fact]
    public void ADisabledPressableAroundOneLink_IsNotRun_AndTheLinkIsFollowed()
    {
        var host = Open(new Pressable(new Link("/orders", Filled(60, 40)), () => _heard.Add("close"), disabled: true));

        Press(host, 30);
        _heard.Should().Equal("/orders");
    }

    [Fact]
    public void ADisabledPressableBetweenTheTwo_IsNotRun_AndTheOneAroundItIs()
    {
        var between = new Pressable(new Link("/orders", Filled(60, 40)), () => _heard.Add("between"), disabled: true);
        var host = Open(new Pressable(between, () => _heard.Add("close")));

        Press(host, 30);
        _heard.Should().Equal("close", "/orders");
    }

    [Fact]
    public void ASentencesLink_IsFollowedAlone_ThoughItIsAllTheSentenceSays()
    {
        var host = Open(Card(new Text("", spans: [new TextRun("Orders") { Destination = "/orders" }]), () => _heard.Add("card")));
        var link = host.LastFrame!.LinkRegions[0].Bounds.Center;

        Press(host, link.X, link.Y);
        _heard.Should().Equal("/orders");
    }

    [Fact]
    public void AFieldThatIsAllAPressableHolds_TakesThePress_AndADisabledOneLeavesIt()
    {
        var open = Open(Card(new TextInput("", _ => { }, title: "Quantity"), () => _heard.Add("card")));
        var field = open.LastFrame!.TextRegions[0].Bounds.Center;
        Press(open, field.X, field.Y);
        open.HasTextFocus.Should().BeTrue();
        _heard.Should().BeEmpty();

        var closed = Open(Card(new TextInput("", _ => { }, title: "Quantity", disabled: true), () => _heard.Add("card")));
        Press(closed, field.X, field.Y);
        closed.HasTextFocus.Should().BeFalse();
        _heard.Should().Equal("card");
    }

    [Fact]
    public void ATapOnALinkOrAFieldInACard_IsTheirs_AndPressesNoCard()
    {
        var link = Open(Card(Beside(new Link("/orders", Filled(60, 40))), () => _heard.Add("card")));
        link.Tap(120, 20).Should().BeTrue();
        _heard.Should().Equal("/orders");
        link.Tap(50, 20).Should().BeTrue();
        _heard.Should().Equal("/orders", "card");

        var field = Open(Card(Beside(new TextInput("", _ => { }, title: "Name")), () => _heard.Add("typed")));
        var at = field.LastFrame!.TextRegions[0].Bounds.Center;
        field.Tap(at.X, at.Y).Should().BeTrue();
        _heard.Should().Equal("/orders", "card");
    }

    [Fact]
    public void AMenuWhoseItemIsALink_ChoosesTheItem_AndFollowsTheLink()
    {
        var host = Open(new Menu(Filled(60, 40), [new MenuItem("Orders")], _ => _heard.Add("chosen"),
            itemBuilder: _ => new Link("/orders", new Text("Orders"))));
        Press(host, 20);
        for (var frame = 0; frame < 40; frame++) host.RenderFrame(new DisplayListBuilder(), timeMs: 16 * frame);
        var link = host.LastFrame!.LinkRegions[0].Bounds.Center;

        Press(host, link.X, link.Y);

        _heard.Should().Equal("chosen", "/orders");
    }

    [Fact]
    public void APanelOpenInALink_KeepsThePressFromIt()
    {
        var host = Open(new Link("/orders", Beside(new Anchored(Filled(60, 40), Filled(120, 80), open: true))));

        Press(host, 120, 80);
        _heard.Should().BeEmpty("the panel is what the pointer is on, from 44 down");

        Press(host, 50);
        _heard.Should().Equal("/orders");
    }

    [Fact]
    public void ThePointerOverADisabledButton_IsWhatAPressThereDoes()
    {
        Open(Beside(Inert(disabled: true))).CursorAt(120, 20).Should().Be(CursorShape.NotAllowed);
        Open(Card(Beside(Inert(disabled: true)), null)).CursorAt(120, 20).Should().Be(CursorShape.NotAllowed);
        Open(Card(Beside(Inert(disabled: true)), () => { })).CursorAt(120, 20).Should().Be(CursorShape.Pointer);
        Open(new Link("/orders", Beside(Inert(disabled: true)))).CursorAt(120, 20).Should().Be(CursorShape.Pointer);
    }

    /// <summary>A page's field, code or cells, and over all of it what the page draws in front: a sheet's row, a dialog's or
    /// a pinned header's.</summary>
    private PhotonHost Over(string behind, VisualNode front)
    {
        var page = new Stack();
        page.Add(new Box(new BoxStyle { Width = 300, Height = 100 }, behind switch
        {
            "field" => new TextInput("", _ => { }, "Behind"),
            "code" => new CodeEditor("one two three four five six", "csharp") { ShowLineNumbers = false, Height = SizeValue.Fixed(100) },
            _ => new SheetSurface(Filled(300, 100), new SheetController(rows: 5, cols: 3)),
        }));
        page.Add(front);
        var host = Open(page);
        var frame = host.LastFrame!;
        var box = behind switch
        {
            "field" => frame.TextRegions[0].Bounds,
            "code" => frame.CodeRegions[0].Bounds,
            _ => frame.SheetRegions[0].Bounds,
        };
        box.Contains(new Point(120, 37)).Should().BeTrue($"the page's {behind} lies under the link, at {box}");
        return host;
    }

    private static bool TookTheKeyboard(PhotonHost host) =>
        host.TextTarget is not null || host.CodeTarget is not null || host.SheetTarget is not null;

    [Theory]
    [InlineData("field", false)]
    [InlineData("field", true)]
    [InlineData("code", false)]
    [InlineData("code", true)]
    [InlineData("cells", false)]
    [InlineData("cells", true)]
    public void WhatLiesBehindTheRow_TakesNoPartInWhoseThePressIs(string behind, bool inert)
    {
        VisualNode link = new Link("/orders", inert ? Inert(disabled: true) : Filled(60, 40));
        var host = Over(behind, Card(Beside(link), () => _heard.Add("row")));

        host.CursorAt(120, 37).Should().Be(CursorShape.Pointer);
        Press(host, 120, 37);

        _heard.Should().Equal("/orders");
        TookTheKeyboard(host).Should().BeFalse($"the page's {behind} is behind the row");

        Press(host, 50, 37);
        _heard.Should().Equal("/orders", "row");
    }

    [Theory]
    [InlineData("field")]
    [InlineData("code")]
    [InlineData("cells")]
    public void ADisabledButtonOfALink_LeavesThePressToTheLink_AndNotToWhatLiesBehind(string behind)
    {
        var host = Over(behind, new Link("/orders", Beside(Inert(disabled: true))));

        Press(host, 120, 37);

        _heard.Should().Equal("/orders");
        TookTheKeyboard(host).Should().BeFalse();
    }

    /// <summary>With no control under the point, the link in front still takes the press alone: a press on it moved the
    /// caret into the field behind it too, and the pointer over it was a beam.</summary>
    [Theory]
    [InlineData("field")]
    [InlineData("code")]
    [InlineData("cells")]
    public void ALinkOverThePage_TakesThePress_AndWhatLiesBehindItDoesNot(string behind)
    {
        var host = Over(behind, new Link("/orders", Filled(200, 60)));

        host.CursorAt(120, 37).Should().Be(CursorShape.Pointer);
        Press(host, 120, 37);

        _heard.Should().Equal("/orders");
        TookTheKeyboard(host).Should().BeFalse($"the page's {behind} is behind the link");
    }

    /// <summary>And the other way about: a pinned header's search over a list of links.</summary>
    [Theory]
    [InlineData("alone")]
    [InlineData("in a row that runs")]
    [InlineData("in a row that runs nothing")]
    public void AFieldOverThePagesLink_TakesTheCaret_AndTheLinkIsNotFollowed(string field)
    {
        var page = new Stack();
        page.Add(new Link("/orders", Filled(300, 100)));
        var search = new Box(new BoxStyle { Width = 200 }, new TextInput("", _ => { }, "Search"));
        page.Add(field == "alone" ? search : Card(search, field == "in a row that runs" ? () => _heard.Add("row") : null));
        var host = Open(page);
        var at = host.LastFrame!.TextRegions[0].Bounds.Center;

        host.CursorAt(at.X, at.Y).Should().Be(CursorShape.Text);
        Press(host, at.X, at.Y);

        host.HasTextFocus.Should().BeTrue();
        _heard.Should().BeEmpty();
    }

    private VisualNode Layer(string kind, VisualNode content, Action? onDismiss) => kind switch
    {
        "dialog" => new Dialog("Edit", content, [new DialogAction("Save", () => _heard.Add("saved"))], onDismiss is not null, onDismiss),
        "sheet" => new BottomSheet(content, onDismiss, onDismiss is not null),
        _ => new Drawer(content, true, onDismiss),
    };

    /// <summary>What a dialog, a sheet or a drawer holds is drawn over its scrim and is not in it: a press on a link or a
    /// field there was the scrim's, which closed the layer or let the press die (#2863).</summary>
    [Theory]
    [InlineData("dialog", true)]
    [InlineData("dialog", false)]
    [InlineData("sheet", true)]
    [InlineData("sheet", false)]
    [InlineData("drawer", true)]
    [InlineData("drawer", false)]
    public void ALinkOrAFieldOverAScrim_TakesItsOwnPress_AndTheLayerStaysOpen(string kind, bool dismisses)
    {
        var content = new Column(gap: 0);
        content.Add(new Link("/orders", Filled(80, 40)));
        content.Add(new TextInput("", _ => { }, "Name"));
        var host = Open(Layer(kind, content, dismisses ? () => _heard.Add("closed") : null));
        var link = host.LastFrame!.LinkRegions[0].Bounds.Center;
        var field = host.LastFrame!.TextRegions[0].Bounds.Center;

        host.CursorAt(link.X, link.Y).Should().Be(CursorShape.Pointer);
        host.CursorAt(field.X, field.Y).Should().Be(CursorShape.Text);
        Press(host, field.X, field.Y);
        host.HasTextFocus.Should().BeTrue();
        _heard.Should().BeEmpty();

        Press(host, link.X, link.Y);
        _heard.Should().Equal("/orders");
    }

    [Theory]
    [InlineData("dialog", true)]
    [InlineData("dialog", false)]
    [InlineData("sheet", true)]
    [InlineData("sheet", false)]
    public void AScrimPressed_ClosesItsLayer_AndNothingAroundItRuns(string kind, bool inARow)
    {
        var declared = Beside(Layer(kind, Filled(80, 40), () => _heard.Add("closed")));
        var host = Open(inARow ? Card(declared, () => _heard.Add("row")) : declared);

        Press(host, 5, 5);

        _heard.Should().Equal("closed");
    }

    /// <summary>What takes a press and does nothing with it is no empty space, a press on which ends the editing.</summary>
    [Theory]
    [InlineData("a disabled button")]
    [InlineData("a panel's own box")]
    public void APressThatDoesNothing_LeavesTheFieldItsKeyboard(string on)
    {
        var page = new Column(gap: 0);
        page.Add(new Box(new BoxStyle { Width = 300, Height = 100 }, new TextInput("", _ => { }, "Name")));
        page.Add(on == "a disabled button" ? Inert(disabled: true) : new Anchored(Filled(60, 1), Filled(60, 80), open: true));
        var host = Open(page);
        var field = host.LastFrame!.TextRegions[0].Bounds.Center;
        Press(host, field.X, field.Y);

        Press(host, 30, 120);
        host.HasTextFocus.Should().BeTrue($"{on} is what the pointer is on");

        Press(host, 350, 280);
        host.HasTextFocus.Should().BeFalse("nothing is there");
    }

    /// <summary>A tap asks whose the press is as a press and its release do.</summary>
    [Fact]
    public void ATapOnAButtonThatTakesNone_IsTheCards_OrTheLinks()
    {
        Open(Card(Beside(Inert(disabled: true)), () => _heard.Add("card"))).Tap(120, 20).Should().BeTrue();
        Open(new Link("/orders", Beside(Inert(disabled: true)))).Tap(120, 20).Should().BeTrue();

        _heard.Should().Equal("card", "/orders");
    }
}
