using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A theme over part of a screen sets the faces of the text under it (#2300): the server writes a face
/// scope on its child's own element, <c>eq-face-scope</c> and the two face variables as atomic classes,
/// and nothing at all where its faces are the ones already in effect. Every case runs twice, drawn once
/// with no frame (<see cref="WebRealizer.Lower(VisualNode, IAppTheme, TypeScale?, StyleSink?, Density, ComponentBoundary?)"/>)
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

    /// <summary>
    /// The face the browser computes for a section whose child is itself a control, a field or a text, read off the
    /// real theme stylesheet and the render's atomic sheet by <see cref="ComputedFace"/>: happy-dom, where the runtime's
    /// specs run, is never handed the C# stylesheet. A pressable's reset (<c>.eq-press { font-family: inherit }</c>) on
    /// the scope's own element outranked the zero-specificity scope rule, so a Button that WAS the section's child took
    /// the face from outside the section (review of #2315). A field is wrapped in its <c>.eq-field</c> shell, which takes
    /// the scope, so its own <c>inherit</c> reads the section's face. A mono text's own face still outranks the scope.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASectionWhoseChildIsAButton_IsDrawnInItsFaces(bool framed)
    {
        var (button, css, _) = Lower(new Theme(SubtreeFacesTheme.Section(App), new eQuantic.UI.Components.Button("Buy")), framed);

        Classes(button).Should().Contain(["eq-face-scope", "eq-press"], "the button is the section's own element");
        ComputedFace(button, Find(button, "Buy"), css).Should().Be("Fraunces", "the label is set in the section's face");
    }

    /// <inheritdoc cref="ASectionWhoseChildIsAButton_IsDrawnInItsFaces"/>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASectionWhoseChildIsAField_IsDrawnInItsFaces(bool framed)
    {
        var (field, css, _) = Lower(new Theme(SubtreeFacesTheme.Section(App), new TextEntry("ana", _ => { })), framed);

        Classes(field).Should().Contain(["eq-face-scope", "eq-field"], "the field's shell is the section's own element");
        ComputedFace(field, Find(field, "eq-entry"), css).Should().Be("Fraunces", "the field inherits the shell's face");
    }

    /// <inheritdoc cref="ASectionWhoseChildIsAButton_IsDrawnInItsFaces"/>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASectionWhoseChildIsAMonoText_KeepsTheTextsOwnFace(bool framed)
    {
        var (code, css, _) = Lower(new Theme(SubtreeFacesTheme.Section(App), new Text("let x = 1;") { Mono = true }), framed);

        ComputedFace(code, code, css).Should().Be("Victor Mono", "a text's own face outranks the scope");
    }

    /// <summary>
    /// The first family of the <c>font-family</c> the browser computes for <paramref name="target"/>, a node of
    /// <paramref name="root"/>'s tree: the theme's stylesheet, then the render's atomic sheet, cascaded over the rules a
    /// node's classes select (a class, a compound of classes, and <c>:where(…)</c> of either, which weighs nothing), the
    /// later rule winning a tie; <c>inherit</c> or no rule takes the parent's, and the root's parent is the body. A
    /// <c>var(--eq-font-family, …)</c> or <c>var(--eq-font-mono, …)</c> reads the variable where the declaration applies:
    /// the nearest node whose atomic classes declare it, else the theme's <c>:root</c>.
    /// </summary>
    private static string ComputedFace(HtmlNode root, HtmlNode target, string atomicCss)
    {
        var rules = Rules(ThemeStylesheet.Generate(App)).Concat(Rules(atomicCss)).ToList();
        var path = PathTo(root, target)!;
        return First(Computed(path.Count - 1));

        string Computed(int at)
        {
            if (at < 0) return Resolve("var(--eq-font-family, system-ui, -apple-system, sans-serif)", -1);
            var classes = Classes(path[at]).ToHashSet();
            var winner = rules.Select((rule, order) => (rule, order))
                .Where(entry => entry.rule.Declarations.ContainsKey("font-family") && entry.rule.Selectors.Any(selector => Matches(selector, classes)))
                .OrderBy(entry => entry.rule.Selectors.Where(selector => Matches(selector, classes)).Max(Specificity)).ThenBy(entry => entry.order)
                .Select(entry => entry.rule.Declarations["font-family"]).LastOrDefault();
            return winner is null or "inherit" ? Computed(at - 1) : Resolve(winner, at);
        }

        string Resolve(string value, int at)
        {
            var match = System.Text.RegularExpressions.Regex.Match(value, @"var\((--eq-font-(?:family|mono)), [^)]*\)");
            return match.Success ? value.Replace(match.Value, Variable(match.Groups[1].Value, at)) : value;
        }

        string Variable(string name, int at)
        {
            for (var node = at; node >= 0; node--)
            {
                var classes = Classes(path[node]).ToHashSet();
                foreach (var rule in rules)
                    if (rule.Declarations.TryGetValue(name, out var value) && rule.Selectors.Any(selector => Matches(selector, classes)))
                        return value;
            }
            return TokenCss.FaceVariable(FaceName.Usable(name == "--eq-font-mono" ? App.MonoFamily?.Name : App.TextFamily?.Name),
                mono: name == "--eq-font-mono");
        }

        static string First(string families) => families.Split(',')[0].Trim().Trim('"');
    }

    /// <summary>The top-level rules of <paramref name="css"/>, an at-rule's block skipped whole.</summary>
    private static IEnumerable<(string[] Selectors, Dictionary<string, string> Declarations)> Rules(string css)
    {
        var at = 0;
        while (at < css.Length)
        {
            var open = css.IndexOf('{', at);
            if (open < 0) yield break;
            var selector = css[at..open].Trim();
            var depth = 0;
            var close = open;
            for (; close < css.Length; close++)
            {
                if (css[close] == '{') depth++;
                else if (css[close] == '}' && --depth == 0) break;
            }
            if (!selector.StartsWith('@'))
            {
                var declarations = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var declaration in css[(open + 1)..close].Split(';'))
                {
                    var colon = declaration.IndexOf(':');
                    if (colon > 0) declarations[declaration[..colon].Trim()] = declaration[(colon + 1)..].Trim();
                }
                yield return (selector.Split(',').Select(part => part.Trim()).ToArray(), declarations);
            }
            at = close + 1;
        }
    }

    /// <summary>Whether <paramref name="selector"/>, classes and <c>:where</c> of classes only, selects a node of
    /// <paramref name="classes"/>.</summary>
    private static bool Matches(string selector, HashSet<string> classes)
    {
        var bare = System.Text.RegularExpressions.Regex.Replace(selector, @":where\(([^)]*)\)", "$1");
        return System.Text.RegularExpressions.Regex.IsMatch(bare, @"^(\.[A-Za-z0-9_-]+)+$")
            && bare.Split('.', StringSplitOptions.RemoveEmptyEntries).All(classes.Contains);
    }

    /// <summary>The classes a selector counts: those outside a <c>:where</c>.</summary>
    private static int Specificity(string selector) =>
        System.Text.RegularExpressions.Regex.Replace(selector, @":where\([^)]*\)", "").Count(character => character == '.');

    /// <summary>The nodes from <paramref name="root"/> down to <paramref name="target"/>, or null.</summary>
    private static List<HtmlNode>? PathTo(HtmlNode root, HtmlNode target)
    {
        if (ReferenceEquals(root, target)) return [root];
        foreach (var child in root.Children)
            if (PathTo(child, target) is { } below) return [root, .. below];
        return null;
    }

    /// <summary>The first node whose text is <paramref name="what"/> or whose classes hold it.</summary>
    private static HtmlNode Find(HtmlNode node, string what)
    {
        if (node.TextContent == what || Classes(node).Contains(what)) return node;
        foreach (var child in node.Children)
            if (FindOrNull(child, what) is { } found) return found;
        throw new InvalidOperationException($"No node is {what}.");

        static HtmlNode? FindOrNull(HtmlNode node, string what)
        {
            if (node.TextContent == what || Classes(node).Contains(what)) return node;
            foreach (var child in node.Children)
                if (FindOrNull(child, what) is { } found) return found;
            return null;
        }
    }

    /// <summary>
    /// A bridge drawn in a theme of its own (<see cref="VisualNodeComponent"/>) is a themed subtree, as Photon draws a
    /// frame in its theme (review of #2315): where its faces differ from the document's, its root carries their scope,
    /// whole, and a section inside it is compared with them, a styled list's own theme included.
    /// </summary>
    [Fact]
    public void ABridgeWhoseFacesDifferFromTheDocuments_ScopesItsRoot()
    {
        var brand = new SubtreeFacesTheme(PhotonTheme.Instance, App.TextFamily, SubtreeFacesTheme.VictorMono);

        var (root, css) = Bridge(Section(), brand);

        const string atkinson = "\"Atkinson Hyperlegible Next\", system-ui, -apple-system, sans-serif";
        Classes(root).Should().Contain(["eq-face-scope", Variable("--eq-font-family", atkinson), Variable("--eq-font-mono", VictorMonoStack)]);
        css.Should().Contain($"{{--eq-font-mono:{VictorMonoStack}}}");
    }

    /// <inheritdoc cref="ABridgeWhoseFacesDifferFromTheDocuments_ScopesItsRoot"/>
    [Fact]
    public void ABridgeWithAStyledList_ScopesItsRootOnce_TheListsSectionHavingItsFaces()
    {
        var brand = new SubtreeFacesTheme(PhotonTheme.Instance, App.TextFamily, SubtreeFacesTheme.VictorMono);
        var list = new eQuantic.UI.Components.List([new eQuantic.UI.Components.ListItem(new eQuantic.UI.Components.CodeBlock("let x = 1;", "csharp"))],
            style: new ListTheme { ItemHeight = 61 });

        var (root, _) = Bridge(list, brand);

        Classes(root).Should().Contain(["eq-face-scope", Variable("--eq-font-mono", VictorMonoStack)]);
        System.Text.RegularExpressions.Regex.Matches(HtmlRenderer.RenderNode(root), "eq-face-scope").Should().HaveCount(1,
            "the list lays a theme with the bridge's faces over its rows, which writes nothing");
    }

    /// <inheritdoc cref="ABridgeWhoseFacesDifferFromTheDocuments_ScopesItsRoot"/>
    [Fact]
    public void ABridgeWhoseFacesAreTheDocuments_WritesNothing()
    {
        var same = new SubtreeFacesTheme(PhotonTheme.Instance, App.TextFamily, App.MonoFamily);

        var (root, _) = Bridge(Section(), same);

        HtmlRenderer.RenderNode(root).Should().NotContain("eq-face-scope");
    }

    /// <summary>
    /// A bridge with no theme of its own, in a document whose faces are not Photon's, is drawn in the document's theme,
    /// as the browser draws it in the page's: it writes no scope, and a section inside it is compared with the
    /// document's faces (review of #2315).
    /// </summary>
    [Fact]
    public void ABridgeWithNoThemeOfItsOwn_IsDrawnInTheDocumentsFaces_AndWritesNothing()
    {
        var same = new SubtreeFacesTheme(PhotonTheme.Instance, App.TextFamily, App.MonoFamily);

        var (plain, _) = Bridge(Section(), theme: null);
        var (holding, _) = Bridge(new Theme(same, Section()), theme: null);

        HtmlRenderer.RenderNode(plain).Should().NotContain("eq-face-scope");
        HtmlRenderer.RenderNode(holding).Should().NotContain("eq-face-scope",
            "a section with the document's faces, in a bridge drawn in the document's theme, writes nothing");
    }

    /// <summary><paramref name="node"/> drawn by a bridge in <paramref name="theme"/>, or in none of its own, in a render
    /// whose document is <see cref="App"/>'s, with the render's atomic sheet.</summary>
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
            return (WebRealizer.Lower(node, App, TypeScale.None, sink).Render(), sink.Css, []);
        }
        var channels = new RenderChannels(App);
        if (framed)
        {
            var host = new MarkupHost(App);
            host.Build(node);
            var lowered = host.Lower(channels).Render();
            host.EndFrame();
            host.Owner.UnmountAll();
            return (lowered, channels.Styles.Css, channels.Faces.Families);
        }
        return (MarkupHost.DrawOnce(node, App, TypeScale.None, channels).Render(), channels.Styles.Css, channels.Faces.Families);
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
    private static string Variable(string name, string value) => StyleAtomizer.AtomicClass(StyleAtomizer.HashState($"{name}:{value}"), probe: 0);
}
