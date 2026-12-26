using eQuantic.UI.Components;
using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The document's OUTLINE on the web (design system A9).
/// <para>
/// Before this the framework emitted no heading element anywhere — every title was a span with a
/// type class, so a page was one flat run of text. A screen reader could not jump by heading, and
/// a crawler read no structure. The gap was reported independently by the site's own session,
/// which is how it got found: nothing in the SDK's tests could see it, because a span renders.
/// </para>
/// </summary>
public class HeadingOutlineTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static HtmlNode Render(VisualNode node) => WebRealizer.Lower(node, Theme).Render();

    private static IEnumerable<HtmlNode> Walk(HtmlNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var descendant in Walk(child))
                yield return descendant;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void ALevelledTextIsTheRealHeadingElement(int level)
    {
        var tree = Render(new Text("Portfolio", TypeRole.Heading, headingLevel: level));

        Walk(tree).Should().Contain(n => n.Tag == $"h{level}");
    }

    [Fact]
    public void TextWithoutALevelStaysASpan()
    {
        // The default has to be the span, or every label in the library becomes a heading and the
        // outline is noise — which is worse for a screen reader than no outline at all.
        Walk(Render(new Text("Total", TypeRole.BodyL))).Should().NotContain(n => n.Tag.StartsWith('h'));
    }

    [Fact]
    public void TheLevelIsIndependentOfTheTypeScale()
    {
        // A section title can be the second level of the outline and visually smaller than a
        // number above it. Tying the level to the role would make every layout choice semantic.
        var small = Render(new Text("Revenue", TypeRole.LabelSmall, headingLevel: 2));
        var heading = Walk(small).Single(n => n.Tag == "h2");

        heading.Attributes["class"].Should().Contain("eq-type-labelsmall");
    }

    [Fact]
    public void ChoosingALevelCostsNothingOnScreen()
    {
        // The whole reason a designer can afford to mark up the outline: the same text at the same
        // role paints identically whether or not it is a heading. Only the TAG differs.
        var plain = Walk(Render(new Text("Portfolio", TypeRole.Heading))).Single(n => n.Tag == "span");
        var levelled = Walk(Render(new Text("Portfolio", TypeRole.Heading, headingLevel: 1))).Single(n => n.Tag == "h1");

        levelled.Attributes.Should().BeEquivalentTo(plain.Attributes);
    }

    [Fact]
    public void TheBrowsersOwnHeadingRulesAreCancelled()
    {
        // An h1 arrives with a UA margin and font size. The type role already owns both, so the
        // sheet zeroes them — otherwise marking up the outline would move the page.
        var css = ThemeStylesheet.Generate(Theme);

        // The WHOLE rule as one substring, selector included. Asserting the properties separately
        // passes on a sheet that lost the heading reset entirely, because `margin: 0` also appears
        // in the anchor scrim's rule — a test that cannot fail on the thing it names.
        //
        // `display` is in the list for the reason the others are not enough: a span is INLINE and
        // a heading is block, which in running text is a line break nobody asked for. Flex and
        // grid blockify their children, so it only shows where a Text sits in prose — exactly
        // where it used to be a span.
        css.Should().Contain(
            "h1, h2, h3, h4, h5, h6 { display: inline; margin: 0; font-size: inherit; "
            + "font-weight: inherit; line-height: inherit; }");
    }

    [Fact]
    public void MarkdownHeadingsAreRealHeadings()
    {
        // The place the outline matters most, and the only one that already knew the level: a
        // `##` has said "level two" since long before the framework could emit one.
        var tree = Render(new Markdown("# Title\n\n## Section\n\nBody text.\n"));

        Walk(tree).Should().Contain(n => n.Tag == "h1");
        Walk(tree).Should().Contain(n => n.Tag == "h2");
        // Prose is not a heading, or the rotor fills with the whole document.
        Walk(tree).Where(n => n.Tag.StartsWith('h')).Should().HaveCount(2);
    }

    /// <summary>
    /// Handoff block B3 AppBar, a11y: "title is the screen's level-1 Heading". The row was filed as
    /// inexpressible — there was no level slot anywhere — and stayed filed after A9 landed one,
    /// because the component was never asked again. It is asked here.
    /// <para>
    /// The heading is the TITLE, not the bar: an `h1` wrapping the leading button and the actions
    /// would name the whole chrome, and a reader jumping by heading would land on a row of icons.
    /// </para>
    /// </summary>
    [Fact]
    public void TheAppBarTitleIsTheScreensLevelOneHeading()
    {
        var tree = Render(new AppBar("Portfolio", leading: new IconButton(new Icon(Icons.ChevronLeft), "Back")));

        var headings = Walk(tree).Where(n => n.Tag.StartsWith('h')).ToArray();
        headings.Should().ContainSingle("a screen has one level-1, and the bar is what names it")
            .Which.Tag.Should().Be("h1");
        // The element IS the title and nothing else — the back button is beside it, not inside it.
        headings[0].Attributes.Should().NotContainKey("role");
        Walk(headings[0]).Should().NotContain(n => n.Tag == "button");
    }

    /// <summary>A bar over a part of the screen says its level (#2675), and says nothing else by it: the bar is drawn as
    /// the one that names the screen is, to the class.</summary>
    [Fact]
    public void AnAppBarOverAPartOfTheScreen_TakesItsOwnLevel_AndDrawsTheSame()
    {
        var name = Walk(Render(new AppBar("Message"))).ToArray();
        var part = Walk(Render(new AppBar("Message", headingLevel: 2))).ToArray();

        part.Select(node => node.Tag).Should().Equal(name.Select(node => node.Tag == "h1" ? "h2" : node.Tag));
        part.Select(node => node.Attributes.GetValueOrDefault("class")).Should()
            .Equal(name.Select(node => node.Attributes.GetValueOrDefault("class")));
        part.Should().ContainSingle(node => node.Tag == "h2");
    }

    /// <summary>A level a bar cannot have is refused where the app writes it, by the type it wrote, and not in the build of
    /// the bar, where the stack holds none of the app's code.</summary>
    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(7)]
    public void ABarsLevelOutsideTheSixIsRefused_WhereItIsWritten(int level)
    {
        Action[] doors =
        [
            () => _ = new AppBar("Inbox", headingLevel: level),
            () => _ = new SliverAppBar("Inbox", headingLevel: level),
            () => _ = new ListDetail(() => new Text("The list"), headingLevel: level),
        ];

        foreach (var door in doors)
            door.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("headingLevel");
    }

    [Fact]
    public void ALevelOutsideTheSixIsRefused_AtEveryDoor()
    {
        var seven = () => new Text("Nope", headingLevel: 7);
        seven.Should().Throw<ArgumentOutOfRangeException>();

        var negative = () => new Text("Nope", headingLevel: -1);
        negative.Should().Throw<ArgumentOutOfRangeException>();

        // The door a parameter check leaves open. An initializer assigns straight to the property,
        // so a guard that only sat on the constructor would let an `h7` through to the realizer.
        var initializer = () => new Text("Nope") { HeadingLevel = 7 };
        initializer.Should().Throw<ArgumentOutOfRangeException>();
    }
}
