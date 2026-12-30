using eQuantic.UI.Components;
using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The six wrappers that stand between a child and its flex parent — Pressable, Hoverable, Link,
/// Adjustable, Progress and LiveRegion — carry the child's WIDTH CONTRACT, not half of it.
/// <para>
/// Each takes `width: 100%` from a Fill child, because a wrapper that hugged would collapse the
/// child's own 100% against a shrink-to-fit box. None of them took the child's MAX-WIDTH, so a
/// card that fills up to a limit became a full-width wrapper holding a narrower block: the card
/// hugged the left edge and the row's `justify-content: center` had a full-width item to centre,
/// which is nothing to centre.
/// </para>
/// <para>
/// Reported from a real page, measured there (wrapper 1392px against a card capped at 980), and
/// reduced to the case below by the site's own session. The SSR suite could not have seen it: the
/// markup is correct on both sides, and only the browser resolves what it means.
/// </para>
/// </summary>
public class WrapperLayoutTransparencyTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static HtmlNode Render(VisualNode node) => WebRealizer.Lower(node, Theme).Render();

    /// <summary>A card that fills its row UP TO a limit — the shape every centred panel has.</summary>
    private static Box CappedCard() => new(new BoxStyle
    {
        Width = SizeValue.Fill,
        MaxWidth = 980,
        Height = SizeValue.Fill,
        Background = Theme.Surface,
    }, new Text("panel"));

    public static TheoryData<string, VisualNode> Wrappers() => new()
    {
        { "Pressable", new Pressable(CappedCard(), () => { }) },
        { "Hoverable", new Hoverable(CappedCard(), _ => { }) },
        { "Measured", new Measured(CappedCard(), _ => { }) },
        { "DropTarget", new DropTarget(CappedCard(), _ => { }) },
        { "ContextTarget", new ContextTarget(CappedCard(), _ => { }) },
        { "Listener", new Listener(CappedCard()) },
        { "RawGestureDetector", new RawGestureDetector(CappedCard(), []) },
        { "Focus", new Focus(CappedCard()) },
        { "FocusScope", new FocusScope(CappedCard()) },
        { "Sortable", new Sortable(CappedCard(), "list", _ => { }) },
        { "SortableItem", new SortableItem(CappedCard(), "item") },
        { "DropZone", new DropZone(CappedCard(), "zone", _ => { }) },
        { "DragItem", new DragItem(CappedCard(), "item") },
        { "Link", new Link("/somewhere", CappedCard()) },
        { "Adjustable", new Adjustable(CappedCard(), _ => { }) },
        { "Progress", new Progress(CappedCard()) },
        { "LiveRegion", new LiveRegion(CappedCard()) },
        { "Group", new Group(CappedCard()) { Label = "Shipping" } },
        // The third role-bearing host, and the one that forwarded NEITHER half (#241): its
        // block div took the container's width while the sheet inside kept its own.
        { "SheetSurface", new SheetSurface(CappedCard(), new SheetController()) },
    };

    [Theory]
    [MemberData(nameof(Wrappers))]
    public void AWrapperCarriesTheChildsCap_NotOnlyItsFill(string name, VisualNode wrapper)
    {
        var row = new Row(gap: 0) { Width = SizeValue.Fill, Main = MainAlign.Center };
        row.Add(wrapper);

        // The row's own element also says `width: 100%`, so the wrapper is taken by POSITION —
        // the row's single child — rather than by a style the parent happens to share.
        var lowered = Render(row).Children.Should().ContainSingle().Which;

        lowered.Attributes.GetValueOrDefault("style", "").Should().Contain("max-width: 980px",
            $"{name} stands in for its child in the row's layout, so it carries the whole width "
            + "contract — a wrapper that takes the fill and drops the cap is full width, and the "
            + "row has nothing left to centre");
    }

    [Theory]
    [MemberData(nameof(Wrappers))]
    public void AWrapperCarriesBothAxes(string name, VisualNode wrapper)
    {
        // Half a contract is its own divergence, and it bit twice in this PR from opposite sides:
        // the twin's Link was short a height, and this side's Adjustable was. A wrapper mirrors
        // the axes it stands in for, or the two targets lay the same tree out differently.
        var column = new Column(gap: 0) { Height = SizeValue.Fill };
        column.Add(wrapper);

        var lowered = Render(column).Children.Should().ContainSingle().Which;

        lowered.Attributes.GetValueOrDefault("style", "").Should().Contain("height: 100%",
            $"{name} stands in for a child that fills the cross axis");
    }

    /// <summary>
    /// BOTH walks reach a child THROUGH the wrappers that are not themselves in the sweep — which
    /// is the half the sweep above cannot see, because it puts one wrapper over a Fill child and
    /// never nests.
    /// <para>
    /// `Simulated`, `InFlow` and `InView` were in the TypeScript `fills` and not in the C# `Fills`.
    /// A missing arm does not throw: it answers `(false, false)`, which is exactly what a child
    /// that does not fill answers, so SSR served a hugging host while the hydrated runtime walked
    /// through and filled.
    /// <para>
    /// Then the FIX was half of one. Adding the three to `Fills` and not to `CapsAt` left the host
    /// taking the child's 100% and dropping its maximum — the same half-contract the Link had, now
    /// written down three times, and on a ROLE-BEARING host it announces a box wider than the bar
    /// it names. So this asserts both halves, and the cap is the half that came second.
    /// </para>
    /// </para>
    /// </summary>
    [Theory]
    [InlineData("Simulated")]
    [InlineData("InFlow")]
    [InlineData("InView")]
    [InlineData("Measured")]
    [InlineData("LabelPart")]
    [InlineData("DescriptionPart")]
    public void TheWholeWidthContractReachesThroughAWrapperTheSweepDoesNotList(string inner)
    {
        var fill = new Box(new BoxStyle { Width = SizeValue.Fill, MaxWidth = 320 }, new Text("x"));
        VisualNode wrapped = inner switch
        {
            "Simulated" => new Simulated(new SimulatedState(), fill),
            "InFlow" => new InFlow(fill),
            "Measured" => new Measured(fill, _ => { }),
            "InView" => new InView(fill, _ => { }),
            "LabelPart" => new LabelPart(fill),
            _ => new DescriptionPart(fill),
        };

        var row = new Row(gap: 0) { Width = SizeValue.Fill };
        row.Add(new Progress(wrapped));

        var lowered = Render(row).Children.Should().ContainSingle().Which;

        lowered.Attributes.GetValueOrDefault("style", "").Should().Contain("width: 100%",
            $"the Fill child is under a {inner}, and the progress host stands in for it — a walk "
            + "that stops at the wrapper reports (false, false), which is what a child that does "
            + "not fill reports, so the host hugs on the server and fills in the browser");

        lowered.Attributes.GetValueOrDefault("style", "").Should().Contain("max-width: 320px",
            $"and the CAP comes through the same {inner} — adding the arm to `Fills` and not to "
            + "`CapsAt` is the half-contract this repository has now written down three times: the "
            + "host takes the child's 100% and drops its maximum, so a role-bearing one announces "
            + "a box wider than the bar it names");
    }

    [Fact]
    public void AChildWithNoCapIsUntouched()
    {
        // The pass-through only mirrors what the child declared. A plain Fill child must not
        // acquire a limit it never had.
        var row = new Row(gap: 0) { Width = SizeValue.Fill };
        row.Add(new Pressable(new Box(new BoxStyle { Width = SizeValue.Fill }, new Text("x")), () => { }));

        var lowered = Render(row).Children.Should().ContainSingle().Which;

        lowered.Attributes.GetValueOrDefault("style", "").Should().Contain("width: 100%");
        lowered.Attributes.GetValueOrDefault("style", "").Should().NotContain("max-width");
    }

    /// <summary>
    /// A SafeArea carries its child's fill and cap on both axes, the insets inside the box it takes,
    /// as Photon measures it (the child's size, plus the insets around it). On the web it hugged:
    /// the Wallet's cards page stood at its content's width beside the dialog over it, its title
    /// bar's action in the middle of the window, and its rail stopped at the last destination.
    /// </summary>
    [Fact]
    public void ASafeAreaCarriesItsChildsWholeContract()
    {
        var column = new Column(gap: 0) { Height = SizeValue.Fill };
        column.Add(new SafeArea(CappedCard()));

        var style = Render(column).Children.Should().ContainSingle().Which.Attributes.GetValueOrDefault("style", "");

        style.Should().Contain("width: 100%").And.Contain("max-width: 980px").And.Contain("height: 100%");
        style.Should().Contain("box-sizing: border-box", "the insets go inside the 100%, not past it");
    }

    /// <summary>
    /// Through a COMPONENT, which is what a SafeArea usually holds (a rail, a page): only what the
    /// component built says whether it fills, so the area reads it off what its child lowered to.
    /// </summary>
    [Fact]
    public void ASafeAreaCarriesTheFillOfWhatAComponentBuilt()
    {
        var row = new Row(gap: 0) { Width = SizeValue.Fill, Height = SizeValue.Fill };
        row.Add(new SafeArea(new TallStrip(), SafeEdges.Start | SafeEdges.Bottom));

        var style = Render(row).Children.Should().ContainSingle().Which.Attributes.GetValueOrDefault("style", "");

        style.Should().Contain("height: 100%", "the strip the component builds fills the row's height");
        style.Should().NotContain("width: 100%", "and states its own width, which the area does not stretch");
    }

    /// <summary>
    /// What an app gives a focus to is a component more often than not, a field or a picker (#1900), and the fields that
    /// settle what was typed when they are left are drawn inside a Focus of their own: each stands in a row as wide as
    /// it stood before.
    /// </summary>
    [Fact]
    public void AFocusCarriesTheFillOfWhatAComponentBuilt()
    {
        static string InARow(VisualNode node)
        {
            var row = new Row(gap: 0) { Width = SizeValue.Fill, Height = SizeValue.Fill };
            row.Add(node);
            return Render(row).Children.Should().ContainSingle().Which.Attributes.GetValueOrDefault("style") ?? "";
        }

        VisualNode[] fields =
        [
            new Focus(new TextInput("", _ => { }, "Name")),
            new FocusScope(new TextInput("", _ => { }, "Name")),
            new NumberInput(1, _ => { }, "Quantity"),
            new MoneyInput(100, _ => { }, "Price", Currency.Euro),
        ];
        foreach (var field in fields)
            InARow(field).Should().Contain("width: 100%").And.Contain("min-width: 0", $"{field.GetType().Name} is a field, as wide as its row");

        InARow(new Focus(new TallStrip())).Should().Contain("height: 100%").And.NotContain("width: 100%",
            "the strip states its own width");
        InARow(new Focus(new Text("x"))).Should().NotContain("width: 100%").And.NotContain("height: 100%");
    }

    /// <summary>
    /// A field's shell is as tall as its container, which centres the field in a row, and that is no fill: in a corner of a
    /// stack a field stands in its corner, with a Focus around it or without, as Photon draws it. The Focus hands the shell
    /// the row's height and keeps the field's own as its least. TypeScript twin: <c>wrapper-width-contract.spec.ts</c>.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AFieldInACornerOfAStack_StandsInItsCorner(bool focused)
    {
        VisualNode Field()
        {
            var entry = new TextEntry("", null, "Name");
            return focused ? new Focus(entry) : entry;
        }

        var stack = new Primitives.Stack { Width = SizeValue.Fixed(300), Height = SizeValue.Fixed(400) };
        stack.Add(new Positioned(Field(), top: 8, start: 8));
        var corner = Render(stack).Children.Should().ContainSingle().Which.Attributes["style"];
        corner.Should().Contain("top: 8px").And.NotContain("bottom");

        var row = new Row(gap: 0) { Height = SizeValue.Fixed(80) };
        row.Add(Field());
        var held = Render(row).Children.Should().ContainSingle().Which;
        if (focused)
            held.Attributes["style"].Should().Contain("height: 100%").And.NotContain("min-height", "a column never shrinks it under its field");
        else held.Attributes["class"].Should().Be("eq-field");
    }

    private sealed class TallStrip : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Box(new BoxStyle { Width = 80, Height = SizeValue.Fill }, new Text("rail"));
    }

    /// <summary>
    /// Around an AdaptiveNode, which lowers to display:contents gates with every arm mounted: the area
    /// fills an axis when EVERY arm does, since the page's media rules show one at a time. The
    /// Wallet's page is that shape (a bar on a phone, a rail on a desktop), and its rail stopped at
    /// the last destination because the area around the two arms hugged.
    /// </summary>
    [Fact]
    public void ASafeAreaAroundAnAdaptiveNode_FillsWhereEveryArmFills()
    {
        static VisualNode Arm(bool fills) => new Column(gap: 0)
        {
            Width = SizeValue.Fill,
            Height = fills ? SizeValue.Fill : SizeValue.Hug,
        };

        var both = new Column(gap: 0) { Height = SizeValue.Fill };
        both.Add(new SafeArea(new AdaptiveNode(Arm(fills: true), Arm(fills: true)), SafeEdges.Top));
        var one = new Column(gap: 0) { Height = SizeValue.Fill };
        one.Add(new SafeArea(new AdaptiveNode(Arm(fills: true), Arm(fills: false)), SafeEdges.Top));

        Render(both).Children.Should().ContainSingle().Which.Attributes.GetValueOrDefault("style", "")
            .Should().Contain("height: 100%").And.Contain("width: 100%");
        Render(one).Children.Should().ContainSingle().Which.Attributes.GetValueOrDefault("style", "")
            .Should().NotContain("height: 100%", "an arm that hugs would stand in an area taller than it")
            .And.Contain("width: 100%");
    }

    /// <summary>
    /// A wrapper that reports rather than lays out lowers to one display:contents element around its
    /// child, which is no adaptive gate: the area reads the child itself through it, not the child's
    /// children. And a fill is the parent's extent, never more: the area carries the min size of 0
    /// that a filling row writes, so one long line cannot grow it.
    /// </summary>
    [Fact]
    public void ASafeAreaReadsThroughABoxlessWrapper_AndNeverGrowsPastItsParent()
    {
        var column = new Column(gap: 0) { Height = SizeValue.Fill };
        column.Add(new SafeArea(new InView(CappedCard(), _ => { })));

        var style = Render(column).Children.Should().ContainSingle().Which.Attributes.GetValueOrDefault("style", "");

        style.Should().Contain("width: 100%").And.Contain("height: 100%").And.Contain("max-width: 980px");
        style.Should().Contain("min-width: 0").And.Contain("min-height: 0");
    }

    [Fact]
    public void ASafeAreaAroundAChildThatHugs_HugsToo()
    {
        var row = new Row(gap: 0) { Width = SizeValue.Fill };
        row.Add(new SafeArea(new Text("x")));

        var style = Render(row).Children.Should().ContainSingle().Which.Attributes.GetValueOrDefault("style", "");

        style.Should().NotContain("width: 100%").And.NotContain("height: 100%").And.NotContain("box-sizing");
    }

    /// <summary>
    /// A <see cref="Pinned"/> is as tall as its content whatever it holds, so an anchor does not span the stack for it: one
    /// anchored at the bottom stood at the stack's top on the web and at its bottom on Photon (#2590; twin: flex-weight.spec.ts).
    /// </summary>
    [Fact]
    public void APinned_FillsNoHeight_SoItStandsAtTheEdgeItIsAnchoredTo()
    {
        var stack = new Stack { Height = 90 };
        stack.Add(new Positioned(new Pinned(new Box(new BoxStyle { Width = 30, Height = SizeValue.Fill })), start: 0, bottom: 10));

        Render(stack).Children.Should().ContainSingle().Which.Attributes.GetValueOrDefault("style", "")
            .Should().Contain("bottom: 10px").And.NotContain("top:");
    }

    /// <summary>
    /// The browser's `fills` walks every wrapper the vocabulary calls layout-transparent, the rule the
    /// C# `Fills` reads. It cannot read the rule, so its cases are compared to it here: a kind left
    /// out answers "does not fill", which is what a child that does not fill answers, and the served
    /// page and the hydrated one lay the same tree out differently, with nothing failing.
    /// </summary>
    [Fact]
    public void TheBrowsersFills_WalksEveryTransparentWrapper()
    {
        var lowering = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "eQuantic.UI.Runtime", "src", "shared", "lowering", "containers.ts"));
        var start = lowering.IndexOf("function fills(node: VisualNodeValue)", StringComparison.Ordinal);
        start.Should().BeGreaterThan(0, "lowering/containers.ts declares the browser's fills");
        var end = lowering.IndexOf("default:", start, StringComparison.Ordinal);
        var walked = System.Text.RegularExpressions.Regex.Matches(lowering[start..end], @"case '([A-Za-z]+)':")
            .Select(match => match.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);

        var transparent = typeof(SingleChildNode).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(SingleChildNode)) && !type.IsAbstract)
            .Select(type => (SingleChildNode)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(type))
            .Where(wrapper => wrapper.IsLayoutTransparent())
            .Select(wrapper => wrapper.NodeKind)
            .ToList();

        transparent.Should().NotBeEmpty();
        transparent.Where(kind => !walked.Contains(kind)).Should().BeEmpty(
            "every wrapper the vocabulary calls layout-transparent passes its child's fill through, on "
            + "the server and in the browser alike");
    }

    /// <summary>One of every node that states a width of its own, at <c>Fill</c>.</summary>
    private static readonly VisualNode[] FillingAcross =
    [
        new Box(new BoxStyle { Width = SizeValue.Fill }, new Text("x")),
        new Row(gap: 0) { Width = SizeValue.Fill },
        new Column(gap: 0) { Width = SizeValue.Fill },
        new Grid([GridTrack.Auto]) { Width = SizeValue.Fill },
        new Stack { Width = SizeValue.Fill },
        new ScrollView(new Text("x")) { Width = SizeValue.Fill },
        new TableViewport(new UniformTableSpans(1, 20), new UniformTableSpans(1, 60), new TableScroll()) { Width = SizeValue.Fill },
        new Drawing(new VectorDrawing(0, 0, 10, 10, [new VectorShape("M0 0 L10 0 L0 10 Z", VectorPaint.Solid(new Color(17, 24, 39, 255)))]), SizeValue.Fill),
        new Canvas(_ => { }, height: 40),
        new WebFrame(WebContent.Document("<p>x</p>"), "x"),
        new Image(new ImageSource("/x.png", 40, 20), width: SizeValue.Fill),
    ];

    /// <summary>
    /// What a wrapper stands in for is every node that can fill, not the ones a list remembered (#2938): a canvas, a web
    /// frame and a grid were in neither walk, so a control around a chart was as wide as the browser's own size for a
    /// picture, 300, and one around a grid as wide as its cells, where Photon gives both the width they are offered.
    /// </summary>
    [Fact]
    public void EveryNodeThatStatesAWidth_FillsAcrossThroughAControl()
    {
        var stating = typeof(VisualNode).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(VisualNode)) && !type.IsAbstract
                && type.GetProperty("Width")?.PropertyType == typeof(SizeValue));
        FillingAcross.Select(node => node.GetType()).Should().Contain(stating);

        var lowering = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "eQuantic.UI.Runtime", "src", "shared", "lowering", "containers.ts"));
        var start = lowering.IndexOf("function fills(node: VisualNodeValue)", StringComparison.Ordinal);
        var browsers = lowering[start..lowering.IndexOf("default:", start, StringComparison.Ordinal)];
        foreach (var node in FillingAcross)
        {
            Render(new Pressable(node, () => { }, label: "x")).Attributes.GetValueOrDefault("style", "")
                .Should().Contain("width: 100%", $"a control around a {node.NodeKind} takes the width it fills");
            browsers.Should().Contain($"case '{node.NodeKind}'", "the browser's twin walks the same nodes");
        }
    }

    /// <summary>
    /// A canvas, a frame and a grid pass on their width alone (#2938). In a line as tall as its tallest item a height of 100%
    /// is no height, and written on the control it kept the line from stretching it: beside a box 200 tall, a control around a
    /// canvas went from 200 to 150. CROSS-PIN with the TS twin (wrapper-width-contract.spec.ts).
    /// </summary>
    [Fact]
    public void AControlAroundAPictureOrAGrid_LeavesItsHeightToItsLine()
    {
        VisualNode[] tall =
        [
            new Canvas(_ => { }),
            new WebFrame(WebContent.Document("<p>x</p>"), "x"),
            new Grid([GridTrack.Auto]) { Width = SizeValue.Fill, Height = SizeValue.Fill },
        ];
        foreach (var node in tall)
            Render(new Pressable(node, () => { }, label: "x")).Attributes.GetValueOrDefault("style", "")
                .Should().Contain("width: 100%").And.NotContain("height: 100%", $"the line a control around a {node.NodeKind} stands in stretches it");
    }

    /// <summary>
    /// The browser's <c>isLayoutTransparent</c>, through which a <see cref="Flexible"/>'s slot reaches its child (#2590),
    /// names exactly the wrappers the vocabulary calls layout-transparent: one left out, or one too many, lays its child out
    /// in two sizes on the two sides of hydration.
    /// </summary>
    [Fact]
    public void TheBrowsersTransparency_IsTheVocabularys()
    {
        var transparent = typeof(SingleChildNode).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(SingleChildNode)) && !type.IsAbstract)
            .Select(type => (SingleChildNode)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(type))
            .Where(wrapper => wrapper.IsLayoutTransparent())
            .Select(wrapper => wrapper.NodeKind)
            .ToHashSet(StringComparer.Ordinal);

        // The second list is the first one's default: the wrappers a cap is read through as well.
        KindsNamedBy("export function isLayoutTransparent(node: VisualNodeValue)")
            .Union(KindsNamedBy("export function standsInForItsWidth(nodeKind: string | undefined)"))
            .Should().BeEquivalentTo(transparent);
    }

    /// <summary>
    /// The browser's <c>keptSize</c>, which decides whether a wrapper in a <see cref="Flexible"/>'s slot fills it, asks its
    /// size of every node type <see cref="DeclaredSize"/> asks, and of no other: the two would lay one pressable out in two
    /// sizes on the two sides of hydration.
    /// </summary>
    [Fact]
    public void TheBrowsersKeptSize_AsksEveryNodeThatDeclaresOne()
    {
        var source = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "eQuantic.UI.Primitives", "Nodes", "DeclaredSize.cs"));
        var arms = System.Text.RegularExpressions.Regex.Matches(source, @"^        ((?:[A-Z][A-Za-z]+(?: or )?)+)(?: [a-z]+)? =>", System.Text.RegularExpressions.RegexOptions.Multiline)
            .SelectMany(match => match.Groups[1].Value.Split(" or "))
            .ToHashSet(StringComparer.Ordinal);
        arms.Should().Contain(["Box", "FlexNode", "Drawing"], "the arms were read from the classifier's own source");

        // A builder, a custom layout and a Hero's picture fill, so they keep nothing and the browser has no case for them.
        var kept = typeof(VisualNode).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(VisualNode).IsAssignableFrom(type))
            .Where(type => arms.Contains(type.Name) || (arms.Contains(nameof(FlexNode)) && type.IsSubclassOf(typeof(FlexNode))))
            .Where(type => type != typeof(LayoutBuilder) && type != typeof(CustomMultiChildLayout) && type != typeof(CustomSingleChildLayout)
                && type != typeof(HeroPicture))
            .Select(type => ((VisualNode)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(type)).NodeKind)
            .ToHashSet(StringComparer.Ordinal);

        KindsNamedBy("function keptSize(node: VisualNodeValue)").Should().BeEquivalentTo(kept);
    }

    private static HashSet<string> KindsNamedBy(string function)
    {
        var slot = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "eQuantic.UI.Runtime", "src", "shared", "lowering", "slot.ts"));
        var start = slot.IndexOf(function, StringComparison.Ordinal);
        start.Should().BeGreaterThan(0, "lowering/slot.ts declares it");
        var end = slot.IndexOf("default:", start, StringComparison.Ordinal);
        return System.Text.RegularExpressions.Regex.Matches(slot[start..end], @"case '([A-Za-z]+)':")
            .Select(match => match.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "eQuantic.UI.sln")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("the repository root holds eQuantic.UI.sln");
    }
}
