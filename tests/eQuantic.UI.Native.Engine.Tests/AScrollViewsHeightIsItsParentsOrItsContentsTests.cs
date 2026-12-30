using System.Runtime.CompilerServices;
using System.Text.Json;
using eQuantic.Console;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A <see cref="ScrollView"/> that states no height is as tall as its parent decides, where the parent decides, and
/// otherwise as its content, never past the room it has (#2697), on the web and on Photon. Over short content the web made
/// it as tall as its parent in a column, and Photon as tall as its content between two edges of a stack.
/// <para>
/// The cases are the dashboard's own <see cref="ViewHeightsScreen"/>, compiled in, and what each measures is written ONCE,
/// in <c>tests/e2e/fixtures/view-heights.json</c>, which the browser is held to over the same page in
/// <c>tests/e2e/tests/view-heights.spec.ts</c>.
/// </para>
/// </summary>
public class AScrollViewsHeightIsItsParentsOrItsContentsTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static readonly JsonElement Table = Load();

    private static JsonElement Load([CallerFilePath] string sourcePath = "")
    {
        var path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "e2e", "fixtures", "view-heights.json"));
        return JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("cases").Clone();
    }

    public static TheoryData<string> Cases() => [.. ViewHeightsScreen.Cases];

    /// <summary>The frame of a case, once the views have said how tall they are and what stands on it was built again.</summary>
    private static LayoutNode Frame(string name)
    {
        var host = new PhotonHost(new ViewHeightsScreen(), Theme, TestSettings.Light, 900, 10000);
        for (var frame = 0; frame < 4; frame++) host.RenderFrame(new DisplayListBuilder(), frame * 16);
        var root = host.RenderFrame(new DisplayListBuilder(), 80).Root;
        var frames = Descendants(root).Where(node => node.Source is Box box
            && box.Style.Width == (SizeValue)ViewHeightsScreen.FrameWidth
            && box.Style.Height == (SizeValue)ViewHeightsScreen.FrameHeight).ToList();
        frames.Should().HaveCount(ViewHeightsScreen.Cases.Length, "each case is one frame");
        return frames[Array.IndexOf(ViewHeightsScreen.Cases, name)];
    }

    private static IEnumerable<LayoutNode> Descendants(LayoutNode node) =>
        node.Children.SelectMany(child => Descendants(child).Prepend(child));

    [Theory]
    [MemberData(nameof(Cases))]
    public void EachView_IsAsTallAsTheTableSays(string name)
    {
        var expected = Table.GetProperty(name).EnumerateArray().Select(view => view.GetString()!).ToArray();
        var frame = Frame(name);

        var views = Descendants(frame).Where(node => node.Source is ScrollView)
            .Select(node => FormattableString.Invariant($"{node.Bounds.Y - frame.Bounds.Y:0.#} {node.Bounds.Height:0.#}"));

        views.Should().Equal(expected, $"{name}: the top and the height of each view in a frame of 200 by 160");
    }

    /// <summary>What a list with no height does not have the room to show, it does not build.</summary>
    [Theory]
    [InlineData("column: a list, tall")]
    [InlineData("stack: a list between two edges, tall")]
    [InlineData("stack: a list, tall")]
    public void ALongList_BuildsTheRowsItsRoomShows(string name)
    {
        var rows = Descendants(Frame(name)).Count(node => node.Source is Text { Content: { } words }
            && words.StartsWith("Row ", StringComparison.Ordinal));

        rows.Should().BeInRange(4, 29, $"{name}: of {ViewHeightsScreen.LongList} rows of 40, a frame of 160 shows four");
    }

    /// <summary>
    /// Two edges size the view that stands between them, through a component, a theme and each wrapper that draws no element
    /// of its own on the web. A wrapper that draws one is as tall as its content there, and so is what a shift moves by its
    /// own size. CROSS-PIN: which wrappers draw one is <c>ScrollViewRealizerTests</c>'s, over the same names.
    /// </summary>
    [Theory]
    [InlineData("the view", 130)]
    [InlineData("a component", 130)]
    [InlineData("a theme", 130)]
    [InlineData("a direction", 130)]
    [InlineData("a component in a theme", 130)]
    [InlineData("a shortcut", 130)]
    [InlineData("a presence", 130)]
    [InlineData("a draggable", 130)]
    [InlineData("a drag to dismiss", 130)]
    [InlineData("an observer", 130)]
    [InlineData("a hero", 130)]
    [InlineData("a layout id", 130)]
    [InlineData("a simulated state", 130)]
    [InlineData("a control", 130)]
    [InlineData("a flow", 130)]
    [InlineData("a sortable", 130)]
    [InlineData("a drop zone", 130)]
    [InlineData("a drag item", 130)]
    [InlineData("a group", 20)]
    [InlineData("a press", 20)]
    [InlineData("a link", 20)]
    [InlineData("a hover", 20)]
    [InlineData("a focus", 20)]
    [InlineData("a safe area", 20)]
    [InlineData("a shift", 20)]
    [InlineData("a view of its own height", 50)]
    public void BetweenTwoEdges_TheViewTakesTheRoom_AndAWrapperDoesNot(string held, float height)
    {
        var view = new ScrollView(new Box(new BoxStyle { Width = 60, Height = 20 }));
        VisualNode child = held switch
        {
            "a component" => new Built(view),
            "a theme" => new Theme(Theme, view),
            "a direction" => new Directionality(TextDirection.RightToLeft, view),
            "a component in a theme" => new Theme(Theme, new Built(view)),
            "a shortcut" => new Shortcut(view, KeyChord.Escape, () => { }),
            "a presence" => new Presence(view),
            "a draggable" => new Draggable(view),
            "a drag to dismiss" => new DragDismiss(view),
            "an observer" => new InView(view, _ => { }),
            "a hero" => new Hero("view", view),
            "a layout id" => new LayoutId("view", view),
            "a simulated state" => new Simulated(SimulatedState.Hovered, view),
            "a control" => new Primitives.Control(view),
            "a flow" => new InFlow(view),
            "a sortable" => new Sortable(new SortableItem(view, "item"), "list", _ => { }),
            "a drop zone" => new DropZone(view, "zone", _ => { }),
            "a drag item" => new DragItem(view, "item"),
            "a group" => new Group(view),
            "a press" => new Pressable(view, () => { }),
            "a link" => new Link("/", view),
            "a hover" => new Hoverable(view, _ => { }),
            "a focus" => new Focus(view),
            "a safe area" => new SafeArea(view),
            "a view of its own height" => new ScrollView(new Box(new BoxStyle { Width = 60, Height = 20 })) { Height = 50 },
            _ => view,
        };
        var placed = new Positioned(child, top: 12, bottom: 18, start: 0) { ShiftY = held == "a shift" ? 0.5f : 0 };

        ViewOf(placed).Height.Should().Be(height, held);
    }

    /// <summary>One edge places the view and decides no height, so it is as tall as its content: a menu under a bar does not
    /// reach the foot of the page.</summary>
    [Theory]
    [InlineData(12f, null, 12)]
    [InlineData(null, 18f, 122)]
    public void OneEdge_LeavesTheViewAsTallAsItsContent(float? top, float? bottom, float y)
    {
        var view = ViewOf(new Positioned(new ScrollView(new Box(new BoxStyle { Width = 60, Height = 20 })), top: top, bottom: bottom, start: 0));

        (view.Y, view.Height).Should().Be((y, 20f));
    }

    /// <summary>Where the one view of a stack of 200 by 160 stands.</summary>
    private static Rect ViewOf(Positioned placed)
    {
        var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        stack.Add(placed);
        var root = LayoutEngine.Layout(new Box(new BoxStyle { Width = 200, Height = 160 }, stack), 200, 160,
            new LayoutContext(Theme, ApproximateTextMeasurer.Instance));

        return Descendants(root).Single(node => node.Source is ScrollView).Bounds;
    }

    private sealed class Built(VisualNode child) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => child;
    }

    [Fact]
    public void TheTable_HoldsEachCaseOnce() =>
        Table.EnumerateObject().Select(entry => entry.Name).Should().Equal(ViewHeightsScreen.Cases);
}
