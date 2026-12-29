using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The weight an app writes is the weight that renders (#680). <c>Flexible(child, flex: 0,
/// basis: 540)</c> rendered as <c>flex: 1 1 540px</c> on the server, because the constructor raised
/// a zero to 1 without a word, while the browser's twin, which never clamped, wrote
/// <c>flex: 0 1 540px</c>: the item grew, and the two realizers disagreed about it.
/// <para>
/// CROSS-PIN: the declarations below are asserted verbatim by the runtime's
/// <c>flex-weight.spec.ts</c>. The server render and the twin must write byte-identical styles, or
/// hydration repaints what the server drew.
/// </para>
/// </summary>
public class FlexibleWeightTests
{
    private static string StyleOf(Flexible flexible)
    {
        var row = new Row(gap: 0);
        row.Add(flexible);
        return WebRealizer.Lower(row, PhotonTheme.Instance).Render().Children[0].Attributes["style"]!;
    }

    /// <summary>"Start at 540 and never grow", as the issue measured it through the factory an app
    /// writes, and as the constructor takes it.</summary>
    [Fact]
    public void AZeroWeight_IsWrittenAsZero_AndKeepsItsBasis()
    {
        StyleOf(Components.UI.Flexible(new Text("t"), flex: 0, basis: 540)).Should().Contain("flex: 0 1 540px");
        StyleOf(new Flexible(new Text("t"), flex: 0, basis: 540, shrink: 0)).Should().Contain("flex: 0 0 540px");
    }

    /// <summary>
    /// Without a basis a zero weight starts from its CONTENT. <c>0%</c>, the basis a weighted child
    /// starts from, would size an item that never grows at nothing: measured in a browser, a 200px
    /// child in a <c>flex: 0 1 0%</c> item came out 0 wide, and in <c>flex: 0 1 auto</c> 200.
    /// </summary>
    [Fact]
    public void AZeroWeight_WithoutABasis_StartsFromItsContent()
    {
        StyleOf(new Flexible(new Text("t"), flex: 0)).Should().Contain("flex: 0 1 auto");
        StyleOf(new Flexible(new Text("t"), flex: 2)).Should().Contain("flex: 2 1 0%",
            "a weighted child without a basis keeps the historical shape");
    }

    /// <summary>
    /// The item is a grid of one cell, whatever its weight, its basis and its container's axis, so its child fills it on
    /// both axes unless it states a size (#2590). Where a browser puts the child is <c>flexible-shares.spec.ts</c>'s.
    /// </summary>
    [Theory]
    [InlineData(1, 0)]
    [InlineData(0, 0)]
    [InlineData(0, 540)]
    [InlineData(2, 540)]
    public void TheItem_IsAGridOfOneCell(int flex, float basis)
    {
        foreach (FlexNode container in new FlexNode[] { new Row(gap: 0), new Column(gap: 0) })
        {
            container.Add(new Flexible(new Text("t"), flex, basis));
            WebRealizer.Lower(container, PhotonTheme.Instance).Render().Children[0].Attributes["style"]
                .Should().Contain("display: grid").And.Contain("grid-template-columns: 100%")
                .And.Contain("grid-template-rows: minmax(0, 1fr)", "the row is the item's height, not a taller child's");
        }
    }

    /// <summary>
    /// What takes its child's size draws an element between the slot and the child, and that element is a cell of its own
    /// (#2590): it fills the axes its child fills and stands at the start of the ones its child keeps, so a button in a share
    /// is as large as what it holds and no larger. TS twin: <c>flex-weight.spec.ts</c>.
    /// </summary>
    [Theory]
    [InlineData("a pressable", false, null, null)]
    [InlineData("a pressable", true, "start", "start")]
    [InlineData("a pressable around a theme", false, null, null)]
    [InlineData("a pressable around a theme", true, "start", "start")]
    [InlineData("a group", false, null, null)]
    [InlineData("a group", true, "start", "start")]
    [InlineData("an anchor", false, null, null)]
    [InlineData("an anchor", true, "start", "start")]
    [InlineData("a pinned", false, null, "start")]
    public void AWrappersElement_IsACellOfItsOwn(string wrapper, bool fixedBox, string? justify, string? align)
    {
        var box = fixedBox ? new Box(new BoxStyle { Width = 60, Height = 24 }) : new Box();
        VisualNode wrapped = wrapper switch
        {
            "a pressable" => new Pressable(box, () => { }),
            "a pressable around a theme" => new Pressable(new Theme(PhotonTheme.Instance, box), () => { }),
            "a group" => new Group(box) { Label = "group" },
            "an anchor" => new Anchored(box, new Text("panel")),
            _ => new Pinned(box),
        };
        var row = new Row(gap: 0);
        row.Add(new Flexible(wrapped));

        var style = WebRealizer.Lower(row, PhotonTheme.Instance).Render().Children[0].Children[0].Attributes["style"];

        style.Should().Contain("display: grid").And.Contain("grid-template-rows: minmax(0, 1fr)");
        Declared(style, "justify-self").Should().Be(justify);
        Declared(style, "align-self").Should().Be(align);
        if (!fixedBox) Declared(style, "width").Should().BeNull("a hugging wrapper would leave the share empty beside it");
    }

    /// <summary>
    /// An image fills each axis it was given a fill on and its aspect decides the other (#682), so a button around one takes
    /// the share's width and stops where the picture does (#2590). TS twin: <c>flex-weight.spec.ts</c>.
    /// </summary>
    [Theory]
    [InlineData(false, false, "start", "start")]
    [InlineData(true, false, null, "start")]
    [InlineData(false, true, "start", null)]
    [InlineData(true, true, null, null)]
    public void AWrapperAroundAnImage_KeepsTheAxisItsAspectDecides(bool width, bool height, string? justify, string? align)
    {
        var image = new Image("/a.png", width ? SizeValue.Fill : 60, height ? SizeValue.Fill : 30, aspectRatio: 2);
        var row = new Row(gap: 0);
        row.Add(new Flexible(new Pressable(image, () => { })));

        var style = WebRealizer.Lower(row, PhotonTheme.Instance).Render().Children[0].Children[0].Attributes["style"]!;

        Declared(style, "justify-self").Should().Be(justify);
        Declared(style, "align-self").Should().Be(align);
    }

    /// <summary>
    /// The page shows one arm of an <see cref="AdaptiveNode"/>, so a button in an arm is sized by that arm alone, whatever the
    /// arm before it holds, and what wraps the node fills the axes any arm fills (#2590). TS twin: <c>flex-weight.spec.ts</c>.
    /// </summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void AnArm_IsSizedAlone_AndWhatWrapsTheArmsByThemAll(params bool[] fixedArms)
    {
        VisualNode Button(bool fixedBox) =>
            new Pressable(fixedBox ? new Box(new BoxStyle { Width = 60, Height = 24 }) : new Box(), () => { });
        var row = new Row(gap: 0);
        row.Add(new Flexible(
            new Group(new AdaptiveNode(Button(fixedArms[0]), expanded: Button(fixedArms[1]))) { Label = "group" }));

        var group = WebRealizer.Lower(row, PhotonTheme.Instance).Render().Children[0].Children[0];

        Declared(group.Attributes["style"]!, "align-self").Should().BeNull("one arm fills the share");
        group.Children[0].Children.Select(gate => Declared(gate.Children[0].Attributes["style"]!, "justify-self"))
            .Should().Equal(fixedArms.Select(fixedArm => fixedArm ? "start" : null));
    }

    /// <summary>Outside a share a wrapper is what it was: the cell is the slot's, never the wrapper's.</summary>
    [Fact]
    public void AWrapperOutsideAShare_IsNoCell()
    {
        var row = new Row(gap: 0);
        row.Add(new Group(new Box()) { Label = "group" });
        row.Add(new Flexible(new Box(default, new Group(new Box()) { Label = "inside a box" })));

        var lowered = WebRealizer.Lower(row, PhotonTheme.Instance).Render();

        lowered.Children[0].Attributes["style"].Should().NotContain("grid");
        lowered.Children[1].Children[0].Children[0].Attributes["style"].Should().NotContain("grid", "a box ends the slot");
    }

    private static string? Declared(string style, string property) => style.Split(';')
        .Select(declaration => declaration.Trim().Split(": ", 2))
        .FirstOrDefault(declaration => declaration[0] == property)?[1];

    /// <summary>The door a parameter check leaves open: an object initializer writes the property
    /// itself. It already kept a zero the constructor clamped, so the same node rendered two ways
    /// depending on how it was written; both doors now render the one the app wrote.</summary>
    [Fact]
    public void AZeroWeight_SetByAnInitializer_RendersAsTheConstructorsDoes()
    {
        var initialized = StyleOf(new Flexible(new Text("t")) { Flex = 0, Basis = 540 });

        initialized.Should().Contain("flex: 0 1 540px");
        initialized.Should().Be(StyleOf(new Flexible(new Text("t"), flex: 0, basis: 540)));
    }

    /// <summary>A basis is a length like any other, written through <c>TokenCss.Px</c>: two decimals
    /// at most. The twin wrote it raw, so a basis of 540.125, or a float such as 540.12, minted a
    /// second class for the same style (#692); it now writes the same declarations.</summary>
    [Fact]
    public void AFractionalBasis_IsWrittenWithTheRuleEveryLengthUses()
    {
        StyleOf(new Flexible(new Text("t"), flex: 1, basis: 540.125f)).Should().Contain("flex: 1 1 540.13px");
        StyleOf(new Flexible(new Text("t"), flex: 1, basis: 540.12f)).Should().Contain("flex: 1 1 540.12px");
    }

    /// <summary>A negative weight, basis or shrink means nothing on any target (CSS drops the
    /// declaration whole), so it is refused where it is written, through the constructor and through
    /// an initializer, and never clamped into a number nobody wrote.</summary>
    [Fact]
    public void ANegativeNumber_IsRefused_AtEveryDoor()
    {
        Refused(() => new Flexible(new Text("t"), flex: -1), nameof(Flexible.Flex));
        Refused(() => new Flexible(new Text("t")) { Flex = -1 }, nameof(Flexible.Flex));
        Refused(() => Components.UI.Flexible(new Text("t"), flex: -1), nameof(Flexible.Flex));

        Refused(() => new Flexible(new Text("t"), basis: -20), nameof(Flexible.Basis));
        Refused(() => new Flexible(new Text("t")) { Basis = -20 }, nameof(Flexible.Basis));

        Refused(() => new Flexible(new Text("t"), shrink: -2), nameof(Flexible.Shrink));
        Refused(() => new Flexible(new Text("t")) { Shrink = -2 }, nameof(Flexible.Shrink));
    }

    /// <summary>A basis is a size: NaN read as "no basis" and an infinity would reach the browser as
    /// a declaration it drops, so neither is one.</summary>
    [Fact]
    public void ABasisThatIsNotAFiniteSize_IsRefused()
    {
        Refused(() => new Flexible(new Text("t"), basis: float.NaN), nameof(Flexible.Basis));
        Refused(() => new Flexible(new Text("t"), basis: float.PositiveInfinity), nameof(Flexible.Basis));
    }

    private static void Refused(Func<Flexible> build, string member) =>
        build.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be(member);
}
