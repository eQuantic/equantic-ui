using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A theme over part of a screen sets the faces of the text under it (#2300): the server writes a face
/// scope on its child's own element, <c>eq-face-scope</c> and the two face variables as atomic classes,
/// and nothing at all where its faces are the ones already in effect. Every case runs twice, drawn once
/// with no frame (<see cref="WebRealizer.Lower(VisualNode, IAppTheme, float, StyleSink?, Density, ComponentBoundary?)"/>)
/// and drawn in a frame of a live tree (<see cref="MarkupHost"/>), since a <see cref="Theme"/> swapped the
/// components' context only without a frame.
/// </summary>
public class SubtreeThemeFacesTests
{
    /// <summary>An app whose theme names faces of its own, other than the section's.</summary>
    private static readonly IAppTheme App = new SubtreeFacesTheme(PhotonTheme.Instance,
        new FontFamily("Atkinson Hyperlegible Next"), new FontFamily("JetBrains Mono"));

    private const string FrauncesStack = "\"Fraunces\", system-ui, -apple-system, sans-serif";
    private const string VictorMonoStack = "\"Victor Mono\", ui-monospace, 'SFMono-Regular', Menlo, Consolas, monospace";

    private static Column Section() => Column(new Text("a"), new Text("b") { Mono = true });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASectionWithOtherFaces_WritesTheScopeOnItsChildsOwnElement(bool framed)
    {
        var (scoped, css, _) = Lower(new Theme(SubtreeFacesTheme.Section(App), Section()), framed);
        var (bare, _, _) = Lower(Section(), framed);

        var classes = Classes(scoped);
        classes.Should().Contain(["eq-face-scope", Variable("--eq-font-family", FrauncesStack), Variable("--eq-font-mono", VictorMonoStack)]);
        css.Should().Contain($".{Variable("--eq-font-family", FrauncesStack)}{{--eq-font-family:{FrauncesStack}}}")
            .And.Contain($".{Variable("--eq-font-mono", VictorMonoStack)}{{--eq-font-mono:{VictorMonoStack}}}");
        // No element was added: the scope is the column's own element, with the column's own classes and children.
        scoped.Tag.Should().Be(bare.Tag);
        classes.Except(["eq-face-scope", Variable("--eq-font-family", FrauncesStack), Variable("--eq-font-mono", VictorMonoStack)])
            .Should().Equal(Classes(bare));
        HtmlRenderer.RenderNode(Children(scoped)).Should().Be(HtmlRenderer.RenderNode(Children(bare)));
        scoped.Attributes.Should().NotContainKey("style", "the face variables are atomic classes, never an inline tail");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASectionWhoseFacesAreTheOnesInEffect_WritesNothing(bool framed)
    {
        var same = new SubtreeFacesTheme(PhotonTheme.Instance, App.TextFamily, App.MonoFamily);

        var (scoped, css, _) = Lower(new Theme(same, Section()), framed);
        var (bare, bareCss, _) = Lower(Section(), framed);

        HtmlRenderer.RenderNode(scoped).Should().Be(HtmlRenderer.RenderNode(bare), "a theme with the faces in effect writes nothing");
        css.Should().Be(bareCss);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASectionThatNamesNoTextFace_UnderAnAppThatNamesOne_WritesTheFallbackAlone(bool framed)
    {
        var plain = new SubtreeFacesTheme(PhotonTheme.Instance, text: null, App.MonoFamily);

        var (scoped, css, _) = Lower(new Theme(plain, Section()), framed);

        const string platform = "system-ui, -apple-system, sans-serif";
        const string jetBrains = "\"JetBrains Mono\", ui-monospace, 'SFMono-Regular', Menlo, Consolas, monospace";
        Classes(scoped).Should().Contain(["eq-face-scope", Variable("--eq-font-family", platform), Variable("--eq-font-mono", jetBrains)],
            "the scope is written whole, the face that did not change included");
        css.Should().Contain($"{{--eq-font-family:{platform}}}");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NestedSections_OnOneElement_LetTheNearestWin_WithOneClassPerVariable(bool framed)
    {
        var newsreader = new SubtreeFacesTheme(PhotonTheme.Instance, new FontFamily("Newsreader"), SubtreeFacesTheme.VictorMono);
        var node = new Theme(SubtreeFacesTheme.Section(App), new Theme(newsreader, new Text("Pricing")));

        var (scoped, _, _) = Lower(node, framed);

        const string newsreaderStack = "\"Newsreader\", system-ui, -apple-system, sans-serif";
        var classes = Classes(scoped);
        classes.Should().Contain(Variable("--eq-font-family", newsreaderStack)).And.NotContain(Variable("--eq-font-family", FrauncesStack));
        classes.Count(name => name == "eq-face-scope").Should().Be(1);
        Declarations(node, framed).Count(declaration => declaration.StartsWith("--eq-font-family:", StringComparison.Ordinal))
            .Should().Be(1, "one class for each face variable on the element");
    }

    /// <summary>
    /// Sections on DIFFERENT elements: a branded section holding a column, and inside it a section that goes back to
    /// the app's faces, then a text, then a section with the branded faces again. The inner section's faces differ
    /// from the ones in effect, the branded section's, so it writes its scope, whole, back to the app's faces (D2).
    /// After it the branded faces are in effect again: the last section names them, so it writes nothing, which it
    /// does only when the faces in effect were put back after the inner section.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASectionInsideAnother_OnItsOwnElement_GoesBackToTheAppsFaces_AndTheOuterFacesComeBackAfterIt(bool framed)
    {
        var app = new SubtreeFacesTheme(PhotonTheme.Instance, App.TextFamily, App.MonoFamily);
        var node = new Theme(SubtreeFacesTheme.Section(App), Column(
            new Theme(app, Column(new Text("inside"))),
            new Text("after"),
            new Theme(SubtreeFacesTheme.Section(App), new Text("again"))));

        var (scoped, _, _) = Lower(node, framed);

        const string atkinson = "\"Atkinson Hyperlegible Next\", system-ui, -apple-system, sans-serif";
        const string jetBrains = "\"JetBrains Mono\", ui-monospace, 'SFMono-Regular', Menlo, Consolas, monospace";
        Classes(scoped).Should().Contain(["eq-face-scope", Variable("--eq-font-family", FrauncesStack)]);
        var (inner, after, again) = (scoped.Children[0], scoped.Children[1], scoped.Children[2]);
        Classes(inner).Should().Contain(["eq-face-scope", Variable("--eq-font-family", atkinson), Variable("--eq-font-mono", jetBrains)],
            "the inner section differs from the branded faces in effect, so it writes the app's back, whole");
        Classes(after).Should().NotContain("eq-face-scope", "the text after it inherits the branded section's scope");
        Classes(again).Should().NotContain("eq-face-scope",
            "the branded faces are in effect again after the inner section, so a section naming them writes nothing");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AMonoTextAsTheChild_KeepsItsOwnFontFamily(bool framed)
    {
        var (scoped, _, _) = Lower(new Theme(SubtreeFacesTheme.Section(App), new Text("let x = 1;") { Mono = true }), framed);
        var (bare, _, _) = Lower(new Text("let x = 1;") { Mono = true }, framed);

        Classes(scoped).Should().Contain(Classes(bare), "the text's own `font-family: var(--eq-font-mono, …)` stays, and reads the scope's variable")
            .And.Contain("eq-face-scope");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASectionWhoseChildLowersToNothing_WritesNothing(bool framed)
    {
        var style = new BoxStyle { Width = 40, Height = 40 };

        var (scoped, css, _) = Lower(new Box(style, new Theme(SubtreeFacesTheme.Section(App), new Spacer())), framed);
        var (bare, bareCss, _) = Lower(new Box(style, new Spacer()), framed);

        HtmlRenderer.RenderNode(scoped).Should().Be(HtmlRenderer.RenderNode(bare));
        css.Should().Be(bareCss);
    }

    /// <summary>
    /// A shipped family a section names is collected for the page's head in a render, as a family a
    /// text names is (#1056), and only when the section writes its scope.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AShippedFamilyTheSectionNames_IsCollectedForTheHead(bool framed)
    {
        var (_, _, faces) = Lower(new Theme(SubtreeFacesTheme.ShippingSection(App), Section()), framed, collect: true);
        var (_, _, none) = Lower(Section(), framed, collect: true);

        faces.Should().Equal([SubtreeFacesTheme.ShippedFraunces]);
        none.Should().BeEmpty();
    }

    private static Column Column(params VisualNode[] children)
    {
        var column = new Column(gap: Space.S2);
        foreach (var child in children) column.Add(child);
        return column;
    }

    /// <summary>
    /// <paramref name="node"/> lowered under <see cref="App"/> and atomized, with the render's atomic sheet
    /// and the shipped families it collected: drawn once with no frame, or in a frame of a live tree, as
    /// the server draws a page. Collecting faces needs a render's channels, so a case drawn once that
    /// collects lowers through a structural host.
    /// </summary>
    private static (HtmlNode Root, string Css, IReadOnlyList<FontFamily> Faces) Lower(VisualNode node, bool framed, bool collect = false)
    {
        if (!framed && !collect)
        {
            var sink = new StyleSink();
            return (WebRealizer.Lower(node, App, 1f, sink).Render(), sink.Css, []);
        }
        var channels = new RenderChannels();
        if (framed)
        {
            var host = new MarkupHost(App);
            host.Build(node);
            var lowered = host.Lower(channels).Render();
            host.EndFrame();
            host.Owner.UnmountAll();
            return (lowered, channels.Styles.Css, channels.Faces.Families);
        }
        return (MarkupHost.DrawOnce(node, App, 1f, channels).Render(), channels.Styles.Css, channels.Faces.Families);
    }

    /// <summary>The declarations of the atomic classes on the root of <paramref name="node"/>'s lowering.</summary>
    private static IEnumerable<string> Declarations(VisualNode node, bool framed)
    {
        var (root, css, _) = Lower(node, framed);
        foreach (var name in Classes(root))
        {
            var at = css.IndexOf($".{name}{{", StringComparison.Ordinal);
            if (at < 0) continue;
            var start = at + name.Length + 2;
            yield return css[start..css.IndexOf('}', start)];
        }
    }

    private static string[] Classes(HtmlNode node) =>
        (node.Attributes.GetValueOrDefault("class") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);

    private static HtmlNode Children(HtmlNode node) =>
        new() { Tag = "children", Children = node.Children };

    /// <summary>The atomic class of one face variable's declaration, as both producers hash it.</summary>
    private static string Variable(string name, string value) => StyleAtomizer.AtomicClass($"{name}:{value}");
}
