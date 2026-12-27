using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A list row, an accordion section and a swipeable row's action take the developer's own content (#1615), on both
/// targets: the web's lowering through <see cref="ComponentTester"/>, and Photon's semantics and layout through
/// <see cref="PhotonHost"/>. Each is named by the words of its content, so a title that is a component of the app's own
/// still names it, and a title takes the look its component states.
/// </summary>
public class ListsTakeTheDevelopersContentTests
{
    /// <summary>An app's own component, whose words exist only once it is built.</summary>
    private sealed class Words(string words) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text(words, TypeRole.BodyM);
    }

    private static IReadOnlyList<SemanticNode> OnPhoton(VisualNode root)
    {
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        return host.Semantics();
    }

    private static IReadOnlyList<Announcement> OnTheWeb(VisualNode root)
    {
        using var tester = new ComponentTester(PhotonTheme.Instance);
        tester.Pump(root);
        return tester.Semantics;
    }

    [Fact]
    public void ARowWhoseTitleIsAComponent_IsNamedByItsTitleAndSubtitle_OnBothTargets()
    {
        var row = () => new ListItem(new Words("Inbox"), "3 new", onPressed: () => { });
        OnTheWeb(row()).Where(stop => stop.Role == SemanticRole.Button).Select(stop => stop.Name)
            .Should().Equal("Inbox 3 new");
        OnPhoton(row()).Where(stop => stop.Role == SemanticRole.Button).Select(stop => stop.Label)
            .Should().Equal("Inbox 3 new");
    }

    [Fact]
    public void AnAccordionHeaderWhoseTitleIsAComponent_IsNamedByIt_OnBothTargets()
    {
        var accordion = () => new Accordion([new AccordionItem(new Words("Shipping"))]);
        OnTheWeb(accordion()).Where(stop => stop.Role == SemanticRole.Button).Select(stop => stop.Name)
            .Should().Equal("Shipping");
        OnPhoton(accordion()).Where(stop => stop.Role == SemanticRole.Button).Select(stop => stop.Label)
            .Should().Equal("Shipping");
    }

    [Fact]
    public void ARevealedActionWhoseTitleIsAComponent_IsNamedByIt_OnBothTargets()
    {
        var swipeable = () => new SwipeableRow(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 60 }),
            new Words("Archive"), new Icon(Icons.Check), onAction: () => { });
        OnTheWeb(swipeable()).Where(stop => stop.Role == SemanticRole.Button).Select(stop => stop.Name)
            .Should().Contain("Archive");
        OnPhoton(swipeable()).Where(stop => stop.Role == SemanticRole.Button).Select(stop => stop.Label)
            .Should().Contain("Archive");
    }

    private static IEnumerable<LayoutNode> Walk(LayoutNode node) => node.Children.SelectMany(Walk).Prepend(node);

    /// <summary>The line height Photon lays out the one text of a tree that says <paramref name="words"/> at.</summary>
    private static float LineHeightOf(VisualNode root, string words, IAppTheme theme)
    {
        var laid = LayoutEngine.Layout(root, 800, 600, new LayoutContext(theme, ApproximateTextMeasurer.Instance));
        return Walk(laid).Single(node => node.Source is Text text && text.Content == words).Text!.LineHeight;
    }

    [Fact]
    public void ARowsTitleThatNamesNoLook_TakesTheRowsTitleLook()
    {
        // The slot's title line height, which no other text of the row or the theme uses, so the title reads it only
        // through the look the row states on the box around it.
        var theme = PhotonTheme.Instance.With(list: new ListTheme { TitleLineHeight = 27 });
        LineHeightOf(new ListItem("Inbox"), "Inbox", theme).Should().Be(27, "a string title draws as it always did");
        LineHeightOf(new ListItem(new Text("Inbox")), "Inbox", theme).Should().Be(27, "and so does a bare Text");
        LineHeightOf(new Text("Inbox"), "Inbox", theme).Should().NotBe(27, "outside the row it keeps its own, or the case proves nothing");
    }

    [Fact]
    public void ARowsTitleThatIsANodeOfItsOwn_IsDrawn_OnBothTargets()
    {
        VisualNode Row()
        {
            var title = new Row(gap: Space.S1);
            title.Add(new Text("Inbox"));
            title.Add(new Icon(Icons.Check));
            return new ListItem(title, "3 new");
        }

        var laid = LayoutEngine.Layout(Row(), 800, 600, new LayoutContext(PhotonTheme.Instance, ApproximateTextMeasurer.Instance));
        Walk(laid).Select(node => node.Source).OfType<Icon>().Should().ContainSingle("the icon the title holds is drawn");
        using var tester = new ComponentTester(PhotonTheme.Instance);
        tester.Pump(Row());
        (tester.Html.Split("<svg").Length - 1).Should().Be(1);
        tester.Html.Should().Contain(">Inbox<").And.Contain(">3 new<");
    }
}
