using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What the element engine does when every member of a keyed list changes, as a table window that moves a page
/// changes all of its cells' (#1505): every key replaced, or every key kept with a member of another type. Each new
/// member asks the old list's table for its key and is compared with the one old member that key names, if any, so
/// replacing the list compares each new member with one old member at most, and never passes over the old members
/// once per new one.
/// <para>
/// Counted, not timed (#2072): the engine counts every comparison it makes (<see cref="BuildOwner.Comparisons"/>),
/// so the answer is the same on a quiet machine and a loaded one. A ratio of two wall-clock times answered to the
/// machine's load, and its twin failed once under the load the local suites run at. Before #1505's fix, a key the old
/// list did not hold walked the whole old list, a comparison per old member for each new one: n² for n members. The
/// count has a floor as well as a ceiling, so matching that stopped being counted fails rather than reading 0, as the
/// transpiled engine's half of this test does (<c>ElementEngineTwinTests</c>, #2050). What it holds is matching, the
/// pass #1505 removed: making the new members and letting the old ones go are not counted here.
/// </para>
/// </summary>
public class KeyedListMatchingTests
{
    private const int Members = 2000;

    private static readonly ComponentContext Context = new(PhotonTheme.Instance);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryMemberReplaced_ComparesEachNewMemberWithOneOldMemberAtMost(bool keysKept)
    {
        var owner = new ComponentBoundary().Owner();
        Frame(owner, Keyed("a", row: false));

        var before = owner.Comparisons;
        Frame(owner, Keyed(keysKept ? "a" : "b", row: keysKept));
        var compared = unchecked(owner.Comparisons - before);

        // The list with the list it replaces, then one old member per new member at most: every kept key names one,
        // of another type, and a key the old list never held names none.
        var floor = 1 + (keysKept ? Members : 0);
        compared.Should().BeInRange(floor, 1 + Members,
            "each new member is compared with the one old member its key names, and never with every old member");
    }

    private static Column Keyed(string prefix, bool row)
    {
        var column = new Column();
        for (var i = 0; i < Members; i++)
            column.Add(row ? new Row { Key = prefix + i } : new Text("cell", TypeRole.Caption) { Key = prefix + i });
        return column;
    }

    private static void Frame(BuildOwner owner, VisualNode root)
    {
        owner.Build(root, Context, 400f, rebuildAll: true);
        owner.EndFrame();
    }
}
