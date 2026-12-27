using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A theme over part of a screen states its own spacing scale, and the web resolves a step against the NEAREST one
/// (#2448): the server writes a space scope on the child's own element, the marker and the ten <c>--eq-space-*</c>
/// variables as atomic classes, where the scale differs from the one in effect, and nothing where it is the same. A step is
/// written as <c>var(--eq-space-s4)</c>, so the browser's cascade resolves it where the scope puts it. Every case runs twice,
/// drawn once with no frame and in a frame of a live tree, as the faces' do.
/// </summary>
public class SubtreeThemeSpacingTests
{
    private static readonly IAppTheme App = PhotonTheme.Instance;
    private static readonly IAppTheme Six = App.With(spacing: SpaceScale.OnGrid(6));
    private static readonly IAppTheme Eight = App.With(spacing: SpaceScale.OnGrid(8));

    private static readonly SpaceStep[] Rungs = Enum.GetValues<SpaceStep>().Where(step => step != SpaceStep.None).ToArray();

    private static Column Section() => Column(new Text("a"), new Text("b"));

    /// <summary>The atomic class of one space variable's declaration under <paramref name="scale"/>, as both producers hash it.</summary>
    private static string Variable(SpaceStep step, SpaceScale scale) =>
        StyleAtomizer.AtomicClass(StyleAtomizer.HashState($"{TokenCss.SpaceVariable(step)}:{TokenCss.SpaceRung(scale.Of(step))}"), probe: 0);

    private static string[] ScopeOf(SpaceScale scale) =>
        ["eq-space-scope", .. Rungs.Select(step => Variable(step, scale))];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASectionOnAnotherGrid_WritesTheTenVariablesOnItsChildsOwnElement(bool framed)
    {
        var (scoped, css) = Lower(new Theme(Six, Section()), framed);
        var (bare, _) = Lower(Section(), framed);

        var classes = Classes(scoped);
        classes.Should().Contain(ScopeOf(SpaceScale.OnGrid(6)));
        css.Should().Contain($".{Variable(SpaceStep.S4, SpaceScale.OnGrid(6))}{{--eq-space-s4:24px}}");
        // No element was added: the scope is the column's own element, with the column's own classes and children.
        scoped.Tag.Should().Be(bare.Tag);
        classes.Except(ScopeOf(SpaceScale.OnGrid(6))).Should().Equal(Classes(bare));
        HtmlRenderer.RenderNode(Children(scoped)).Should().Be(HtmlRenderer.RenderNode(Children(bare)));
        scoped.Attributes.Should().NotContainKey("style", "the variables are atomic classes, never an inline tail");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASectionWhoseScaleIsTheOneInEffect_WritesNotAByteMore(bool framed)
    {
        var same = App.With(spacing: SpaceScale.OnGrid(4));

        var (scoped, css) = Lower(new Theme(same, Section()), framed);
        var (bare, bareCss) = Lower(Section(), framed);

        HtmlRenderer.RenderNode(scoped).Should().Be(HtmlRenderer.RenderNode(bare));
        css.Should().Be(bareCss);
    }

    /// <summary>
    /// The case the feature is about, and the likeliest wrong fix's: the SIBLING outside the section keeps the page's scale.
    /// Resolved through the root theme the section would write nothing, and resolved through the section's the sibling would
    /// carry the scope too.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheSiblingOutsideTheSection_KeepsThePagesScale(bool framed)
    {
        var (page, _) = Lower(Column(new Theme(Six, Section()), Section()), framed);

        var (inside, outside) = (page.Children[0], page.Children[1]);
        Classes(inside).Should().Contain(ScopeOf(SpaceScale.OnGrid(6)));
        Classes(outside).Should().NotContain("eq-space-scope");
        Classes(outside).Should().NotContain(Variable(SpaceStep.S4, SpaceScale.OnGrid(6)));
        Classes(page).Should().NotContain("eq-space-scope", "the page itself stands in the app's scale");
    }

    /// <summary>
    /// The page is on another grid, and a section goes back to the default one: the section writes the default's variables,
    /// which nothing would if the scale were resolved through the root theme.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASectionGoingBackToTheDefaultGrid_InsideASectionOnAnother_WritesTheDefaultsBack(bool framed)
    {
        var (page, _) = Lower(new Theme(Six, Column(new Theme(App, Section()), new Text("after"))), framed);

        var (inner, after) = (page.Children[0], page.Children[1]);
        Classes(page).Should().Contain(ScopeOf(SpaceScale.OnGrid(6)));
        Classes(inner).Should().Contain(ScopeOf(SpaceScale.Default), "the section differs from the grid in effect, which is the page section's");
        Classes(inner).Should().NotContain(Variable(SpaceStep.S4, SpaceScale.OnGrid(6)));
        Classes(after).Should().NotContain("eq-space-scope", "after the inner section the page section's grid is in effect again");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASectionNamingTheScaleInEffect_InsideAnotherSection_WritesNothing(bool framed)
    {
        var (page, _) = Lower(new Theme(Six, Column(new Theme(Six, Section()), new Text("after"))), framed);

        Classes(page.Children[0]).Should().NotContain("eq-space-scope");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NestedSections_OnOneElement_LetTheNearestWin_WithOneClassPerVariable(bool framed)
    {
        var (scoped, _) = Lower(new Theme(Six, new Theme(Eight, new Text("Pricing"))), framed);

        var classes = Classes(scoped);
        classes.Should().Contain(ScopeOf(SpaceScale.OnGrid(8)));
        classes.Should().NotContain(Variable(SpaceStep.S4, SpaceScale.OnGrid(6)));
        classes.Count(name => name == "eq-space-scope").Should().Be(1);
    }

    /// <summary>A section whose faces and scale both differ writes the face scope's marker after the space scope's: the twin does too.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASectionOfOtherFacesAndAnotherScale_WritesBothScopes_SpaceFirst(bool framed)
    {
        var both = new SubtreeFacesTheme(Six, SubtreeFacesTheme.Fraunces, SubtreeFacesTheme.VictorMono);

        var (scoped, _) = Lower(new Theme(both, Section()), framed);

        scoped.Attributes["class"].Should().StartWith("eq-space-scope eq-face-scope ");
    }

    /// <summary>The theme's stylesheet declares the page's scale at <c>:root</c>: what a step reads where no section scopes it.</summary>
    [Fact]
    public void TheRootDeclaresTheAppThemesScale_AndASectionTheNearestOnes()
    {
        ThemeStylesheet.Generate(Six).Should().Contain("--eq-space-s4: 24px;");
        ThemeStylesheet.Generate(App).Should().Contain("--eq-space-s4: 16px;");
    }

    /// <summary>A page drawn in a theme of its own for the whole document writes the scale at the root, and its sections compare with it.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASectionInADocumentOnAnotherGrid_IsComparedWithTheDocumentsScale(bool framed)
    {
        var (page, _) = Lower(Column(new Theme(Six, Section()), new Theme(App, Section())), framed, document: Six);

        Classes(page.Children[0]).Should().NotContain("eq-space-scope", "the document's grid is the section's");
        Classes(page.Children[1]).Should().Contain(ScopeOf(SpaceScale.Default));
    }

    /// <summary>
    /// A bridge drawn in a theme of its own is a themed subtree (<see cref="VisualNodeComponent"/>): where its scale differs
    /// from the document's, its root carries the scope, and where it is the same it writes nothing.
    /// </summary>
    [Fact]
    public void ABridgeOnAnotherGrid_ScopesItsRoot_AndOneOnTheDocumentsGridWritesNothing()
    {
        var (scoped, _) = Bridge(Section(), Six);
        var (same, _) = Bridge(Section(), App);
        var (themeless, _) = Bridge(Section(), theme: null);

        Classes(scoped).Should().Contain(ScopeOf(SpaceScale.OnGrid(6)));
        HtmlRenderer.RenderNode(same).Should().NotContain("eq-space-scope");
        HtmlRenderer.RenderNode(themeless).Should().NotContain("eq-space-scope");
    }

    private static (HtmlNode Root, string Css) Bridge(VisualNode node, IAppTheme? theme)
    {
        var channels = new RenderChannels(App);
        using (RenderChannels.BridgeWith(channels))
            return (new VisualNodeComponent(node, theme).Render(), channels.Styles.Css);
    }

    private static Column Column(params VisualNode[] children)
    {
        var column = new Column(gap: Space.S2);
        foreach (var child in children) column.Add(child);
        return column;
    }

    /// <summary><paramref name="node"/> lowered under <paramref name="document"/> (the app's theme by default) and atomized, with the render's
    /// atomic sheet: drawn once with no frame, or in a frame of a live tree, as the server draws a page.</summary>
    private static (HtmlNode Root, string Css) Lower(VisualNode node, bool framed, IAppTheme? document = null)
    {
        var theme = document ?? App;
        if (!framed)
        {
            var sink = new StyleSink();
            return (WebRealizer.Lower(node, theme, null, sink).Render(), sink.Css);
        }
        var channels = new RenderChannels(theme);
        var host = new MarkupHost(theme);
        host.Build(node);
        var lowered = host.Lower(channels).Render();
        host.EndFrame();
        host.Owner.UnmountAll();
        return (lowered, channels.Styles.Css);
    }

    private static string[] Classes(HtmlNode node) =>
        (node.Attributes.GetValueOrDefault("class") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);

    private static HtmlNode Children(HtmlNode node) =>
        new() { Tag = "children", Children = node.Children };
}
