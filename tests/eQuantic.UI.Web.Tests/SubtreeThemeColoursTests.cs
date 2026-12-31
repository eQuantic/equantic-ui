using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Json;
using eQuantic.UI.Tests;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What a target picks for itself inside a section takes the section's colours (#2310, #2311): the server writes, on the
/// child's own element, ONE class that declares every <c>--eq-color-*</c> of the section's theme, the ink where no foreground
/// is in effect above, and reads every literal below back to a variable through those colours. Where the colours are the
/// ones in effect it writes nothing. Every case runs twice, drawn once with no frame and in a frame of a live tree, as the
/// faces' and the spacing's do; <c>subtree-theme-colours.spec.ts</c> holds the browser to the same.
/// </summary>
public class SubtreeThemeColoursTests
{
    private static readonly IAppTheme App = PhotonTheme.Instance;
    private static readonly ColorToken Ivory = new(new Color(250, 240, 220, 255), new Color(30, 20, 10, 255));
    private static readonly ColorToken Plum = new(new Color(90, 20, 80, 255), new Color(240, 200, 235, 255));
    /// <summary>One colour in both modes.</summary>
    private static readonly ColorToken Bone = new(new Color(250, 240, 220, 255));

    private static readonly IAppTheme Brand = Themed((nameof(IAppTheme.TextPrimary), Ivory), (nameof(IAppTheme.Background), Plum));
    private static readonly IAppTheme Other = Themed((nameof(IAppTheme.TextPrimary), Plum), (nameof(IAppTheme.Background), Ivory));

    private const string Marker = WebLoweringVisitor.ColorScope;

    private static IAppTheme Themed(params (string Member, ColorToken? Colour)[] colours) => RecolouredTheme.Of(App, colours);

    /// <summary>The class of a section's block, and of its ink, as both producers hash them.</summary>
    private static string Block(IAppTheme theme) => Class(ThemeColors.Of(theme).Block);
    private static string Ink(IAppTheme theme) =>
        Class($"color:var(--eq-ink, var(--eq-color-text-primary, {TokenCss.ValueAt(theme.TextPrimary, ContrastLevel.Standard)}))");
    private static string Class(string declaration) => StyleAtomizer.AtomicClass(StyleAtomizer.HashState(declaration), probe: 0);

    /// <summary>A text that names no colour.</summary>
    private static Text Plain(string content = "a") => new(content);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASectionOfOtherColours_WritesTheMarkerOneBlockAndTheInk_OnItsChildsOwnElement(bool framed)
    {
        var (scoped, css) = Lower(new Theme(Brand, Column(Plain(), Plain("b"))), framed);
        var (bare, _) = Lower(Column(Plain(), Plain("b")), framed);

        Classes(scoped).Except(Classes(bare)).Should().BeEquivalentTo([Marker, Block(Brand), Ink(Brand)]);
        css.Should().Contain($".{Block(Brand)}{{{ThemeColors.Of(Brand).Block}}}");
        ThemeColors.Of(Brand).Block.Should().Contain($"--eq-color-text-primary:{TokenCss.Value(Ivory)};")
            .And.Contain($"--eq-color-surface:{TokenCss.Value(App.Surface)};", "the block is whole, the colours the section keeps included");
        scoped.Tag.Should().Be(bare.Tag);
        HtmlRenderer.RenderNode(Children(scoped)).Should().Be(HtmlRenderer.RenderNode(Children(bare)));
        scoped.Attributes.Should().NotContainKey("style", "the colours are a class, never an inline tail");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASectionWhoseColoursAreTheOnesInEffect_WritesNotAByteMore(bool framed)
    {
        var (scoped, css) = Lower(new Theme(App.With(list: new ListTheme { ItemHeight = 61 }), Column(Plain())), framed);
        var (bare, bareCss) = Lower(Column(Plain()), framed);

        HtmlRenderer.RenderNode(scoped).Should().Be(HtmlRenderer.RenderNode(bare));
        css.Should().Be(bareCss);
    }

    /// <summary>The sibling outside keeps the page's colours, and after an inner section the outer one's are in effect again.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatStandsOutsideASection_KeepsTheColoursAroundIt(bool framed)
    {
        var (page, _) = Lower(Column(new Theme(Brand, Column(new Theme(App, Column(Plain())), Plain("after"))), Column(Plain())), framed);
        var (bare, _) = Lower(Column(Plain()), framed);

        var brand = page.Children[0];
        Classes(page).Should().NotContain(Marker);
        Classes(brand).Should().Contain([Marker, Block(Brand)]);
        Classes(page.Children[1]).Should().Equal(Classes(bare));
        Classes(brand.Children[0]).Should().Contain([Marker, Block(App), Ink(App)], "the page's theme inside another goes back to its colours");
        Classes(brand.Children[1]).Should().NotContain(Marker);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NestedSections_OnOneElement_LetTheNearestWin_WithOneBlockAndOneInk(bool framed)
    {
        var (text, _) = Lower(new Theme(Brand, new Theme(Other, Plain())), framed);

        var classes = Classes(text);
        classes.Count(name => name == Marker).Should().Be(1);
        classes.Should().Contain([Block(Other), Ink(Other)]).And.NotContain([Block(Brand), Ink(Brand)]);
    }

    [Fact]
    public void TwoThemesThatDifferOnlyAtMore_AreTwoBlocks_EachWithItsMorePair()
    {
        var louder = Themed((nameof(IAppTheme.TextPrimary),
            App.TextPrimary.WithMore(new Color(1, 2, 3, 255), new Color(4, 5, 6, 255))));

        var (text, css) = Lower(new Theme(louder, Plain()), framed: true);

        ThemeColors.Same(App, louder).Should().BeFalse();
        Classes(text).Should().Contain(Block(louder));
        Block(louder).Should().NotBe(Block(App));
        css.Should().Contain(TokenCss.Value(louder.TextPrimary), "the variable answers More inside the section too");
    }

    /// <summary>
    /// A literal equal to a colour of the PAGE that the section answers otherwise. Read back through the page's colours it
    /// would name the page's variable, which the scope declares as another colour.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ALiteralInASection_IsReadBackThroughTheSectionsColours(bool framed)
    {
        var section = Themed((nameof(IAppTheme.Background), Plum), (nameof(IAppTheme.TextPrimary), App.Background));

        var (_, css) = Lower(new Theme(section, Column(Filled(App.Background), Filled(Plum))), framed);

        css.Should().Contain("{background-color:var(--eq-color-text-primary, ").And.Contain("{background-color:var(--eq-color-background, ");
        css.Should().NotContain($"{{background-color:var(--eq-color-background, {TokenCss.ValueAt(App.Background, ContrastLevel.Standard)}");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AForegroundAboveASection_WinsOverItsInk(bool framed)
    {
        var (box, _) = Lower(new Box(new BoxStyle { Foreground = Plum }, Column(new Theme(Brand, Plain()), Plain())), framed);
        var scoped = Descendants(box).Single(node => Classes(node).Contains(Marker));

        Classes(scoped).Should().Contain(Block(Brand)).And.NotContain(Ink(Brand), "the box's colour is inherited, as Photon hands it down");
    }

    /// <summary>A foreground only a state says is known to the cascade alone: the state's own rule sets the variable the ink
    /// below it reads first.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AForegroundOnlyAStateSays_ReachesTheSectionBelow_ThroughTheCascade(bool framed)
    {
        var (_, css) = Lower(new Box(new BoxStyle { Hover = new StyleDiff { Foreground = Plum } }, new Theme(Brand, Plain())), framed);
        var (resting, restingCss) = Lower(new Box(
            new BoxStyle { Foreground = Ivory, Hover = new StyleDiff { Foreground = Plum } }, new Theme(Brand, Plain())), framed);

        css.Should().Contain(":hover{--eq-ink:currentcolor}").And.Contain($".{Ink(Brand)}{{color:var(--eq-ink, ");
        restingCss.Should().NotContain("--eq-ink", "a box with a foreground at rest hands it down itself");
        HtmlRenderer.RenderNode(resting).Should().Contain(Block(Brand));
    }

    /// <summary>
    /// A header that collapses blends its text's colour at every fraction, over what it says at rest: as a section's own
    /// root it starts from the section's ink, where <c>currentcolor</c> would be the page's. In a box inside the section
    /// the inherited colour is the section's already, and a foreground above the section is what both start from.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ACollapsingHeaderThatIsASectionsRoot_StartsFromTheSectionsInk(bool framed)
    {
        Box Bar() => new(new BoxStyle { Collapsed = new StyleDiff { Foreground = Plum } }, Plain());
        string Collapsed(VisualNode node) => Lower(new Pinned(node, collapseExtent: 144), framed).Css.Split('}')
            .Single(rule => rule.Contains("{color:color-mix(", StringComparison.Ordinal));
        var ink = $", var(--eq-color-text-primary, {TokenCss.ValueAt(Ivory, ContrastLevel.Standard)}))";

        Collapsed(new Theme(Brand, Bar())).Should().EndWith(ink).And.NotContain("currentcolor");
        Collapsed(new Theme(Brand, Column(Bar()))).Should().EndWith(", currentcolor)");
        Collapsed(new Box(new BoxStyle { Foreground = Ivory }, new Theme(Brand, Bar()))).Should().EndWith(", currentcolor)");
    }

    /// <summary>A field inherits its ink as a text does (#3010), the one that is the section's own child included.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AField_TakesTheSectionsInk(bool framed)
    {
        var (inside, insideCss) = Lower(new Theme(Brand, Column(new TextEntry("a", _ => { }, label: "Field"))), framed);
        var (itself, itselfCss) = Lower(new Theme(Brand, new TextEntry("a", _ => { }, label: "Field")), framed);

        Classes(inside).Should().Contain(Ink(Brand));
        Classes(itself).Should().Contain([Marker, Block(Brand), Ink(Brand)]);
        foreach (var (root, css) in new[] { (inside, insideCss), (itself, itselfCss) })
        {
            var field = Descendants(root).Single(node => node.Tag == "input");
            Classes(field).Should().Contain(Class("color:inherit")).And.NotContain(Ink(Brand));
            css.Should().Contain($".{Class("color:inherit")}{{color:inherit}}");
        }
    }

    /// <summary>What the populated state says of the foreground is a state's too (#3010): the section below reads it.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AForegroundOnlyAPopulatedControlSays_ReachesTheSectionBelow(bool framed)
    {
        var (_, css) = Lower(new Control(new Column(gap: 0)
        {
            new TextEntry("a", _ => { }, label: "Field"),
            new Box(new BoxStyle { Populated = new StyleDiff { Foreground = Plum } }, new Theme(Brand, Plain())),
        }), framed);

        css.Should().Contain("{--eq-ink:currentcolor}").And.Contain($".{Ink(Brand)}{{color:var(--eq-ink, ");
    }

    /// <summary>The carets of a sheet and of code name their ink themselves: it is the nearest theme's.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheCarets_AreDrawnInTheSectionsInk(bool framed)
    {
        var ink = TokenCss.ValueAt(Ivory, ContrastLevel.Standard);
        foreach (var node in new Func<VisualNode>[]
                 {
                     () => new CodeSurface(Plain(), new eQuantic.UI.Code.CodeEditorController("x")),
                     () => new SheetSurface(Plain(), Editing()),
                 })
        {
            var (inside, insideCss) = Lower(new Theme(Brand, Column(node())), framed);
            var (outside, outsideCss) = Lower(Column(node()), framed);

            // The block says the ink once and the scope once: whatever draws in it says it again.
            Occurrences(HtmlRenderer.RenderNode(inside) + Rules(insideCss, ThemeColors.Of(Brand).Block, Ink(Brand)), ink)
                .Should().BePositive($"{node().NodeKind} draws in the section's ink");
            (HtmlRenderer.RenderNode(outside) + outsideCss).Should().NotContain(ink);
        }

        // A sheet writes a caret only while a cell is being edited.
        static eQuantic.UI.Sheet.SheetController Editing()
        {
            var sheet = new eQuantic.UI.Sheet.SheetController(rows: 4, cols: 4);
            sheet.BeginEdit("a", eQuantic.UI.Sheet.SheetEditMode.Edit);
            return sheet;
        }
    }

    /// <summary>The fills a drawing tile can be a layer of, each built with a tint for it, or with none.</summary>
    private static readonly Dictionary<string, Func<ColorToken?, VisualNode>> Tiled = new()
    {
        ["a box"] = tint => new Box(new BoxStyle { Background = Tile(tint) }, Plain()),
        ["a box's hover"] = tint => new Box(new BoxStyle { Hover = new StyleDiff { Background = Tile(tint) } }, Plain()),
        ["a row"] = tint => new Row(gap: Space.S2, background: Tile(tint)),
        ["a header once it is scrolled"] = tint => new Pinned(Plain(),
            scrolledStyle: new StyleDiff { Background = Tile(tint) }),
        // The colour is clipped otherwise than the tile, so the collapse writes the tile again above the colour it blends.
        ["a header that collapses"] = tint => new Pinned(new Box(new BoxStyle
        {
            Background = Brush.Layered(new SolidBrush(App.Surface) { ClipTo = BoxArea.Content }, Tile(tint)),
            Collapsed = new StyleDiff { Background = Plum },
        }, Plain()),
            collapseExtent: 144),
    };

    private static DrawingPattern Tile(ColorToken? tint) => new(new VectorDrawing(0, 0, 10, 10,
        [new VectorShape("M0 0H10V10H0Z", new VectorPaint(VectorPaintKind.Inherit, Color.Black))]), 20, tint: tint);

    public static TheoryData<string, bool> TiledFills()
    {
        var data = new TheoryData<string, bool>();
        foreach (var fill in Tiled.Keys)
            foreach (var framed in new[] { false, true }) data.Add(fill, framed);
        return data;
    }

    /// <summary>A drawing tile that names no tint is drawn in the section's ink, whatever the fill is written for: the markup and
    /// the sheet are the ones of the same tile told the ink by name. An image that differs by mode is written through a
    /// variable, whose name says nothing of the ink. So the second section's ink is one colour where the page's is two: a
    /// fill that read the page's would name a variable no element writes.</summary>
    [Theory]
    [MemberData(nameof(TiledFills))]
    public void ATileThatNamesNoTint_IsDrawnInTheSectionsInk_InEveryFill(string fill, bool framed)
    {
        foreach (var ink in new[] { Ivory, Bone })
        {
            var section = Themed((nameof(IAppTheme.TextPrimary), ink));
            string Written(ColorToken? tint)
            {
                var (root, css) = Lower(new Theme(section, Column(Tiled[fill](tint))), framed);
                return HtmlRenderer.RenderNode(root) + css;
            }

            Written(null).Should().Be(Written(ink));
            Written(null).Should().NotBe(Written(App.TextPrimary), "the page's ink is another");
        }
    }

    /// <summary><c>scrollbar-color</c> inherits as a computed pair, so a section says it again: its own, or the platform's.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheBrowsersScrollbars_AreTheSections_ThePlatforms_OrUnsaid(bool framed)
    {
        var stated = Themed((nameof(IAppTheme.ScrollbarThumb), Plum), (nameof(IAppTheme.TextPrimary), Ivory));

        Lower(new Theme(stated, Plain()), framed).Css.Should().Contain($"{{scrollbar-color:{ThemeColors.Scrollbars}}}");
        Lower(new Theme(stated, Column(new Theme(Brand, Plain()))), framed).Css.Should().Contain("{scrollbar-color:auto}");
        Lower(new Theme(Brand, Plain()), framed).Css.Should().NotContain("scrollbar-color");
    }

    [Fact]
    public void ABridgeOfOtherColours_ScopesItsRoot_AndOneOfTheDocumentsWritesNothing()
    {
        Classes(Bridge(Brand)).Should().Contain([Marker, Block(Brand), Ink(Brand)]);
        HtmlRenderer.RenderNode(Bridge(App.With())).Should().NotContain(Marker);
        HtmlRenderer.RenderNode(Bridge(null)).Should().NotContain(Marker);
    }

    /// <summary>The text a selection covers: the page's <c>::selection</c> writes a colour only when its theme states one, so a
    /// section's is written by the scope's own rule, and a section that states none keeps each text's.</summary>
    [Fact]
    public void ASelectionInASection_CoversItsTextInTheSectionsColour_OrLeavesIt()
    {
        var page = Themed((nameof(IAppTheme.OnSelection), Ivory));

        ThemeStylesheet.Generate(App).Should()
            .Contain($":where(.{Marker}, .{Marker} *)::selection {{ color: var(--eq-color-on-selection, currentcolor); }}");
        ThemeStylesheet.Generate(page).IndexOf($":where(.{Marker}", StringComparison.Ordinal).Should()
            .BeGreaterThan(ThemeStylesheet.Generate(page).IndexOf("::selection", StringComparison.Ordinal), "it stands after the page's");
        ThemeColors.Of(page).Block.Should().Contain($"--eq-color-on-selection:{TokenCss.Value(Ivory)};");
        ThemeColors.Of(App).Block.Should().Contain("--eq-color-on-selection:initial;", "a section inside such a page states none");
    }

    /// <summary>
    /// Every colour a theme answers is in the block. A colour the interface grows and the list does not would be the page's
    /// inside every section, which is the defect of #2311.
    /// </summary>
    [Fact]
    public void EveryColourOfATheme_IsInTheBlock()
    {
        var odd = new ColorToken(new Color(1, 2, 3, 255), new Color(3, 2, 1, 255));
        var members = typeof(IAppTheme).GetProperties()
            .Where(member => (Nullable.GetUnderlyingType(member.PropertyType) ?? member.PropertyType) == typeof(ColorToken))
            .Select(member => member.Name).ToList();

        members.Should().HaveCountGreaterThan(15);
        members.Where(member => !ThemeColors.Of(Themed((member, odd))).Block.Contains(TokenCss.Value(odd), StringComparison.Ordinal))
            .Should().BeEmpty("a section declares every colour its theme answers");
        members.Where(member => ThemeColors.Same(App, Themed((member, odd))))
            .Should().BeEmpty("a theme that answers one colour otherwise is a section of its own");
        foreach (var variant in Enum.GetValues<Variant>().Where(variant => variant is not (Variant.Outline or Variant.Ghost or Variant.Link)))
        {
            ThemeColors.Of(App).Block.Should().Contain($"--eq-color-{variant.ToString().ToLowerInvariant()}-base:");
            foreach (var (part, changed) in new (string, Func<VariantColors, VariantColors>)[]
                     {
                         (nameof(VariantColors.Base), colours => colours with { Base = odd }),
                         (nameof(VariantColors.OnBase), colours => colours with { OnBase = odd }),
                         (nameof(VariantColors.Pressed), colours => colours with { Pressed = odd }),
                         (nameof(VariantColors.Subtle), colours => colours with { Subtle = odd }),
                         (nameof(VariantColors.OnSubtle), colours => colours with { OnSubtle = odd }),
                     })
            {
                var theme = RecolouredTheme.Of(App, variant, changed);
                ThemeColors.Same(App, theme).Should().BeFalse($"a theme that answers {variant}'s {part} otherwise is a section of its own");
                ThemeColors.Of(theme).Block.Should().Contain(TokenCss.Value(odd), $"a section declares {variant}'s {part}");
            }
        }
    }

    /// <summary>
    /// No node writes a colour on its child's own element: the ink a section says on its child would be lost under it. Every
    /// concrete node of the vocabulary that takes a child is built with a section in each of its child's places.
    /// </summary>
    [Fact]
    public void NoNode_WritesAColourOnTheElementOfAChildThatIsASection()
    {
        var probed = 0;
        var wrong = new List<string>();
        foreach (var type in typeof(VisualNode).Assembly.GetTypes().Where(type => typeof(VisualNode).IsAssignableFrom(type)
                     && type is { IsAbstract: false, IsGenericTypeDefinition: false }))
        {
            var constructor = type.GetConstructors().OrderByDescending(candidate => candidate.GetParameters().Length).FirstOrDefault();
            if (constructor is null || !FactoryArguments.For(constructor.GetParameters(), out var arguments, out _)) continue;
            for (var at = 0; at < arguments.Length; at++)
                if (constructor.GetParameters()[at].ParameterType == typeof(VisualNode)) arguments[at] = new Theme(Brand, Plain());
            VisualNode node;
            HtmlNode root;
            string css;
            try
            {
                node = (VisualNode)constructor.Invoke(arguments);
                if (node is IEnumerable<VisualNode> && type.GetMethod("Add", [typeof(VisualNode)]) is { } add)
                    add.Invoke(node, [new Theme(Brand, Plain())]);
                (root, css) = Lower(node, framed: true);
            }
            catch (Exception)
            {
                continue; // A node no plausible argument builds: ChildSlotsCoverageTests names it.
            }
            foreach (var scoped in Descendants(root).Where(element => Classes(element).Contains(Marker)))
            {
                probed++;
                var colours = Classes(scoped).Where(name => css.Contains($".{name}{{color:", StringComparison.Ordinal)).ToArray();
                if (!colours.SequenceEqual([Ink(Brand)])) wrong.Add($"{type.Name}: {string.Join(' ', colours)}");
            }
        }

        probed.Should().BeGreaterThan(30, "the vocabulary's nodes that take a child were lowered with a section in it");
        wrong.Should().BeEmpty();
    }

    /// <summary>The parts of a theme's JSON its colours are read from. The rest is left out, so a size, a type style or a
    /// component's slot that changes does not rewrite the fixture.</summary>
    private static readonly string[] ColourParts = ["surfaces", "variants", "onSelection", "code", "data"];

    private static string ColoursOnTheWire(IAppTheme theme)
    {
        var whole = JsonNode.Parse(ThemeBridge.SerializeJson(theme,
            record => JsonSerializer.Serialize(record, record.GetType(), EqJson.Options)))!.AsObject();
        foreach (var part in whole.Select(entry => entry.Key).Except(ColourParts).ToList()) whole.Remove(part);
        return whole.ToJsonString();
    }

    private static string FixturePath([CallerFilePath] string sourcePath = "") => Path.Combine(
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "..")),
        "src", "eQuantic.UI.Runtime", "src", "shared", "theme-colours.fixture.json");

    /// <summary>
    /// The block both producers write, for the two themes the SDK ships and one that answers what they do not: the colours of
    /// each theme as the bridge hands them to the browser, beside the block, whether it states its scrollbars and the
    /// variable of each literal. <c>theme-colours.spec.ts</c> revives the theme and compares. Refresh with
    /// <c>EQ_UPDATE_THEME_JSON=1</c>.
    /// </summary>
    [Fact]
    public void TheFixture_IsWhatThisSideDeclares()
    {
        var themes = new (string Name, IAppTheme Theme)[]
        {
            ("photon", App),
            ("material", MaterialTheme.Instance),
            ("stated", RecolouredTheme.Of(App, (nameof(IAppTheme.OnSelection), Ivory), (nameof(IAppTheme.ScrollbarTrack), Plum),
                (nameof(IAppTheme.TextPrimary), App.Background))),
        };
        var fixture = new JsonObject([.. themes.Select(entry =>
        {
            var colors = ThemeColors.Of(entry.Theme);
            return KeyValuePair.Create(entry.Name, (JsonNode?)new JsonObject
            {
                // One line of text each: indented, every number of them would be a line of the file.
                ["theme"] = ColoursOnTheWire(entry.Theme),
                ["block"] = colors.Block,
                ["textPrimary"] = colors.TextPrimary,
                ["statesScrollbars"] = colors.StatesScrollbars,
                ["literals"] = new JsonObject([.. ThemeColors.Slots
                    .Select(slot => slot.Read(entry.Theme)).OfType<ColorToken>().Select(TokenCss.Value).Distinct()
                    .Select(value => KeyValuePair.Create(value, (JsonNode?)colors.Variables.Rewrite(value)))]),
            });
        })]);
        var written = FixtureJson.Write<JsonNode>(fixture);

        if (Environment.GetEnvironmentVariable("EQ_UPDATE_THEME_JSON") == "1")
        {
            File.WriteAllText(FixturePath(), written);
            return;
        }
        File.Exists(FixturePath()).Should().BeTrue("the runtime's spec reads it: run once with EQ_UPDATE_THEME_JSON=1");
        File.ReadAllText(FixturePath()).Should().Be(written, "regenerate with EQ_UPDATE_THEME_JSON=1 when a theme's colours change");
    }

    private static Box Filled(ColorToken background) => new(new BoxStyle { Background = background }, Plain());

    private static Column Column(params VisualNode[] children)
    {
        var column = new Column(gap: Space.S2);
        foreach (var child in children) column.Add(child);
        return column;
    }

    private static HtmlNode Bridge(IAppTheme? theme)
    {
        using (RenderChannels.BridgeWith(new RenderChannels(App)))
            return new VisualNodeComponent(Column(Plain()), theme).Render();
    }

    /// <summary><paramref name="node"/> lowered under the app's theme and atomized, with the render's atomic sheet: drawn once
    /// with no frame, or in a frame of a live tree, as the server draws a page.</summary>
    private static (HtmlNode Root, string Css) Lower(VisualNode node, bool framed)
    {
        if (!framed)
        {
            var sink = new StyleSink();
            return (WebRealizer.Lower(node, App, TypeScale.None, sink).Render(), sink.Css);
        }
        var channels = new RenderChannels(App);
        var host = new MarkupHost(App);
        host.Build(node);
        var lowered = host.Lower(channels).Render();
        host.EndFrame();
        host.Owner.UnmountAll();
        return (lowered, channels.Styles.Css);
    }

    /// <summary>The sheet without the section's block and its ink's rule.</summary>
    private static string Rules(string css, string block, string ink) => string.Join('\n', css.Split('}')
        .Where(rule => !rule.Contains(block, StringComparison.Ordinal) && !rule.Contains(ink, StringComparison.Ordinal)));

    private static int Occurrences(string text, string part) => text.Split(part).Length - 1;

    private static string[] Classes(HtmlNode node) =>
        (node.Attributes.GetValueOrDefault("class") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);

    private static IEnumerable<HtmlNode> Descendants(HtmlNode node) =>
        new[] { node }.Concat((node.Children ?? []).SelectMany(Descendants));

    private static HtmlNode Children(HtmlNode node) => new() { Tag = "children", Children = node.Children };
}
