using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A <see cref="LabelPart"/> names a nameable by its words, and a <see cref="MergeSemantics"/> hides the words it reads, so
/// whichever is around the other, the nameable keeps its name, and a container the merge read whole is heard once, in the
/// merge (#2856). The browser's half is <c>merge-semantics.spec.ts</c>, and the component parity fixture holds the two to
/// one markup.
/// </summary>
public class AMergeAroundWhatNamesTests
{
    private static Text Words(string text) => new(text, TypeRole.BodyM);

    private static Row Line(params VisualNode[] children) => Holding(new Row(), children);

    private static Column Stacked(params VisualNode[] children) => Holding(new Column(), children);

    private static T Holding<T>(T parent, VisualNode[] children) where T : FlexNode
    {
        foreach (var child in children) parent.Add(child);
        return parent;
    }

    private static HtmlNode Lower(VisualNode node) => WebRealizer.Lower(node, PhotonTheme.Instance).Render();

    private static IEnumerable<HtmlNode> Walk(HtmlNode node) => node.Children.SelectMany(Walk).Prepend(node);

    private static HtmlNode WithRole(HtmlNode tree, string role) =>
        Walk(tree).Last(node => node.Attributes.TryGetValue("role", out var its) && its == role);

    /// <summary>The words an attribute's ids give an element, as a browser reads them: what is hidden inside an element an id
    /// points at is left out, unless the id points at the hidden element itself.</summary>
    private static string Heard(HtmlNode stop, HtmlNode tree, string attribute = "aria-labelledby")
    {
        var ids = (stop.Attributes.GetValueOrDefault(attribute) ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var words = ids.Select(id =>
        {
            var part = Walk(tree).Single(node => node.Attributes.GetValueOrDefault("id") == id);
            return Read(part, IsHidden(part));
        });
        return string.Join(' ', string.Join(' ', words).Split(' ', StringSplitOptions.RemoveEmptyEntries));

        static bool IsHidden(HtmlNode node) => node.Attributes.GetValueOrDefault("aria-hidden") == "true";

        static string Read(HtmlNode node, bool hidden) =>
            node.TextContent
            ?? (node.Attributes.GetValueOrDefault("aria-label") is { Length: > 0 } label
                ? label
                : string.Join(' ', node.Children.Where(child => hidden || !IsHidden(child)).Select(child => Read(child, hidden))));
    }

    private static VisualNode Container(string role, VisualNode content, string label = "") => role switch
    {
        "radiogroup" => new Adjustable(content, _ => { }, role: AdjustableRole.Radiogroup, label: label),
        "group" => new Group(content) { Label = label },
        _ => new LiveRegion(content) { Label = label },
    };

    /// <summary>The roles a reader meets in a tree: of no element that is hidden, nor inside one that is.</summary>
    private static List<string> Met(HtmlNode node) =>
        node.Attributes.GetValueOrDefault("aria-hidden") == "true"
            ? []
            : [.. new[] { node.Attributes.GetValueOrDefault("role") }.OfType<string>(), .. node.Children.SelectMany(Met)];

    public static TheoryData<string, int?> Containers => new()
    {
        { "radiogroup", null }, { "radiogroup", 2 }, { "group", null }, { "group", 2 }, { "status", null }, { "status", 2 },
    };

    private static (string Name, List<string> Met) HeardInAMerge(VisualNode container, int? level)
    {
        var tree = Lower(new MergeSemantics(Line(container, Words("Billing")), level));
        return (Heard(level is null ? tree : WithRole(tree, "heading"), tree), Met(tree));
    }

    [Theory]
    [MemberData(nameof(Containers))]
    public void AContainerAPartNames_IsHeardOnce_InTheMerge(string role, int? level)
    {
        var heard = HeardInAMerge(Container(role, Stacked(new LabelPart(Words("Plan")), Words("Monthly"))), level);

        heard.Name.Should().Be("Plan Monthly Billing");
        heard.Met.Should().Equal(level is null ? "group" : "heading");
    }

    [Theory]
    [MemberData(nameof(Containers))]
    public void AContainerItsAuthorNamed_IsHeardOnce_InTheMerge(string role, int? level)
    {
        var heard = HeardInAMerge(Container(role, Words("Monthly"), "Plan"), level);

        heard.Name.Should().Be("Plan Monthly Billing");
        heard.Met.Should().Equal(level is null ? "group" : "heading");
    }

    [Theory]
    [MemberData(nameof(Containers))]
    public void AContainerNamedTwice_IsNamedByItsPart_AndByItsLabelWhenThePartSaysNothing(string role, int? level)
    {
        VisualNode Named(VisualNode part) => Container(role, Stacked(new LabelPart(part), Words("Monthly")), "Settings");

        HeardInAMerge(Named(Words("Plan")), level).Name.Should().Be("Plan Monthly Billing");
        HeardInAMerge(Named(new ExcludeSemantics(Words("JD"))), level).Name.Should().Be("Settings Monthly Billing");
    }

    [Theory]
    [MemberData(nameof(Containers))]
    public void AContainerThatHoldsAControl_KeepsItsRoleAndItsName(string role, int? level)
    {
        var content = Stacked(new LabelPart(Words("Plan")), new Pressable(Words("Monthly"), () => { }));
        var tree = Lower(new MergeSemantics(Line(Container(role, content), Words("Billing")), level));

        Met(tree).Should().Contain(role, "hiding it would hide the control with it");
        Heard(WithRole(tree, role), tree).Should().Be("Plan");
    }

    [Fact]
    public void AControlThatIsNoStopOfTheMerge_KeepsTheNameItsPartGaveIt()
    {
        var weekly = new Pressable(new Row(), () => { }) { Role = PressableRole.Checkbox, Selected = true };
        var tree = Lower(new MergeSemantics(Stacked(
            new Pressable(Words("Send news"), () => { }), Stacked(weekly, new LabelPart(Words("Weekly"))))));

        Heard(WithRole(tree, "checkbox"), tree).Should().Be("Weekly");
    }

    [Fact]
    public void TheControlThatIsTheStopOfTheMerge_IsNamedByTheWordsOfItsPartOnce_InTheirPlace()
    {
        var accept = new Pressable(new Row(), () => { }) { Role = PressableRole.Checkbox, Selected = true };
        var tree = Lower(new MergeSemantics(Stacked(
            Line(accept, new LabelPart(Words("I accept"))), Words("the terms"))));

        Heard(WithRole(tree, "checkbox"), tree).Should().Be("I accept the terms");
    }

    [Fact]
    public void ADialog_IsNamedByATitleThatIsAMerge()
    {
        var title = new MergeSemantics(Line(Words("Rename"), Words("file")));
        var tree = Lower(new Overlay(Stacked(new LabelPart(title), Words("The name is shared."))));

        Heard(WithRole(tree, "dialog"), tree).Should().Be("Rename file");
    }

    [Fact]
    public void ADialog_IsNamedByATitleThatIsAHeading_AndByWhatStandsBesideIt()
    {
        var title = Line(new MergeSemantics(Words("Rename"), 2), new ExcludeSemantics(Words("JD")), Words("file"));
        var tree = Lower(new Overlay(Stacked(new LabelPart(title))));

        Heard(WithRole(tree, "dialog"), tree).Should().Be("Rename file");
    }

    [Fact]
    public void ADialog_IsNamedByATitleThatIsAMergeAroundANamedGroup_ByThatNameAlone_AsWithNoMerge()
    {
        var title = new MergeSemantics(Line(new Group(Line(Words("beta"))) { Label = "Acme" }, new Group(Words("cloud"))));
        var tree = Lower(new Overlay(Stacked(new LabelPart(title))));

        Heard(WithRole(tree, "dialog"), tree).Should().Be("Acme cloud");
    }

    [Fact]
    public void AGroup_IsNamedByAPartInsideAMerge_ByThePartAlone()
    {
        var tree = Lower(new Group(Stacked(
            new MergeSemantics(Line(Words("Your"), new LabelPart(Words("Plan")))), Words("Monthly"))));

        Heard(tree, tree).Should().Be("Plan");
    }

    [Fact]
    public void ADialog_IsDescribedByAMergeAsWell()
    {
        var note = new DescriptionPart(new MergeSemantics(Line(Words("It cannot"), Words("be undone"))));
        var tree = Lower(new Overlay(Stacked(new LabelPart(Words("Delete?")), note)));

        Heard(WithRole(tree, "dialog"), tree, "aria-describedby").Should().Be("It cannot be undone");
    }
}
