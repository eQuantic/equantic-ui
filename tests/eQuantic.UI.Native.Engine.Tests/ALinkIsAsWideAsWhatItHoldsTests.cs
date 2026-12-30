using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A link is as wide as what it holds, unless what holds it gives it a width (#3252). Photon always laid it out so, and these
/// are the numbers <c>tests/e2e/tests/a-links-width.spec.ts</c> holds a browser to, where an anchor is a block. The grid stands
/// there alone: Photon's gives its items no width yet (#2829).
/// </summary>
public class ALinkIsAsWideAsWhatItHoldsTests
{
    private static Box Drawn() => new(new BoxStyle { Width = SizeValue.Fixed(60), Height = SizeValue.Fixed(24) });

    private static Box Filling() => new(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(24) });

    private static Row InARow(VisualNode child, SizeValue width = default)
    {
        var row = new Row(gap: 0) { Width = width };
        row.Add(child);
        return row;
    }

    private static Column InAColumn(VisualNode child)
    {
        var column = new Column(gap: 0) { Width = SizeValue.Fill };
        column.Add(child);
        return column;
    }

    private static Box InABox(VisualNode child) => new(new BoxStyle(), child);

    private static Link Around(VisualNode? child = null) => new("/there", child ?? InARow(Drawn()));

    private sealed class Built : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Filling();
    }

    private static readonly Dictionary<string, (VisualNode Tree, float Width)> Cases = new()
    {
        ["in a box"] = (InABox(Around()), 60),
        ["in a box, through a wrapper"] = (InABox(new Hoverable(Around(), _ => { })), 60),
        ["in a box, around a control"] = (InABox(Around(new Pressable(Drawn(), () => { }, "Press"))), 60),
        ["in a box, around what fills it"] = (InABox(Around(Filling())), 240),
        ["in a box, around a component that fills it"] = (InABox(Around(new Built())), 240),
        ["in a column"] = (InAColumn(Around()), 240),
        ["in a column, through a wrapper"] = (InAColumn(new Hoverable(Around(), _ => { })), 240),
        ["in a column, around what states its width"] = (InAColumn(Around(Drawn())), 60),
        ["in a share"] = (InARow(new Flexible(Around()), SizeValue.Fill), 240),
    };

    public static TheoryData<string> Names => [.. Cases.Keys];

    /// <summary>A page 240 wide that holds one case, in a column that stretches it as the browser's does.</summary>
    private static PhotonHost HostOf(VisualNode tree) =>
        new(InAColumn(tree), PhotonTheme.Instance, TestSettings.Light, 240, 300);

    [Theory]
    [MemberData(nameof(Names))]
    public void ALink_IsAsWideAsWhatItHolds_UnlessItIsGivenAWidth(string name)
    {
        var (tree, width) = Cases[name];

        HostOf(tree).RenderFrame(new DisplayListBuilder(), 0).LinkRegions.Should().ContainSingle()
            .Which.Bounds.Width.Should().BeApproximately(width, 0.01f, name);
    }

    /// <summary>A line longer than its room is cut, and the link around it ends where the room does.</summary>
    [Fact]
    public void ALinkAroundALongLine_IsNoWiderThanItsRoom()
    {
        var line = new Text("A line of words far longer than the two hundred and forty it has", TypeRole.BodyM) { MaxLines = 1 };

        HostOf(InABox(Around(line))).RenderFrame(new DisplayListBuilder(), 0).LinkRegions.Should().ContainSingle()
            .Which.Bounds.Width.Should().BeInRange(200, 240);
    }

    /// <summary>A press just inside the drawing follows the link, and one just past it meets nothing.</summary>
    [Theory]
    [InlineData(58, "/there")]
    [InlineData(62, null)]
    public void ALinkInABox_AnswersThePressOverWhatItDraws(float x, string? followed)
    {
        var host = HostOf(InABox(Around()));
        host.RenderFrame(new DisplayListBuilder(), 0);
        string? navigated = null;
        host.NavigationRequested = href => navigated = href;

        host.PressDown(x, 12);
        host.PressUp(x, 12);

        navigated.Should().Be(followed);
    }
}
