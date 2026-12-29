using System.Runtime.CompilerServices;
using System.Text;
using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The atomic style pipeline's C# half (docs/STYLE-SEMANTICS-PLAN.md §2). The FIXTURE test is the
/// load-bearing one: it pins declaration→class for a canonical set into a shared JSON the vitest
/// twin replays — if either side's hash, var-rewrite or class format drifts, one of the two suites
/// fails and hydration-by-class-identity would have broken. Refresh with EQ_UPDATE_ATOMIC_FIXTURE=1.
/// </summary>
public class StyleAtomizerTests
{
    private static string FixturePath([CallerFilePath] string sourcePath = "")
    {
        var repoRoot = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));
        return Path.Combine(repoRoot, "src", "eQuantic.UI.Runtime", "src", "shared", "style-atomizer.fixture.json");
    }

    // The canonical declaration set: plain values, theme-var rewrites, composites (border/gradient).
    private static readonly (string Prop, string Value)[] Canonical =
    [
        ("padding", "0 16px 0 16px"),
        ("border-radius", "10px"),
        ("box-sizing", "border-box"),
        ("width", "100%"),
        ("flex", "1 1 0%"),
        ("background-color", TokenCss.Value(PhotonTheme.Instance.Surface)),
        ("color", TokenCss.Value(PhotonTheme.Instance.TextPrimary)),
        ("border", $"1px solid {TokenCss.Value(PhotonTheme.Instance.BorderStrong)}"),
        ("background-color", TokenCss.Value(PhotonTheme.Instance.Colors(Variant.Primary).Base)),
        // The mono stack, which the SERVER writes here and the CLIENT writes in lowering/text.ts. Its
        // atomic class is a hash of the declaration, so the two spellings have to be identical to
        // the character or a page mints two classes for one style and re-paints on hydration.
        // Pinning it through the shared fixture is what makes a drift on either side fail a build.
        ("font-family", TokenCss.MonoStack),
        // A VENDOR PAIR: both spellings are one declaration and must land on ONE class, whose rule
        // carries both names. Alone, the prefixed one is dropped whole by an engine that only takes
        // the standard name — the class was on the element and did nothing.
        ("backdrop-filter", "blur(8px)"),
        ("-webkit-backdrop-filter", "blur(8px)"),
        // A declaration whose hash starts as an adaptive gate's name does (vc191n): both twins write its
        // class outside the gates' namespace, or the runtime takes it for a gate (#2133).
        ("height", "38px"),
        // A variable a subtree redeclares on its root is a class, not an inline tail: both twins hold the same list
        // of them, or the class the server wrote is dropped where the browser renders the root again (#343).
        ("--eq-rem", "20.8px"),
    ];

    /// <summary>
    /// A theme an app can write and the shipped palette does not hold, where a role's whole value sits inside another
    /// role's written colour: the fixture names it (<c>"theme":"shared-pair"</c>) and the twin replays these entries
    /// under the same theme. A composite value is read once, so each fallback is the role's own pair (#2009).
    /// </summary>
    private static readonly SharedPairTheme SharedPair = new(PhotonTheme.Instance);

    private static readonly (string Prop, string Value)[] SharedPairCanonical =
    [
        ("border", $"1px solid {TokenCss.Value(SharedPair.BorderStrong)}"),
        ("border", $"1px solid {TokenCss.Value(SharedPair.Border)}"),
        ("box-shadow", $"0 0 0 1px {TokenCss.Value(SharedPair.BorderStrong)}, 0 0 0 2px {TokenCss.Value(SharedPair.Border)}"),
    ];

    [Fact]
    public void CanonicalDeclarations_MatchTheSharedFixture()
    {
        var sink = new StyleSink();
        var json = new StringBuilder("[\n");
        var first = true;
        Append(PhotonTheme.Instance, null, Canonical);
        Append(SharedPair, "shared-pair", SharedPairCanonical);
        json.Append("\n]\n");

        void Append(IAppTheme theme, string? name, (string Prop, string Value)[] declarations)
        {
            var vars = ThemeVarMap.For(theme);
            foreach (var (prop, value) in declarations)
            {
                var rewritten = vars.Rewrite(value);
                var className = sink.ClassFor(prop, rewritten);
                if (!first) json.Append(",\n");
                first = false;
                json.Append(name is null ? "  {" : $"  {{\"theme\":\"{name}\",");
                json.Append($"\"prop\":\"{prop}\",\"value\":{System.Text.Json.JsonSerializer.Serialize(value)}," +
                            $"\"rewritten\":{System.Text.Json.JsonSerializer.Serialize(rewritten)},\"class\":\"{className}\"}}");
            }
        }

        var path = FixturePath();
        if (Environment.GetEnvironmentVariable("EQ_UPDATE_ATOMIC_FIXTURE") == "1")
        {
            File.WriteAllText(path, json.ToString());
            return;
        }

        File.Exists(path).Should().BeTrue($"run once with EQ_UPDATE_ATOMIC_FIXTURE=1 to create {path}");
        File.ReadAllText(path).Should().Be(json.ToString(),
            "the C# atomizer and the TS twin must hash identically — regenerate with EQ_UPDATE_ATOMIC_FIXTURE=1 and re-run vitest");
    }

    private static string OwnershipFixturePath([CallerFilePath] string sourcePath = "")
    {
        var repoRoot = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));
        return Path.Combine(repoRoot, "src", "eQuantic.UI.Runtime", "src", "shared", "style-atomizer-ownership.fixture.json");
    }

    /// <summary>The family a key is written under: none is the resting rule, <c>scrolled</c> the pinned header's own.</summary>
    private static readonly string?[] Families =
        [null, ":hover", StyleSink.ControlHover, StyleSink.ControlFocus, StyleSink.ControlPressed,
         StyleSink.HeaderScrolled, StyleSink.HeaderCollapsed, "scrolled"];

    private static string Mint(StyleSink sink, string? family, string prop, string value) =>
        family == "scrolled" ? sink.ClassForScrolled(prop, value) : sink.ClassFor(prop, value, family);

    private static string Entry(string? family, string prop, string value, string className, string? rule = null)
    {
        static string J(string? text) => text is null ? "null" : System.Text.Json.JsonSerializer.Serialize(text);
        return $"{{\"family\":{J(family)},\"prop\":{J(prop)},\"value\":{J(value)},\"class\":{J(className)}"
            + (rule is null ? "}" : $",\"rule\":{J(rule)}}}");
    }

    /// <summary>
    /// Both producers write the same rule, for every family, and name the same keys alike when two of them share a hash,
    /// in every order the fixture holds: C# writes the file (<c>EQ_UPDATE_ATOMIC_FIXTURE=1</c>) and the twin replays it
    /// (#1947). The rule's text is what the browser compares a served sheet's rules with, so a drift in either writer is
    /// a failed test before it is a repainted page.
    /// </summary>
    [Fact]
    public void EveryFamilysRule_AndEveryProbe_MatchTheSharedFixture()
    {
        (string Prop, string Value)[] declarations =
        [
            ("padding", "8px"),
            ("backdrop-filter", "blur(8px)"),
            ("background-image", "url(\"https://cdn.example.com/a</style>b.png\")"),
            ("background-image", DataUrl.Css("https://cdn.example.com/c{d}.png")),
        ];
        var rules = new List<string>();
        foreach (var family in Families)
            foreach (var (prop, value) in declarations)
            {
                var sink = new StyleSink();
                var className = Mint(sink, family, prop, value);
                rules.Add("    " + Entry(family, prop, value, className, sink.Css));
            }

        // What a declaration's own rule says of the words in the element (WordRoom, #2930): those that say something, and
        // beside each the ones that look like it and say nothing.
        (string? Family, string Prop, string Value)[] ofWords =
        [
            (null, "grid-template-columns", "auto minmax(0, 1fr)"), (null, "grid-template-columns", "40px auto"),
            (null, "grid-template-columns", "40px auto 40px"), (null, "grid-template-columns", "auto"),
            (null, "grid-template-columns", "minmax(0, 1fr) 40px"),
            (null, "grid-template-columns", "repeat(auto-fill, minmax(min(120px, 100%), 1fr))"),
            (null, "width", "240px"), (null, "width", "12.5px"), (null, "width", "100%"), (null, "width", "50%"),
            (":hover", "width", "240px"),
            (null, "width", "100vw"), (null, "width", "calc(100vw - 120px)"), (null, "width", "calc(100% - 8px)"),
            (null, "width", "fit-content"),
        ];
        foreach (var (family, prop, value) in ofWords)
        {
            var sink = new StyleSink();
            var className = Mint(sink, family, prop, value);
            rules.Add("    " + Entry(family, prop, value, className, sink.Css));
        }

        (string? Family, string Prop, string Value) hidden = (null, "display", "none");
        (string? Family, string Prop, string Value) one = (null, "background-image", SourceOne);
        (string? Family, string Prop, string Value) two = (null, "background-image", SourceTwo);
        (string? Family, string Prop, string Value) source = (null, "background-image", SourceOfAHiddenDeclarationsName);
        (string? Family, string Prop, string Value) state = (":hover", "background-image", SourceOfAStatesName);
        (string? Family, string Prop, string Value) scroll = ("scrolled", "background-image", SourceOfAScrollsName);
        (string? Family, string Prop, string Value) probed = (null, "background-image", SourceOfAProbedName);
        (string? Family, string Prop, string Value)[][] sequences =
        [
            [one, two], [two, one],
            [hidden, source], [source, hidden],
            [hidden, state], [state, hidden],
            [hidden, scroll], [scroll, hidden],
            [hidden, source, probed], [probed, source, hidden],
            [hidden, source, state, scroll], [scroll, state, source, hidden],
        ];
        var orders = new List<string>();
        foreach (var sequence in sequences)
        {
            var sink = new StyleSink();
            var entries = sequence.Select(k => "      " + Entry(k.Family, k.Prop, k.Value, Mint(sink, k.Family, k.Prop, k.Value)));
            orders.Add("    [\n" + string.Join(",\n", entries) + "\n    ]");
        }

        // A sheet with adaptive gates, whose first rule reads as a declaration's own, and a source that spells a gate's name:
        // without the declarations a gate's rules look like, and with them.
        (string? Family, string Prop, string Value) spelled = (null, "background-image", "url(\"https://cdn.example.com/a.eq-vx1200/b.png\")");
        (string? Family, string Prop, string Value)[][] beside =
            [[spelled], [spelled, hidden, (null, "display", "contents"), (":hover", "display", "none")]];
        var gated = new List<string>();
        foreach (var keys in beside)
        {
            var sink = new StyleSink();
            foreach (var gate in (string[])["eq-vc600", "eq-vm600-840", "eq-vx840"]) sink.AddAdaptiveGate(gate);
            var entries = keys.Select(k => "      " + Entry(k.Family, k.Prop, k.Value, Mint(sink, k.Family, k.Prop, k.Value))).ToList();
            gated.Add($"    {{\"css\":{System.Text.Json.JsonSerializer.Serialize(sink.Css)},\"entries\":[\n{string.Join(",\n", entries)}\n    ]}}");
        }

        var json = "{\n  \"rules\": [\n" + string.Join(",\n", rules) + "\n  ],\n  \"sequences\": [\n"
            + string.Join(",\n", orders) + "\n  ],\n  \"gated\": [\n" + string.Join(",\n", gated) + "\n  ]\n}\n";

        var path = OwnershipFixturePath();
        if (Environment.GetEnvironmentVariable("EQ_UPDATE_ATOMIC_FIXTURE") == "1")
        {
            File.WriteAllText(path, json);
            return;
        }

        File.Exists(path).Should().BeTrue($"run once with EQ_UPDATE_ATOMIC_FIXTURE=1 to create {path}");
        File.ReadAllText(path).Should().Be(json,
            "the C# sink and the TS registry must write the same rules and the same probed names — regenerate with EQ_UPDATE_ATOMIC_FIXTURE=1 and re-run vitest");
    }

    /// <summary>
    /// The pair is ONE class, and its rule says both names — with the standard one LAST, so an
    /// engine that understands both lands on it.
    /// </summary>
    [Fact]
    public void AVendorPrefix_SharesItsClassWithTheStandardProperty()
    {
        var sink = new StyleSink();

        var standard = sink.ClassFor("backdrop-filter", "blur(8px)");
        var prefixed = sink.ClassFor("-webkit-backdrop-filter", "blur(8px)");

        prefixed.Should().Be(standard, "a prefix is the same declaration written for another engine");
        sink.Css.Should().Contain("-webkit-backdrop-filter:blur(8px);backdrop-filter:blur(8px)");
    }

    [Fact]
    public void ThemeColors_RewriteToVariables_WithResolvedFallbacks()
    {
        var vars = ThemeVarMap.For(PhotonTheme.Instance);
        var surface = TokenCss.Value(PhotonTheme.Instance.Surface);

        vars.Rewrite(surface).Should().Be($"var(--eq-color-surface, {surface})");
        // Composite values rewrite inside (the border shorthand keeps its structure).
        vars.Rewrite($"1px solid {surface}").Should().Be($"1px solid var(--eq-color-surface, {surface})");
        // Unknown colors pass through untouched.
        vars.Rewrite("#123456").Should().Be("#123456");
    }

    /// <summary>
    /// A token color that is a PREFIX of a longer hex literal must NOT be rewritten inside it.
    /// Hex colors are variable-length, so an opaque token (<c>#ffffff</c>) is a prefix of its own
    /// translucent form (<c>#ffffff0a</c>); rewriting the prefix strands the alpha outside the var
    /// (<c>var(--x, #ffffff)0a</c>) — invalid CSS the browser drops entirely, so the declaration
    /// silently disappears. Found by the site dogfood: a hero grid line of white-at-4% vanished.
    /// </summary>
    [Fact]
    public void TranslucentVariantOfATokenColor_IsNotCorruptedByPrefixRewriting()
    {
        var theme = PhotonTheme.Instance;
        var vars = ThemeVarMap.For(theme);
        var surface = TokenCss.Value(theme.Surface);

        // Sanity: the token itself still rewrites.
        vars.Rewrite(surface).Should().Be($"var(--eq-color-surface, {surface})");

        // A LONGER hex literal that merely STARTS with the token must pass through untouched.
        // The real-world trigger (found by the site dogfood) is a same-in-both-modes token that
        // serializes as a bare hex — an opaque `#ffffff` next to a hero grid line of `#ffffff0a`.
        var extended = surface + "0a";
        vars.Rewrite(extended).Should().Be(extended,
            "the trailing hex digits extend the literal into a DIFFERENT color; rewriting the "
            + "prefix would strand them outside the var() and produce CSS the browser drops");

        // Same rule inside a composite value (the grid pattern's gradient layers).
        var gradient = $"linear-gradient(to right, {extended} 1px, transparent 1px)";
        vars.Rewrite(gradient).Should().Be(gradient);

        // And a genuine occurrence inside a composite still rewrites.
        vars.Rewrite($"1px solid {surface}").Should().Be($"1px solid var(--eq-color-surface, {surface})");
    }

    /// <summary>
    /// The names an adaptive gate takes (<c>eq-v</c> and <c>c</c>, <c>m</c> or <c>x</c>) are the gates' alone:
    /// the runtime tells a gate by its name, and the sink keeps both under one dictionary of names, so a
    /// declaration whose hash starts as a gate's does is written after an underscore. <c>height:38px</c>
    /// hashed to <c>vc191n</c>, and the box that carried it was taken for a gate's arm, which draws no box
    /// (#2133).
    /// </summary>
    [Fact]
    public void ADeclaration_IsNeverNamedAsAnAdaptiveGateIs()
    {
        var sink = new StyleSink();

        StyleAtomizer.Hash("height:38px").Should().Be("vc191n", "the hash spells the start of a compact gate's name");
        var className = sink.ClassFor("height", "38px");

        className.Should().Be("eq-_vc191n", "an underscore is outside base 36, so no other class is named so");
        sink.Css.Should().Contain(".eq-_vc191n{height:38px}");
    }

    // Declarations whose hash is the same 32-bit name as another declaration's (#1947). Each source is what an app takes
    // from its data; the values are measured against the hash, and the test below says so before it relies on them.
    private const string SourceOne = "url(\"https://cdn.example.com/avatars/112789.png\")";
    private const string SourceTwo = "url(\"https://cdn.example.com/avatars/349192.png\")";
    private const string SourceOfAHiddenDeclarationsName = "url(\"https://cdn.example.com/u/77774366.png\")";
    private const string SourceOfAStatesName = "url(\"https://cdn.example.com/f/973282135.png\")";
    private const string SourceOfAScrollsName = "url(\"https://cdn.example.com/s/3981741686.png\")";
    // A resting declaration whose own name is the NEXT name the source of a hidden declaration's name is offered.
    private const string SourceOfAProbedName = "url(\"https://cdn.example.com/w/2058820986.png\")";

    /// <summary>The first probe is the key's hash alone, as it has always been: what the cases below rely on.</summary>
    [Fact]
    public void TheCasesOfTheOwnershipTests_ShareTheNamesTheyAreWrittenToShare()
    {
        StyleAtomizer.Hash($"background-image:{SourceOne}").Should().Be(StyleAtomizer.Hash($"background-image:{SourceTwo}"));
        StyleAtomizer.Hash($"background-image:{SourceOfAHiddenDeclarationsName}").Should().Be(StyleAtomizer.Hash("display:none"));
        StyleAtomizer.Hash($":hover|background-image:{SourceOfAStatesName}").Should().Be(StyleAtomizer.Hash("display:none"));
        StyleAtomizer.Hash($"scrolled|background-image:{SourceOfAScrollsName}").Should().Be(StyleAtomizer.Hash("display:none"));
        StyleAtomizer.Hash($"background-image:{SourceOfAProbedName}").Should().Be(
            StyleAtomizer.Hash($"background-image:{SourceOfAHiddenDeclarationsName}\u00041"));
    }

    /// <summary>
    /// Many declarations that share one hash share every name they are offered, so the last walks past all the others':
    /// each is read once whatever it walks, since a walk that read its declaration again at every name cost a server the
    /// square of their number times their length for one page. The bound is far over what the walk takes and far under
    /// what reading again takes, four billion characters here.
    /// </summary>
    [Fact]
    public void ManyDeclarationsThatShareAHash_AreEachReadOnce_AndNamedApart()
    {
        const int count = 400;
        const uint inverseOfThePrime = 899433627;
        var start = $"background-image:url(\"{new string('a', 50_000)}";
        var state = StyleAtomizer.HashState(start);
        var preimage = StyleAtomizer.HashState("z", state) * inverseOfThePrime;
        var declarations = new List<string>();
        for (var i = 0; declarations.Count < count; i++)
        {
            // The last character of the address is solved for: the one that brings it to the state they all share.
            var middle = i.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var last = StyleAtomizer.HashState(middle, state) ^ preimage;
            if (last is > 127 and < 0xD800) declarations.Add($"{start}{middle}{(char)last}\")"["background-image:".Length..]);
        }
        declarations.Select(value => StyleAtomizer.Hash($"background-image:{value}")).Distinct().Should().ContainSingle();

        var sink = new StyleSink();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var names = declarations.ConvertAll(value => sink.ClassFor("background-image", value));
        clock.Stop();

        names.Should().OnlyHaveUniqueItems();
        clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(3));
        declarations.ConvertAll(value => sink.ClassFor("background-image", value)).Should().Equal(names, "a declaration keeps its name");
    }

    public static TheoryData<string> HandWritten()
    {
        var names = new TheoryData<string>();
        foreach (var name in HandWrittenClasses.Names) names.Add(name);
        return names;
    }

    /// <summary>
    /// A class the theme's stylesheet and the lowerings write by hand is never a declaration's, whatever the declaration
    /// hashes to: the source here is written to hash to it, and takes its next name.
    /// </summary>
    [Theory]
    [MemberData(nameof(HandWritten))]
    public void AClassWrittenByHand_IsNeverADeclarations(string written)
    {
        var declaration = ASourceNamed(written);
        var sink = new StyleSink();

        var className = sink.ClassFor("background-image", declaration["background-image:".Length..]);

        className.Should().Be(StyleAtomizer.AtomicClass(StyleAtomizer.HashState(declaration), 1));
        sink.Css.Should().Be($".{className}{{{declaration}}}");
    }

    public static TheoryData<string> SelectedByTheStylesheet() => [.. SelectedDeclarations.All];

    /// <summary>
    /// A class the theme's stylesheet selects by is its declaration's, whatever the page draws first (#2912): a source written
    /// to hash to it and drawn before takes its next name, or what the rule says of the declaration would be said of the picture
    /// and not of what it was written for.
    /// </summary>
    [Theory]
    [MemberData(nameof(SelectedByTheStylesheet))]
    public void AClassTheStylesheetSelectsBy_IsItsDeclarations_WhateverIsNamedFirst(string declaration)
    {
        var name = StyleSink.ClassOf(declaration);
        var source = ASourceNamed(name);
        var said = declaration.Split(':', 2);
        var sink = new StyleSink();

        var other = sink.ClassFor("background-image", source["background-image:".Length..]);
        var own = sink.ClassFor(said[0], said[1]);

        own.Should().Be(name);
        other.Should().Be(StyleAtomizer.AtomicClass(StyleAtomizer.HashState(source), 1));
        sink.Css.Should().Contain($".{name}{{{declaration}").And.NotContain($".{name}{{{source}");
        sink.ClassFor(said[0], said[1]).Should().Be(name, "a declaration keeps its name");
        ThemeStylesheet.Generate(PhotonTheme.Instance).Should().Contain($".{name}", "a declaration nothing selects by leaves the list");
    }

    /// <summary>Two of them are never one name, and one that is not among them has none to select by.</summary>
    [Fact]
    public void TheClassesTheStylesheetSelectsBy_AreOneEach_AndNoOtherIsGiven()
    {
        SelectedDeclarations.All.Select(StyleSink.ClassOf).Should().OnlyHaveUniqueItems();
        ((Action)(() => StyleSink.ClassOf("padding:8px"))).Should().Throw<ArgumentException>().WithMessage("*padding:8px*");
    }

    /// <summary>A picture's address whose declaration the hash gives <paramref name="written"/>: the last character of the
    /// address is solved for.</summary>
    private static string ASourceNamed(string written)
    {
        const uint inverseOfThePrime = 899433627;
        const string start = "background-image:url(\"https://cdn.example.com/";
        var state = written["eq-".Length..].Aggregate(0u, (value, digit) =>
            value * 36 + (uint)(char.IsAsciiDigit(digit) ? digit - '0' : digit - 'a' + 10));
        foreach (var ch in ")\"") state = (state * inverseOfThePrime) ^ ch;
        var declaration = Enumerable.Range(0, int.MaxValue)
            .Select(i => (Text: $"{start}{i}", Last: StyleAtomizer.HashState($"{start}{i}") ^ (state * inverseOfThePrime)))
            .Where(found => found.Last is > 127 and < 0xD800)
            .Select(found => $"{found.Text}{(char)found.Last}\")").First();
        StyleAtomizer.AtomicClass(StyleAtomizer.HashState(declaration), 0).Should().Be(written, "the name the hash offers");
        return declaration;
    }

    /// <summary>
    /// The walk of a hash goes on from where the last key of that hash stopped, and answers the names a walk from the start
    /// would: each name is offered once, whatever number of keys share the hash, and one another key holds is passed.
    /// </summary>
    [Fact]
    public void TheWalkOfAHash_OffersEachNameOnce_AndPassesTheNamesAlreadyHeld()
    {
        const int count = 10_000;
        var state = StyleAtomizer.HashState("display:none");
        var held = new[] { 0, 1, 40 }.Select(probe => StyleAtomizer.AtomicClass(state, probe)).ToHashSet();
        var taken = new HashSet<string>(held);
        var probes = new NameProbes();
        var offered = 0;

        var given = Enumerable.Range(0, count).Select(_ => probes.Take(state, (of, probe) =>
        {
            offered++;
            return StyleAtomizer.AtomicClass(of, probe);
        }, taken.Add)).ToList();

        offered.Should().Be(count + held.Count, "each name is offered to one key");
        given.Should().Equal(Enumerable.Range(0, count + held.Count).Select(probe => StyleAtomizer.AtomicClass(state, probe))
            .Where(name => !held.Contains(name)));
    }

    /// <summary>The sink takes that walk: twenty thousand declarations of one hash are named in the time their number asks
    /// for, where each walk from the start offered two hundred million names.</summary>
    [Fact]
    public void TheSink_NamesManyDeclarationsOfOneHash_WithoutWalkingPastEachOther()
    {
        const int count = 20_000;
        const uint inverseOfThePrime = 899433627;
        const string start = "background-image:url(\"";
        var state = StyleAtomizer.HashState(start);
        var preimage = StyleAtomizer.HashState("z", state) * inverseOfThePrime;
        var declarations = new List<string>();
        for (var i = 0; declarations.Count < count; i++)
        {
            var middle = i.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var last = StyleAtomizer.HashState(middle, state) ^ preimage;
            if (last is > 127 and < 0xD800) declarations.Add($"{start}{middle}{(char)last}\")"["background-image:".Length..]);
        }

        var sink = new StyleSink();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var names = declarations.ConvertAll(value => sink.ClassFor("background-image", value));
        clock.Stop();

        names.Should().OnlyHaveUniqueItems();
        clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(3));
    }

    /// <summary>
    /// A key walks as many names as it takes: the name it is offered second is another key's own, and it takes the
    /// third, in either order. The probe sequence is a pure function of the key.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AKeyWhoseSecondNameIsTakenWalksOn(bool reversed)
    {
        var sink = new StyleSink();
        string hidden, source, probed;
        if (reversed)
        {
            probed = sink.ClassFor("background-image", SourceOfAProbedName);
            source = sink.ClassFor("background-image", SourceOfAHiddenDeclarationsName);
            hidden = sink.ClassFor("display", "none");
        }
        else
        {
            hidden = sink.ClassFor("display", "none");
            source = sink.ClassFor("background-image", SourceOfAHiddenDeclarationsName);
            probed = sink.ClassFor("background-image", SourceOfAProbedName);
        }

        new[] { hidden, source, probed }.Distinct().Should().HaveCount(3);
        sink.Css.Should().Contain($".{hidden}{{display:none}}")
            .And.Contain($".{source}{{background-image:{SourceOfAHiddenDeclarationsName}}}")
            .And.Contain($".{probed}{{background-image:{SourceOfAProbedName}}}");
        sink.Css.Count(ch => ch == '{').Should().Be(3, "one rule for each key");
    }

    /// <summary>Two sources that share a name, in both orders: each element is drawn by a rule whose declaration is its own.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TwoSourcesThatShareAName_AreEachDrawnByTheirOwnRule(bool reversed)
    {
        var sink = new StyleSink();
        var (first, second) = reversed ? (SourceTwo, SourceOne) : (SourceOne, SourceTwo);

        var firstClass = sink.ClassFor("background-image", first);
        var secondClass = sink.ClassFor("background-image", second);

        secondClass.Should().NotBe(firstClass, "a name belongs to one declaration");
        sink.Css.Should().Contain($".{firstClass}{{background-image:{first}}}")
            .And.Contain($".{secondClass}{{background-image:{second}}}");
        sink.Css.Count(ch => ch == '{').Should().Be(2, "one rule for each source");
        sink.ClassFor("background-image", first).Should().Be(firstClass, "a declaration keeps the name it was given");
        sink.ClassFor("background-image", second).Should().Be(secondClass);
    }

    /// <summary>A source that takes a hidden declaration's name, in both orders: the hidden element stays the only one hidden.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASourceThatTakesAHiddenDeclarationsName_NeitherHidesNorShowsTheOther(bool sourceFirst)
    {
        var sink = new StyleSink();
        string hidden, source;
        if (sourceFirst)
        {
            source = sink.ClassFor("background-image", SourceOfAHiddenDeclarationsName);
            hidden = sink.ClassFor("display", "none");
        }
        else
        {
            hidden = sink.ClassFor("display", "none");
            source = sink.ClassFor("background-image", SourceOfAHiddenDeclarationsName);
        }

        source.Should().NotBe(hidden);
        sink.HidesAt(hidden, 400f).Should().BeTrue();
        sink.HidesAt(source, 400f).Should().BeFalse("the element with the source is not the hidden one");
        sink.Css.Should().Contain($".{hidden}{{display:none}}")
            .And.Contain($".{source}{{background-image:{SourceOfAHiddenDeclarationsName}}}");
    }

    /// <summary>
    /// A state's key and a scroll's key meet a resting declaration's name through the same walk, in both orders, and the
    /// rule each class is drawn by keeps its own family's selector.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AStateThatMeetsARestingDeclarationsName_KeepsItsOwnFamilyAndItsOwnRule(bool restingFirst)
    {
        var sink = new StyleSink();
        string resting, state, scroll;
        if (restingFirst)
        {
            resting = sink.ClassFor("display", "none");
            state = sink.ClassFor("background-image", SourceOfAStatesName, ":hover");
            scroll = sink.ClassForScrolled("background-image", SourceOfAScrollsName);
        }
        else
        {
            scroll = sink.ClassForScrolled("background-image", SourceOfAScrollsName);
            state = sink.ClassFor("background-image", SourceOfAStatesName, ":hover");
            resting = sink.ClassFor("display", "none");
        }

        new[] { resting, state, scroll }.Distinct().Should().HaveCount(3, "three declarations, three names");
        sink.HidesAt(resting, 400f).Should().BeTrue();
        sink.HidesAt(state, 400f).Should().BeFalse("a state never hides the element at rest");
        sink.HidesAt(scroll, 400f).Should().BeFalse();
        sink.Css.Should().Contain($".{resting}{{display:none}}")
            .And.Contain($"@media (hover: hover){{{StyleSink.StateSelector(":hover", state)}{{background-image:{SourceOfAStatesName}}}}}")
            .And.Contain($".{scroll}[{StyleSink.ScrolledMarker}]{{background-image:{SourceOfAScrollsName}}}");
    }

    [Fact]
    public void Sink_Deduplicates_AndEmitsSortedRules()
    {
        var sink = new StyleSink();
        var a = sink.ClassFor("padding", "16px");
        var b = sink.ClassFor("padding", "16px");
        var c = sink.ClassFor("gap", "8px");

        a.Should().Be(b, "identical declarations are the same class");
        sink.Css.Count(ch => ch == '{').Should().Be(2, "two DISTINCT declarations, two rules");
        sink.Css.Should().Contain($".{a}{{padding:16px}}").And.Contain($".{c}{{gap:8px}}");
    }

    [Fact]
    public void AtomizedTree_CarriesSortedClasses_AndOnlyCustomPropsInline()
    {
        var style = new HtmlStyle
        {
            Padding = "16px",
            BackgroundColor = TokenCss.Value(PhotonTheme.Instance.Surface),
            CustomProperties = new Dictionary<string, string> { ["--eq-x"] = "42px" },
        };
        var sink = new StyleSink();
        var classes = StyleAtomizer.Atomize(style, ThemeVarMap.For(PhotonTheme.Instance), sink);

        classes.Split(' ').Should().HaveCount(2).And.BeInAscendingOrder(
            "the class attribute is order-independent (sorted) so both producers emit the same string");
        style.CustomProperties.Should().ContainKey("--eq-x", "tier-3 inputs are not atomized");
    }
}
