using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The list-detail pane on PHOTON — the half that proves the component is write-once rather than a
/// web layout with a native excuse. The web emits both shapes and lets media queries pick; here the
/// engine lays out exactly one, so the same source has to answer the window's real width.
/// </summary>
public class ListDetailTests
{
    private static VisualNode Inbox() => new ScrollView(new Column(gap: 0)
    {
        new ListItem("First message", "Someone", onPressed: () => { }),
        new ListItem("Second message", "Someone else", onPressed: () => { }),
    });

    private static IReadOnlyList<string> TextsAt(VisualNode root, float width, float height = 700)
    {
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, width, height);
        var frame = host.RenderFrame(new DisplayListBuilder());
        var texts = new List<string>();
        Gather(frame.Root, texts);
        return texts;

        static void Gather(LayoutNode node, List<string> texts)
        {
            if (node.Source is Text { Content.Length: > 0 } text) texts.Add(text.Content);
            foreach (var child in node.Children) Gather(child, texts);
        }
    }

    /// <summary>A phone shows ONE pane. Nothing chosen means the list is the screen.</summary>
    [Fact]
    public void OnAPhone_TheListIsTheScreenUntilSomethingIsChosen()
    {
        var texts = TextsAt(new ListDetail(Inbox, listTitle: () => "Inbox"), width: 390);

        texts.Should().Contain("Inbox").And.Contain("First message");
        texts.Should().NotContain(SdkStrings.NothingSelected,
            "the empty state belongs to the WIDE right pane, which a phone does not have");
    }

    /// <summary>And once something is chosen it REPLACES the list — the pane swap a phone needs and
    /// a tablet must not do.</summary>
    [Fact]
    public void OnAPhone_TheDetailReplacesTheList()
    {
        var texts = TextsAt(new ListDetail(Inbox, () => new Text("The message body"), onBack: () => { },
            title: () => "Message detail", listTitle: () => "Inbox"), width: 390);

        texts.Should().Contain("The message body").And.Contain("Message detail");
        texts.Should().NotContain("First message", "the list is not on screen beside it");
    }

    /// <summary>A tablet shows BOTH, from the same component and the same call.</summary>
    [Fact]
    public void OnATablet_BothPanesAreOnScreen()
    {
        var texts = TextsAt(new ListDetail(Inbox, () => new Text("The message body"),
            title: () => "Message detail", listTitle: () => "Inbox"), width: 1100);

        texts.Should().Contain("First message", "the list keeps its pane")
            .And.Contain("The message body", "and the detail has its own");
    }

    /// <summary>A title says what its pane's builder just found (#2675): the bar over the pane on screen names the very
    /// build of the pane under it, at both widths. With the title built first it named the build before.</summary>
    [Theory]
    [InlineData(390, false)]
    [InlineData(1100, false)]
    [InlineData(390, true)]
    [InlineData(1100, true)]
    public void ATitleReadsWhatItsPaneJustFound(float width, bool chosen)
    {
        var (lists, details) = (0, 0);
        var texts = TextsAt(new ListDetail(() => new Text($"list {++lists}"),
            chosen ? () => new Text($"detail {++details}") : null, onBack: () => { },
            listTitle: () => $"over list {lists}", title: () => $"over detail {details}"), width);

        var panes = texts.Where(text => text.StartsWith("list ") || text.StartsWith("detail ")).ToList();
        panes.Should().HaveCount(chosen && width > 840 ? 2 : 1);
        texts.Should().Contain(panes.Select(pane => $"over {pane}"));
    }

    /// <summary>Wide with nothing chosen still shows a designed screen rather than a blank half.</summary>
    [Fact]
    public void OnATablet_NothingChosenShowsTheEmptyState()
    {
        var texts = TextsAt(new ListDetail(Inbox, listTitle: () => "Inbox"), width: 1100);

        texts.Should().Contain("First message").And.Contain(SdkStrings.NothingSelected);
    }

    /// <summary>
    /// The pane the engine lays out follows the WINDOW, with no listener and no state: the same node
    /// answers differently either side of the threshold, which is the whole claim.
    /// </summary>
    [Theory]
    [InlineData(600, false)]
    [InlineData(839, false)]
    [InlineData(840, true)]
    public void TheThresholdIsTheSpecsExpandedClass(float width, bool twoPanes)
    {
        var texts = TextsAt(new ListDetail(Inbox, () => new Text("The message body"),
            title: () => "Message detail"), width);

        texts.Contains("First message").Should().Be(twoPanes);
        texts.Should().Contain("The message body", "the detail is on screen at every width here");
    }

    /// <summary>The list pane's rows still say WHICH one is current — on a wide window the highlight
    /// is the only thing that says it, so the semantics tree has to carry it.</summary>
    [Fact]
    public void TheChosenRowIsCurrentInTheSemanticsTree()
    {
        static VisualNode List() => new ScrollView(new Column(gap: 0)
        {
            new ListItem("First message", onPressed: () => { }, selected: true),
            new ListItem("Second message", onPressed: () => { }),
        });
        var host = new PhotonHost(new ListDetail(List, () => new Text("Body")), PhotonTheme.Instance,
            TestSettings.Light, 1100, 700);
        host.RenderFrame(new DisplayListBuilder());

        host.Semantics().Where(node => node.Current).Should().ContainSingle()
            .Which.Label.Should().Be("First message");
    }

    /// <summary>
    /// The titles are builders, like the panes (#2086, extending #366): the component calls a title's builder once
    /// for each shape that shows its bar, and Photon mounts only the title of the shape the width lays out, once. A
    /// title built once and handed to both shapes is one call, and this fails on it.
    /// </summary>
    [Theory]
    [InlineData(390)]
    [InlineData(1100)]
    public void EachShapeBuildsItsOwnTitle_AndPhotonMountsTheLaidOutOne_Once(float width)
    {
        var titles = new List<Probe>();

        VisualNode NewTitle()
        {
            var probe = new Probe("Inbox");
            titles.Add(probe);
            return probe;
        }

        var texts = TextsAt(new ListDetail(Inbox, listTitle: NewTitle), width);

        texts.Should().Contain("Inbox");
        titles.Should().HaveCount(2, "nothing is chosen, so both shapes show the list's bar, and each builds its title");
        titles.Count(probe => probe.Builds == 1).Should().Be(1, "Photon lays out the one shape the width calls for");
        titles.Should().OnlyContain(probe => probe.Builds <= 1, "no title is mounted twice");
    }

    /// <summary>A title of the app's own, a glyph beside the words, is the bar's title and the screen's one
    /// level-1 heading, named by its words.</summary>
    [Fact]
    public void ATitleOfTheAppsOwn_IsTheScreensOneHeading()
    {
        var host = new PhotonHost(new ListDetail(Inbox,
            listTitle: () => new Row(gap: Space.S1) { new Icon(Icons.Mail), new Text("Inbox") }),
            PhotonTheme.Instance, TestSettings.Light, 390, 700);
        host.RenderFrame(new DisplayListBuilder());

        var heading = host.Semantics().Where(node => node.HeadingLevel > 0).Should().ContainSingle().Subject;
        (heading.Role, heading.Label, heading.HeadingLevel).Should().Be((SemanticRole.StaticText, "Inbox", 1));
    }

    /// <summary>A string still reads through the builder, and the bar makes it the screen's one heading, as it
    /// makes any title.</summary>
    [Fact]
    public void AStringTitle_ThroughItsBuilder_IsTheScreensOneHeading()
    {
        var host = new PhotonHost(new ListDetail(Inbox, listTitle: () => "Inbox"),
            PhotonTheme.Instance, TestSettings.Light, 390, 700);
        host.RenderFrame(new DisplayListBuilder());

        var heading = host.Semantics().Where(node => node.HeadingLevel > 0).Should().ContainSingle().Subject;
        (heading.Role, heading.Label, heading.HeadingLevel).Should().Be((SemanticRole.StaticText, "Inbox", 1));
    }

    /// <summary>A builder that returns nothing draws no bar, as a null title did: <c>() =&gt; open?.Subject</c> for an
    /// item with no subject reaches the pane as a null node, and a bar around nothing is an empty heading.</summary>
    [Theory]
    [InlineData(390)]
    [InlineData(1100)]
    public void ATitleBuilderThatReturnsNothing_DrawsNoBar(int width)
    {
        string? subject = null;
        var host = new PhotonHost(new ListDetail(Inbox, listTitle: () => subject),
            PhotonTheme.Instance, TestSettings.Light, width, 700);
        host.RenderFrame(new DisplayListBuilder());

        host.Semantics().Where(node => node.HeadingLevel > 0).Should().BeEmpty("the shape has no title to head it with");
    }

    /// <summary>
    /// A screen has ONE level-1 heading, and a wide window has both bars on it (#2675): each was a level 1, so a reader
    /// heard two names for one screen. The list's names it and the detail's is one level under, since what is open belongs
    /// to the list beside it. A phone shows one pane, so its title is the name; so is the detail's where the list has none.
    /// </summary>
    [Theory]
    [InlineData(390, "Inbox", 1, "Message detail 1")]
    [InlineData(1100, "Inbox", 1, "Inbox 1, Message detail 2")]
    [InlineData(1100, null, 1, "Message detail 1")]
    [InlineData(1100, "", 1, "Message detail 1")]
    [InlineData(1100, " ", 1, "Message detail 1")]
    [InlineData(390, "Inbox", 2, "Message detail 2")]
    [InlineData(1100, "Inbox", 2, "Inbox 2, Message detail 3")]
    [InlineData(1100, null, 2, "Message detail 2")]
    [InlineData(1100, "Inbox", 6, "Inbox 6, Message detail 6")]
    public void OneTitleNamesTheScreen_AndTheOtherIsUnderIt(int width, string? listTitle, int level, string expected)
    {
        var host = new PhotonHost(new ListDetail(Inbox, () => new Text("The message body"), onBack: () => { },
                listTitle: () => listTitle, title: () => "Message detail", headingLevel: level),
            PhotonTheme.Instance, TestSettings.Light, width, 700);
        host.RenderFrame(new DisplayListBuilder());

        string.Join(", ", host.Semantics().Where(node => node.HeadingLevel > 0).Select(node => $"{node.Label} {node.HeadingLevel}"))
            .Should().Be(expected);
    }

    private sealed class Probe(string marker) : StatefulComponent
    {
        public int Builds { get; private set; }

        public override VisualNode Build(ComponentContext context)
        {
            Builds++;
            return new Text(marker, TypeRole.BodyM);
        }
    }
}
