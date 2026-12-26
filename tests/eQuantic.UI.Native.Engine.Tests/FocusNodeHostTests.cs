using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using eQuantic.UI.Spreadsheets;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The focus node on Photon (#1897): a held <see cref="FocusNode"/> handed to a <see cref="Focus"/> around any child
/// stands for that child's keyboard focus, and one <see cref="FocusManager"/> decides where Tab, Shift+Tab, a request
/// and <c>NextFocus()</c> go. Driven through the host as a shell drives it: keys, a pointer and frames over a laid-out
/// tree. Each case is a scenario of <c>openspec/specs/focus-traversal</c> that names Photon, and the web runs the same
/// ones against the same manager in <c>focus-traversal.fixture.json</c>.
/// </summary>
public class FocusNodeHostTests
{
    private static PhotonHost Host(VisualNode root) =>
        new(root, PhotonTheme.Instance, TestSettings.Light, 600, 400)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            Density = Density.Compact,
            SmoothScroll = false,
        };

    private static RealizeResult Frame(PhotonHost host) => host.RenderFrame(new DisplayListBuilder());

    private static PhotonHost Settle(PhotonHost host)
    {
        Frame(host);
        Frame(host);
        return host;
    }

    private static Pressable Button(string label) =>
        new(new Box(new BoxStyle { Width = SizeValue.Fixed(80), Height = SizeValue.Fixed(32) }), () => { })
        {
            Label = label,
        };

    private static Column Controls(params VisualNode[] children)
    {
        var column = new Column(gap: 8);
        foreach (var child in children) column.Add(child);
        return column;
    }

    /// <summary>
    /// The name of what holds the keyboard: the pressable's own label, or else the words drawn inside it, which is how a
    /// <c>Button</c> is named since it takes the developer's own content (#2076). A field is named by its label.
    /// </summary>
    private static string? Held(PhotonHost host) =>
        host.Focused is { } held ? held.Label ?? Words(held.Child) : host.TextTarget?.Label;

    /// <summary>The first words drawn in <paramref name="node"/>, in tree order.</summary>
    private static string? Words(VisualNode? node) => node switch
    {
        Text text => text.Content,
        SingleChildNode wrapper => Words(wrapper.Child),
        Box box => Words(box.Child),
        FlexNode flex => flex.Children.Select(Words).FirstOrDefault(words => words is not null),
        _ => null,
    };

    /// <summary>A component the cases rebuild by hand, which builds what <paramref name="build"/> says.</summary>
    private sealed class Screen(Func<Screen, VisualNode> build) : StatefulComponent
    {
        public void Change(Action change) => SetState(change);

        public override VisualNode Build(ComponentContext context) => build(this);
    }

    /// <summary>The labels Tab lands on, <paramref name="presses"/> times, from where the focus is.</summary>
    private static List<string?> Tab(PhotonHost host, int presses, KeyModifiers modifiers = KeyModifiers.None)
    {
        var landed = new List<string?>();
        for (var i = 0; i < presses; i++)
        {
            host.KeyDown("Tab", modifiers);
            Frame(host);
            landed.Add(Held(host));
        }
        return landed;
    }

    private static IEnumerable<LayoutNode> Walk(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Walk(child))
                yield return below;
    }

    private static Point CenterOf(PhotonHost host, string label) =>
        Walk(host.LastFrame!.Root).First(n => n.Source is Pressable { Label: var l } && l == label).Bounds.Center;

    private static DrawCommand[] Paint(PhotonHost host)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        return builder.Build().Commands.ToArray();
    }

    // ---- a request, and the node that asked ---------------------------------------------------------

    [Fact]
    public void RequestFocus_GivesTheWrappedButtonTheKeyboard_AfterTheNextFrame()
    {
        var node = new FocusNode();
        var host = Settle(Host(Controls(Button("A"), new Focus(Button("B"), node))));
        host.NeedsRender.Should().BeFalse("nothing is moving, so the next frame is only built when asked for");

        node.RequestFocus();

        host.NeedsRender.Should().BeTrue("a request waits for a frame, which Photon builds only when asked");
        Held(host).Should().BeNull("a request is applied after the write that follows it, never in the call");
        Frame(host);
        Held(host).Should().Be("B");
        node.HasFocus.Should().BeTrue();
        node.HasPrimaryFocus.Should().BeTrue();
        host.NeedsRender.Should().BeTrue("the frame the request landed in was drawn before it, so the one that draws its ring is owed");
        Frame(host);
        host.NeedsRender.Should().BeFalse("and nothing more once it is drawn");
    }

    [Fact]
    public void ARequestAHandlerMakesWhenItHearsAPress_LandsInTheSameAdoption_AndItsRingIsOwedAFrame()
    {
        var b = new FocusNode();
        var host = Settle(Host(Controls(
            new Focus(Button("A"), onFocusChange: has => { if (has) b.RequestFocus(); }),
            new Focus(Button("B"), b))));
        var at = CenterOf(host, "A");

        host.PressDown(at.X, at.Y);
        host.PressUp(at.X, at.Y);
        Frame(host);

        Held(host).Should().Be("B", "A's handler heard the press when the frame reported it, and the same adoption took the ask");
        b.HasPrimaryFocus.Should().BeTrue();
        host.NeedsRender.Should().BeTrue("the frame was drawn before the request landed, so the one that draws B's ring is owed");
    }

    [Fact]
    public void Unfocus_TakesTheKeyboardAway_WhenTheNodeHasIt()
    {
        var node = new FocusNode();
        var host = Settle(Host(Controls(Button("A"), new Focus(Button("B"), node))));
        node.RequestFocus();
        Frame(host);
        Held(host).Should().Be("B");

        node.Unfocus();
        host.NeedsRender.Should().BeTrue();
        Frame(host);

        Held(host).Should().BeNull("no control has the keyboard");
        host.FocusedId.Should().BeNull();
        node.HasFocus.Should().BeFalse();
        node.HasPrimaryFocus.Should().BeFalse();
    }

    [Fact]
    public void Unfocus_OnANodeThatDoesNotHaveTheKeyboard_MovesNothing()
    {
        var node = new FocusNode();
        var other = new FocusNode();
        var host = Settle(Host(Controls(new Focus(Button("A"), other), new Focus(Button("B"), node))));
        other.RequestFocus();
        Frame(host);

        node.Unfocus();
        Frame(host);

        Held(host).Should().Be("A");
    }

    [Fact]
    public void AGroupAroundAFieldAndAButton_IsFocusedWhileEitherHoldsTheKeyboard_AndAsksForItsFirstStop()
    {
        var group = new FocusNode();
        var elsewhere = new FocusNode();
        var host = Settle(Host(Controls(
            new Focus(Controls(new TextEntry("", _ => { }, placeholder: "Name"), Button("Save")), group),
            new Focus(Button("Other"), elsewhere))));

        Tab(host, 2).Should().Equal(new string?[] { null, "Save" }, "the first stop of the group is its field, which Tab starts editing");
        group.HasFocus.Should().BeTrue();
        group.HasPrimaryFocus.Should().BeTrue("the button is the group's own stop");

        elsewhere.RequestFocus();
        Frame(host);
        Held(host).Should().Be("Other");
        group.HasFocus.Should().BeFalse();

        group.RequestFocus();
        Frame(host);

        (host.TextTarget?.Placeholder).Should().Be("Name", "a request lands on the first of the group's own stops");
        group.HasFocus.Should().BeTrue();
        group.HasPrimaryFocus.Should().BeTrue();
    }

    [Fact]
    public void ARequest_IsAppliedAfterTheWriteThatRemovesTheControl_AndTheLostFocusIsToldFirst()
    {
        var renaming = true;
        var told = new List<string>();
        var tree = new FocusNode();
        var screen = new Screen(_ =>
        {
            var column = new Column(gap: 8);
            column.Add(new Focus(Button("Tree"), tree, onFocusChange: has => told.Add($"tree {has}")));
            if (renaming)
                column.Add(new Focus(new TextEntry("", _ => { }, placeholder: "Rename"),
                    onFocusChange: has => told.Add($"field {has}")));
            return column;
        });
        var host = Settle(Host(screen));
        Tab(host, 2);
        (host.TextTarget?.Placeholder).Should().Be("Rename", "the field has the keyboard");
        told.Should().Equal("tree True", "tree False", "field True");

        // One handler removes the field and gives the keyboard to the tree.
        screen.Change(() => renaming = false);
        tree.RequestFocus();
        Frame(host);

        Held(host).Should().Be("Tree");
        host.TextTarget.Should().BeNull();
        told.Should().Equal(["tree True", "tree False", "field True", "field False", "tree True"],
            "the field's focus is lost before the tree's stop takes the keyboard");
        tree.HasFocus.Should().BeTrue();
    }

    [Fact]
    public void ARequestBeforeTheFirstBuild_IsHonouredWhenTheNodeIsFirstShown()
    {
        var node = new FocusNode();
        node.RequestFocus();
        var host = Host(Controls(Button("A"), new Focus(Button("B"), node)));

        Frame(host);

        Held(host).Should().Be("B", "the ask was kept on the node until a Focus showed it");
        node.HasPrimaryFocus.Should().BeTrue();
    }

    [Fact]
    public void OfTwoRequestsBeforeOneFrame_TheLaterWins_AndTheFirstNeverHadTheKeyboard()
    {
        var first = new FocusNode();
        var second = new FocusNode();
        var heard = 0;
        first.Changed += () => heard++;
        var host = Settle(Host(Controls(new Focus(Button("A"), first), new Focus(Button("B"), second))));

        first.RequestFocus();
        second.RequestFocus();
        Frame(host);

        Held(host).Should().Be("B");
        first.HasFocus.Should().BeFalse();
        heard.Should().Be(0, "A never had the keyboard");
    }

    // ---- one traversal -------------------------------------------------------------------------------

    [Fact]
    public void NextFocus_LandsWhereTabLands()
    {
        PhotonHost Page(out FocusNode a)
        {
            a = new FocusNode();
            var host = Settle(Host(Controls(new Focus(Button("A"), a), Button("B"), Button("C"))));
            a.RequestFocus();
            Frame(host);
            Held(host).Should().Be("A");
            return host;
        }

        var viaNode = Page(out var node);
        node.NextFocus().Should().BeTrue("the keyboard has somewhere to go");
        Frame(viaNode);

        var viaTab = Page(out _);
        viaTab.KeyDown("Tab");
        Frame(viaTab);

        Held(viaNode).Should().Be("B");
        Held(viaTab).Should().Be(Held(viaNode), "the stop a Tab from A reaches");
    }

    [Fact]
    public void PreviousFocus_LandsWhereShiftTabLands()
    {
        var node = new FocusNode();
        var host = Settle(Host(Controls(Button("A"), new Focus(Button("B"), node), Button("C"))));
        node.RequestFocus();
        Frame(host);

        node.PreviousFocus().Should().BeTrue();
        Frame(host);

        Held(host).Should().Be("A");
    }

    private static PhotonHost Scoped(TraversalEdgeBehavior? edge)
    {
        var scope = new FocusScope(Controls(Button("B"), Button("C")), traversalEdgeBehavior: edge);
        return Settle(Host(Controls(Button("A"), scope, Button("D"))));
    }

    [Fact]
    public void AClosedLoopScope_WrapsInsideItself_AndDIsNotReached()
    {
        var host = Scoped(TraversalEdgeBehavior.ClosedLoop);

        Tab(host, 3).Should().Equal("A", "B", "C");
        Tab(host, 3).Should().Equal(["B", "C", "B"], "past C the scope wraps to B, and D is never reached");
    }

    [Fact]
    public void ADefaultScope_IsClosedLoop()
    {
        var host = Scoped(edge: null);

        Tab(host, 5).Should().Equal(["A", "B", "C", "B", "C"]);
    }

    [Fact]
    public void AParentScopeEdge_GoesOnPastTheScope_BothWays()
    {
        var host = Scoped(TraversalEdgeBehavior.ParentScope);

        Tab(host, 4).Should().Equal(["A", "B", "C", "D"], "past C the walk goes on in the enclosing scope, after the scope");
        Tab(host, 1).Should().Equal(["A"], "and the root wraps");
        Tab(host, 2).Should().Equal(["B", "C"]);
        Tab(host, 2, KeyModifiers.Shift).Should().Equal(["B", "A"], "Shift+Tab from B goes on to A");
    }

    [Fact]
    public void AStopEdge_KeepsTheKeyboardWhereItIs()
    {
        var host = Scoped(TraversalEdgeBehavior.Stop);

        Tab(host, 3).Should().Equal(["A", "B", "C"]);
        Tab(host, 2).Should().Equal(["C", "C"], "past C a stop scope leaves the keyboard on C, and does not wrap");
        Tab(host, 1, KeyModifiers.Shift).Should().Equal(["B"]);
        Tab(host, 1, KeyModifiers.Shift).Should().Equal(["B"], "before B it stays too");
    }

    [Theory]
    [InlineData(null, "C")]
    [InlineData(TraversalEdgeBehavior.Stop, "C")]
    [InlineData(TraversalEdgeBehavior.ClosedLoop, "B")]
    [InlineData(TraversalEdgeBehavior.ParentScope, "D")]
    public void AScopesDirectionalEdge_IsWhatItsFocusScopeSays(TraversalEdgeBehavior? edge, string lands)
    {
        var c = new FocusNode();
        var scope = new FocusScope(Controls(Button("B"), new Focus(Button("C"), c)), directionalTraversalEdgeBehavior: edge);
        var host = Settle(Host(Controls(Button("A"), scope, Button("D"))));
        c.RequestFocus();
        Frame(host);

        c.FocusInDirection(TraversalDirection.Down).Should().Be(lands != "C", "it answers whether the keyboard goes anywhere");
        Frame(host);

        Held(host).Should().Be(lands, "C is the scope's last stop going down, and D lies under it in the page");
    }

    [Fact]
    public void AStopEdge_PastTheField_LeavesItsCaretWhereItWas()
    {
        // A Tab the edge keeps moves nothing (#1897): the field that has the keyboard is not landed on again, which would
        // begin editing it anew and put the caret at its end, as the browser's driver moves nothing past a Stop edge.
        var field = new TextEntry("hello", _ => { }, placeholder: "Name");
        var scope = new FocusScope(Controls(Button("B"), field), traversalEdgeBehavior: TraversalEdgeBehavior.Stop);
        var host = Settle(Host(Controls(Button("A"), scope)));

        Tab(host, 3);
        host.EditingValue.Should().NotBeNull("the third Tab reaches the field and edits it");
        host.KeyDown("ArrowLeft");
        host.KeyDown("ArrowLeft");
        Frame(host);
        host.CaretIndex.Should().Be(3);

        host.KeyDown("Tab").Should().BeTrue("the scope keeps the key at its edge");
        Frame(host);

        host.EditingValue.Should().NotBeNull("the field still has the keyboard");
        host.CaretIndex.Should().Be(3, "a Tab that moves nothing leaves the caret where the person put it");
    }

    [Fact]
    public void ARequestLandsWhereTheStopIs_AndTabBringsItIntoView()
    {
        // Flutter's requestFocus scrolls nothing, and its traversal brings the stop it reaches into view (#1897): a tree
        // given the keyboard back after a rename stays where the person was, where AdoptCompositeFocus scrolled nothing.
        var far = new FocusNode();
        var column = Controls(Button("A"));
        for (var i = 0; i < 20; i++) column.Add(new Box(new BoxStyle { Width = SizeValue.Fixed(80), Height = SizeValue.Fixed(40) }));
        column.Add(new Focus(Button("Far"), focusNode: far));
        var host = Settle(Host(new ScrollView(column)));
        float Offset() => host.ScrollOffsetOf(host.LastFrame!.ScrollRegions.Single(r => r.MaxOffset > 0).Element);
        Offset().Should().Be(0);

        far.RequestFocus();
        Frame(host);
        Frame(host);
        Held(host).Should().Be("Far");
        Offset().Should().Be(0, "a request lands where the stop is, and scrolls nothing");

        Tab(host, 1, KeyModifiers.Shift).Should().Equal(["A"]);
        Tab(host, 1).Should().Equal(["Far"]);
        Offset().Should().BeGreaterThan(0, "Tab brings the stop it reaches into view");
    }

    [Theory]
    [InlineData("field")]
    [InlineData("code")]
    [InlineData("sheet")]
    public void ARequestForAStopThatShowsACaret_BringsItIntoView(string kind)
    {
        // A request scrolls nothing, but a stop that shows a caret brings it into view whatever gave it the keyboard (#1897):
        // Flutter's text field does so whenever it takes the focus, and on the web a field, a code surface and a sheet each
        // take the keyboard through an element the browser scrolls to. Photon brought only the field into view.
        var far = new FocusNode();
        VisualNode surface = kind switch
        {
            "field" => new TextEntry("hello", _ => { }, placeholder: "Far"),
            "code" => new CodeSurface(new Box(new BoxStyle { Width = 200, Height = 80 }), new CodeEditorController("far")),
            _ => new SheetSurface(new Box(new BoxStyle { Width = 200, Height = 80 }), new SheetController(rows: 4, cols: 3)),
        };
        var column = Controls(Button("A"));
        for (var i = 0; i < 20; i++) column.Add(new Box(new BoxStyle { Width = SizeValue.Fixed(80), Height = SizeValue.Fixed(40) }));
        column.Add(new Focus(surface, focusNode: far));
        var host = Settle(Host(new ScrollView(column)));
        float Offset() => host.ScrollOffsetOf(host.LastFrame!.ScrollRegions.Single(r => r.MaxOffset > 0).Element);
        Offset().Should().Be(0);

        far.RequestFocus();
        Frame(host);
        Frame(host);

        far.HasFocus.Should().BeTrue($"the {kind} has the keyboard");
        Offset().Should().BeGreaterThan(0, $"the {kind} shows a caret, which a request brings into view as the web's does");
    }

    /// <summary>Empty boxes <paramref name="count"/> long, enough of them to push what follows below the fold.</summary>
    private static void Fill(Column column, int count)
    {
        for (var i = 0; i < count; i++) column.Add(new Box(new BoxStyle { Width = SizeValue.Fixed(80), Height = SizeValue.Fixed(40) }));
    }

    [Theory]
    [InlineData("code", false)]
    [InlineData("code", true)]
    [InlineData("sheet", false)]
    [InlineData("sheet", true)]
    public void ASurfaceTallerThanItsView_IsShownWhereItTypes(string kind, bool byTab)
    {
        // The surface is 1600 tall in a view of 400, below the fold, and it types halfway down: brought into view whole, it
        // showed one of its ends, 600 from the caret (#2400). The browser scrolls to the textarea that stands at the caret,
        // or at the active cell.
        var far = new FocusNode();
        var code = new CodeEditorController(string.Join("\n", Enumerable.Range(0, 90).Select(line => $"line {line}")));
        code.Selection = new CodeRange(new CodePosition(45, 0));
        var sheet = new SheetController(rows: 60, cols: 3);
        sheet.Selection = new SheetRange(new CellRef(30, 1));
        var box = new Box(new BoxStyle { Width = 200, Height = 1600 });
        VisualNode surface = kind == "code" ? new CodeSurface(box, code) : new SheetSurface(box, sheet);
        var column = Controls(Button("A"));
        Fill(column, 20);
        column.Add(new Focus(surface, focusNode: far));
        Fill(column, 20);
        var host = Settle(Host(new ScrollView(column)));

        if (byTab) Tab(host, 2);
        else far.RequestFocus();
        Frame(host);
        Frame(host);

        far.HasFocus.Should().BeTrue($"the {kind} has the keyboard");
        var view = host.LastFrame!.ScrollRegions.Single(r => r.MaxOffset > 0).Bounds;
        var stop = host.LastFrame.FocusStops.Single(one => one.Code is not null || one.Sheet is not null).Bounds;
        var input = kind == "code" ? code.Carets[0] : sheet.InputBounds;
        input.Y.Should().BeInRange(view.Height, stop.Height - view.Height, "neither end of the surface shows where it types");
        (stop.Y + input.Y).Should().BeInRange(view.Y, view.Bottom - input.Height, $"where the {kind} types is on screen");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnEditorThatScrollsItself_InAPageThatScrolls_IsShownWhereItTypes(bool thenTheCaretMoves)
    {
        // Two scroll views hold the caret: the editor's, which nothing of is on screen, and the page's. The page was scrolled
        // to where the caret stood before the editor's own scroll brought it up, over a thousand past the editor.
        var far = new FocusNode();
        var editor = new CodeEditor(string.Join("\n", Enumerable.Range(0, 90).Select(line => $"line {line}")), "csharp")
        {
            ShowLineNumbers = false,
            MaxHeight = 120,
        };
        editor.Editor.Selection = new CodeRange(new CodePosition(70, 0));
        var column = Controls(Button("A"));
        Fill(column, 20);
        column.Add(new Focus(editor, focusNode: far));
        Fill(column, 60);
        var host = Settle(Host(new ScrollView(column)));

        far.RequestFocus();
        Frame(host);
        Frame(host);
        if (thenTheCaretMoves)
        {
            // Seventy lines before the next frame, as a jump to a definition moves it, which the caret's own reveal follows.
            // The focus arrives on a surface that owns the keyboard, and activating it enters: its keys are its own then.
            host.Activate(host.LastFrame!.CodeRegions.Single().Element.Id).Should().BeTrue();
            for (var i = 0; i < 70; i++) host.KeyDown("ArrowUp").Should().BeTrue("the editor takes the arrow");
            Frame(host);
            Frame(host);
            editor.Editor.Caret.Line.Should().Be(0);
        }

        far.HasFocus.Should().BeTrue("the editor has the keyboard");
        var code = host.LastFrame!.CodeRegions.Single();
        var caret = code.Bounds.Y + code.Surface.Model.Carets[0].Y;
        var views = host.LastFrame.ScrollRegions.Where(r => r.Axis == ScrollAxis.Vertical && r.MaxOffset > 0
            && Positions.IsUnder(code.Element, r.Element)).ToList();
        views.Should().HaveCount(2, "the page's view and the editor's own are both on screen");
        foreach (var view in views)
            caret.Should().BeInRange(view.Bounds.Y, view.Bounds.Bottom - code.Surface.Model.Carets[0].Height, "each of them shows the caret");
    }

    [Fact]
    public void ASheetScrolledAwayFromItsActiveCell_IsBroughtIntoView_AndThePageStopsThere()
    {
        // The active cell is thousands of points above what the sheet shows, so a page scrolled to where the cell would be
        // leaves the sheet that has the keyboard off screen.
        var far = new FocusNode();
        var sheet = new SheetController(rows: 500, cols: 3);
        var column = Controls(Button("A"));
        Fill(column, 20);
        column.Add(new Focus(new Spreadsheet(sheet) { Width = SizeValue.Fixed(400), Height = SizeValue.Fixed(300) }, focusNode: far));
        Fill(column, 20);
        var host = Settle(Host(new ScrollView(column)));
        sheet.Grid.Scroll!.Wheel(0, 3000, stepped: false, KeyModifiers.None);
        Settle(host);
        sheet.InputBounds.Y.Should().BeLessThan(-1000, "the grid was scrolled away from its active cell");

        far.RequestFocus();
        Frame(host);
        Frame(host);

        far.HasFocus.Should().BeTrue("the sheet has the keyboard");
        host.LastFrame!.FocusStops.Single(stop => stop.Sheet is not null).Bounds.Y.Should().BeInRange(0, 400 - sheet.InputBounds.Height,
            "the edge of the sheet its active cell is past is on screen");
    }

    [Fact]
    public void TabsPressedBeforeTheNextFrame_EachScrollFromWhereTheLastOneLeftTheView()
    {
        // Both distances are read off one frame, and the second was added to the first: the view went 312 past the button.
        var column = Controls(Button("A"));
        Fill(column, 20);
        column.Add(Button("B"));
        column.Add(Button("C"));
        Fill(column, 20);
        var host = Settle(Host(new ScrollView(column)));

        for (var i = 0; i < 3; i++) host.KeyDown("Tab");
        Frame(host);

        Held(host).Should().Be("C");
        var button = host.LastFrame!.FocusStops.Single(stop => stop.Pressable?.Label == "C").Bounds;
        button.Y.Should().BeInRange(0, 400 - button.Height, "the button that has the keyboard is on screen");
    }

    [Fact]
    public void AControlInAStripBelowTheFold_IsBroughtIntoView_AcrossAndDown()
    {
        // The strip scrolls across and the page down: only the strip was scrolled to its button, and the page left the
        // strip, and the ring on the button, below the fold. The browser scrolls every view around what takes the focus.
        var strip = new Row(gap: 8);
        for (var i = 0; i < 12; i++) strip.Add(Button($"S{i}"));
        var column = Controls(Button("A"));
        Fill(column, 20);
        column.Add(new ScrollView(strip) { Axis = ScrollAxis.Horizontal });
        Fill(column, 20);
        var host = Settle(Host(new ScrollView(column)));

        Tab(host, 1, KeyModifiers.Shift).Should().Equal(["S11"], "the last control, from nowhere, backwards");
        Frame(host);

        var button = host.LastFrame!.FocusStops.Single(stop => stop.Pressable?.Label == "S11").Bounds.Center;
        button.X.Should().BeInRange(0, 600, "the strip shows the button");
        button.Y.Should().BeInRange(0, 400, "and the page shows the strip");
    }

    [Fact]
    public void AStopEdge_PastAPressedButton_ShowsItsRing_AndMovesNothing()
    {
        // A Tab the edge keeps is the keyboard's, and the ring follows the keyboard: the button the pointer focused shows
        // its ring, as it did when the walk landed on it again (#1897).
        var host = Scoped(TraversalEdgeBehavior.Stop);
        var at = CenterOf(host, "C");
        host.PressDown(at.X, at.Y);
        host.PressUp(at.X, at.Y);
        Frame(host);
        Held(host).Should().Be("C");
        host.FocusVisible.Should().BeFalse("a press shows no ring");

        Tab(host, 1).Should().Equal(["C"], "past C the scope keeps the keyboard on C");
        host.FocusVisible.Should().BeTrue("a Tab is the keyboard's, and the ring follows it");
    }

    [Fact]
    public void WithNothingFocused_AndNoStopTabMayTake_TheKeyIsNotTheFrames()
    {
        // The one control skips traversal and nothing has the keyboard: the walk answers nowhere, and with no modal layer
        // holding the keyboard nowhere the key is not the frame's (#1897), as the browser's driver leaves it to the page.
        // With the focus on a stop the walk answers that stop instead, and the key is kept, moving nothing.
        var host = Settle(Host(Controls(new Focus(Button("A"), skipTraversal: true))));

        host.FocusNext().Should().BeFalse("nothing Tab may stop on, and nothing holds the keyboard");
        host.FocusPrevious().Should().BeFalse();
        Held(host).Should().BeNull();
    }

    [Fact]
    public void WithNoScope_TabFromThePagesLastControl_WrapsToTheFirst()
    {
        var host = Settle(Host(Controls(Button("A"), Button("B"), Button("C"))));

        Tab(host, 4).Should().Equal(["A", "B", "C", "A"]);
        Tab(host, 1, KeyModifiers.Shift).Should().Equal(["C"]);
    }

    [Fact]
    public void ANodeThatSkipsTraversal_IsPassedByTab_ButCanStillBeAsked()
    {
        var node = new FocusNode();
        var host = Settle(Host(Controls(Button("A"), new Focus(Button("B"), node, skipTraversal: true), Button("C"))));

        Tab(host, 3).Should().Equal(["A", "C", "A"], "Tab goes past B");

        node.RequestFocus();
        Frame(host);

        Held(host).Should().Be("B", "a request still gives it the keyboard");
        Tab(host, 1).Should().Equal(["C"]);
    }

    [Fact]
    public void ANodeThatMayNotTakeTheKeyboard_IsPassedByTab_AndARequestMovesNothing()
    {
        var node = new FocusNode();
        var host = Settle(Host(Controls(Button("A"), new Focus(Button("B"), node, canRequestFocus: false), Button("C"))));

        Tab(host, 2).Should().Equal(["A", "C"]);

        node.RequestFocus();
        Frame(host);

        Held(host).Should().Be("C", "the keyboard stays where it was");
        node.HasFocus.Should().BeFalse();
    }

    // ---- a Focus around no control --------------------------------------------------------------------

    [Fact]
    public void AFocusAroundNoControl_MakesItsChildAStop_AFocusScopedShortcutAnswers_AndTheRingIsDrawn()
    {
        var deleted = 0;
        var panel = new Box(new BoxStyle { Width = SizeValue.Fixed(120), Height = SizeValue.Fixed(40) },
            new Text("Row", TypeRole.Label));
        var shortcut = new Shortcut(new Focus(panel), new KeyChord("Delete"), () => deleted++, focusScoped: true);
        var host = Settle(Host(Controls(Button("A"), shortcut)));
        var bounds = host.LastFrame!.FocusStops.Single(stop => stop.Pressable is null).Bounds;
        var before = Paint(host);

        Tab(host, 1).Should().Equal("A");
        host.KeyDown("Delete").Should().BeFalse("the keyboard is not inside the shortcut's subtree");
        deleted.Should().Be(0);
        Tab(host, 1).Should().Equal(new string?[] { null }, "the panel is a stop, and no pressable has the keyboard");

        host.FocusedId.Should().Be(host.LastFrame!.FocusStops.Single(stop => stop.Pressable is null).Id);
        var after = Paint(host);
        after.Length.Should().BeGreaterThan(before.Length, "the panel has the keyboard with its focus ring");
        after.Where(c => c.StrokeWidth > 0).Should().Contain(c => Rings(c.Shape, bounds),
            "the ring is drawn around the panel, not around the button before it");
        host.KeyDown("Delete").Should().BeTrue();
        deleted.Should().Be(1, "the shortcut answers for the focus inside it");
    }

    private static bool Rings(RRect shape, Rect control) =>
        MathF.Abs(shape.Rect.Center.X - control.Center.X) < 0.5f
        && MathF.Abs(shape.Rect.Center.Y - control.Center.Y) < 0.5f
        && shape.Rect.Width > control.Width;

    [Fact]
    public void AFocusAroundControls_AddsNoStopOfItsOwn()
    {
        var host = Settle(Host(Controls(new Focus(Controls(Button("A"), Button("B"))), new Focus(Button("C")))));

        host.LastFrame!.FocusStops.Should().HaveCount(3);
        Tab(host, 4).Should().Equal(["A", "B", "C", "A"]);
    }

    [Fact]
    public void AFocusAroundADisabledControl_IsNoStop_AndTabGoesPastIt()
    {
        var pressable = new Pressable(new Box(new BoxStyle { Width = SizeValue.Fixed(40), Height = SizeValue.Fixed(40) }), () => { })
        {
            Disabled = true,
            Label = "Off",
        };
        var host = Settle(Host(Controls(Button("A"), new Focus(new TextEntry("", _ => { }, "Name", disabled: true)),
            new Focus(pressable), new DateTimePicker(disabled: true), Button("B"))));

        host.LastFrame!.FocusStops.Should().HaveCount(2, "a disabled field, a button and a picker are controls, and no stops");
        Tab(host, 3).Should().Equal(["A", "B", "A"]);
    }

    // ---- what a node tells ----------------------------------------------------------------------------

    [Fact]
    public void OnFocusChange_IsCalledOnce_WhenAButtonIsPressedWithAPointer()
    {
        var told = new List<bool>();
        var node = new FocusNode();
        var changed = 0;
        node.Changed += () => changed++;
        var host = Settle(Host(Controls(Button("A"), new Focus(Button("B"), node, onFocusChange: told.Add))));
        var at = CenterOf(host, "B");

        host.PressDown(at.X, at.Y);
        host.PressUp(at.X, at.Y);
        Frame(host);
        Frame(host);

        Held(host).Should().Be("B");
        told.Should().Equal(true);
        changed.Should().Be(1, "HasFocus and HasPrimaryFocus changed together, once");
        node.HasPrimaryFocus.Should().BeTrue();
    }

    [Fact]
    public void WhenTheFocusedControlLeaves_ItsNodeRaisesChanged_AndTellsItHasLostTheFocus()
    {
        var shown = true;
        var told = new List<bool>();
        var node = new FocusNode();
        var changed = 0;
        node.Changed += () => changed++;
        var screen = new Screen(_ => shown
            ? Controls(Button("A"), new Focus(Button("B"), node, onFocusChange: told.Add))
            : Controls(Button("A")));
        var host = Settle(Host(screen));
        node.RequestFocus();
        Frame(host);
        told.Should().Equal(true);

        screen.Change(() => shown = false);
        Frame(host);

        told.Should().Equal(true, false);
        changed.Should().Be(2);
        node.HasFocus.Should().BeFalse();
        Held(host).Should().BeNull();
    }

    [Fact]
    public void TheNodesOfTheChain_AreToldOutermostFirst()
    {
        var told = new List<string>();
        var outer = new FocusNode();
        var inner = new FocusNode();
        var host = Settle(Host(Controls(Button("A"),
            new Focus(new Focus(Button("B"), inner, onFocusChange: has => told.Add($"inner {has}")), outer,
                onFocusChange: has => told.Add($"outer {has}")))));

        Tab(host, 2);

        told.Should().Equal("outer True", "inner True");
    }

    /// <summary>Fixed chrome is drawn at the end of its layer and stands in the document where it is written, its focus
    /// nodes included: a floating bar inside a scope left the scope's walk, and the nodes around it heard nothing.</summary>
    [Fact]
    public void FloatingChrome_StandsUnderTheNodesItIsWrittenUnder()
    {
        var told = new List<bool>();
        var host = Settle(Host(Controls(Button("A"),
            new Focus(new FocusScope(Controls(Button("B"), new Pinned(Button("C")) { Float = true })), onFocusChange: told.Add),
            Button("D"))));

        Tab(host, 4).Should().Equal("A", "B", "C", "B");
        told.Should().Equal([true], "C is inside it as B is");
    }

    // ---- autofocus -------------------------------------------------------------------------------------

    [Fact]
    public void Autofocus_AsksOnce_AndATabAwayIsNotUndoneByTheNextBuild()
    {
        var screen = new Screen(_ => Controls(Button("A"), new Focus(Button("B"), autofocus: true)));
        var host = Settle(Host(screen));
        Held(host).Should().Be("B", "the position asked for the keyboard when it was first built");

        Tab(host, 1).Should().Equal("A");
        screen.Change(() => { });
        Frame(host);
        Frame(host);

        Held(host).Should().Be("A", "the second build does not ask again");
    }

    /// <summary>Only somebody typing keeps the keyboard from an autofocus (#1900): a button that has it is what the person
    /// pressed to show the control that asks.</summary>
    [Theory]
    [InlineData(false, "B")]
    [InlineData(true, "Name")]
    public void Autofocus_TakesTheKeyboardFromAControl_AndNotFromSomebodyTyping(bool typing, string holds)
    {
        var showB = false;
        var screen = new Screen(_ =>
        {
            var column = Controls(typing ? new TextEntry("", _ => { }, label: "Name") : Button("A"));
            if (showB) column.Add(new Focus(Button("B"), autofocus: true));
            return column;
        });
        var host = Settle(Host(screen));
        Tab(host, 1).Should().Equal(typing ? "Name" : "A");

        screen.Change(() => showB = true);
        Frame(host);

        Held(host).Should().Be(holds);
    }

    // ---- a modal layer --------------------------------------------------------------------------------

    private static Overlay Dialog(params VisualNode[] controls) => new(Controls(controls), label: "Dialog");

    private static PhotonHost Page(params VisualNode[] layers)
    {
        var page = new Stack();
        foreach (var child in layers) page.Add(child);
        return Settle(Host(page));
    }

    [Fact]
    public void NextFocus_FromCodeInsideADialog_WalksTheDialogAlone()
    {
        var second = new FocusNode();
        var host = Page(Button("Behind"),
            Dialog(Button("First"), new Focus(Button("Second"), second)));
        Held(host).Should().Be("First", "the dialog took the keyboard when it opened");
        second.RequestFocus();
        Frame(host);
        Held(host).Should().Be("Second");

        second.NextFocus().Should().BeTrue();
        Frame(host);
        Held(host).Should().Be("First", "the dialog wraps, and the page's button is never reached");

        second.PreviousFocus().Should().BeTrue();
        Frame(host);
        Held(host).Should().Be("Second", "back from the dialog's first control wraps to its last");
    }

    [Fact]
    public void ARequestForAControlBehindADialog_MovesNothing()
    {
        var behind = new FocusNode();
        var host = Page(new Focus(Button("Behind"), behind), Dialog(Button("First"), Button("Second")));
        Held(host).Should().Be("First");

        behind.RequestFocus();
        Frame(host);

        Held(host).Should().Be("First", "the control in the dialog keeps the keyboard");
        behind.HasFocus.Should().BeFalse();
    }

    [Fact]
    public void ARecycledFrame_KeepsTheChainsItsOwnStopsStandUnder_AndNoneOfTheFramesBefore()
    {
        var page = new Stack();
        page.Add(new Focus(Button("Behind")));
        page.Add(Dialog(new Focus(Button("First")), Button("Second")));
        var host = Settle(new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 600, 400)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            Density = Density.Compact,
            SmoothScroll = false,
            RecycleFrames = true,
        });
        var chains = host.LastFrame!.FocusChains.Count;

        for (var frame = 0; frame < 6; frame++) Frame(host);

        host.LastFrame!.FocusChains.Count.Should().Be(chains,
            "a frame that reuses the lists of the frame before last empties its table of chains too");
        Tab(host, 3).Should().Equal(["Second", "First", "Second"], "and the dialog still walks its own loop");
    }

    [Fact]
    public void AMenuOpenInADialog_IsPartOfTheDialogsWalk_ThroughItsChain()
    {
        var menu = new Anchored(Button("Pick"), Controls(Button("Option")), open: true);
        var host = Page(Button("Behind"), Dialog(Button("First"), menu));

        Tab(host, 4).Should().Equal(["Pick", "Option", "First", "Pick"]);
    }

    // ---- the dashboard's Focus screen -----------------------------------------------------------------

    /// <summary>The dashboard's own <see cref="eQuantic.Console.FocusScreen"/>, compiled in from the sample (the file
    /// the browser runs transpiled), in a window tall enough to lay every control out.</summary>
    private static PhotonHost FocusScreenHost() =>
        Settle(new PhotonHost(new eQuantic.Console.FocusScreen(), PhotonTheme.Instance, TestSettings.Light, 900, 1200)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            Density = Density.Compact,
            SmoothScroll = false,
        });

    /// <summary>The screen's line under its heading, which says what holds the keyboard.</summary>
    private static string KeyboardLine(PhotonHost host) =>
        Walk(host.LastFrame!.Root).Select(n => n.Source).OfType<Text>().Select(t => t.Content)
            .Single(c => c.StartsWith("The keyboard is on", StringComparison.Ordinal) || c.StartsWith("Nothing here", StringComparison.Ordinal));

    /// <summary>A key as the shell sends it, then the frame that applies what it asked and the one that draws what the
    /// screen heard.</summary>
    private static void Press(PhotonHost host, string key, KeyModifiers modifiers = KeyModifiers.None)
    {
        host.KeyDown(key, modifiers);
        Frame(host);
        Frame(host);
    }

    [Fact]
    public void TheDashboardsFocusScreen_EnterOpensTheResults_TheArrowsWalkThemAndOnPastTheLast_EscapeGoesBack()
    {
        var host = FocusScreenHost();
        KeyboardLine(host).Should().Be("Nothing here has the keyboard.");

        Press(host, "Tab");
        KeyboardLine(host).Should().Be("The keyboard is on the search field.");
        host.TextInput("r");
        Frame(host);
        Frame(host);

        Press(host, "Enter");
        Held(host).Should().Be("Madrid", "Enter gives the first city the search shows the keyboard, not the first city");
        KeyboardLine(host).Should().Be("The keyboard is on Madrid.");

        Press(host, "ArrowDown");
        Held(host).Should().Be("Paris");
        Press(host, "ArrowDown");
        Held(host).Should().Be("Rome");
        KeyboardLine(host).Should().Be("The keyboard is on Rome.");
        Press(host, "ArrowDown");
        Held(host).Should().Be("Start over", "past the last result the walk goes on in the page, as Tab does");
        KeyboardLine(host).Should().Be("The keyboard is on Start over.");

        Press(host, "Tab", KeyModifiers.Shift);
        Held(host).Should().Be("Rome");
        Press(host, "ArrowUp");
        Held(host).Should().Be("Paris");

        Press(host, "Escape");
        Held(host).Should().Be("Search a city", "the field has it back, and no button holds the keyboard");
        KeyboardLine(host).Should().Be("The keyboard is on the search field.");
    }

    /// <summary>The screen with the keyboard on the button named <paramref name="label"/>, reached with Tab.</summary>
    private static PhotonHost FocusScreenOn(string label)
    {
        var host = FocusScreenHost();
        for (var press = 0; press < 40 && Held(host) != label; press++) Press(host, "Tab");
        Held(host).Should().Be(label, "Tab reaches the button");
        return host;
    }

    [Theory]
    [InlineData("Enter")]
    [InlineData("Backspace")]
    public void TheDashboardsFocusScreen_ADialogStartsOnItsSafeAction_AndGivesTheFocusBackToWhatOpenedIt(string key)
    {
        var host = FocusScreenOn("Delete Invoice");

        Press(host, key);
        Held(host).Should().Be("Keep", "the dialog starts on its safe action, the second of the two");
        Press(host, "Tab");
        Held(host).Should().Be("Delete", "Tab stays in the dialog");
        Press(host, "Tab");
        Press(host, "Enter");

        Held(host).Should().Be("Delete Invoice");
        KeyboardLine(host).Should().StartWith("Nothing here", "the button in the files is in no Focus of the screen's");
    }

    [Fact]
    public void TheDashboardsFocusScreen_AFileThatIsGone_GivesTheFocusToTheButtonInItsPlace()
    {
        var host = FocusScreenOn("Delete Invoice");

        Press(host, "Enter");
        Press(host, "Tab");
        Held(host).Should().Be("Delete");
        Press(host, "Enter");
        Held(host).Should().Be("Delete Receipt", "the file after the deleted one stands in its place");

        Press(host, "Enter");
        Press(host, "Tab");
        Press(host, "Enter");
        Held(host).Should().Be("Delete them all", "the control after the list stands in the place of its last file");
    }

    [Fact]
    public void TheDashboardsFocusScreen_TwoDialogsClosingTogether_GiveTheFocusBackToWhatOpenedTheFirst()
    {
        var host = FocusScreenOn("Delete them all");

        Press(host, "Enter");
        Held(host).Should().Be("Keep them");
        Press(host, "Tab");
        Press(host, "Enter");
        Held(host).Should().Be("Leave", "the second dialog starts on its own safe action");
        Press(host, "Enter");

        Held(host).Should().Be("Delete them all");
    }

    [Fact]
    public void TheDashboardsFocusScreen_FourArrowsBeforeOneFrame_LandWhereFourTabsDo()
    {
        var byArrow = FocusScreenHost();
        var byTab = FocusScreenHost();
        foreach (var host in new[] { byArrow, byTab })
        {
            Press(host, "Tab");
            Press(host, "Enter");
            Held(host).Should().Be("Lisbon");
        }

        // Four keys in one frame: each arrow asks the node that has the keyboard, which is still Lisbon's until the frame.
        for (var key = 0; key < 4; key++)
        {
            byArrow.KeyDown("ArrowDown");
            byTab.KeyDown("Tab");
        }
        Frame(byArrow);
        Frame(byTab);

        Held(byTab).Should().Be("Vienna");
        Held(byArrow).Should().Be("Vienna", "a walk asked before the one before it landed goes on from where that one lands");
    }

    [Fact]
    public void TheDashboardsFocusScreen_AnArrowPastTheLastResult_LandsWhereTab_Lands()
    {
        var byArrow = FocusScreenHost();
        var byTab = FocusScreenHost();
        foreach (var host in new[] { byArrow, byTab })
        {
            Press(host, "Tab");
            Press(host, "Enter");
            Held(host).Should().Be("Lisbon", "with nothing typed the first city takes the keyboard");
            for (var step = 0; step < 4; step++) Press(host, "ArrowDown");
            Held(host).Should().Be("Vienna");
        }

        Press(byArrow, "ArrowDown");
        Press(byTab, "Tab");

        Held(byArrow).Should().Be("Start over").And.Be(Held(byTab));
    }

    [Fact]
    public void TheDashboardsFocusScreen_TheKeypadsArrows_MoveTheKeyboardByDirection_AndUpRetracesDown()
    {
        var host = FocusScreenHost();
        // Shift+Tab enters at the screen's last stop, and walks back past the four buttons of the files to the keypad.
        for (var press = 0; press < 5; press++) Press(host, "Tab", KeyModifiers.Shift);
        Held(host).Should().Be("0", "the keypad's last stop is its wide 0");

        Press(host, "ArrowUp");
        Held(host).Should().Be("8", "with nothing to retrace, the key nearest above the 0's centre takes the keyboard");
        Press(host, "ArrowLeft");
        Held(host).Should().Be("7");
        Press(host, "ArrowDown");
        Held(host).Should().Be("0", "the 0 lies under the 7, where Tab's order goes on to the 8");
        Press(host, "ArrowUp");
        Held(host).Should().Be("7", "Up after Down takes the same path back, where the search alone picks the 8");
        Press(host, "ArrowUp");
        Held(host).Should().Be("4");
        Press(host, "ArrowRight");
        Held(host).Should().Be("5");
        Press(host, "ArrowRight");
        Held(host).Should().Be("6");
        Press(host, "ArrowRight");
        Held(host).Should().Be("6", "the keypad's scope keeps the keyboard at its edge, its directional edge being Stop");
        KeyboardLine(host).Should().Be("The keyboard is on the key 6.");

        Press(host, "Enter");
        Walk(host.LastFrame!.Root).Select(n => n.Source).OfType<Text>().Select(t => t.Content)
            .Should().Contain("Typed: 6", "the key the arrows reached is the one Enter presses");

        // Back from the 6, past the 1: Tab leaves the keypad at its edge rather than wrapping inside it.
        for (var press = 0; press < 5; press++) Press(host, "Tab", KeyModifiers.Shift);
        Held(host).Should().Be("1");
        Press(host, "Tab", KeyModifiers.Shift);
        Held(host).Should().Be("Start over", "the keypad's scope hands Tab back to the page");
    }
}
