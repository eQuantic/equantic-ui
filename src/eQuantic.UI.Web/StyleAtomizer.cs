using System.Collections.Frozen;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// The web half of the style pipeline (docs/STYLE-SEMANTICS-PLAN.md §2): every REGULAR style
/// declaration becomes one ATOMIC CSS RULE, deduplicated app-wide — a style value is immutable, so
/// identical declarations are the same declaration, hashed to the same class name. The 100th card
/// adds zero bytes of CSS and a handful of short class names, instead of a full inline style string.
/// Custom properties (<c>--*</c>) are tier 3 — per-element inputs that stay inline by design — but for the
/// ones a subtree redeclares on its root (<see cref="SubtreeVariables"/>): the theme's two face variables
/// (#2300), its spacing variables (#2448) and the length type is a function of (#343), which are atomized like any
/// declaration.
/// The TypeScript runtime carries a byte-identical twin (<c>style-atomizer.ts</c>): both sides hash
/// the same declaration text to the same class, so SSR markup and client lowering agree by CLASS
/// IDENTITY and hydration never repaints. The twin pair is cross-pinned by a shared fixture.
/// </summary>
public static class StyleAtomizer
{
    /// <summary>
    /// One atomic class per declaration; classes come back SORTED so the joined attribute is
    /// order-independent (the C# realizer and the TS lowering may compute properties in different
    /// orders yet must emit the same class attribute). Theme-sourced colors are rewritten to
    /// <c>var(--eq-color-*, fallback)</c> so the RULES are theme-independent — swapping the theme
    /// swaps variables, never rules.
    /// </summary>
    public static string Atomize(HtmlStyle style, ThemeVarMap vars, StyleSink sink)
    {
        var classes = new List<string>();
        AtomizeInto(classes, style, vars, sink);
        classes.Sort(StringComparer.Ordinal);
        return string.Join(" ", classes);
    }

    /// <summary>The class of each declaration of <paramref name="style"/>, added to <paramref name="classes"/> unsorted.</summary>
    private static void AtomizeInto(List<string> classes, HtmlStyle style, ThemeVarMap vars, StyleSink sink)
    {
        foreach (var declaration in style.EnumerateDeclarations())
        {
            var value = vars.Rewrite(declaration.Value);
            AddOnce(classes, sink.ClassFor(declaration.Key, value));
        }
        if (style.CustomProperties is { } custom)
        {
            foreach (var name in SubtreeVariables)
                if (custom.TryGetValue(name, out var value)) AddOnce(classes, sink.ClassFor(name, vars.Rewrite(value)));
        }
    }

    /// <summary>
    /// The custom properties that are declarations like any other, because a subtree redeclares them on its
    /// child's own element: the theme's text and code face variables and its ten spacing variables, which a
    /// section's scope writes (#2300, #2448), and <see cref="TokenCss.RemVariable"/>, which a tree lowered at a text size its host stated
    /// writes (#343). They are no per-element input: a theme has a dozen, a page a handful, and none carries
    /// a value of one instance. And they cannot stay inline: the runtime lowers a component again alone and
    /// replays what its parents did to its root as an attribute difference, and a <c>style</c> attribute is
    /// replayed whole, so a parent's inline tail wrote back the old value of the child's own variables. A class
    /// is replayed by its place in the set. Every other custom property stays inline. The TypeScript twin is
    /// <c>SUBTREE_VARIABLES</c>.
    /// </summary>
    internal static readonly IReadOnlyList<string> SubtreeVariables =
    [
        TokenCss.FontFamilyVariable, TokenCss.FontMonoVariable,
        .. Enum.GetValues<SpaceStep>().Where(step => step != SpaceStep.None).Select(TokenCss.SpaceVariable),
        TokenCss.RemVariable,
        // The slot a state's inset border is drawn in (#712): declared blank at rest and written by a state's rule,
        // which an inline declaration would outrank.
        TokenCss.BorderInsetVariable,
    ];

    /// <summary>The custom properties of <paramref name="custom"/> that stay inline: all of them but the
    /// ones a subtree redeclares, which <see cref="Atomize"/> made classes of.</summary>
    private static Dictionary<string, string>? InlineTail(Dictionary<string, string>? custom)
    {
        if (custom is null || !SubtreeVariables.Any(custom.ContainsKey)) return custom;
        var tail = new Dictionary<string, string>(custom, custom.Comparer);
        foreach (var name in SubtreeVariables) tail.Remove(name);
        return tail;
    }

    /// <summary>
    /// Post-pass over a realized tree: converts every element's style object into atomic classes
    /// (collected into <paramref name="sink"/>), leaving inline ONLY the custom-property tail, the variables
    /// a subtree redeclares taken out of it (<see cref="SubtreeVariables"/>).
    /// This is the single choke point — the 39 per-node style computations upstream stay untouched.
    /// <para>
    /// A literal is read back to the variable of the colours in effect where its element was LOWERED (#2310): on the
    /// element a section's scope stands on and below it, the section's (<see cref="RealizedElement.Colors"/>). Read through
    /// the page's, a section's literal that equals a colour of the page would name a variable the scope declares
    /// otherwise, and be drawn in another colour. The browser atomizes as it lowers, with the same colours in effect.
    /// </para>
    /// </summary>
    public static void AtomizeTree(HtmlElement element, ThemeVarMap vars, StyleSink sink)
    {
        var atomic = new List<string>();
        if (element is RealizedElement { Colors: { } colors })
        {
            vars = colors.Variables;
            AddOnce(atomic, sink.ClassForBlock(colors.Block));
        }
        if (element is RealizedElement { ScrollbarColor: { } scrollbars })
            AddOnce(atomic, sink.ClassFor("scrollbar-color", scrollbars));
        if (element.Style is { } style) AtomizeInto(atomic, style, vars, sink);
        if (atomic.Count > 0)
        {
            atomic.Sort(StringComparer.Ordinal);
            var classes = string.Join(" ", atomic);
            element.ClassName = string.IsNullOrEmpty(element.ClassName) ? classes : $"{element.ClassName} {classes}";
        }
        if (element.Style is { } inline)
        {
            element.Style = InlineTail(inline.CustomProperties) is { Count: > 0 } tail
                ? new HtmlStyle { CustomProperties = tail }
                : null;
        }

        // Spec S6: an adaptive gate registers its fixed media blob (idempotent) — the class shows
        // the variant only inside its size-class range (display:contents/none, zero JS).
        if (element is IAdaptiveGated { AdaptiveGate: { } gate })
        {
            sink.AddAdaptiveGate(gate);
            element.ClassName = string.IsNullOrEmpty(element.ClassName) ? gate : $"{element.ClassName} {gate}";
        }

        // Scroll-linked variant classes (Pinned.ScrolledStyle) — root-gated rules, appended like
        // pseudo variants.
        if (element is IScrolledStyled { ScrolledDeclarations: { Count: > 0 } scrolledDecls })
        {
            var scrolledClasses = new List<string>();
            foreach (var (prop, value) in scrolledDecls)
                AddOnce(scrolledClasses, sink.ClassForScrolled(prop, vars.Rewrite(value)));
            scrolledClasses.Sort(StringComparer.Ordinal);
            var joinedScrolled = string.Join(" ", scrolledClasses);
            element.ClassName = string.IsNullOrEmpty(element.ClassName)
                ? joinedScrolled : $"{element.ClassName} {joinedScrolled}";
        }

        // Spec S5 pseudo-variant classes come AFTER the base atomic set — the same order the TS
        // lowering appends them (hydration compares the class attribute as one string).
        if (element is IPseudoStyled { PseudoDeclarations: { Count: > 0 } pseudos })
        {
            var classes = new List<string>();
            foreach (var (pseudo, prop, value) in pseudos)
                AddOnce(classes, sink.ClassFor(prop, vars.Rewrite(value), pseudo));
            classes.Sort(StringComparer.Ordinal);
            var joined = string.Join(" ", classes);
            element.ClassName = string.IsNullOrEmpty(element.ClassName) ? joined : $"{element.ClassName} {joined}";
        }

        foreach (var child in element.Children)
        {
            if (child is HtmlElement childElement)
                AtomizeTree(childElement, vars, sink);
        }
    }

    /// <summary>
    /// A class goes on the element once. The two spellings of a vendor pair hash to ONE class (see
    /// <see cref="StyleSink"/>), and the element listed it twice, once per spelling. The TypeScript
    /// twin is <c>addOnce</c>; the attribute is compared as one string when the page hydrates.
    /// </summary>
    private static void AddOnce(List<string> classes, string className)
    {
        if (!classes.Contains(className)) classes.Add(className);
    }

    /// <summary>
    /// The name a key PROPOSES for its atomic declaration on <paramref name="probe"/>: <c>eq-</c> and the
    /// <see cref="HashName"/> of the key (the declaration, after its pseudo or scroll family), whose
    /// <see cref="HashState"/> is <paramref name="state"/>, the one spelling both twins mint (the TypeScript twin is
    /// <c>atomicClass</c>). Probe 0 is the key's own hash, as it has
    /// always been; probe n is the hash of the key, <c>\u0004</c> and n, so a key that meets a name another declaration
    /// owns walks a sequence that is a pure function of the key.
    /// <para>
    /// A hash only PROPOSES the name: <see cref="StyleSink"/> hands a name out for a key only when it is free or
    /// that key's own, comparing the declaration itself (#1947). Correctness rests on that comparison and never on the
    /// separator, which no declaration written today carries.
    /// </para>
    /// <para>
    /// The names that start <c>eq-v</c> and a gate's kind (<c>c</c>, <c>m</c> or <c>x</c>) are the
    /// adaptive gates' alone (<see cref="AdaptiveGates"/>), so a hash that starts as one does is
    /// written after an underscore, which base 36 never spells: no declaration is named as a gate is,
    /// nor looks like one. The two share the sink's rules by name, and the runtime tells a gate by its
    /// name, so <c>height:38px</c>, whose hash is <c>vc191n</c>, was taken for a compact gate's and
    /// its box for one that draws none: a pressable's content was lifted in the browser and not on the
    /// server, and the page did not hydrate as served (#2133).
    /// </para>
    /// </summary>
    internal static string AtomicClass(uint state, int probe)
    {
        var hash = HashName(state, probe);
        return hash.Length > 1 && hash[0] == 'v' && (hash[1] is 'c' or 'm' or 'x') ? $"eq-_{hash}" : $"eq-{hash}";
    }

    /// <summary>FNV-1a 32-bit over UTF-16 code units, base36 — deterministic, tiny, and trivially
    /// mirrored in TypeScript (charCodeAt sees the same code units).</summary>
    internal static string Hash(string text) => HashName(HashState(text), probe: 0);

    /// <summary>What the hash holds after it read <paramref name="text"/>, going on from <paramref name="state"/>. A key
    /// is read once, however many names it proposes: two keys that share a hash share every probe too, since the hash
    /// goes on from the same 32 bits, so keys written to collide walk past each other's names one by one, and a walk
    /// that read its key again at every step cost the square of their number times their length (#1947).</summary>
    internal static uint HashState(string text, uint state = 2166136261u)
    {
        foreach (var ch in text)
        {
            state ^= ch;
            state *= 16777619u;
        }

        return state;
    }

    /// <summary>The name the text behind <paramref name="state"/> proposes on <paramref name="probe"/>, in base 36: the
    /// hash of the text, and past probe 0 the hash of the text, <c>\u0004</c> and the probe's number.</summary>
    internal static string HashName(uint state, int probe)
    {
        var hash = probe == 0 ? state : HashState($"\u0004{probe}", state);
        const string digits = "0123456789abcdefghijklmnopqrstuvwxyz";
        Span<char> buffer = stackalloc char[8];
        var i = buffer.Length;
        do
        {
            buffer[--i] = digits[(int)(hash % 36)];
            hash /= 36;
        } while (hash > 0);
        return new string(buffer[i..]);
    }
}

/// <summary>Spec S5 channel: elements carrying pseudo-state declarations for the atomizer pass.</summary>
[NotAService]
public interface IPseudoStyled
{
    List<(string Pseudo, string Prop, string Value)> PseudoDeclarations { get; }
}

/// <summary>Scroll-linked channel (Pinned.ScrolledStyle): declarations gated by the header's own
/// <c>data-eq-scrolled</c>.</summary>
[NotAService]
public interface IScrolledStyled
{
    List<(string Prop, string Value)> ScrolledDeclarations { get; }
}

/// <summary>Spec S6 channel: an adaptive-variant wrapper carrying its size-class GATE.</summary>
[NotAService]
public interface IAdaptiveGated
{
    string? AdaptiveGate { get; }
}

/// <summary>
/// The atomic-rule registry of one render (SSR) or one app (client twin): class → declaration,
/// insert-once. <see cref="Css"/> is what the server injects next to the page so hydration sees the
/// exact rules the markup references.
/// </summary>
public sealed class StyleSink
{
    /// <summary>Name to the rule it was minted for.</summary>
    private readonly Dictionary<string, string> _rules = new();

    /// <summary>Rule to the name it was given: a declaration the sink met before keeps its name without a walk.</summary>
    private readonly Dictionary<string, string> _names = new(StringComparer.Ordinal);

    private readonly NameProbes _probes = new();

    /// <summary>The declarations the theme's stylesheet selects by to the name each owns (<see cref="SelectedDeclarations"/>).</summary>
    private static readonly FrozenDictionary<string, string> Selected = SelectedDeclarations.All.ToFrozenDictionary(
        declaration => declaration, declaration => StyleAtomizer.AtomicClass(StyleAtomizer.HashState(declaration), probe: 0), StringComparer.Ordinal);

    private static readonly FrozenSet<string> SelectedNames = Selected.Values.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>The class every element that says <paramref name="declaration"/> at rest carries, whatever the page named
    /// before it, for a rule of the stylesheet to select by. Only a declaration of <see cref="SelectedDeclarations"/> has one:
    /// the name of any other is settled by the page.</summary>
    internal static string ClassOf(string declaration) => Selected.TryGetValue(declaration, out var name) ? name
        : throw new ArgumentException($"`{declaration}` is not one of SelectedDeclarations, so its name is the page's to settle.", nameof(declaration));

    /// <summary>The selectors of <paramref name="declarations"/>, one after another.</summary>
    internal static string Selecting(params string[] declarations) =>
        string.Join(", ", declarations.Select(declaration => $".{ClassOf(declaration)}"));

    /// <summary>
    /// A vendor prefix is not a declaration of its own — it is the SAME declaration written for
    /// another engine, and the two belong in one rule.
    /// <para>
    /// Alone in an atomic class, <c>-webkit-backdrop-filter</c> is dropped whole by engines that
    /// only take the standard name (measured: <c>insertRule</c> leaves an empty rule in Chromium),
    /// so the class existed, was on the element, and did nothing — while the sibling class carrying
    /// the standard property worked. Written as a pair, whichever name an engine knows survives and
    /// the rule is never empty. Both spellings hash to the same declaration, so the pair costs one
    /// class rather than two.
    /// </para>
    /// <para>The TS twin pairs the identical text — the classes are cross-pinned by hash.</para>
    /// </summary>
    private static readonly Dictionary<string, string> VendorPairs = new()
    {
        ["backdrop-filter"] = "-webkit-backdrop-filter",
        ["-webkit-backdrop-filter"] = "backdrop-filter",
    };

    private static string Declaration(string property, string value)
    {
        if (!VendorPairs.TryGetValue(property, out var twin)) return $"{property}:{value}";
        // Prefixed FIRST, standard last: an engine that understands both must land on the standard.
        var prefixed = property.StartsWith('-') ? property : twin;
        var standard = property.StartsWith('-') ? twin : property;
        return $"{prefixed}:{value};{standard}:{value}";
    }

    public string ClassFor(string property, string value) => ClassFor(property, value, pseudo: null);

    /// <summary>Spec S5: a PSEUDO-VARIANT rule of the same atomic family — the declaration only
    /// applies under <paramref name="pseudo"/> (":hover", ":focus-visible"). The pseudo is part of
    /// the hash, so hover and base variants of the same declaration are distinct classes.</summary>
    public string ClassFor(string property, string value, string? pseudo)
    {
        var declaration = Declaration(property, value);
        return Own(pseudo is null ? declaration : $"{pseudo}|{declaration}",
            pseudo is null ? declaration : $"{pseudo}\u0001{declaration}");
    }

    /// <summary>The class of a whole block of declarations, one rule at rest: a section's colours, sixty variables that are
    /// always declared together, so an element carries one name for them and two sections with the same colours share it
    /// (#2310). Owned by its text as a single declaration is.</summary>
    internal string ClassForBlock(string declarations) => Own(declarations, declarations);

    /// <summary>
    /// The name of <paramref name="key"/>, which the sink hands out only for the declaration it was minted for (#1947).
    /// The hash only proposes a name: <paramref name="rule"/> is the declaration after its family, as
    /// <see cref="_rules"/> keeps it, and a rule the sink met before is handed the name it was given. A new one takes the
    /// first free name of its probe sequence (<see cref="StyleAtomizer.AtomicClass"/>), so the first key to reach a name
    /// keeps it and a page that collides nowhere names every key as it always did. A class written by hand is never free
    /// (<see cref="HandWrittenClasses"/>), and one the stylesheet selects by is its declaration's alone (<see cref="ClassOf"/>).
    /// </summary>
    private string Own(string key, string rule)
    {
        if (_names.TryGetValue(rule, out var owned)) return owned;
        if (Selected.TryGetValue(rule, out var selected))
        {
            _rules.Add(selected, rule);
            return _names[rule] = selected;
        }

        return _names[rule] = _probes.Take(StyleAtomizer.HashState(key), StyleAtomizer.AtomicClass,
            name => !HandWrittenClasses.Names.Contains(name) && !SelectedNames.Contains(name) && _rules.TryAdd(name, rule));
    }

    public bool IsEmpty => _rules.Count == 0;

    /// <summary>
    /// Whether <paramref name="className"/> takes the element that carries it out of what a screen
    /// reader reads, at a viewport <paramref name="widthDp"/> wide. An adaptive gate does when its
    /// arm does not show at that width (<see cref="AdaptiveGates.Shows"/>); a declaration that
    /// always applies does when it is <c>display:none</c> or <c>visibility:hidden</c>, the two that
    /// remove an element from the platform's accessibility tree (<c>opacity:0</c> does not). A
    /// variant that applies only under a state, a pseudo-class or a scroll never does.
    /// <para>
    /// The sink answers it because the sink holds the rule a class names: a reader of the markup
    /// alone would have to parse <see cref="Css"/> back, which is this class's format written twice.
    /// </para>
    /// </summary>
    public bool HidesAt(string className, float widthDp)
    {
        if (!_rules.TryGetValue(className, out var rule)) return false;
        if (rule.StartsWith('\u0002')) return !AdaptiveGates.Shows(className, widthDp);
        return rule is "display:none" or "visibility:hidden";
    }

    /// <summary>Spec S6: the FIXED gate rules — visible ranges follow the AdaptiveNode fallback
    /// chain (a variant shows until the next DECLARED variant takes over). Raw blobs, one per gate
    /// class, byte-identical to the TS twin.</summary>
    public void AddAdaptiveGate(string gate) => _rules.TryAdd(gate, "\u0002" + AdaptiveGates.Css(gate));

    /// <summary>The attribute the runtime sets on a pinned header while its surface has scrolled
    /// past <see cref="Primitives.Pinned.ScrolledThreshold"/> (markers.ts' <c>SCROLLED_MARKER</c>).</summary>
    internal const string ScrolledMarker = "data-eq-scrolled";

    /// <summary>The attribute a pinned header carries while it collapses, with how far in dp (markers.ts'
    /// <c>COLLAPSE_MARKER</c>, #1558): the runtime publishes <c>--eq-collapse</c> on it, and a box's collapsed rule
    /// reads it to apply under a collapsing header and nowhere else.</summary>
    internal const string CollapseMarker = "data-eq-collapse";

    /// <summary>The attribute every pinned header carries (markers.ts' <c>PINNED_MARKER</c>), which a
    /// box's scrolled rule reads to stop at a nested header that is not scrolled (#1769).</summary>
    internal const string PinnedMarker = "data-eq-pinned";

    /// <summary>The attribute the runtime sets on a pinned header that stands under others, with how many (markers.ts'
    /// <c>UNDER_MARKER</c>, #2337). The theme's sheet puts it that much lower.</summary>
    internal const string UnderMarker = "data-eq-under";

    /// <summary>The same count as a property the sheet can subtract (pinned-layers.ts' <c>UNDER_VARIABLE</c>).</summary>
    internal const string UnderVariable = "--eq-under";

    /// <summary>SCROLL-LINKED variant (Pinned.ScrolledStyle): the declaration only applies while
    /// the header carries <c>data-eq-scrolled</c>, which the runtime sets from the surface the header
    /// pins to, its own ScrollView or the page (#506). The same hash family as the pseudo variants
    /// ("scrolled|" prefix).</summary>
    public string ClassForScrolled(string property, string value)
    {
        var declaration = Declaration(property, value);
        return Own($"scrolled|{declaration}", "\u0003" + declaration);
    }

    /// <summary>The family of a CONTROL's hover: the diff of a box inside an enabled
    /// <see cref="Primitives.Pressable"/> applies while that control is hovered, wherever the pointer
    /// is on it, the arrow of a button nudging with the pointer on its label (#614). A box outside
    /// every control keeps its own <c>:hover</c>.</summary>
    internal const string ControlHover = "hover";

    /// <summary>The family of a CONTROL's focus: the box's diff applies while the
    /// <see cref="Primitives.Pressable"/> it is inside has keyboard focus (#508).</summary>
    internal const string ControlFocus = "focus";

    /// <summary>The family of a CONTROL's press: the box's diff applies while the
    /// <see cref="Primitives.Pressable"/> it is inside is pressed (#508).</summary>
    internal const string ControlPressed = "pressed";

    /// <summary>The three families of a box whose control is a <see cref="Primitives.Control"/>, a control of
    /// several nodes (#2602): the pressable's three, selected through <see cref="ControlMarker"/>.</summary>
    internal const string NodeHover = "node-hover";

    /// <inheritdoc cref="NodeHover"/>
    internal const string NodeFocus = "node-focus";

    /// <inheritdoc cref="NodeHover"/>
    internal const string NodePressed = "node-pressed";

    /// <summary>The class of an enabled <see cref="Primitives.Control"/>'s host, what the node families select. The
    /// TypeScript twin is <c>CONTROL_MARKER</c>.</summary>
    internal const string ControlMarker = "eq-control";

    /// <summary>The class of a disabled <see cref="Primitives.Control"/>'s host, which no family selects: it only stops
    /// the control around it, whose focus and press are not the ones in it. A hyphenated name, which no hash spells. The
    /// TypeScript twin is <c>DISABLED_CONTROL_MARKER</c>.</summary>
    internal const string DisabledControlMarker = "eq-control-disabled";

    /// <summary>
    /// The family of the POPULATED diff of a box whose control is a <see cref="Primitives.Control"/> (#3010), written with
    /// the control's depth, the count of <c>Control</c>s above the box: <c>node-populated-1</c> in a field, a two in a
    /// control nested in another.
    /// </summary>
    internal const string NodePopulated = "node-populated-";

    /// <summary>The class of a control that says it is populated (<see cref="Primitives.Control.Populated"/>). Hyphenated
    /// and longer than any hash. The TypeScript twin is <c>POPULATED_MARKER</c>.</summary>
    internal const string PopulatedMarker = "eq-populated";

    /// <summary>The class of a control that says it is NOT populated, whatever its entries hold.</summary>
    internal const string UnpopulatedMarker = "eq-unpopulated";

    /// <summary>What an entry that shows a value matches: it shows no placeholder, or the browser filled it in (measured,
    /// #3010). Every entry inside a control writes a placeholder, a space when it has none, or an empty one would
    /// match.</summary>
    private const string ShownValue = ".eq-entry:is(:not(:placeholder-shown), :autofill)";

    /// <summary>The classes of a <see cref="Primitives.Control"/>'s host: its marker, its depth where it is nested in
    /// another, and what it says about being populated. The TypeScript twin is <c>controlClasses</c>.</summary>
    internal static string ControlClasses(bool disabled, int depth, bool? populated)
    {
        var classes = disabled ? DisabledControlMarker : ControlMarker;
        if (depth > 1) classes += $" {ControlMarker}-{depth.ToString(CultureInfo.InvariantCulture)}";
        if (populated is { } stated) classes += stated ? $" {PopulatedMarker}" : $" {UnpopulatedMarker}";
        return classes;
    }

    /// <summary>
    /// The control at <paramref name="depth"/> that is populated: one that says so, or that holds an entry showing a value
    /// and says nothing. An entry is the control's own when no control nested in it holds it, which is an entry that
    /// <paramref name="depth"/> + 1 controls do not stand above: CSS has no "not inside a nearer control" of its anchor, so
    /// the depth is said. A nested control carries it as a class; a control that is not nested needs none.
    /// </summary>
    internal static string PopulatedControl(int depth)
    {
        var host = depth == 1 ? AnyControl : $".{ControlMarker}-{depth.ToString(CultureInfo.InvariantCulture)}";
        var deeper = string.Join(' ', Enumerable.Repeat(AnyControl, depth + 1));
        return $"{host}:is(.{PopulatedMarker}, :not(.{UnpopulatedMarker}):has({ShownValue}:not({deeper} *)))";
    }

    /// <summary>A <see cref="Primitives.Control"/>'s host, enabled or not: where the control around it stops.</summary>
    private const string AnyControl = $":is(.{ControlMarker}, .{DisabledControlMarker})";

    /// <summary>Whatever takes a press from the pressable around it, which then neither runs nor looks pressed (#2747): a
    /// control, a drawing's shape, a link, a field, a surface of code or of cells, and what stands over the page from inside
    /// the pressable's element, an anchored panel or an overlay. The TypeScript twin is <c>TAKES_THE_PRESS</c>
    /// (<c>press-owner.ts</c>), which the click's own rule reads.</summary>
    internal const string TakesThePress =
        ".eq-pressable,.eq-shape,a[href],input,textarea,select,[contenteditable=\"true\"],[contenteditable=\"\"],"
        + "[data-eq-code],[data-eq-sheet],.eq-anchor-panel,.eq-overlay";

    /// <summary>A <see cref="Primitives.Control"/> a stop inside it shows the focus of, and no control nested in it
    /// does: a nested control's focus is its own.</summary>
    private const string FocusedNode =
        $".{ControlMarker}:has(:focus-visible):not(:has({AnyControl} :focus-visible))";

    /// <summary>A <see cref="Primitives.Control"/> a press is held in, and in no control nested in it.</summary>
    private const string PressedNode = $".{ControlMarker}:active:not(:has({AnyControl}:active))";

    /// <summary>
    /// The family of a HEADER's scroll: the <see cref="Primitives.BoxStyle.Scrolled"/> diff of a box
    /// applies while the nearest <see cref="Primitives.Pinned"/> around it carries
    /// <see cref="ScrolledMarker"/> (#1769). Not <c>scrolled</c>, which is the header's own rule's
    /// hash (<see cref="ClassForScrolled"/>): one class names one rule.
    /// </summary>
    internal const string HeaderScrolled = "header-scrolled";

    /// <summary>
    /// The family of a HEADER's collapse: the <see cref="Primitives.BoxStyle.Collapsed"/> diff of a box, each member
    /// written as a declaration that interpolates on the <c>--eq-collapse</c> its collapsing header publishes
    /// (<see cref="CollapsedLook"/>), applying under a header that carries <see cref="CollapseMarker"/> (#1558).
    /// </summary>
    internal const string HeaderCollapsed = "header-collapsed";

    /// <summary>
    /// The selector a state family's rule takes for a class. A hover is the box's OWN state, so it
    /// is the class's own pseudo-class. A focus and a press happen to the CONTROL, and only an
    /// enabled control carries <c>eq-pressable</c>, so they select every box inside one in that
    /// state, and NOT a box of a control nested in it (#616): a button in a pressed row is not
    /// pressed. A press reaches the ANCESTORS of what is pressed (<c>:active</c> matches them), so the
    /// pressed control is the active one holding nothing active that takes the press from it
    /// (<see cref="TakesThePress"/>), and a box under a control that is not active is under a control
    /// nobody pressed; a pressed button leaves its row as it is, as on Photon, whose host presses the
    /// one control under the pointer. A focus is the one element's,
    /// so a box under a control inside the focused one is that inner control's. Photon's twin scopes
    /// its press and focus to the nearest control the same way.
    /// <para>
    /// The order of the three is their SPECIFICITY, never their order in the sheet, which the
    /// server sorts by class and the browser fills in the order it lowers: hover (0,2,0) under focus
    /// (0,3,0) under pressed (0,4,0), the control's class written twice for it — the handoff's
    /// "pressed beats hover". The nesting rule rides in a <c>:where()</c>, which weighs nothing, so
    /// it leaves that order as it is. The TypeScript twin is <c>stateSelector</c>.
    /// </para>
    /// <para>
    /// A header's scroll is laid UNDER all three and over the box's resting class (0,1,0): (0,1,1),
    /// its header part in a <c>:where()</c> and the <c>html</c> every element of the page is under
    /// as the one type, so a link in a scrolled header still lights under the pointer (#1769). It is
    /// the NEAREST header's: a box under a header that is not scrolled, inside one that is, rests.
    /// CSS has no nearest-ancestor combinator, so that is exact for one header nested in another
    /// and not for a third level that alternates again; Photon's twin is exact at any depth.
    /// </para>
    /// </summary>
    internal static string StateSelector(string family, string className) => family switch
    {
        // (0,1,3): over the header's scroll (0,1,1) and collapse (0,1,2), under the control's hover (0,2,0), focus and
        // press. The control rides in a :where(); the :not() names no element and gives the third type's weight.
        _ when family.StartsWith(NodePopulated, StringComparison.Ordinal) =>
            $"html body :where({PopulatedControl(int.Parse(family.AsSpan(NodePopulated.Length), CultureInfo.InvariantCulture))}) "
            + $".{className}:not(eq-none)",
        // (0,2,0), the weight of the box's own :hover it stands for: the control's part rides in a
        // :where(), which weighs nothing, and the class written twice gives the second class. A
        // pointer over a nested control is over this one too, as :hover rises through ancestors,
        // so only a box under a control nobody hovers is left out (#614).
        ControlHover =>
            $":where(.eq-pressable:hover) .{className}.{className}"
            + $":not(:where(.eq-pressable:not(:hover) .{className}))",
        ControlFocus =>
            $".eq-pressable:focus-visible .{className}:not(:where(.eq-pressable:focus-visible .eq-pressable .{className}))",
        ControlPressed =>
            $".eq-pressable.eq-pressable:active:not(:where(:has(:is({TakesThePress}):active))) .{className}"
            + $":not(:where(.eq-pressable:not(:active) .{className}))",
        // The same three of a control of several nodes (#2602). Every part of the control rides in a :where(), so
        // the weight is the box's own class written two, three and four times: the pressable families' order.
        NodeHover =>
            $":where(.{ControlMarker}:hover) .{className}.{className}"
            + $":not(:where(.{ControlMarker}:not(:hover) .{className}))",
        NodeFocus =>
            $":where({FocusedNode}) .{className}.{className}.{className}"
            + $":not(:where({FocusedNode} .{ControlMarker} .{className}))",
        NodePressed =>
            $":where({PressedNode}) .{className}.{className}.{className}.{className}"
            + $":not(:where({PressedNode} .{ControlMarker} .{className}))",
        HeaderScrolled =>
            $"html :where([{ScrolledMarker}]) .{className}"
            + $":not(:where([{ScrolledMarker}] [{PinnedMarker}]:not([{ScrolledMarker}]) .{className}))",
        // (0,1,2): over the header's scroll (0,1,1) and under every state of the box and its control. The marker rides
        // in a :where(), which weighs nothing, so the two types, html and body, are the second weight: a box under
        // no collapsing header keeps what its scroll and its resting class say. Ordinary rules, not an animation,
        // because an animation sits above every rule and a hover could not win (#1558).
        HeaderCollapsed => $"html body :where([{CollapseMarker}]) .{className}",
        _ => $".{className}{family}",
    };

    /// <summary>Every collected rule, sorted by class name (deterministic output for tests/caching).</summary>
    public string Css
    {
        get
        {
            var css = new StringBuilder();
            foreach (var rule in _rules.OrderBy(r => r.Key, StringComparer.Ordinal))
            {
                if (rule.Value.StartsWith('\u0002')) { css.Append(rule.Value[1..]); continue; }
                if (rule.Value.StartsWith('\u0003'))
                {
                    css.Append('.').Append(rule.Key).Append('[').Append(ScrolledMarker).Append(']')
                       .Append('{').Append(rule.Value[1..]).Append('}');
                    continue;
                }
                var split = rule.Value.IndexOf('\u0001');
                if (split >= 0)
                {
                    // Spec §10: hover never fires on touch — but a touch browser's tap leaves a
                    // STICKY emulated :hover behind, so the whole family only exists for devices
                    // that can actually hover. The gate wraps the RULE, never the hash: the class
                    // string is untouched and hydration compares equal.
                    var pseudo = rule.Value[..split];
                    var gated = pseudo is ":hover" or ControlHover or NodeHover;
                    if (gated) css.Append("@media (hover: hover){");
                    css.Append(StateSelector(pseudo, rule.Key))
                       .Append('{').Append(rule.Value[(split + 1)..]).Append('}');
                    if (gated) css.Append('}');
                }
                else
                    css.Append('.').Append(rule.Key).Append('{').Append(rule.Value).Append('}');
            }
            return css.ToString();
        }
    }
}

/// <summary>
/// Spec S6: the size-class gate vocabulary — a gate CLASS plus the media blob that makes it show
/// its variant only inside one width range. Names encode the range in dp (<c>eq-vc600</c> = compact
/// until 600, <c>eq-vx1024</c> = expanded from 1024), so a design with its own breakpoints gets its
/// own gates with no registry to keep in sync; the TS twin derives the identical name and CSS from
/// the same thresholds. Ranges encode the fallback chain: a variant is visible from its own
/// threshold until the next DECLARED variant's threshold.
/// <para>
/// A threshold need not be whole — a fluid design switches where a clamp() crosses a value, which
/// rarely is — so it travels as a whole number of ten-thousandths of a dp, and the name spells its
/// point as an UNDERSCORE: <c>eq-vc703_7037</c>. A dot in a selector opens a second class, so
/// <c>.eq-vc703.7037</c> named no gate at all, the browser dropped every rule of it, and each arm
/// showed at every width (#669). The media condition, which is a length, spells it as a dot.
/// </para>
/// </summary>
public static class AdaptiveGates
{
    /// <summary>A dp in the units a threshold travels in: four decimals, the resolution a gate has
    /// always been written to.</summary>
    private const long Scale = 10_000;

    /// <summary>
    /// The threshold in ten-thousandths of a dp, rounded from the single's EXACT value: the integer
    /// the TypeScript twin computes from the same single (eqc writes a float constant through
    /// <c>Math.fround</c>), so the two spellings agree by construction. Formatting the float
    /// instead rounded it to seven significant digits first — 1066.6667 was <c>1066.667</c> here
    /// and <c>1066.6667</c> there, two classes for one gate.
    /// </summary>
    private static long Units(float dp) => (long)Math.Round((double)dp * Scale, MidpointRounding.AwayFromZero);

    /// <summary>The threshold as text, its point spelled <paramref name="point"/>.</summary>
    private static string Spell(long units, char point)
    {
        if (units < 0) return "-" + Spell(-units, point);
        var whole = (units / Scale).ToString(CultureInfo.InvariantCulture);
        var fraction = units % Scale;
        return fraction == 0
            ? whole
            : $"{whole}{point}{fraction.ToString("D4", CultureInfo.InvariantCulture).TrimEnd('0')}";
    }

    /// <summary>A threshold as a NAME spells it — the inverse of <see cref="Spell"/> with an underscore.</summary>
    private static long Read(string spelled)
    {
        var point = spelled.IndexOf('_');
        var whole = long.Parse(point < 0 ? spelled : spelled[..point], CultureInfo.InvariantCulture);
        return point < 0
            ? whole * Scale
            : whole * Scale + long.Parse(spelled[(point + 1)..].PadRight(4, '0'), CultureInfo.InvariantCulture);
    }

    private static string Name(float dp) => Spell(Units(dp), '_');

    /// <summary>A threshold as the media condition's length.</summary>
    private static string Px(long units) => $"{Spell(units, '.')}px";

    /// <summary>The upper bound of a range, as CSS max-width (0.02dp short of the next threshold).</summary>
    private static string Below(long units) => Px(units - 200);

    /// <summary>The variant that serves the SMALLEST widths, hidden from <paramref name="until"/>.</summary>
    public static string CompactUntil(float until) => $"eq-vc{Name(until)}";

    /// <summary>The MIDDLE variant: from <paramref name="from"/>, hidden from <paramref name="until"/>
    /// (pass <c>0</c> for open-ended — no larger variant is declared).</summary>
    public static string MediumFrom(float from, float until) =>
        until > 0 ? $"eq-vm{Name(from)}-{Name(until)}" : $"eq-vm{Name(from)}";

    /// <summary>The variant that serves the LARGEST widths, from <paramref name="from"/>.</summary>
    public static string ExpandedFrom(float from) => $"eq-vx{Name(from)}";

    /// <summary>The gate's rules — the NORMATIVE blob (the TS twin emits the same string).</summary>
    public static string Css(string gate)
    {
        var (kind, from, until) = Parse(gate);
        return kind switch
        {
            'c' => $".{gate}{{display:contents}}@media (min-width: {Px(until)}){{.{gate}{{display:none}}}}",
            'm' when until > 0 =>
                $".{gate}{{display:none}}@media (min-width: {Px(from)}) and (max-width: {Below(until)}){{.{gate}{{display:contents}}}}",
            'm' => $".{gate}{{display:none}}@media (min-width: {Px(from)}){{.{gate}{{display:contents}}}}",
            'x' => $".{gate}{{display:none}}@media (min-width: {Px(from)}){{.{gate}{{display:contents}}}}",
            _ => throw new ArgumentOutOfRangeException(nameof(gate), gate, "Unknown adaptive gate."),
        };
    }

    /// <summary>
    /// Whether the arm behind <paramref name="gate"/> shows at a viewport <paramref name="widthDp"/>
    /// wide: the media conditions <see cref="Css"/> writes, read as numbers, arm by arm. The two are
    /// one table in two forms and change together. A headless reader asks it through
    /// <see cref="StyleSink.HidesAt"/> rather than parsing gate names of its own, which would be the
    /// grammar spelled twice.
    /// </summary>
    internal static bool Shows(string gate, float widthDp)
    {
        var (kind, from, until) = Parse(gate);
        var width = Units(widthDp);
        return kind switch
        {
            'c' => width < until,
            'm' when until > 0 => width >= from && width <= until - 200,
            'm' or 'x' => width >= from,
            _ => throw new ArgumentOutOfRangeException(nameof(gate), gate, "Unknown adaptive gate."),
        };
    }

    /// <summary>(kind, from, until) parsed back out of the gate name — the name IS the spec.</summary>
    private static (char Kind, long From, long Until) Parse(string gate)
    {
        if (gate.Length < 6 || !gate.StartsWith("eq-v", StringComparison.Ordinal))
            throw new ArgumentOutOfRangeException(nameof(gate), gate, "Unknown adaptive gate.");
        var kind = gate[4];
        var range = gate[5..].Split('-');
        var first = Read(range[0]);
        var second = range.Length > 1 ? Read(range[1]) : 0;
        return kind == 'c' ? ('c', 0, first) : (kind, first, second);
    }
}

/// <summary>
/// Reverse map of the ACTIVE theme's color tokens to their <c>--eq-color-*</c> variables (the names
/// <see cref="ThemeStylesheet"/> emits). Values arrive at the atomizer already resolved to
/// <c>light-dark()</c> strings; rewriting them to <c>var(--eq-color-x, light-dark(…))</c> makes the
/// atomic rules THEME-INDEPENDENT (the fallback keeps them correct even with no token stylesheet).
/// Built once per theme instance; when two roles resolve to the same color the FIRST registration
/// wins — registration order is fixed and mirrored by the TS twin, so both sides pick the same var.
/// </summary>
public sealed class ThemeVarMap
{
    private static readonly ConditionalWeakTable<IAppTheme, ThemeVarMap> Cache = new();

    // Ordered list, not a dictionary: rewrite order IS the contract (first registration wins when
    // two roles share a color), and the TS twin replays the identical order.
    private readonly List<(string TokenCss, string Variable)> _entries = new();
    private readonly HashSet<string> _seen = new();

    public static ThemeVarMap For(IAppTheme theme) => Cache.GetValue(theme, Build);

    public string Rewrite(string value)
    {
        // Fast path: no token color in the value. A token with a More pair is written behind the contrast
        // toggles (TokenCss.Value), and its legs may be plain hex in the middle of the value.
        if (!value.Contains("light-dark(") && !value.StartsWith('#') && !value.Contains("var(--eq-on-more")) return value;

        // A value that IS a token's is its variable, before any token is looked for inside it: a colour
        // written with its More pair holds its Standard pair, which can be another role's whole value. A value
        // that holds no token passes through as it is, before it is read position by position.
        var holdsOne = false;
        foreach (var (tokenCss, variable) in _entries)
        {
            if (value == tokenCss) return variable;
            holdsOne = holdsOne || value.Contains(tokenCss, StringComparison.Ordinal);
        }
        if (!holdsOne) return value;

        // A composite value (a gradient, a border) is read ONCE, start to end (#2009). At each position the colours
        // written with a More pair are tried before the plain ones, for the same reason, and a replacement is
        // passed over whole: replaced in turn on the value already rewritten, a later entry matched inside the
        // fallback an earlier one had just written, and `1px solid var(--eq-color-border-strong,
        // var(--eq-color-border, …))` came out nested.
        var builder = new System.Text.StringBuilder(value.Length);
        var index = 0;
        while (index < value.Length)
        {
            var matched = false;
            foreach (var (tokenCss, variable) in _steppedFirst)
            {
                if (!value.AsSpan(index).StartsWith(tokenCss, StringComparison.Ordinal)) continue;
                var after = index + tokenCss.Length;
                // A hex colour is variable-length: an opaque token is a PREFIX of its own translucent form, so a
                // match counts only where the next character cannot extend the literal (see ExtendsLiteral).
                if (ExtendsLiteral(value, after)) continue;
                builder.Append(variable);
                index = after;
                matched = true;
                break;
            }
            if (!matched) builder.Append(value[index++]);
        }
        return builder.ToString();
    }

    /// <summary>The entries in the order a composite value tries them at each position: the colours written with a
    /// More pair before the plain ones, each group in the order the theme's roles registered. Written once, by
    /// <see cref="Build"/>: a map is shared by every request rendered under its theme.</summary>
    private (string TokenCss, string Variable)[] _steppedFirst = [];

    /// <summary>
    /// Whether the character at <paramref name="after"/> extends a colour literal that ended just before it. Substring
    /// replacement is WRONG for hex colors: they are variable-length, so an opaque token (<c>#ffffff</c>) is a PREFIX of
    /// its own translucent form (<c>#ffffff0a</c>). Replacing the prefix strands the alpha OUTSIDE the var —
    /// <c>var(--x, #ffffff)0a</c> — which is invalid CSS, so the browser drops the whole declaration and the style
    /// silently vanishes. Any palette holding "white at 10%" next to an opaque white token hits this. A match therefore
    /// only counts when the following character cannot extend the color literal.
    /// </summary>
    private static bool ExtendsLiteral(string value, int after) => after < value.Length && Uri.IsHexDigit(value[after]);

    private static ThemeVarMap Build(IAppTheme theme)
    {
        var map = new ThemeVarMap();
        // The names ThemeStylesheet declares, in its order, from the one list both read.
        foreach (var slot in ThemeColors.Slots)
            if (!slot.Chrome && slot.Read(theme) is { } token) map.Register(token, slot.Name);

        static bool Stepped((string TokenCss, string Variable) entry) =>
            entry.TokenCss.StartsWith("var(--eq-on-more", StringComparison.Ordinal);
        map._steppedFirst = [.. map._entries.Where(Stepped), .. map._entries.Where(entry => !Stepped(entry))];
        return map;
    }

    /// <summary>The token as the realizer writes it, read as its variable with its Standard pair as the
    /// fallback: a theme colour steps up through its variable, which the stylesheet declares again under
    /// the contrast query, so the class a theme colour writes does not depend on its More pair.</summary>
    private void Register(ColorToken token, string name)
    {
        var value = TokenCss.Value(token);
        if (_seen.Add(value))
            _entries.Add((value, $"var(--eq-color-{name}, {TokenCss.ValueAt(token, ContrastLevel.Standard)})"));
    }
}
