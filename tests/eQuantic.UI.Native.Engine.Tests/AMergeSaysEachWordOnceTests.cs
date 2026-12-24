using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using eQuantic.UI.Web;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A <see cref="MergeSemantics"/> says each word it holds once, where it stands (#2856): the parts that name and describe its
/// control, the runs of a text that link, a table's cells, an inner merge's words. And it says none of what stands over the
/// page. Read on Photon and in the markup the server writes, whose twin in the browser the component parity fixture holds.
/// </summary>
public class AMergeSaysEachWordOnceTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static Text Words(string text) => new(text, TypeRole.BodyM);

    private static Text Linking(string before, string link) =>
        new("", TypeRole.BodyM, spans: [new TextRun(before), new TextRun(link) { Destination = "/terms" }]);

    private static Text Linking(string link) => new("", TypeRole.BodyM, spans: [new TextRun(link) { Destination = "/terms" }]);

    private static Row Line(params VisualNode[] children)
    {
        var row = new Row(gap: 8);
        foreach (var child in children) row.Add(child);
        return row;
    }

    private static MergeSemantics Merged(params VisualNode[] children) => new(Line(children));

    private static Pressable Check(VisualNode? content = null) =>
        new(content ?? new Row(), () => { }) { Role = PressableRole.Checkbox, Selected = true };

    private static VisualNode Cells(params VisualNode[] cells) =>
        new TableView(new UniformTableSpans(cells.Length, 40), new UniformTableSpans(1, 300), (row, _) => cells[row])
        {
            Role = TableRole.Table, Width = SizeValue.Fixed(400), Height = SizeValue.Fixed(200),
        };

    private static string Said(object role, string? name, string? description) =>
        $"{role} \"{name}\"{(string.IsNullOrEmpty(description) ? "" : $" ({description})")}";

    private static List<string> OnPhoton(VisualNode root)
    {
        var host = new PhotonHost(root, Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        return [.. host.Semantics().Select(stop => Said(stop.Role, stop.Label, stop.Description))];
    }

    private static List<string> OnTheWeb(VisualNode root)
    {
        using var tester = new ComponentTester(Theme, width: 800);
        tester.Pump(root);
        return [.. tester.Semantics.Select(stop => Said(stop.Role, stop.Name, stop.Description))];
    }

    /// <summary>What a reader hears of each screen, the same on both targets.</summary>
    private static readonly Dictionary<string, (Func<VisualNode> Screen, string[] Heard)> Screens = new()
    {
        ["a setting with its name, what it does and its switch"] = (
            () => Merged(new LabelPart(Words("Wi-Fi")), new DescriptionPart(Words("Connects by itself")), Check()),
            ["Checkbox \"Wi-Fi Connects by itself\""]),
        ["a description outside the merge"] = (
            () => Line(new DescriptionPart(Words("Connects by itself")), Merged(Words("Wi-Fi"), Check())),
            ["StaticText \"Connects by itself\"", "Checkbox \"Wi-Fi\" (Connects by itself)"]),
        ["a description inside the control's own content"] = (
            () => Merged(Check(Line(Words("Wi-Fi"), new DescriptionPart(Words("fast")))), Words("home")),
            ["Checkbox \"Wi-Fi fast home\" (fast)"]),
        ["a setting inside another merge"] = (
            () => Merged(Merged(Words("Wi-Fi"), new DescriptionPart(Words("Connects by itself")), Check()), Words("home")),
            ["Checkbox \"Wi-Fi Connects by itself home\""]),
        ["a part between two merges"] = (
            () => Merged(Line(Merged(Check(Words("On")), Words("now")), new LabelPart(Words("Wi-Fi"))), Words("home")),
            ["Checkbox \"On now Wi-Fi home\""]),
        ["a control named by a part outside the merge, over words of its own"] = (
            () => Line(Merged(Check(Words("I accept")), Words("today")), new LabelPart(Words("the terms"))),
            ["Checkbox \"I accept today the terms\"", "StaticText \"the terms\""]),
        ["a control alone in a merge, named by a part outside it"] = (
            () => Line(Merged(Check(Words("I accept"))), new LabelPart(Words("the terms"))),
            ["Checkbox \"the terms\"", "StaticText \"the terms\""]),
        ["a control named by a part inside the merge, over words of its own"] = (
            () => Merged(Check(Words("I accept")), new LabelPart(Words("the terms"))),
            ["Checkbox \"the terms\""]),
        ["a control named by a part that says nothing"] = (
            () => Merged(Line(Check(Words("I accept")), new LabelPart(Words("  "))), Words("today")),
            ["Checkbox \"I accept today\""]),
        ["a part that holds a button"] = (
            () => Merged(Line(new LabelPart(new Pressable(Words("Terms"), () => { }) { Label = null }), Check()), Words("today")),
            ["Button \"Terms today\"", "Checkbox \"Terms\""]),
        ["a consent whose text links"] = (
            () => Merged(Line(Check(), new LabelPart(Linking("I accept the ", "terms"))), Words("today")),
            ["Checkbox \"I accept the terms today\"", "Link \"terms\""]),
        ["a text whose link is the merge's control"] = (
            () => Merged(Linking("Read the ", "terms"), Words("today")),
            ["Link \"Read the terms today\""]),
        ["a text whose link is the control of two merges"] = (
            () => Merged(Merged(Linking("Read the ", "terms")), Words("today")),
            ["Link \"Read the terms today\""]),
        ["a heading that holds a control, inside another merge"] = (
            () => Merged(new MergeSemantics(Line(Words("Backup"), new Pressable(Words("Now"), () => { })), 2), Words("today")),
            ["Button \"Backup Now today\""]),
        ["a setting named by a part that is a merge of its own, inside another"] = (
            () => Merged(Line(Merged(new LabelPart(Words("Wi-Fi"))), Check()), Words("home")),
            ["Checkbox \"Wi-Fi home\""]),
        ["a setting named by a part that a merge around both reads twice"] = (
            () => Merged(Merged(Line(new LabelPart(Words("Wi-Fi")), Words("at"))), Line(Words("home"), Check())),
            ["Checkbox \"Wi-Fi at home\""]),
        ["a button whose words are a merge of their own"] = (
            () => Merged(new Pressable(Merged(Words("Terms"), Words("of use")), () => { }), Words("today")),
            ["Button \"Terms of use today\""]),
        ["a merge with a control of its own, after another control"] = (
            () => Merged(new Pressable(Words("Go"), () => { }), Merged(Words("Monthly"), Check(Words("Paid")))),
            ["Button \"Go\"", "Checkbox \"Monthly Paid\""]),
        ["a dialog titled by a merge around a named group"] = (
            () => new Overlay(new LabelPart(Merged(new Group(Words("beta")) { Label = "Acme" }, Words("cloud")))),
            ["Dialog \"Acme cloud\"", "Group \"Acme beta cloud\""]),
        ["a group with a blank part over its label"] = (
            () => Merged(new Group(Line(new LabelPart(Words("  ")), Words("Monthly"))) { Label = "Plan" }),
            ["Group \"Plan Monthly\""]),
        ["a table whose cell holds a group a part names"] = (
            () => Merged(Cells(new Group(Line(new LabelPart(Words("Plan")), Words("Monthly"))), Words("Total")), Words("today")),
            ["Group \"Plan Monthly Total today\""]),
        ["a table in a table's cell, whose cell holds a heading"] = (
            () => Merged(Cells(Cells(new MergeSemantics(Words("Plan"), 3), Words("Monthly"))), Words("today")),
            ["Group \"Plan Monthly today\""]),
        ["a table whose cell holds a heading"] = (
            () => Merged(Cells(new MergeSemantics(Words("Plan"), 3), Words("Monthly")), Words("today")),
            ["Group \"Plan Monthly today\""]),
        ["a merge in the part that names a second control"] = (
            () => Merged(new Pressable(Words("Go"), () => { }), Line(
                new LabelPart(Line(Words("Plan"), Merged(Words("beta")), Line(Words("cloud"), new Icon(Icons.Heart)))),
                Check())),
            ["Button \"Go Plan beta cloud\"", "Checkbox \"Plan beta cloud\""]),
        ["a consent whose text is a link and nothing else"] = (
            () => Merged(Line(Check(), new LabelPart(Linking("terms"))), Words("today")),
            ["Checkbox \"terms today\"", "Link \"terms\""]),
        ["a control before the part that names it, which holds a button"] = (
            () => Merged(Check(), new LabelPart(Line(Words("I accept"), new Pressable(Words("Terms"), () => { })))),
            ["Checkbox \"Terms I accept\"", "Button \"Terms\""]),
        ["a dialog written inside the merge"] = (
            () => Merged(Words("Backup"), new Overlay(Line(Words("Copying"), new Pressable(Words("Close"), () => { })), label: "Copy")),
            ["Group \"Backup\"", "Dialog \"Copy\"", "StaticText \"Copying\"", "Button \"Close\""]),
        ["a dialog written inside a group of the merge"] = (
            () => Line(new MergeSemantics(Line(Words("Backup"), new Overlay(Words("Copying"), label: "Copy")), 2)),
            ["StaticText \"Backup\"", "Dialog \"Copy\"", "StaticText \"Copying\""]),
        ["a heading that is a merge, inside another"] = (
            () => Merged(new MergeSemantics(Words("Backup"), 1), Words("today")),
            ["Group \"Backup today\""]),
    };

    public static TheoryData<string> Names => [.. Screens.Keys];

    [Theory]
    [MemberData(nameof(Names))]
    public void OnPhoton_EachWordIsHeardOnce(string screen) => OnPhoton(Screens[screen].Screen()).Should().Equal(Screens[screen].Heard);

    [Theory]
    [MemberData(nameof(Names))]
    public void OnTheWeb_EachWordIsHeardOnce(string screen) => OnTheWeb(Screens[screen].Screen()).Should().Equal(Screens[screen].Heard);

    /// <summary>What names and what describes is a list of ids, so an id written twice says other words than the screen's,
    /// and one no element has says none.</summary>
    [Theory]
    [MemberData(nameof(Names))]
    public void OnTheWeb_EachIdIsWrittenOnce_AndEachOneListedIsThere(string screen) => EachIdIsWrittenOnce(Screens[screen].Screen());

    private static void EachIdIsWrittenOnce(VisualNode root)
    {
        using var tester = new ComponentTester(Theme, width: 800);
        tester.Pump(root);
        var elements = Elements(tester.Root).ToList();
        var written = elements.Select(element => element.Attributes.GetValueOrDefault("id")).Where(id => id is { Length: > 0 }).ToList();

        written.Should().OnlyHaveUniqueItems();
        elements.SelectMany(element => new[] { "aria-labelledby", "aria-describedby" }
                .SelectMany(list => element.Attributes.GetValueOrDefault(list)?.Split(' ') ?? []))
            .Should().BeSubsetOf(written);

        static IEnumerable<HtmlNode> Elements(HtmlNode node) => [node, .. node.Children.SelectMany(Elements)];
    }

    /// <summary>A table keeps its role on the web when it holds the merge's control, and the cell that names the control says
    /// its words in the merged name alone.</summary>
    [Fact]
    public void ATableThatHoldsTheControl_KeepsItsRolesOnTheWeb_AndTheFieldSaysItsLabelOnce()
    {
        static VisualNode Screen() => Merged(Cells(
            Line(new LabelPart(Words("Mail")), new TextEntry("", _ => { })), Words("required")));

        OnPhoton(Screen()).Should().Equal("TextField \"Mail required\"");
        OnTheWeb(Screen()).Should().HaveCount(3).And.Contain("TextField \"Mail required\"")
            .And.Contain(stop => stop.StartsWith("Table")).And.Contain(stop => stop.StartsWith("Cell"));
    }

    /// <summary>A part that is a control alone says none of its words where it stands, so the group it names says the name
    /// its author gave it, or the merge would drop it.</summary>
    [Fact]
    public void AGroupNamedByAControlAlone_SaysItsOwnNameInTheMerge()
    {
        static VisualNode Screen() =>
            Merged(new Group(new LabelPart(new Pressable(Words("Monthly"), () => { }))) { Label = "Plan" }, Words("today"));

        OnPhoton(Screen()).Should().Equal("Button \"Plan Monthly today\"");
        OnTheWeb(Screen()).Should().Equal("Group \"Monthly\"", "Button \"Plan Monthly today\"");
    }

    /// <summary>The same where the button's own words are a merge, which hides them: they are the button's, and name no
    /// group.</summary>
    [Fact]
    public void AGroupNamedByAButtonWhoseWordsAreAMerge_SaysItsOwnNameInTheMerge()
    {
        static VisualNode Screen() => Merged(
            new Group(new LabelPart(new Pressable(Merged(Words("Monthly")), () => { }))) { Label = "Plan" }, Words("today"));

        OnPhoton(Screen()).Should().Equal("Button \"Plan Monthly today\"");
        OnTheWeb(Screen()).Should().Equal("Group \"Monthly\"", "Button \"Plan Monthly today\"");
    }

    /// <summary>A part says a group its author named by that name alone, and none of the controls in it, as it does outside a
    /// merge, whether the control the part names is the merge's stop or not.</summary>
    [Fact]
    public void AControlNamedByAPartAroundANamedGroup_SaysTheGroupByItsNameAlone()
    {
        static VisualNode Part() => new LabelPart(
            Line(Merged(Words("Backup")), new Group(Line(Words("Monthly"), new Pressable(Words("Change"), () => { }))) { Label = "Plan" }));
        static VisualNode First() => Merged(Line(Check(), Part()));
        static VisualNode Last() => Merged(Line(Part(), Check()));

        OnPhoton(First()).Should().Equal("Checkbox \"Backup Plan Monthly\"", "Button \"Change\"");
        OnTheWeb(First()).Should().Equal("Checkbox \"Backup Plan Monthly\"", "Group \"Plan\"", "Button \"Change\"");
        OnPhoton(Last()).Should().Equal("Button \"Backup Plan Monthly Change\"", "Checkbox \"Backup Plan\"");
        OnTheWeb(Last()).Should().Equal("Group \"Plan\"", "Button \"Backup Plan Monthly Change\"", "Checkbox \"Backup Plan\"");
    }

    /// <summary>A link in a part its author named is no stop a reader reaches, on either target, so the merge is a group and none
    /// of its words is left on the link. The part stays in the page on the web, where the keyboard still reaches the link.</summary>
    [Fact]
    public void ALinkInsideAPartItsAuthorNamed_IsNotTheMergesControl()
    {
        static VisualNode Screen() => Merged(new Semantics(new Link("/", Words("logo"))) { Label = "Acme" }, Words("Open"));

        OnPhoton(Screen()).Should().Equal("Group \"Acme Open\"");
        OnTheWeb(Screen()).Should().Equal("Group \"Acme Open\"", "Image \"Acme\"");
    }

    /// <summary>Two controls in a merge: the one that is no stop of it keeps its own name and its own description.</summary>
    [Fact]
    public void AControlThatIsNoStopOfTheMerge_KeepsItsDescription()
    {
        static VisualNode Screen() => Merged(
            new Pressable(Words("Send"), () => { }),
            Line(Check(Words("Weekly")), new DescriptionPart(Words("each Monday"))));

        string[] heard = ["Button \"Send each Monday\"", "Checkbox \"Weekly\" (each Monday)"];
        OnPhoton(Screen()).Should().Equal(heard);
        OnTheWeb(Screen()).Should().Equal(heard);
    }

    /// <summary>A merge inside another, after the control the other is heard as: it is the stop its own control makes, with the
    /// name of the group that holds that control, and the other merge says none of it.</summary>
    [Fact]
    public void AMergeThatIsAControlOfItsOwn_GivesNothingToTheMergeAroundIt()
    {
        static VisualNode Screen() => Merged(
            new Pressable(Words("Go"), () => { }),
            Merged(new Group(Line(Words("Monthly"), Check(Words("Paid")))) { Label = "Plan" }));

        OnPhoton(Screen()).Should().Equal("Button \"Go\"", "Checkbox \"Plan Monthly Paid\"");
        OnTheWeb(Screen()).Should().Equal("Button \"Go\"", "Group \"Plan\"", "Checkbox \"Plan Monthly Paid\"");
    }

    /// <summary>A part that holds a merge numbers its words for the group it names, and again for the merge around them both,
    /// which reads a row of it: the second time takes no number the first gave.</summary>
    [Fact]
    public void APartWhoseWordsAreNumberedTwice_WritesEachIdOnce()
    {
        static VisualNode Screen() => Merged(Words("Account"), new Group(Line(
            new LabelPart(Line(Words("Plan"), Merged(Words("beta")), Line(Words("cloud"), new Box(new BoxStyle { Width = 8, Height = 8 })))),
            new Pressable(Words("Change"), () => { }))));

        EachIdIsWrittenOnce(Screen());
        OnPhoton(Screen()).Should().Equal("Button \"Account Plan beta cloud Change\"");
        OnTheWeb(Screen()).Should().Equal("Group \"Plan beta cloud\"", "Button \"Account Plan beta cloud Change\"");
    }
}
