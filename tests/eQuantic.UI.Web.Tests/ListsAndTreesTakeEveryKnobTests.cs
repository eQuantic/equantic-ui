using System.Reflection;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Every knob of a list's row, a list built on demand, a list-detail, a table's cell, a tree and a navigable composite
/// is a constructor parameter the factory mirrors (#2145), the tails of their factories included (#2349). The factory
/// hands them on by position, so a factory that passed two of the same type in each other's place would compile: each
/// knob here gets a value no other one has, and each is read back, with the defaults an initializer used to start from
/// when none is given. A tree is kept across its parent's rebuilds, so its knobs are read again after a second config.
/// </summary>
public class ListsAndTreesTakeEveryKnobTests
{
    private static readonly VisualNode Child = new Text("x");

    [Fact]
    public void AListItem_TakesItsTenKnobs_EachFromItsOwnArgument()
    {
        VisualNode title = new Text("title"), subtitle = new Text("subtitle"), leading = new Text("leading"),
            trailing = new Text("trailing");
        Action pressed = () => { };
        var style = new ListTheme { ItemHeight = 61 };

        var item = Components.UI.ListItem(title, subtitle, pressed, style, leading, trailing, leadingWidth: 56,
            subtitleLines: 2, selected: true);

        (item.Title, item.Subtitle).Should().Be((title, subtitle));
        (item.Leading, item.Trailing).Should().Be((leading, trailing));
        item.OnPressed.Should().BeSameAs(pressed);
        item.Style.Should().BeSameAs(style);
        (item.LeadingWidth, item.SubtitleLines).Should().Be((56f, 2));
        // One true at a time, so the two booleans swapped are seen.
        (item.Selected, item.Disabled).Should().Be((true, false));
        var disabled = Components.UI.ListItem(title, disabled: true);
        (disabled.Selected, disabled.Disabled).Should().Be((false, true));

        var plain = Components.UI.ListItem(title);
        Unset(plain.Subtitle, plain.Leading, plain.Trailing, plain.OnPressed, plain.Style);
        (plain.LeadingWidth, plain.SubtitleLines).Should().Be((24f, 1), "an icon's slot, and a subtitle of one line");
        (plain.Selected, plain.Disabled).Should().Be((false, false));
    }

    [Fact]
    public void AListView_TakesItsSizeAndItsOverscan_AndBuildsThatManyRowsBeyondEachEdge()
    {
        var list = Components.UI.ListView(100, 48, _ => Child, width: SizeValue.Fixed(320), height: SizeValue.Fixed(640),
            overscan: 5);

        (list.Width, list.Height).Should().Be((SizeValue.Fixed(320), SizeValue.Fixed(640)));
        list.Overscan.Should().Be(5);
        var scroll = list.BuildContainedAlone(new ComponentContext(PhotonTheme.Instance))
            .Should().BeOfType<CustomScrollView>().Subject;
        scroll.CacheExtent.Should().Be(5 * 48, "the rows beyond each edge are the scroll view's extent beyond it");
        (scroll.Width, scroll.Height).Should().Be((SizeValue.Fixed(320), SizeValue.Fixed(640)));

        var plain = Components.UI.ListView(100, 48, _ => Child);
        (plain.Width, plain.Height).Should().Be((default(SizeValue), default(SizeValue)));
        plain.Overscan.Should().Be(3);
    }

    [Fact]
    public void AListDetail_TakesItsNineKnobs_EachFromItsOwnArgument()
    {
        Func<VisualNode> list = () => new Text("list"), detail = () => new Text("detail");
        Func<VisualNode?> listTitle = () => new Text("Inbox"), title = () => new Text("Message");
        Action back = () => { };
        var style = new ListTheme { ItemHeight = 61 };
        VisualNode placeholder = new Text("Pick a message");

        var panes = Components.UI.ListDetail(list, detail, back, listTitle, title, style, placeholder, listWidth: 280,
            twoPaneFrom: 1024);

        panes.List.Should().BeSameAs(list);
        panes.Detail.Should().BeSameAs(detail);
        panes.OnBack.Should().BeSameAs(back);
        panes.ListTitle.Should().BeSameAs(listTitle);
        panes.Title.Should().BeSameAs(title);
        panes.Style.Should().BeSameAs(style);
        panes.Placeholder.Should().BeSameAs(placeholder);
        (panes.ListWidth, panes.TwoPaneFrom).Should().Be((280f, 1024f));

        var plain = Components.UI.ListDetail(list);
        Unset(plain.Detail, plain.OnBack, plain.ListTitle, plain.Title, plain.Style, plain.Placeholder);
        (plain.ListWidth, plain.TwoPaneFrom).Should().Be((360f, WindowSizeClasses.ExpandedMinDp));
    }

    [Fact]
    public void ATableViewCell_TakesItsSixKnobs_AndKeepsTheKeyOfItsPlace()
    {
        var glide = new MotionSpec(200, Curve.Standard);

        var mark = Components.UI.TableViewCell(4, 2, Child, mark: true, rows: 3, columns: 5,
            role: TableCellRole.RowHeader, selected: true, glide: glide);

        (mark.Row, mark.Column, mark.Rows, mark.Columns).Should().Be((4, 2, 3, 5));
        mark.Role.Should().Be(TableCellRole.RowHeader);
        (mark.Selected, mark.Current).Should().Be((true, false));
        mark.Glide.Should().Be(glide);
        mark.Key.Should().BeNull("two marks can start at one cell, so a mark names itself or nothing does");

        var current = Components.UI.TableViewCell(4, 2, Child, current: true);
        (current.Selected, current.Current).Should().Be((false, true));
        current.Key.Should().Be("4:2");
        (current.Rows, current.Columns).Should().Be((1, 1));
        current.Role.Should().Be(TableCellRole.Cell);
        current.Glide.Should().BeNull();
    }

    [Fact]
    public void ANavigable_TakesItsFiveKnobs_EachFromItsOwnArgument()
    {
        Action<string> search = _ => { };

        var composite = Components.UI.Navigable(_ => { }, [Child], "Files", NavigableRole.Tree, hasHeaderRow: true,
            activeCell: (1, 0), onTextSearch: search);

        composite.Label.Should().Be("Files");
        composite.Role.Should().Be(NavigableRole.Tree);
        composite.HasHeaderRow.Should().BeTrue();
        composite.ActiveCell.Should().Be((1, 0));
        composite.OnTextSearch.Should().BeSameAs(search);

        var plain = Components.UI.Navigable(_ => { }, [Child]);
        plain.Label.Should().BeEmpty();
        plain.Role.Should().Be(NavigableRole.Grid);
        plain.HasHeaderRow.Should().BeFalse();
        plain.ActiveCell.Should().BeNull();
        plain.OnTextSearch.Should().BeNull();
    }

    [Fact]
    public void ATree_TakesItsKnobs_EachFromItsOwnArgument()
    {
        var knobs = new TreeKnobs();

        knobs.ShouldBeOn(knobs.Tree());

        var plain = Components.UI.TreeView([]);
        Unset(plain.LoadChildren, plain.OnToggled, plain.ExpandedKeys, plain.RevealPath, plain.RowBuilder,
            plain.OnRenamed, plain.OnCreated, plain.Edit, plain.Reload, plain.BusyKeys, plain.MenuBuilder,
            plain.OnMenuSelect, plain.OnMoved, plain.CanMove);
        plain.Label.Should().BeEmpty();
        plain.Height.Should().BeNull("the rows flow in the page until a height is given");
        plain.Width.Should().Be(SizeValue.Fill);
    }

    [Fact]
    public void ATree_KeptAcrossItsParentsRebuilds_TakesTheKnobsOfItsNextConfig()
    {
        var knobs = new TreeKnobs();
        var kept = new TreeView([], expandedKeys: knobs.Expanded);

        kept.AdoptConfig(knobs.Tree());
        knobs.ShouldBeOn(kept);

        kept.AdoptConfig(new TreeView([]));
        // A knob the next config leaves out goes back to its default.
        Unset(kept.LoadChildren, kept.OnToggled, kept.RevealPath, kept.RowBuilder, kept.OnRenamed, kept.OnCreated,
            kept.Edit, kept.Reload, kept.BusyKeys, kept.MenuBuilder, kept.OnMenuSelect, kept.OnMoved, kept.CanMove,
            kept.Height);
        (kept.Label, kept.Width).Should().Be(("", SizeValue.Fill));
        kept.ExpandedKeys.Should().BeSameAs(knobs.Expanded, "which nodes are open is the tree's own after its first build");
    }

    /// <summary>A setter an app could reach is a second door to the knob beside its argument (#2349).</summary>
    [Theory]
    [InlineData(typeof(ListItem))]
    [InlineData(typeof(ListView))]
    [InlineData(typeof(ListDetail))]
    [InlineData(typeof(TableViewCell))]
    [InlineData(typeof(TreeView))]
    [InlineData(typeof(Navigable))]
    public void NoKnobOfTheFamily_IsSetByAnInitializer(Type type)
    {
        var declared = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

        declared.Should().NotBeEmpty();
        declared.Where(knob => knob.SetMethod is { IsPublic: true }).Select(knob => knob.Name).Should().BeEmpty();
    }

    private static void Unset(params object?[] knobs) => knobs.Should().OnlyContain(knob => knob == null);

    /// <summary>A tree given every knob, each one a value of its own, and what reads them all back.</summary>
    private sealed class TreeKnobs
    {
        public readonly IReadOnlyList<string> Expanded = ["src"];
        private readonly IReadOnlyList<TreeNode> _roots = [new TreeNode("src", "src")];
        private readonly Action<TreeNode> _pressed = _ => { };
        private readonly ListTheme _style = new() { ItemHeight = 61 };
        private readonly Func<TreeNode, Task<IReadOnlyList<TreeNode>>> _load =
            _ => Task.FromResult<IReadOnlyList<TreeNode>>([]);
        private readonly Action<TreeNode, bool> _toggled = (_, _) => { };
        private readonly IReadOnlyList<string> _reveal = ["src", "src/App.cs"];
        private readonly Func<TreeRowState, VisualNode> _row = _ => Child;
        private readonly Func<TreeNode, string, Task> _renamed = (_, _) => Task.CompletedTask;
        private readonly Func<TreeNode, string, Task> _created = (_, _) => Task.FromResult(1);
        private readonly TreeEditRequest _edit = new(1, "src");
        private readonly TreeReloadRequest _reload = new(2, ["src"]);
        private readonly IReadOnlyList<string> _busy = ["docs"];
        private readonly Func<TreeNode, IReadOnlyList<MenuItem>> _menu = _ => [];
        private readonly Action<TreeNode, int> _chosen = (_, _) => { };
        private readonly Func<TreeMove, Task> _moved = _ => Task.CompletedTask;
        private readonly Func<TreeMove, bool> _canMove = _ => true;

        public TreeView Tree() => Components.UI.TreeView(_roots, "src/App.cs", _pressed, _style, _load, _toggled, Expanded,
            _reveal, "Files", SizeValue.Fixed(400), _row, _renamed, _created, _edit, _reload, _busy, _menu, _chosen, _moved,
            _canMove, SizeValue.Fixed(240));

        public void ShouldBeOn(TreeView tree)
        {
            tree.Roots.Should().BeSameAs(_roots);
            tree.SelectedKey.Should().Be("src/App.cs");
            tree.OnPressed.Should().BeSameAs(_pressed);
            tree.Style.Should().BeSameAs(_style);
            tree.LoadChildren.Should().BeSameAs(_load);
            tree.OnToggled.Should().BeSameAs(_toggled);
            tree.ExpandedKeys.Should().BeSameAs(Expanded);
            tree.RevealPath.Should().BeSameAs(_reveal);
            tree.Label.Should().Be("Files");
            tree.Height.Should().Be(SizeValue.Fixed(400));
            tree.RowBuilder.Should().BeSameAs(_row);
            tree.OnRenamed.Should().BeSameAs(_renamed);
            tree.OnCreated.Should().BeSameAs(_created);
            tree.Edit.Should().BeSameAs(_edit);
            tree.Reload.Should().BeSameAs(_reload);
            tree.BusyKeys.Should().BeSameAs(_busy);
            tree.MenuBuilder.Should().BeSameAs(_menu);
            tree.OnMenuSelect.Should().BeSameAs(_chosen);
            tree.OnMoved.Should().BeSameAs(_moved);
            tree.CanMove.Should().BeSameAs(_canMove);
            tree.Width.Should().Be(SizeValue.Fixed(240));
        }
    }
}
