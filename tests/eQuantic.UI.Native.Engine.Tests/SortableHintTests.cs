using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// On Photon a sortable item's keyboard stops say how to sort it (#1596): the semantics walk gives each of them its
/// list's instructions as the node's hint, which every shell reads after the name, as the web describes the focused
/// control of an item with them (<c>dom/sortable.ts</c>, <c>describe</c>). The shells' half is
/// <see cref="AppKitAccessibilityTests"/> for AppKit.
/// </summary>
public class SortableHintTests
{
    private static readonly SortAnnouncements OwnWords = new("Use Space.", "Took {0}.", "{0} now {1}.", "{0} in {1}.",
        "Not there.", "Left {0}.", "Left {0} in {1}.", "Back.");

    private static Pressable Card(string name) =>
        new(new Box(new BoxStyle { Width = 150, Height = 40 }), () => { }) { Label = name };

    /// <summary>A pressable outside any list, then a list of a card, a disabled card, a field and an item holding a
    /// list of its own, with words of its own.</summary>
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
            list.Add(new SortableItem(holder, "c"));

            var page = new Column(gap: 8);
            page.Add(Card("outside"));
            page.Add(new Sortable(list, "todo", _ => { }, words) { Label = "To do" });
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

        nodes["a"].Hint.Should().Be(SdkStrings.Sorting.Instructions);
        SdkStrings.Sorting.Instructions.Should().Be(
            "Press Space to pick it up, the arrow keys to move it, and Space again to drop it.");
    }

    [Fact]
    public void ACardsStop_SaysHowToSortIt_InTheAppsOwnWords()
    {
        Read(OwnWords)["a"].Hint.Should().Be("Use Space.");
    }

    [Fact]
    public void NothingIsSaid_WhereNoKeyPicksAnItemUp()
    {
        var nodes = Read(OwnWords);

        nodes["outside"].Hint.Should().BeNull("a control outside any item sorts nothing");
        nodes["b"].Hint.Should().BeNull("a disabled item is picked up by no key");
        nodes["Note"].Hint.Should().BeNull("a field keeps its own keys: Space types into it, as the web leaves it alone");
        nodes["To do"].Hint.Should().BeNull("the list is a group a reader walks into, not a stop that sorts");
        Read(null)["a"].Hint.Should().BeNull("a list with no words says nothing more");
    }

    [Fact]
    public void AnItemOfANestedList_SaysItsOwnListsWords()
    {
        var nodes = Read(OwnWords);

        nodes["c1"].Hint.Should().Be("Inner.", "an item reads the words of the list it belongs to");
        nodes["c"].Hint.Should().Be("Use Space.", "a control of the outer item, outside the inner list's items");
    }
}
