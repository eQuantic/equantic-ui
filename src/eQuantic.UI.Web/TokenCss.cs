using System.Text;
using System.Globalization;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// CSS formatting for the shared token types — used by BOTH the stylesheet generator and the
/// realizer's inline styles, so there is exactly one way a token becomes CSS.
/// </summary>
public static class TokenCss
{
    /// <summary>#RRGGBB (or #RRGGBBAA when translucent), lowercase.</summary>
    public static string Hex(Color color) => color.A == 255
        ? $"#{color.R:x2}{color.G:x2}{color.B:x2}"
        : $"#{color.R:x2}{color.G:x2}{color.B:x2}{color.A:x2}";

    /// <summary>
    /// A <see cref="ColorToken"/> as a single CSS value: <c>light-dark(#light, #dark)</c> — the modern
    /// CSS color function that theme-switches with <c>color-scheme</c>, keeping lowered HTML mode-free
    /// exactly like the abstract tree. Collapses to a plain hex when both modes match.
    /// <para>
    /// A token with a More pair (<see cref="ColorToken.DiffersAtMore"/>) is written with both pairs,
    /// each behind the contrast toggle that selects it: <c>var(--eq-on-more, standard)
    /// var(--eq-on-std, more)</c>. The theme's stylesheet sets <c>--eq-on-more</c> empty and
    /// <c>--eq-on-std</c> to <c>initial</c> under <c>prefers-contrast: more</c>, the query a theme colour
    /// steps up under, so an app's own token reaches More as Photon resolves it (#1951). A theme colour
    /// is written through its variable instead (<see cref="ThemeVarMap"/>), as before. The toggles are
    /// declared on <c>:root</c> by that stylesheet, which every page carries, as a tile's variants
    /// already need them (#1937).
    /// </para>
    /// </summary>
    public static string Value(ColorToken token) => token.DiffersAtMore
        ? $"var(--eq-on-more, {ValueAt(token, ContrastLevel.Standard)}) var(--eq-on-std, {ValueAt(token, ContrastLevel.More)})"
        : ValueAt(token, ContrastLevel.Standard);

    /// <summary>The token's pair at <paramref name="contrast"/>, written as <see cref="Value"/> writes
    /// the Standard one.</summary>
    public static string ValueAt(ColorToken token, ContrastLevel contrast)
    {
        var light = token.Resolve(ThemeMode.Light, contrast);
        var dark = token.Resolve(ThemeMode.Dark, contrast);
        return light == dark ? Hex(light) : $"light-dark({Hex(light)}, {Hex(dark)})";
    }

    /// <summary>
    /// The PROPORTIONAL stack, behind <c>--eq-font-family</c>: the theme's text face
    /// (<see cref="IAppTheme.TextFamily"/>), which the theme's stylesheet declares on <c>:root</c> when
    /// the theme names one, in front of the platform's own. The document and every role with no face
    /// of its own are set in it.
    /// <para>
    /// CHARACTER-IDENTICAL to the runtime's SANS_STACK (face-stacks.ts), for the reason
    /// <see cref="MonoStack"/> gives.
    /// </para>
    /// </summary>
    public const string SansStack = "var(--eq-font-family, " + SansFallback + ")";

    /// <summary>The stack behind <c>--eq-font-family</c> — named once so the variable's declaration
    /// and its fallback cannot drift apart.</summary>
    public const string SansFallback = "system-ui, -apple-system, sans-serif";

    /// <summary>The stack behind <c>--eq-font-mono</c> — named once so the variable's declaration
    /// and its fallback cannot drift apart.</summary>
    public const string MonoFallback =
        "ui-monospace, 'SFMono-Regular', Menlo, Consolas, monospace";

    /// <summary>
    /// The monospace stack (Text.Mono / rich runs), behind <c>--eq-font-mono</c>: the theme's code
    /// face (<see cref="IAppTheme.MonoFamily"/>) when it names one, in front of ui-monospace, so each
    /// OS otherwise uses its native mono face.
    /// <para>
    /// A mono run lands on an atomic class, and an atomic class beats a <c>body</c> rule, so a face
    /// for code reaches it through the variable: the class name is a content hash that moves between
    /// builds, which is no hook at all.
    /// </para>
    /// <para>
    /// This string must stay CHARACTER-IDENTICAL to the runtime's MONO_STACK (face-stacks.ts): the
    /// atomic class name is a hash of the declaration, so a server that emits one spelling and a
    /// client that emits another mint two classes for one style and the page re-paints on
    /// hydration.
    /// </para>
    /// </summary>
    public const string MonoStack = "var(--eq-font-mono, " + MonoFallback + ")";

    /// <summary>The length 16dp of type becomes at the person's text size: every size a <see cref="TypeStyle"/> sets
    /// is a function of it, the theme's stylesheet declares it as <c>1rem</c>, and a host that lowers at a stated text
    /// size writes it on its root.</summary>
    internal const string RemVariable = "--eq-rem";

    /// <summary>The theme's text face variable, which <see cref="SansStack"/> reads.</summary>
    internal const string FontFamilyVariable = "--eq-font-family";

    /// <summary>The theme's code face variable, which <see cref="MonoStack"/> reads.</summary>
    internal const string FontMonoVariable = "--eq-font-mono";

    /// <summary>
    /// The value of a face variable (<see cref="FontFamilyVariable"/>, <see cref="FontMonoVariable"/>): the
    /// face a theme names in front of the stack behind the variable, or that stack alone for a theme that
    /// names none, which is the platform's face. ONE writer for the two places a face variable is declared,
    /// the theme's <c>:root</c> (<see cref="ThemeStylesheet"/>) and the face scope of a section whose theme
    /// names other faces than the ones in effect above it (#2300), so a scope that names the app's face
    /// declares it character for character as the app's sheet does.
    /// <para>
    /// CHARACTER-IDENTICAL to the runtime's <c>faceVariable</c> (face-stacks.ts): a scope's variables are
    /// atomic classes, and their names are hashes of this text.
    /// </para>
    /// </summary>
    /// <param name="usableName">A family that passed <see cref="FaceName.Usable"/>, or null for none.</param>
    /// <param name="mono">Whether the value is the code face's.</param>
    internal static string FaceVariable(string? usableName, bool mono)
    {
        var fallback = mono ? MonoFallback : SansFallback;
        return usableName is null ? fallback : $"\"{usableName}\", {fallback}";
    }

    /// <summary>
    /// A NAMED face in front of the stack that would have been used anyway. The fallback is the
    /// point: a browser asked for a family it does not have silently draws the next one, exactly as
    /// CoreText does — but here we get to say what the next one is, so an unavailable brand face
    /// lands on the system stack rather than on whatever the browser felt like.
    /// <para>
    /// Quoted always. A family with a space in it is the common case ("IBM Plex Sans"), and an
    /// unquoted one is a CSS parse error that takes the whole declaration with it.
    /// </para>
    /// </summary>
    /// <remarks>
    /// The family must already have passed <see cref="FaceName.IsWellFormed"/>: this QUOTES, it
    /// does not sanitise, and a family that reached here unchecked could close the style element.
    /// The quoting stays because quoting is what CSS needs, not because it is a defence.
    /// </remarks>
    public static string Face(string family, bool mono) =>
        $"\"{family}\", " + (mono ? MonoStack : SansStack);

    /// <summary>
    /// The custom property a spacing step is read through: <c>--eq-space-s4</c> for <see cref="SpaceStep.S4"/>. Declared on
    /// <c>:root</c> from the app theme's scale (<see cref="ThemeStylesheet"/>), and again on the child of a
    /// <see cref="Theme"/> whose scale differs (<see cref="WebLoweringVisitor.SpaceScope"/>), so a step resolves where the
    /// cascade puts the node. The TypeScript twin is <c>spaceVariable</c>.
    /// </summary>
    internal static string SpaceVariable(SpaceStep step) => $"--eq-space-{step.ToString().ToLowerInvariant()}";

    /// <summary>
    /// What a rung of a scale is declared as: its px, a zero rung too. A step is written <c>calc(var(--eq-space-s4) * 2)</c>,
    /// where a unitless <c>0</c> is a number and the declaration is invalid, which <see cref="Px"/> writes for zero. The
    /// runtime's <c>rungValue</c> writes the same text, since a scope's variables are atomic classes hashed from it.
    /// </summary>
    internal static string SpaceRung(float dp) => $"{dp.ToString("0.##", CultureInfo.InvariantCulture)}px";

    /// <summary>
    /// A distance as the CSS length that reaches the page: a LITERAL its px, and a STEP the variable the nearest scale
    /// declares, <c>var(--eq-space-s4)</c>, <c>calc(var(--eq-space-s2) * 2)</c> where the step is repeated and
    /// <c>calc(var(--eq-space-s2) * -1)</c> where it is negated. A step of no distance is <c>0</c>, as a literal's is. ONE
    /// writer for every gap, padding, inset and offset, character for character the runtime's <c>spaceValue</c>: the atomic
    /// class of a declaration is a hash of this text.
    /// </summary>
    public static string Space(Space space)
    {
        if (space.IsLiteral || space.Value == 0) return Px(space.Value);
        var step = $"var({SpaceVariable(space.Step)})";
        return space.Value == 1 ? step : $"calc({step} * {Number(space.Value)})";
    }

    /// <summary>dp → px (1:1 on web; density is the platform's concern).</summary>
    public static string Px(float dp) => dp switch
    {
        0 => "0",
        _ => $"{dp.ToString("0.##", CultureInfo.InvariantCulture)}px",
    };

    public static string Radius(CornerRadii radii) =>
        CornerList(Px(radii.TopStart), Px(radii.TopEnd), Px(radii.BottomEnd), Px(radii.BottomStart));

    /// <summary>The four corners as <c>border-radius</c> takes them, from the four stated from the start: one value
    /// where the four are alike, and a corner that differs from the one across is read by the direction (#814). The TS
    /// <c>cornerList</c> twin writes the same.</summary>
    internal static string CornerList(string topStart, string topEnd, string bottomEnd, string bottomStart)
    {
        var (topLeft, topRight) = (Across(topStart, topEnd), Across(topEnd, topStart));
        var (bottomRight, bottomLeft) = (Across(bottomEnd, bottomStart), Across(bottomStart, bottomEnd));
        return topLeft == topRight && topRight == bottomRight && bottomRight == bottomLeft
            ? topLeft
            : $"{topLeft} {topRight} {bottomRight} {bottomLeft}";
    }

    /// <summary>A corner that is <paramref name="ltr"/> where the text runs left to right and <paramref name="rtl"/>
    /// where it runs right to left, by the sign the theme's stylesheet writes where a direction is said. A zero keeps its
    /// unit there: inside <c>calc</c> a bare <c>0</c> is a number, and a number added to a length drops the declaration.
    /// </summary>
    private static string Across(string ltr, string rtl)
    {
        if (ltr == rtl) return ltr;
        var (left, right) = (ltr == "0" ? "0px" : ltr, rtl == "0" ? "0px" : rtl);
        return $"calc(({left} + {right}) / 2 + var(--eq-inline, 1) * ({left} - {right}) / 2)";
    }

    /// <summary>
    /// A padding as the physical shorthand, <c>top right bottom left</c>, when its start and its end are
    /// equal, so it reads the same in both directions and the classes of a symmetric padding never move
    /// (#1568); null for none, and when the two differ, which <see cref="PaddingBlock"/> and
    /// <see cref="PaddingInline"/> write instead. The TS <c>paddingEntries</c> twin writes the same three.
    /// </summary>
    public static string? Padding(EdgeInsets insets) =>
        insets == EdgeInsets.Zero || insets.Start != insets.End
            ? null
            : $"{Px(insets.Top)} {Px(insets.End)} {Px(insets.Bottom)} {Px(insets.Start)}";

    /// <summary>A padding whose start and end differ, its top and bottom as <c>padding-block</c>; null otherwise.</summary>
    public static string? PaddingBlock(EdgeInsets insets) =>
        insets.Start == insets.End ? null : Pair(insets.Top, insets.Bottom);

    /// <summary>A padding whose start and end differ, as <c>padding-inline</c>, which mirrors under <c>rtl</c>; null otherwise.</summary>
    public static string? PaddingInline(EdgeInsets insets) =>
        insets.Start == insets.End ? null : Pair(insets.Start, insets.End);

    /// <summary>The two sides of one axis, as a logical shorthand writes them: one length when they are equal.</summary>
    internal static string Pair(string first, string second) => first == second ? first : $"{first} {second}";

    private static string Pair(float first, float second) => Pair(Px(first), Px(second));

    /// <summary>
    /// The focus ring's place in a box's shadow list (#508). A transparent zero shadow until the
    /// control the box is the surface of takes keyboard focus, when the generated stylesheet sets
    /// <c>--eq-ring</c> to the handoff's double ring: the ring is drawn INSIDE the list, beside the
    /// box's elevation and glow, where a rule of its own replaced them. The TypeScript twin is
    /// <c>RING_SLOT</c>.
    /// </summary>
    internal const string RingSlot = "var(--eq-ring, 0 0 #0000)";

    /// <summary>
    /// The custom property a box's states draw their inset sides in (#712): a position of its own in the box's shadow
    /// list, which a state's border writes and a state's shadow does not, so a focus ring drawn there stays under a press
    /// that raises the box. A box with the position declares it blank at rest. The TypeScript twin is
    /// <c>BORDER_INSET_VARIABLE</c>.
    /// </summary>
    internal const string BorderInsetVariable = "--eq-border-inset";

    /// <summary>The position in a box's shadow list the property is drawn in. The TypeScript twin is <c>BORDER_SLOT</c>.</summary>
    internal const string BorderSlot = "var(" + BorderInsetVariable + ")";

    /// <summary>
    /// <see cref="RingSlot"/> as wide as the ring it holds, two shadows, for a box with an inner shadow: CSS does not
    /// interpolate two lists whose kinds differ at one position, so a ring that grew the slot from one layer to two would
    /// move every inner layer of the list and make the change jump (#2482). The TypeScript twin is <c>WIDE_RING_SLOT</c>.
    /// </summary>
    internal const string WideRingSlot = "var(--eq-ring, 0 0 #0000, 0 0 #0000)";

    /// <summary>One shadow as a box-shadow value: offsets, blur, spread and light-dark colour, <c>inset</c> first for an
    /// inner one, and <c>none</c> for a shadow with nothing to draw.</summary>
    public static string Shadow(ShadowSpec spec) => spec.IsNone
        ? "none"
        : $"{(spec.Inner ? "inset " : "")}{Px(spec.OffsetX)} {Px(spec.OffsetY)} {Px(spec.Blur)} {Px(spec.Spread)} {Value(spec.Color)}";

    /// <summary>A list of shadows as a box-shadow value, the first on top, a shadow with nothing to draw left out, and
    /// <c>none</c> for a list with none.</summary>
    internal static string Shadows(IReadOnlyList<ShadowSpec> shadows)
    {
        var layers = string.Join(", ", shadows.Where(spec => !spec.IsNone).Select(Shadow));
        return layers.Length > 0 ? layers : "none";
    }

    /// <summary>A fraction as a CSS percentage (loop-motion endpoints: -0.35 → "-35%").</summary>
    public static string Percent(float fraction) =>
        $"{(fraction * 100).ToString("0.##", CultureInfo.InvariantCulture)}%";

    /// <summary>
    /// A style's font size as a function of <c>var(--eq-rem)</c> where it grows with the person's text size, and
    /// <c>px</c> where it does not (<see cref="TypeScaling.Fixed"/>), <c>clamp()</c>ed between its two grown ends
    /// when it follows the window. <see cref="TypeCss"/> is the one description; the runtime's <c>fontSize()</c>
    /// twin writes the same string.
    /// </summary>
    public static string FontSize(TypeStyle style) => new TypeCss(style).FontSize();

    /// <summary>
    /// A style's line height: its ratio to the size, unitless, where the size grows or follows the window, the
    /// stops' own line boxes for a table, and <c>px</c> otherwise. The runtime's <c>lineHeight()</c> twin.
    /// </summary>
    public static string LineHeight(TypeStyle style) => new TypeCss(style).LineHeight();

    /// <summary>
    /// A style's letter spacing: <c>px</c> for a linear growth, whose tracking does not change, and <c>em</c> at the
    /// style's own ratio otherwise, so the tracking tightens with the glyphs. The runtime's <c>letterSpacing()</c> twin.
    /// </summary>
    public static string LetterSpacing(TypeStyle style) => new TypeCss(style).LetterSpacing();

    /// <summary>
    /// One edge of a positioned box: a point offset, a fraction of the containing box, or both
    /// added (<c>calc(30% - 16px)</c>); null when neither is set. The TS <c>edge()</c> twin writes
    /// the same string. A start and an end are written as <c>inset-inline-start</c> and
    /// <c>inset-inline-end</c>, so they are measured from the side the text starts and ends on.
    /// </summary>
    public static string? Edge(float? point, float? fraction) => (point, fraction) switch
    {
        (null, null) => null,
        ({ } p, null) => Px(p),
        (null, { } f) => Percent(f),
        ({ } p, { } f) when p == 0 => Percent(f),
        ({ } p, { } f) => $"calc({Percent(f)} {(p < 0 ? "-" : "+")} {Px(Math.Abs(p))})",
    };

    /// <summary>
    /// A shift by fractions of the box's OWN size, or null for none: across, toward the END, so the
    /// centring idiom (a start at half the stack, a shift of half the box back) stays centred under
    /// <c>rtl</c>. The token sheet sets <c>--eq-inline</c> to 1 under <c>ltr</c> and -1 under <c>rtl</c>
    /// (<see cref="ThemeStylesheet"/>): <c>translate(calc(var(--eq-inline, 1) * -50%), -100%)</c>. The TS
    /// <c>shift()</c> twin writes the same string.
    /// </summary>
    public static string? Shift(float x, float y) =>
        x == 0 && y == 0
            ? null
            : $"translate({(x == 0 ? "0" : TowardEnd(Percent(x)))}, {(y == 0 ? "0" : Percent(y))})";

    /// <summary>
    /// A horizontal length measured toward the END of the direction where its element sits:
    /// <c>calc(var(--eq-inline, 1) * 25%)</c>. The token sheet sets <c>--eq-inline</c> to 1 under
    /// <c>ltr</c> and -1 under <c>rtl</c> (<see cref="ThemeStylesheet"/>), so the same string is
    /// "toward the right" in one and "toward the left" in the other, and follows a direction that
    /// changes with no lowering again. A shift (<see cref="Shift"/>) and a draggable's horizontal rest
    /// both write through it; the TS <c>towardEnd()</c> twin writes the same string.
    /// </summary>
    internal static string TowardEnd(string length) => $"calc(var(--eq-inline, 1) * {length})";

    /// <summary>A bare invariant number ("0.####") — opacity, aspect-ratio, scale factors.</summary>
    public static string Number(float value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    /// <summary>The CSS keyword for a <see cref="PointerCursor"/> — the enum's names ARE the CSS
    /// ones, so this is only the kebab-case spelling of the multi-word members.</summary>
    public static string Cursor(PointerCursor cursor) => cursor switch
    {
        PointerCursor.Pointer => "pointer",
        PointerCursor.Text => "text",
        PointerCursor.NotAllowed => "not-allowed",
        PointerCursor.Crosshair => "crosshair",
        PointerCursor.ColResize => "col-resize",
        PointerCursor.RowResize => "row-resize",
        _ => "default",
    };

    /// <summary>
    /// The S1 transform components as the equivalent CSS list — translate → rotate → scale, only the
    /// non-neutral parts, in that fixed order (the same order the native realizer's center-anchored
    /// matrix applies). Identity → null (no declaration).
    /// </summary>
    public static string? Transform(Transform2D transform)
    {
        if (transform.IsIdentity) return null;
        var parts = new List<string>(3);
        if (transform.TranslateX != 0 || transform.TranslateY != 0
            || transform.TranslateFractionX != 0 || transform.TranslateFractionY != 0)
            parts.Add($"translate({Offset(transform.TranslateX, transform.TranslateFractionX)}, "
                + $"{Offset(transform.TranslateY, transform.TranslateFractionY)})");
        if (transform.RotationDegrees != 0)
            parts.Add($"rotate({Number(transform.RotationDegrees)}deg)");
        if (transform.ScaleX != 1 || transform.ScaleY != 1)
            parts.Add(transform.ScaleX == transform.ScaleY
                ? $"scale({Number(transform.ScaleX)})"
                : $"scale({Number(transform.ScaleX)}, {Number(transform.ScaleY)})");
        return string.Join(" ", parts);
    }

    /// <summary>One axis of a translation: units, a percentage of the element's own size (CSS reads a
    /// translate percentage against the element itself, which is what a fraction means), or their sum.
    /// The TypeScript twin is <c>offsetValue</c>.</summary>
    private static string Offset(float units, float fraction) =>
        fraction == 0 ? Px(units)
        : units == 0 ? $"{Number(fraction * 100)}%"
        : $"calc({Number(fraction * 100)}% + {Px(units)})";

    /// <summary>A <see cref="Curve"/> as the CSS <c>cubic-bezier()</c> function.</summary>
    public static string Bezier(Curve curve) =>
        $"cubic-bezier({Number(curve.X1)}, {Number(curve.Y1)}, {Number(curve.X2)}, {Number(curve.Y2)})";

    /// <summary>
    /// Every property a box's transition lists, with the family of channels it belongs to, in the order they are written
    /// (spec S6). The mapping is the NORMATIVE contract (the TS lowering mirrors it byte for byte; class identity across
    /// SSR and hydration depends on it). background-image rides Colors: a gradient swap snaps where the browser cannot
    /// interpolate it, the same as the reference design.
    /// </summary>
    internal static readonly (StyleChannels Channel, string Property)[] Glided =
    [
        (StyleChannels.Colors, "background-color"),
        (StyleChannels.Colors, "background-image"),
        (StyleChannels.Colors, "border-color"),
        (StyleChannels.Colors, "color"),
        (StyleChannels.Colors, "fill"),
        (StyleChannels.Colors, "stroke"),
        (StyleChannels.Opacity, "opacity"),
        (StyleChannels.Transform, "transform"),
        (StyleChannels.Shadow, "box-shadow"),
        (StyleChannels.Filters, "filter"),
        (StyleChannels.Filters, "backdrop-filter"),
        (StyleChannels.Size, "width"),
        (StyleChannels.Size, "height"),
        (StyleChannels.Size, "max-width"),
        (StyleChannels.Size, "max-height"),
        // The corners are geometry too (#2569), and can be given a motion apart (#2728).
        (StyleChannels.Corners, "border-radius"),
    ];

    /// <summary>The type's four properties, which glide with the geometry (#3010).</summary>
    internal static readonly (StyleChannels Channel, string Property)[] GlidedType =
    [
        (StyleChannels.Size, "font-size"),
        (StyleChannels.Size, "line-height"),
        (StyleChannels.Size, "letter-spacing"),
        (StyleChannels.Size, "font-weight"),
    ];

    /// <summary>What a border drawn with an outline glides its colour by (#712).</summary>
    internal static readonly (StyleChannels Channel, string Property) GlidedOutline = (StyleChannels.Colors, "outline-color");

    /// <summary>
    /// Spec S6: a <see cref="TransitionSpec"/> as the CSS transition list, one entry per property a channel of the spec
    /// covers, each with the timing of the entry that channel takes (<see cref="TransitionSpec.MotionOf"/>). Where
    /// every channel several entries name is snapped, or the spec names no channel (#814), <c>none</c>: an empty value is no
    /// declaration at all, and the theme's sheet would glide the box anyway.
    /// </summary>
    public static string Transition(TransitionSpec spec) =>
        TransitionList(new GlideTimings(spec, StyleChannels.None), Glided) ?? "none";

    /// <summary>
    /// What a list of several entries writes where nothing of it glides: <c>none</c>, since a list left out would leave a
    /// press surface the theme sheet's own fade, where Photon changes at once. A spec of one entry, and a box with no
    /// motion, write nothing, as they did. The TypeScript twin is <c>saysNone</c>.
    /// </summary>
    internal static string? SaysNone(GlideTimings glides) => glides.Rest is { Others: not null } ? "none" : null;

    /// <summary>
    /// A box's whole list, or null where it states no motion: one motion writes its own list, <c>none</c> where it names no
    /// channel (#814).
    /// </summary>
    internal static string? WholeList(GlideTimings glides) =>
        !glides.Moves ? null
        : glides.States == StyleChannels.None && glides.Rest is { Others: null } one ? Transition(one)
        : TransitionList(glides, Glided) ?? SaysNone(glides);

    /// <summary>
    /// The list of <paramref name="properties"/> under <paramref name="glides"/>, without <paramref name="left"/>'s, or
    /// null when nothing is left: the members a box's collapsed look writes follow the scroll exactly, so they stay out of
    /// its transition or each frame's value would glide behind the finger (#1558). The TypeScript twin is
    /// <c>transitionList</c>.
    /// </summary>
    internal static string? TransitionList(GlideTimings glides, ReadOnlySpan<(StyleChannels Channel, string Property)> properties,
        IReadOnlySet<string>? left = null)
    {
        var list = new StringBuilder();
        foreach (var (channel, property) in properties)
        {
            if (left?.Contains(property) == true || glides.Of(channel) is not { } timing) continue;
            if (list.Length > 0) list.Append(", ");
            list.Append(property).Append(' ').Append(timing);
        }
        return list.Length == 0 ? null : list.ToString();
    }

    /// <summary>The <c>outline-color</c> entry beside the box's list, or null where nothing glides the colours.</summary>
    internal static string? OutlineColorTransition(GlideTimings glides) => TransitionList(glides, [GlidedOutline]);

    /// <summary>
    /// The list for the sizes alone, or null where nothing glides them: what the slot of a box a state resizes glides
    /// (#2569), which draws no corner and no colour. The TypeScript twin is <c>sizeTransition</c>.
    /// </summary>
    internal static string? SizeTransition(GlideTimings glides) =>
        TransitionList(glides, Glided.Where(entry => entry.Channel == StyleChannels.Size).ToArray()) ?? SaysNone(glides);

    /// <summary>The properties a cut-out box draws its border from, at rest and in every state (#3011). The TypeScript twin
    /// is <c>CUTOUT_VARIABLES</c>.</summary>
    internal static readonly IReadOnlyList<string> CutoutVariables =
        [.. new[] { "t", "b", "s", "e", "yb", "yi", "cb", "ci", "o", "r", "x", "z", "p", "pad", "glide" }.Select(name => $"--eq-cut-{name}")];

    /// <summary>The entry for a gap's progress, or null where nothing glides the geometry: what a cut-out box glides beside
    /// its sizes (#3011). The TypeScript twin is <c>cutoutTransition</c>.</summary>
    internal static string? CutoutTransition(GlideTimings glides) => TransitionList(glides, [(StyleChannels.Size, "--eq-cut-p")]);

    /// <summary>The type's four properties, or null where nothing glides the geometry: what a box whose states change the
    /// type it hands down glides beside its sizes (#3010). The TypeScript twin is <c>typeTransition</c>.</summary>
    internal static string? TypeTransition(GlideTimings glides) => TransitionList(glides, GlidedType);

    /// <summary>
    /// The timing <paramref name="channel"/> takes of <paramref name="spec"/>, or null where it does not glide: no entry
    /// covers it, or, in a spec of several, the entry that does says at once. A spec of one entry writes what it says,
    /// its time of none included.
    /// </summary>
    internal static string? Timing(TransitionSpec? spec, StyleChannels channel)
    {
        if (spec is not { } whole || whole.MotionOf(channel) is not { } entry) return null;
        if (whole.Others is not null && entry.DurationMs <= 0 && entry.DelayMs <= 0) return null;
        return Timing(entry);
    }

    /// <summary>One entry's duration, curve and delay, as a transition writes them.</summary>
    internal static string Timing(TransitionSpec entry) =>
        $"{MotionTime(entry.DurationMs)} {Bezier(entry.Easing)}" + (entry.DelayMs > 0 ? $" {MotionTime(entry.DelayMs)}" : "");

    /// <summary>The variable that says how much of its time a transition takes: 1, and 0 for a person who asked the
    /// system for less motion (<see cref="ThemeStylesheet"/>).</summary>
    internal const string MotionVariable = "--eq-motion";

    /// <summary>
    /// The time a transition the SDK writes takes, or waits before it starts. With Reduce Motion on it is none, so the
    /// new value is drawn at once, as Photon's <c>TransitionClock</c> draws it (#2673). The time carries the variable,
    /// and no rule of the sheet takes transitions away, because a page may write one of its own through
    /// <c>HtmlElement</c>, and that one stays as it was written. The TypeScript twin is <c>motionTime</c>.
    /// </summary>
    internal static string MotionTime(float ms) => $"calc({Number(ms)}ms * var({MotionVariable}, 1))";

}
