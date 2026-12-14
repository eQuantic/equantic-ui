using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// On Photon a sortable item's keyboard stops say how to sort it (#1596): the semantics walk describes each of them
/// with its list's instructions, after the words that describe it already, as the web appends them to the focused
/// control's <c>aria-describedby</c> (<c>dom/sortable.ts</c>, <c>describe</c>). Every shell reads a stop's
/// description after its name (#1920); AppKit's half is <see cref="AppKitAccessibilityTests"/>.
/// </summary>
public class SortableItemDescriptionTests
{
    private static readonly SortAnnouncements OwnWords = new("Use Space.", "Took {0}.", "{0} now {1}.", "{0} in {1}.",
        "Not there.", "Left {0}.", "Left {0} in {1}.", "Back.");

    private static Pressable Card(string name) =>
        new(new Box(new BoxStyle { Width = 150, Height = 40 }), () => { }) { Label = name };

    /// <summary>A pressable outside any list, then a list of a card, a disabled card, a field, a checkbox a part beside
    /// it describes, an item holding a list of its own, with words of its own, and a card after it, a row merged into
    /// one stop, a table whose cell holds a button, and a zone whose block holds a button; then a pressable after the
    /// list.</summary>
    private sealed class Page(SortAnnouncements? words) : StatefulComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            var inner = new Column(gap: 4);
            inner.Add(new SortableItem(Card("c1"), "c1"));
            var holder = new Column(gap: 4);
            holder.Add(Card("c"));
            holder.Add(new Sortable(inner, "inner", _ => { }, new SortAnnouncements("Inner.", "", "", "", "", "", "", "")));

            var list = new Column(gap: 8);
            list.Add(new SortableItem(Card("a"), "a"));
            list.Add(new SortableItem(Card("b"), "b") { Enabled = false });
            list.Add(new SortableItem(new TextEntry("", _ => { }) { Label = "Note" }, "note"));
            var task = new Column(gap: 4);
            task.Add(new Pressable(new Box(new BoxStyle { Width = 22, Height = 22 }), () => { })
            {
                Role = PressableRole.Checkbox,
                Label = "Done",
            });
            task.Add(new DescriptionPart(new Text("Due today.", TypeRole.Caption)));
            list.Add(new SortableItem(task, "task"));
            list.Add(new SortableItem(holder, "c"));
            list.Add(new SortableItem(Card("d"), "d"));
            var row = new Row(gap: 4);
            row.Add(new Text("Row", TypeRole.BodyM));
            row.Add(Card("m"));
            list.Add(new SortableItem(new MergeSemantics(row), "merged"));
            list.Add(new SortableItem(new TableViewport(new UniformTableSpans(1, 40), new UniformTableSpans(1, 150),
                new TableScroll())
            {
                Role = TableRole.Table,
                Cells = { new TableViewCell(0, 0, Card("cell")) },
            }, "table"));
            var blocks = new Column(gap: 4);
            blocks.Add(new DragItem(Card("both"), "both"));
            list.Add(new SortableItem(new DropZone(blocks, "zone", _ => { },
                new ZoneAnnouncements("Use Enter.", "", "", "", "", "")), "zoned"));

            var page = new Column(gap: 8);
            page.Add(Card("outside"));
            page.Add(new Sortable(list, "todo", _ => { }, words) { Label = "To do" });
            page.Add(Card("after"));
            return page;
        }
    }

    private static Dictionary<string, SemanticNode> Read(SortAnnouncements? words)
    {
        var host = new PhotonHost(new Page(words), PhotonTheme.Instance, ThemeMode.Light, 400, 600);
        host.RenderFrame(new DisplayListBuilder(), 0);
        return host.Semantics().Where(node => node.Label.Length > 0).GroupBy(node => node.Label)
            .ToDictionary(group => group.Key, group => group.First());
    }

    [Fact]
    public void ACardsStop_SaysHowToSortIt_InTheSdksWords()
    {
        var nodes = Read(SdkStrings.Sorting);

        nodes["a"].Description.Should().Be(SdkStrings.Sorting.Instructions);
        SdkStrings.Sorting.Instructions.Should().Be(
            "Press Space to pick it up, the arrow keys to move it, and Space again to drop it.");
    }

    [Fact]
    public void ACardsStop_SaysHowToSortIt_InTheAppsOwnWords()
    {
        Read(OwnWords)["a"].Description.Should().Be("Use Space.");
    }

    [Fact]
    public void NothingIsSaid_WhereNoKeyPicksAnItemUp()
    {
        var nodes = Read(OwnWords);

        nodes["outside"].Description.Should().BeNull("a control outside any item sorts nothing");
        nodes["b"].Description.Should().BeNull("a disabled item is picked up by no key");
        nodes["Note"].Description.Should().BeNull("a field keeps its own keys: Space types into it, as the web leaves it alone");
        nodes["To do"].Description.Should().BeNull("the list is a group a reader walks into, not a stop that sorts");
        Read(null)["a"].Description.Should().BeNull("a list with no words says nothing more");
    }

    [Fact]
    public void AnItemOfANestedList_SaysItsOwnListsWords()
    {
        var nodes = Read(OwnWords);

        nodes["c1"].Description.Should().Be("Inner.", "an item reads the words of the list it belongs to");
        nodes["c"].Description.Should().Be("Use Space.", "a control of the outer item, outside the inner list's items");
        nodes["d"].Description.Should().Be("Use Space.", "the inner list's words end with it");
        nodes["after"].Description.Should().BeNull("the items' words end with the list");
    }

    [Fact]
    public void AStopAPartDescribes_HearsThatFirst_ThenHowToSortIt()
    {
        Read(OwnWords)["Done"].Description.Should().Be("Due today. Use Space.",
            "the web appends the instructions to the ids aria-describedby already names, read in that order");
    }

    [Fact]
    public void AStopReadOnItsOwn_ByAMergeOrACell_IsDescribedAsItIsAnywhereInTheItem()
    {
        var nodes = Read(OwnWords);

        nodes["Row m"].Description.Should().Be("Use Space.", "a merge reads its row where the row stands");
        nodes["cell"].Description.Should().Be("Use Space.", "a cell reads its content where the table stands");
    }

    [Fact]
    public void ABlockInsideAnItem_HearsBothItemsKeys_TheListsFirst()
    {
        Read(OwnWords)["both"].Description.Should().Be("Use Space. Use Enter.",
            "the web's two controllers each append their own instructions to the focused control's description");
    }
}
