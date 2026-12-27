using System.Globalization;
using System.Text;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// Generates the NORMATIVE embedded stylesheet from the design tokens (docs/SHARED-COMPONENTS-PLAN.md:
/// "every CSS artifact the embedded engine ships is GENERATED at build time from the Primitives tokens
/// — hand-maintained CSS copies of token values are forbidden"). One theme in, one stylesheet out:
/// <c>color-scheme</c> setup, <c>--eq-*</c> custom properties (colors as <c>light-dark()</c> pairs,
/// radius/space scales, the theme's faces), the document's rules (its surface, text, face,
/// selection, placeholder and scrollbars), <c>.eq-type-*</c> classes for the type roles, and
/// <c>.eq-elevation-*</c> shadows. Parity with the C# tokens is TESTED, not promised.
/// <para>
/// Every page carries it, the theme the app chose or Photon's, and it comes before the app's own
/// CSS in the head, so an app's rule wins every tie with it.
/// </para>
/// </summary>
public static class ThemeStylesheet
{
    /// <param name="mode">
    /// The mode the app DECLARED, or <c>null</c> to follow the operating system.
    /// <para>
    /// This drives <c>color-scheme</c>, and it has to: every token resolves through
    /// <c>light-dark()</c>, which reads <c>color-scheme</c> and nothing else. Declaring a mode
    /// anywhere else — on a controller, in an option — while this said <c>light dark</c> left two
    /// answers to one question: the page painted whatever the OS wanted while the toggle reported
    /// what the app had asked for, so with a dark desktop the site came up dark and offered to
    /// "switch to dark".
    /// </para>
    /// <para>
    /// Null stays the default and stays honest: the page follows the OS, which is what most apps
    /// want, and the toggle's label is only settled once the browser's own controller resolves it
    /// at hydration — a server cannot know a preference it was never sent.
    /// </para>
    /// </param>
    /// <param name="theme">The theme whose tokens become the custom properties.</param>
    public static string Generate(IAppTheme theme, ThemeMode? mode = null)
    {
        var css = new StringBuilder();
        css.AppendLine("/* GENERATED from eQuantic.UI.Primitives design tokens — do not edit (docs/SHARED-COMPONENTS-PLAN.md). */");
        // Every colour variable, as it is declared: the contrast block below writes the ones that
        // step up at ContrastLevel.More, under the same names.
        var colors = new List<(string Name, ColorToken Token)>();
        css.AppendLine(":root {");
        // The length 16dp of type becomes at the person's text size, which every size a type style sets is a function
        // of (TokenCss.FontSize): the browser resolves it, with no script. A registered <length>, so that a rule below
        // can set it on another element and have it computed THERE.
        css.AppendLine($"  {TokenCss.RemVariable}: 1rem;");
        css.AppendLine($"  color-scheme: {mode switch
        {
            ThemeMode.Light => "light",
            ThemeMode.Dark => "dark",
            _ => "light dark",
        }};");

        // Surfaces, text tiers, interaction chrome (§01).
        AppendColor(css, colors, "background", theme.Background);
        AppendColor(css, colors, "surface", theme.Surface);
        AppendColor(css, colors, "surface-subtle", theme.SurfaceSubtle);
        AppendColor(css, colors, "surface-highlight", theme.SurfaceHighlight);
        AppendColor(css, colors, "border", theme.Border);
        AppendColor(css, colors, "border-strong", theme.BorderStrong);
        AppendColor(css, colors, "text-primary", theme.TextPrimary);
        AppendColor(css, colors, "text-secondary", theme.TextSecondary);
        AppendColor(css, colors, "text-muted", theme.TextMuted);
        AppendColor(css, colors, "text-inverse", theme.TextInverse);
        AppendColor(css, colors, "focus", theme.FocusRing);
        AppendColor(css, colors, "link", theme.LinkColor);
        AppendColor(css, colors, "scrim", theme.Scrim);

        // The document's chrome (#1038): what the page draws around the components.
        AppendColor(css, colors, "selection", theme.Selection);
        if (theme.OnSelection is { } onSelection) AppendColor(css, colors, "on-selection", onSelection);
        AppendColor(css, colors, "placeholder", theme.Placeholder);
        AppendColor(css, colors, "scrollbar-thumb", theme.ScrollbarThumb);
        AppendColor(css, colors, "scrollbar-track", theme.ScrollbarTrack);

        // Interactive variants — the five sub-tokens each (§01).
        foreach (var variant in new[]
                 {
                     Variant.Primary, Variant.Secondary, Variant.Destructive,
                     Variant.Success, Variant.Warning, Variant.Info, Variant.Tertiary,
                 })
        {
            var name = variant.ToString().ToLowerInvariant();
            var slots = theme.Colors(variant);
            AppendColor(css, colors, $"{name}-base", slots.Base);
            AppendColor(css, colors, $"{name}-on", slots.OnBase);
            AppendColor(css, colors, $"{name}-pressed", slots.Pressed);
            AppendColor(css, colors, $"{name}-subtle", slots.Subtle);
            AppendColor(css, colors, $"{name}-on-subtle", slots.OnSubtle);
            // The derived hover (§10) as a variable of its own, so a filled control's hover steps up
            // with its fill: the midpoint of Base and Pressed at each contrast level.
            AppendColor(css, colors, $"{name}-hover", slots.Hover);
        }

        // Shape scale (§04) — theme-sourced (Material overrides the ladder) — and spacing (§03).
        css.AppendLine($"  --eq-radius-xs: {TokenCss.Px(theme.Shape(ShapeScale.ExtraSmall))};");
        css.AppendLine($"  --eq-radius-sm: {TokenCss.Px(theme.Shape(ShapeScale.Small))};");
        css.AppendLine($"  --eq-radius-md: {TokenCss.Px(theme.Shape(ShapeScale.Medium))};");
        css.AppendLine($"  --eq-radius-lg: {TokenCss.Px(theme.Shape(ShapeScale.Large))};");
        css.AppendLine($"  --eq-radius-xl: {TokenCss.Px(theme.Shape(ShapeScale.ExtraLarge))};");
        css.AppendLine("  --eq-radius-full: 9999px;");
        foreach (var step in Enum.GetValues<SpaceStep>().Where(step => step != SpaceStep.None))
            css.AppendLine($"  {TokenCss.SpaceVariable(step)}: {TokenCss.SpaceRung(theme.Spacing.Of(step))};");

        // The theme's CODE FACE, as the variable both sides already read. `MonoStack` is
        // `var(--eq-font-mono, …)`, so declaring it here reaches the role class, every node that
        // says mono, the client's own lowering and the canvas measurer at once — without the
        // lowering having to learn about a theme it cannot see. The app keeps the last word: this
        // sheet comes before the app's own CSS, so an app's own `:root` rule wins.
        if (FaceName.Usable(theme.MonoFamily?.Name) is { } code)
            css.AppendLine($"  {TokenCss.FontMonoVariable}: {TokenCss.FaceVariable(code, mono: true)};");
        // And its TEXT FACE, by the same rule: `SansStack` is `var(--eq-font-family, …)`, and the
        // document below and every role with no face of its own are set in it.
        if (FaceName.Usable(theme.TextFamily?.Name) is { } text)
            css.AppendLine($"  {TokenCss.FontFamilyVariable}: {TokenCss.FaceVariable(text, mono: false)};");

        // Motion (§06). How much of its time a transition takes (#2673): the query below brings it to none for a
        // person who asked for less motion, and every time the SDK writes on a transition is multiplied by it.
        css.AppendLine($"  {TokenCss.MotionVariable}: 1;");
        css.AppendLine($"  --eq-motion-fast: {TokenCss.MotionTime(Motion.FastMs)};");
        css.AppendLine($"  --eq-motion-base: {TokenCss.MotionTime(Motion.BaseMs)};");
        css.AppendLine($"  --eq-motion-slow: {TokenCss.MotionTime(Motion.SlowMs)};");
        css.AppendLine($"  --eq-curve-standard: cubic-bezier({Cubic(Curve.Standard)});");
        css.AppendLine($"  --eq-curve-decelerate: cubic-bezier({Cubic(Curve.Decelerate)});");
        css.AppendLine($"  --eq-curve-accelerate: cubic-bezier({Cubic(Curve.Accelerate)});");
        // Which way the inline axis runs (#1568): 1 left to right, -1 right to left. A positioned
        // child's shift across multiplies by it (TokenCss.Shift), so it moves toward the end in both.
        css.AppendLine("  --eq-inline: 1;");
        // The contrast toggles a tile's variants read (#1937), standard until the query below says more.
        // Here and not beside the mode toggles: the More block that flips them ties with this :root, so
        // only a declaration BEFORE it lets it win, and one written after it beat it on every page.
        css.AppendLine("  --eq-on-std: ;");
        css.AppendLine("  --eq-on-more: initial;");
        css.AppendLine("}");
        // Set again wherever a direction is said, the page's <html dir> and a Directionality's host, and
        // inherited from there: after :root, which these tie with, so the nearest `dir` wins.
        css.AppendLine("[dir=ltr] { --eq-inline: 1; }");
        css.AppendLine("[dir=rtl] { --eq-inline: -1; }");
        // Less motion (#2673): no transition the SDK writes takes any time, colour included, as on Photon. The variable
        // is read where a transition is used, so a page that is open follows the setting both ways with no render.
        css.AppendLine($"@media (prefers-reduced-motion: reduce) {{ :root {{ {TokenCss.MotionVariable}: 0; }} }}");

        // Contrast levels (§01): the same variables at ContrastLevel.More, under the query the browser
        // answers from the system's own setting. Every atomic class reads a theme colour through its
        // variable, so the whole page steps up without a class of its own, and the theme stays free
        // of the level the way it is free of the mode. Only the tokens whose More pair differs.
        css.AppendLine("@media (prefers-contrast: more) {");
        css.AppendLine("  :root {");
        foreach (var (name, token) in colors.Where(color => color.Token.DiffersAtMore))
            css.AppendLine($"    --eq-color-{name}: {TokenCss.ValueAt(token, ContrastLevel.More)};");
        // The contrast toggles an app's own token (TokenCss.Value, #1951) and a tile's variants (#1937) read,
        // switched by the query the palette switches by, whether or not the theme states a More pair of its
        // own: an app's token can state one where its theme states none.
        css.AppendLine("    --eq-on-std: initial;");
        css.AppendLine("    --eq-on-more: ;");
        css.AppendLine("  }");
        css.AppendLine("}");

        // The DOCUMENT (#1038): the page around the components, from the theme rather than from a
        // block each app wrote. Ordinary selectors on purpose: this sheet comes before the app's own
        // CSS in the head, so an app's rule wins every tie by coming later. The placeholder's
        // opacity is the UA's: Firefox draws it at 54% unless told, which is not the theme's colour.
        css.AppendLine("body { margin: 0; background: var(--eq-color-background); color: var(--eq-color-text-primary); "
            + $"font-family: {TokenCss.SansStack}; -webkit-font-smoothing: antialiased; -moz-osx-font-smoothing: grayscale; }}");
        // The person's text size on iOS, where neither <meta name="text-scale"> nor env(preferred-text-scale) exists and
        // Safari leaves the root at 16px at every content size (measured on a simulator, at each of the twelve). WebKit
        // sets an element in the system's Body style from `font: -apple-system-body`, 17px at the default text size and
        // Apple's Body column at each of the others, and a registered <length> computes `1em` WHERE it is declared: so the
        // body carries the keyword and the unit becomes Body's size over 17, times 16. The root stays at 16px, which is
        // what keeps an app's own `rem` where it was. Held to iOS by the test that is true there and not on macOS, whose
        // Body is 13 (-webkit-touch-callout). The face is said again, since the shorthand resets it.
        css.AppendLine($"@property {TokenCss.RemVariable} {{ syntax: \"<length>\"; inherits: true; initial-value: 16px; }}");
        css.AppendLine("@supports (-webkit-touch-callout: none) { body { font: -apple-system-body; "
            + $"font-family: {TokenCss.SansStack}; {TokenCss.RemVariable}: calc(1em * 16 / 17); }} }}");
        // A SECTION'S FACES (#2300): a Theme whose faces differ from the ones in effect above it redeclares both
        // face variables on its child's own element, which carries this class. The variables reach every mono
        // class, mono run and named face below, which read them where they are used; `font-family` itself
        // does not, since it inherits as a COMPUTED value, resolved at the body, so the scope says it again.
        // At zero specificity: a text's own face and a role's outrank it, in any order. A field stands inside its
        // `.eq-field` shell, which takes the scope, so its `inherit` reads the scope's face; a pressable that is
        // the scope's own element is the one exception, said after the pressable's reset below.
        css.AppendLine($":where(.{WebLoweringVisitor.FaceScope}) {{ font-family: {TokenCss.SansStack}; }}");
        css.AppendLine(theme.OnSelection is null
            ? "::selection { background: var(--eq-color-selection); }"
            : "::selection { background: var(--eq-color-selection); color: var(--eq-color-on-selection); }");
        css.AppendLine("::placeholder { color: var(--eq-color-placeholder); opacity: 1; }");
        // The placeholder a page shows until its module mounts, when the server did not render it
        // (the shell's and boot.ts's): centred in the frame, as the shell's base block styled it.
        // What every layout box declares (a Box, a Row, a Column), stated once by the class each carries rather than
        // as two atomic classes on each (#2283): its borders draw inside its bounds, as Photon's do, and it is a target.
        // FIRST of the classes, and at a class's specificity, so every rule below and every atomic class outranks it,
        // as a box that paints nothing does with its `pointer-events: none`.
        css.AppendLine($".{WebLoweringVisitor.LayoutBox} {{ box-sizing: border-box; pointer-events: auto; }}");
        CutoutRules(css);
        // What draws is under the pointer where it is drawn, as in Flutter: words, whose class names their role, and
        // everything else drawn. A row or a stack's layer that paints nothing gives the pointer up, and that inherits: the
        // words in one let it through to what lies behind them (#2871). A control's are in its element, so a press on them
        // is the control's. They take what is around them where that has given the pointer up: in a control that is off in
        // another, and in a layer the page is used through, but for the words of a control there.
        css.AppendLine($"[class*=eq-type-], .{WebLoweringVisitor.Ink} {{ pointer-events: auto; }}");
        css.AppendLine($":is([class*=eq-type-], .{WebLoweringVisitor.Ink}):where(.eq-pressable :is([disabled], "
            + $"[aria-disabled=\"true\"]) *, .eq-overlay-passthrough :not(.{WebLoweringVisitor.PressableReset} *)) "
            + "{ pointer-events: inherit; }");
        // The shapes of a drawing that are inputs take a press wherever their path is, whatever is drawn after them (#674):
        // a shape that only decorates the drawing is no target, and a river's press is the region's under it.
        css.AppendLine($".{WebLoweringVisitor.Ink}:has(> .eq-shape) > :not(.eq-shape) {{ pointer-events: none; }}");
        // A stack's layer is no target beside what it holds (#2865), but while something in it is pressed: a selection
        // that began in its words follows the mouse past their end, and over what lies behind it would jump there. No
        // selection begins on a link or an image, which the browser drags instead, and Firefox leaves what it dragged
        // pressed after the button is up: a layer that was one's would swallow the next press beside it.
        css.AppendLine($".{WebLoweringVisitor.Layer} {{ pointer-events: none; }}");
        css.AppendLine($".{WebLoweringVisitor.Layer}:active:not(:has(a[href]:active, img:active)) "
            + "{ pointer-events: auto; }");
        css.AppendLine(".eq-loading { display: flex; justify-content: center; align-items: center; height: 100vh; font-size: 1.5rem; }");
        // The page's own scrollbars only when the theme has an opinion on them. `scrollbar-color` is
        // inherited by every element, and Chromium ignores `::-webkit-scrollbar` wherever it is set,
        // so writing the defaults would switch off an app's own scrollbar CSS for a colour the
        // platform's scrollbars already follow through `color-scheme`. The SDK's own drawn
        // scrollbars (a table's) take the slots either way.
        if (theme.ScrollbarThumb != theme.TextMuted.WithOpacity(0.55f) || theme.ScrollbarTrack != theme.SurfaceSubtle)
            css.AppendLine(":root { scrollbar-color: var(--eq-color-scrollbar-thumb) var(--eq-color-scrollbar-track); }");

        // Type roles (§02) — one class per role; components reference the class, never raw sizes.
        //
        // Over the ENUM, never a hand-written list. It was a list, and it stopped at Caption while
        // the scale grew its dense end (TitleSmall, LabelSmall, Overline) — so the realizer stamped
        // `.eq-type-labelsmall` on elements that had no such rule behind them and they silently
        // inherited the body's 16px/400, a fifth too large, in exactly the chrome those rungs exist
        // for. Nothing failed; the type was just wrong. Enumerating makes the drift impossible.
        foreach (var role in Enum.GetValues<TypeRole>())
        {
            var style = theme.Type(role);
            css.AppendLine($".eq-type-{role.ToString().ToLowerInvariant()} {{");
            css.AppendLine($"  font-size: {TokenCss.FontSize(style)};");
            css.AppendLine($"  line-height: {TokenCss.LineHeight(style)};");
            css.AppendLine($"  font-weight: {(int)style.Weight};");
            css.AppendLine($"  letter-spacing: {TokenCss.LetterSpacing(style)};");
            // The face a theme cut this ROLE in, on the class rather than inline on every node. The
            // client's lowering cannot read the theme's type scale — its component context is
            // opaque there — so a role face emitted inline by SSR would vanish on the first
            // client re-render. In the sheet both sides get it by not emitting anything.
            //
            // A mono ROLE is the same question with no family to name: it still has to reach the
            // element, and the stack is the answer. Its white-space belongs here too — a role that
            // is CODE keeps its indentation wherever it is used, and a rule the client cannot see
            // is a rule SSR must not emit inline either.
            var roleFace = FaceName.Usable(style.Family?.Name);
            if (roleFace is { } face) css.AppendLine($"  font-family: {TokenCss.Face(face, style.Mono)};");
            else if (style.Mono) css.AppendLine($"  font-family: {TokenCss.MonoStack};");
            if (style.Mono) css.AppendLine("  white-space: pre-wrap;");
            // And the slant, for the same reason as the face and the stack beside it: a theme may
            // cut a ROLE italic, the client's lowering cannot read the type scale to know, and a
            // slant SSR applies inline is a slant hydration drops.
            if (style.Italic) css.AppendLine("  font-style: italic;");
            css.AppendLine("}");

            // A form control does not inherit the document's face: the UA gives `input` and
            // `textarea` a font of their own, so something must say otherwise. It used to be an
            // inline `font-family: inherit` on every entry, which also beat the role's own family
            // — a themed brand worked for Text and never for a field. Said HERE instead, and only
            // for the roles whose class carries no family of its own, so the two never compete.
            if (roleFace is null && !style.Mono)
                css.AppendLine($".eq-entry.eq-type-{role.ToString().ToLowerInvariant()} "
                    + "{ font-family: inherit; }");
        }

        // Elevation (§05) — one class per level.
        for (var level = 0; level <= 5; level++)
        {
            css.AppendLine($".eq-elevation-{level} {{ box-shadow: {TokenCss.Shadows(theme.Elevation(level))}; }}");
        }

        // Interaction mechanics (spec §01; feedback at Fast motion). A pressed fill is no mechanic of
        // the control's: it is the Pressed diff of the box it fills, written as an atomic rule in the
        // pressed family (#616), and nothing here may outrank it.
        // The user agent's button neutralized on every pressable, enabled or not, so the child carries all
        // its visuals: the same declarations on every control, stated here once rather than as an atomic
        // class for each of them (#2283). At a class's specificity, as the atomic classes were, so an app's
        // `button { … }` does not outrank it. Its buttontext would stand between the text and icons inside
        // and the foreground they inherit (#614), and `none` inherits from any transparent row above it,
        // which a control, a target by definition, refuses.
        // A press is a BOX, never a letter: a button is inline to the browser, which laid it on a line of text in every
        // parent that is a plain block, a box or the cell of a Positioned, so the parent was as tall as that line and the
        // press stood on its baseline (#2763). As a block it keeps the width of what it holds, as a button does, and in a
        // flex or a grid parent nothing changes, since each makes a block of its item.
        css.AppendLine($".{WebLoweringVisitor.PressableReset} {{ display: block; padding: 0; background: none; border: none; "
            + "font-family: inherit; color: inherit; text-align: start; pointer-events: auto; }");
        // One that holds a control and nothing else, a Button of the catalog, yields the button to it and is a span, and a
        // span that is a block is as wide as its parent: the room beside the control pressed too. So it is an inline
        // block, at the top of its line, which hugs the control. After the reset and at its weight.
        css.AppendLine($".{WebLoweringVisitor.PressableAround} {{ display: inline-block; vertical-align: top; }}");
        // A pressable that IS a section's own element (#2300): its reset's `inherit` took the face from outside
        // the section, for the button and every label in it. At the reset's own weight and after it, so the scope's
        // face wins there, and a text's own face and an atomic class, both later, still outrank it.
        css.AppendLine($".{WebLoweringVisitor.PressableReset}:where(.{WebLoweringVisitor.FaceScope}) {{ font-family: {TokenCss.SansStack}; }}");
        // Only an enabled control is pointed at as one.
        css.AppendLine(".eq-pressable { cursor: pointer; }");
        css.AppendLine(".eq-pressable { -webkit-tap-highlight-color: transparent; }");
        // The fill's fade is a DEFAULT, at zero specificity: at (0,2,0) it replaced the surface's own
        // transition (0,1,0), so a press that scales and a hover that lifts a control snapped,
        // measured in Chromium as `background-color 0.1s ease-out` on a surface that declared
        // `transform 0.2s` (#508). A surface that declares a transition keeps it.
        css.AppendLine(":where(.eq-pressable > :first-child) { transition: background-color var(--eq-motion-fast) ease-out; }");
        // Focus (spec §01): the double ring — 2dp Surface gap + 2dp FocusRing — on keyboard focus only
        // (:focus-visible). It sits on the CHILD so it follows the control's border-radius.
        css.AppendLine(".eq-pressable { outline: none; }");
        // INERT yields to its wrapper (the native dispatch twin): a disabled control inside an
        // enabled pressable lets the click reach the pressable that composed it — a Menu whose
        // trigger is a disabled-looking Button still opens. Without this the browser suppresses
        // the click on the disabled control entirely and the wrapper never hears it.
        css.AppendLine(".eq-pressable [disabled], .eq-pressable [aria-disabled=\"true\"] { pointer-events: none; }");
        // The ring is a slot in the child's OWN shadow list (TokenCss.RingSlot leads every list the
        // realizers write), never a rule of its own: a box-shadow rule here outranked the box's, so
        // keyboard focus took a raised or glowing control's elevation and glow away, where the
        // handoff has the ring "coexist with any fill" (#508). The property does not inherit, so a
        // shadowed box INSIDE the control draws no ring of its own, and a child with no shadow list
        // takes the ring from a rule of zero specificity that any list of its own outranks. A
        // SIMULATED focus (eq-focused) draws the same ring, as Photon's does.
        css.AppendLine("@property --eq-ring { syntax: \"*\"; inherits: false; }");
        css.AppendLine(".eq-pressable:not([data-eq-ring]):focus-visible > :first-child, .eq-focused > :first-child "
            + "{ --eq-ring: 0 0 0 2px var(--eq-color-surface), 0 0 0 4px var(--eq-color-focus); }");
        css.AppendLine(":where(.eq-pressable:focus-visible > :first-child, .eq-focused > :first-child) "
            + "{ box-shadow: var(--eq-ring); }");
        // A box a state resizes stands in a slot of its resting size, centred on it (#2569, WebLoweringVisitor.Slot). The
        // slot is no surface: it takes no pointer, and the rules that reach a control's surface reach the box inside it, so
        // the fill fades and the ring is drawn round the box's drawn rectangle and never round its resting one.
        css.AppendLine($":where(.{WebLoweringVisitor.StateSlot}) {{ position: relative; pointer-events: none; }}");
        css.AppendLine($".{WebLoweringVisitor.StateSlot} > .{WebLoweringVisitor.LayoutBox} "
            + "{ position: absolute; left: 50%; top: 50%; margin: 0; translate: -50% -50%; }");
        var sizedSurface = $"> .{WebLoweringVisitor.StateSlot}:first-child > .{WebLoweringVisitor.LayoutBox}";
        css.AppendLine($":where(.eq-pressable {sizedSurface}) {{ transition: background-color var(--eq-motion-fast) ease-out; }}");
        // Over the ring's own rule above, so it asks for the same focus.
        css.AppendLine($".eq-pressable:not([data-eq-ring]):focus-visible > .{WebLoweringVisitor.StateSlot}:first-child, "
            + $".eq-focused > .{WebLoweringVisitor.StateSlot}:first-child {{ --eq-ring: initial; }}");
        css.AppendLine($".eq-pressable:not([data-eq-ring]):focus-visible {sizedSurface}, .eq-focused {sizedSurface} "
            + "{ --eq-ring: 0 0 0 2px var(--eq-color-surface), 0 0 0 4px var(--eq-color-focus); }");
        css.AppendLine($":where(.eq-pressable:focus-visible {sizedSurface}, .eq-focused {sizedSurface}) "
            + "{ box-shadow: var(--eq-ring); }");
        // A control with no room for a ring outside it, one that fills a box that clips, has it inside, over what it
        // holds (#2807): the runtime measures the room when the focus arrives and marks the control (focus-ring.ts), and
        // says what the clips leave of it and how round its corners are. The focus colour is the outer line there, on the
        // edge, and Surface parts it from the content. It is a border, which a high contrast mode of the system keeps
        // where it drops shadows. The control is a stacking context of its own while it lasts, so no layer in it is drawn
        // over the ring and the ring is over nothing else. One that holds a panel or an overlay is none, since those open
        // over the page and could not leave it: its ring's layer is under theirs, which start at 1000, and under a pinned
        // header's, 100, for a row half scrolled beneath one. A Link, a row of tabs or a table has the browser's own
        // outline, which the same clip cuts, and which goes. A list that scrolls what it holds would scroll the ring away
        // with it, so its ring is an outline of its own, inside its edge. One with room outside whose child draws no box to
        // shadow, a picture that follows the theme's mode, has the theme's two lines around the box in it: a shadow too,
        // since a box placed out there would make the list or the page around it scroll.
        css.AppendLine(":where([data-eq-ring]:focus-visible) { position: relative; }");
        css.AppendLine("[data-eq-ring]:focus-visible { outline: none; }");
        css.AppendLine("[data-eq-ring]:not([data-eq-ring=edge], :has(.eq-anchor-panel, .eq-overlay)):focus-visible { isolation: isolate; }");
        css.AppendLine(":is([data-eq-ring=over], [data-eq-ring=around]):focus-visible::after { content: \"\"; position: absolute; z-index: 99; "
            + "inset: var(--eq-ring-inset, 0); border-radius: var(--eq-ring-radius, 0); pointer-events: none; "
            + "box-shadow: 0 0 0 2px var(--eq-color-surface), 0 0 0 4px var(--eq-color-focus); }");
        css.AppendLine("[data-eq-ring=over]:focus-visible::after { border: 2px solid var(--eq-color-focus); "
            + "box-shadow: inset 0 0 0 2px var(--eq-color-surface); }");
        css.AppendLine("[data-eq-ring=edge]:focus-visible { outline: 2px solid var(--eq-color-focus); outline-offset: -2px; "
            + "border-radius: var(--eq-ring-radius, 0); }");
        // An input shape of a drawing (#674) has no box to ring, and a ring around its box would cross
        // its neighbours: the keyboard's focus strokes its own outline, 2px of the focus colour whatever
        // the drawing is scaled to, as Photon strokes it.
        css.AppendLine(".eq-shape { outline: none; }");
        // The class twice: a hover's own stroke is an atomic `:hover` rule of the same weight, and the
        // ring is drawn over the hover, as Photon draws it.
        css.AppendLine(".eq-shape.eq-shape:focus-visible { stroke: var(--eq-color-focus); stroke-width: 2px; "
            + "vector-effect: non-scaling-stroke; }");

        // HIT SLOP (spec §08). `Touch.MinTarget`'s own doc promised it — "visuals may be smaller, the
        // framework expands hit-slop symmetrically" — and on the web nothing kept the promise: every
        // small pressable shipped with its visual as its hit rect, and the components that cared
        // (Slider, PageIndicator, SearchField's clear) each sized a target by hand. Photon has always
        // done it in one place (EmitVisitor.ExpandHitRect); this is the same contract, once, here.
        //
        // A PSEUDO-ELEMENT rather than padding: the target has to grow without moving anything, and
        // padding is layout. It is centred on the control and at least the minimum on each side, so
        // the growth is symmetric and needs to know nothing about the control's own size.
        //
        // The finger's minimum is gated on a COARSE pointer, which is the browser answering the
        // question Photon answers with Density: a pointer lands where it is aimed, and expanding a
        // dense toolbar's buttons to it would grow each one into its neighbour. A finger gets the
        // minimum, always.
        //
        // A FINE pointer keeps a floor of its own, Touch.MinPointerTarget, the minimum WCAG 2.2 SC
        // 2.5.8 asks of a target: a 20px checkbox was a 20px target, while a dense toolbar's 26px
        // buttons are past it and grow nothing (#430). Photon's Compact density is the same rule.
        HitSlop(css, "coarse", Touch.MinTarget);
        HitSlop(css, "fine", Touch.MinPointerTarget);

        // Overlay layer (Phase C): the viewport-fixed stacking layer — composition (scrim,
        // centering) belongs to the component; only the layer mechanics live here. The single
        // grid cell hands the child the VIEWPORT'S size: a layer lays out against the viewport
        // by contract, and without this a child that hugs (Drawer's bare Stack) collapses to its
        // content while its Fill-sized descendants resolve against zero. Anchored and Positioned
        // children are absolute, so the stretch changes nothing they do.
        css.AppendLine(".eq-overlay { position: fixed; top: 0; right: 0; bottom: 0; left: 0; z-index: 1000; display: grid; pointer-events: auto; }");
        // Non-modal layers (toasts): input passes through except on the layer's own pressables.
        css.AppendLine(".eq-overlay-passthrough { pointer-events: none; }");
        css.AppendLine(".eq-overlay-passthrough .eq-pressable { pointer-events: auto; }");
        // Wave 3 anchored overlays: relative host, absolute panel, invisible fixed scrim for tap-outside. The placement
        // classes put the panel at the side it names; the runtime then measures it, puts it where the window has room and
        // draws it in the browser's top layer, which no box of the page cuts (`dom/anchor-panels.ts`, #2696, #2806).
        css.AppendLine(".eq-anchorhost { position: relative; display: flex; flex-direction: column; }");
        css.AppendLine(".eq-anchor-scrim { position: fixed; top: 0; right: 0; bottom: 0; left: 0; z-index: 1040; background: transparent; border: none; padding: 0; margin: 0; appearance: none; }");
        // What a browser's own sheet gives an element of its top layer: a popover is centred, framed and filled there, and an
        // element of ours is raised as it is. At no weight at all, so every class it has still says what it said. The display is
        // for the moment before it is shown, when that sheet lays a popover out nowhere: an element that was laid out nowhere
        // starts its transitions over, and a hint would show at once instead of fading in.
        css.AppendLine(":where([data-eq-raised]) { display: block; inset: auto; width: auto; height: auto; margin: 0; border: 0; padding: 0; "
            + "overflow: visible; color: inherit; background: none; }");
        // `max-content`, and it is not a nicety: an absolutely positioned panel sizes shrink-to-fit
        // against its CONTAINING BLOCK, which here is the anchor — a 24dp icon button. Every menu
        // therefore collapsed onto its own min-width and wrapped any label longer than that ("
        // Workspace settings" came out on two lines inside a one-line row). The panel measures its
        // CONTENT instead, still bounded: never wider than the viewport it must stay inside.
        // The panel already refused to outgrow the window ACROSS — `max-width: min(92vw, 420px)`
        // has been there since the start. This is the same refusal DOWN, and it was missing: a
        // panel taller than the window ran past the bottom of it with its content unreachable,
        // and every menu, dropdown and picker in the library shares this rule.
        //
        // 100vh and not less, because CSS cannot know where the panel STARTS: it is positioned
        // against its anchor, and the distance from there to the edge of the window is a runtime
        // fact, which the runtime reads to cut the panel to the room it has. Until it runs, this is
        // the safety net: never taller than the whole window, scrolls instead of overflowing. An
        // author who wants a list shorter than its room says it: `MaxHeight = SizeValue.WindowMinus(88)`.
        //
        // It takes the pointer over all of it, its scrollbar and what lies between its words included, wherever its anchor
        // stands: a press there is the panel's and not the page's.
        css.AppendLine(".eq-anchor-panel { position: absolute; z-index: 1050; width: max-content; "
            + "max-width: min(92vw, 420px); max-height: 100vh; overflow-y: auto; pointer-events: auto; }");
        // Raised, it is out of the page before it is placed: hung there under its anchor for the moment it is measured in, it
        // gave a page no taller than the window a scrollbar, and the anchor was read with less room than it has.
        css.AppendLine(".eq-anchor-panel[data-eq-raised] { position: fixed; }");
        // A PAINTED scrim (ScrimStyle) must dim the page, never its own anchor: the anchor lifts
        // between the scrim (1040) and the panel (1050).
        css.AppendLine(".eq-anchor-above { position: relative; z-index: 1045; }");
        css.AppendLine(".eq-anchor-b-start { top: 100%; inset-inline-start: 0; }");
        css.AppendLine(".eq-anchor-b-end { top: 100%; inset-inline-end: 0; }");
        css.AppendLine(".eq-anchor-t-start { bottom: 100%; inset-inline-start: 0; }");
        css.AppendLine(".eq-anchor-t-end { bottom: 100%; inset-inline-end: 0; }");
        css.AppendLine(".eq-anchor-match { min-width: 100%; }");
        // The centre is PHYSICAL on both of its halves, so it reads the same in both directions: a
        // logical start at 50% beside a physical shift of -50% put the panel a whole width off centre
        // under rtl (#1568).
        css.AppendLine(".eq-anchor-b-center { top: 100%; left: 50%; transform: translateX(-50%); }");
        css.AppendLine(".eq-anchor-t-center { bottom: 100%; left: 50%; transform: translateX(-50%); }");
        // Wave 3b hover reveal (the Tooltip mechanism): the panel exists in the DOM but only shows
        // while the HOST is hovered — pure CSS, zero JS, never on touch (hover media handled by
        // the browser's hover emulation rules). At rest the panel carries an atomic
        // visibility:hidden, which takes it out of the accessibility tree as opacity alone does not
        // (#1329); these rules outrank that class, and visibility rides the fade so it flips at its
        // start on the way in and at its end on the way out.
        // And at rest it takes no room: a hidden box still counts in what a scroller around it scrolls to, so a list ended in
        // the height of its last row's hint, and lost it as the hint was raised, with the row leaving the pointer (#2806). It
        // is scaled to nothing once the fade is over, and back before it starts.
        css.AppendLine($".eq-hoverreveal > .eq-anchor-panel {{ opacity: 0; pointer-events: none; scale: 0; transition: opacity {TokenCss.MotionTime(120)} ease-out, visibility {TokenCss.MotionTime(120)} ease-out, scale {TokenCss.MotionTime(120)} step-end; }}");
        // The host is under the pointer over the whole of its box, as Flutter's Tooltip is: a row it is about paints
        // nothing between its parts, and in a layer the hint closed while the pointer crossed from one to the next.
        css.AppendLine(".eq-hoverreveal { pointer-events: auto; }");
        // The runtime places the panel as it shows, and an animation that moves nothing is how it hears of it, whatever
        // reveals the panel: the fade says nothing under Reduce Motion, where it takes no time (#2681).
        css.AppendLine("@keyframes eq-revealed { from { outline-offset: 0; } }");
        css.AppendLine(".eq-hoverreveal:hover > .eq-anchor-panel { opacity: 1; visibility: visible; scale: none; transition-timing-function: ease-out, ease-out, step-start; animation: eq-revealed 1ms; }");
        // Keyboard FOCUS reveals the same panel — :focus-visible, not :focus-within, because a
        // tooltip popping on every mouse click sits in the way; keyboard users are the ones who
        // cannot hover. Still zero JS.
        css.AppendLine(".eq-hoverreveal:has(:focus-visible) > .eq-anchor-panel { opacity: 1; visibility: visible; scale: none; transition-timing-function: ease-out, ease-out, step-start; animation: eq-revealed 1ms; }");
        // WCAG 1.4.13: Escape hides a revealed panel WITHOUT moving pointer or focus. The class is
        // set by the runtime's suppression controller and cleared when the trigger condition ends
        // (mouseleave/focusout) — !important because it must beat both reveal rules above.
        css.AppendLine(".eq-hoverreveal.eq-reveal-suppressed > .eq-anchor-panel { opacity: 0 !important; visibility: hidden !important; scale: 0 !important; "
            + "transition-timing-function: ease-out, ease-out, step-end !important; animation: none !important; }");

        // Link mechanics: the anchor is pure semantics — the child owns every visual (the Pressable
        // contract). display:block keeps flex/stack sizing natural.
        css.AppendLine(".eq-link { display: block; text-decoration: none; color: inherit; }");

        // A themed IMAGE pair (Image.DarkSource): both artworks ship, CSS shows one.
        //
        // It has to follow the SAME decision the palette follows, and it did not: the colours
        // resolve through `light-dark()` (which reads `color-scheme`) while this pair read
        // `prefers-color-scheme` — the OS, and only the OS. So an app that declared a mode got a
        // dark palette carrying the light logo, and no amount of app-side code could fix it: the
        // theme switch deliberately does NOT re-render (it flips one declaration), so choosing the
        // artwork in C# would freeze it at the first paint instead.
        //
        // A declared mode therefore decides outright, with no media query to disagree with it. The
        // data-theme rules below stay in every case: the browser's controller stamps it on a
        // toggle, and a live choice outranks a build-time default.
        //
        // A TILE that differs by mode follows the same decision through the mode TOGGLES (#1937): a
        // data URL is a document of its own and reads no variable of the page, so a box carries each
        // variant as a custom property that is valid only while its toggle is empty, and a toggle is
        // empty under exactly the selectors that show `.eq-themed-dark` or `.eq-themed-light`. Both
        // families are written from ONE list of those selectors (ModeDecisions), so the image pair and
        // the tiles cannot follow two decisions.
        css.AppendLine(".eq-themed-dark { display: none; }");
        css.AppendLine(":root { --eq-on-light: ; --eq-on-dark: initial; }");
        foreach (var (media, attribute, dark) in ModeDecisions(mode))
        {
            var scope = attribute.Length == 0 ? "" : $":root{attribute} ";
            var rules = $"{scope}.eq-themed-light {{ display: {(dark ? "none" : "block")}; }} "
                + $"{scope}.eq-themed-dark {{ display: {(dark ? "block" : "none")}; }} "
                + $":root{attribute} {{ --eq-on-light: {(dark ? "initial" : "")}; --eq-on-dark: {(dark ? "" : "initial")}; }}";
            css.AppendLine(media is null ? rules : $"@media ({media}) {{ {rules} }}");
        }

        // Enter motion (spec §06 — Presence): a mount-playing animation on the subtree's own root
        // element (no wrapper — the class rides the lowered child, so flex/stack layout is
        // untouched). Reduce Motion replaces movement with the spec's short crossfade.
        css.AppendLine("@keyframes eq-presence-fade { from { opacity: 0; } }");
        css.AppendLine($"@keyframes eq-presence-slideup {{ from {{ opacity: 0; transform: translateY({TokenCss.Px(Presence.SlideDistance)}); }} }}");
        css.AppendLine(".eq-presence-fade { animation: eq-presence-fade var(--eq-motion-base) ease-out; }");
        css.AppendLine(".eq-presence-slideup { animation: eq-presence-slideup var(--eq-motion-base) ease-out; }");
        // Exit motion: the reconciler adds the exit class on removal (the layer reparents to body
        // while it plays) — Fast duration, held at the end state until the deferred removal lands.
        // These rules sit AFTER the enter rules, so swapping the class retargets the animation.
        css.AppendLine("@keyframes eq-presence-exit-fade { to { opacity: 0; } }");
        css.AppendLine($"@keyframes eq-presence-exit-slideup {{ to {{ opacity: 0; transform: translateY({TokenCss.Px(Presence.SlideDistance)}); }} }}");
        css.AppendLine(".eq-presence-exit-fade { animation: eq-presence-exit-fade var(--eq-motion-fast) ease-in forwards; }");
        css.AppendLine(".eq-presence-exit-slideup { animation: eq-presence-exit-slideup var(--eq-motion-fast) ease-in forwards; }");
        css.AppendLine($"@media (prefers-reduced-motion: reduce) {{ .eq-presence-fade, .eq-presence-slideup {{ animation: eq-presence-fade {Motion.ReducedCrossfadeMs}ms ease-out; }} .eq-presence-exit-fade, .eq-presence-exit-slideup {{ animation: eq-presence-exit-fade {Motion.ReducedCrossfadeMs}ms ease-in forwards; }} }}");

        // Spinner mechanics (spec B15): the 800ms sawtooth fade each bar rides with its own
        // negative delay (the rotation phase); the 400ms anti-flash appear; Reduce Motion zeroes
        // the stagger so the bars pulse IN PLACE — same fade, no rotation phase.
        css.AppendLine($"@keyframes eq-spinner-fade {{ from {{ opacity: 1; }} to {{ opacity: 0.3; }} }}");
        // LONGHANDS, never the `animation` shorthand: a shorthand sets EVERY longhand it omits, so
        // this rule would write `animation-delay: 0s` over all eight bars. Each bar carries its own
        // delay as an atomic class, and a class alone (0,1,0) loses to a class-plus-type selector
        // (0,1,1). The stagger is the rotation, so losing it leaves a ring that pulses in place.
        css.AppendLine($".eq-spinner rect {{ animation-name: eq-spinner-fade; animation-duration: {Spinner.RevolutionMs}ms; animation-timing-function: linear; animation-iteration-count: infinite; }}");
        css.AppendLine("@keyframes eq-appear { to { opacity: 1; } }");
        css.AppendLine($".eq-spinner {{ opacity: 0; animation: eq-appear 1ms linear {Spinner.AppearDelayMs}ms forwards; }}");
        css.AppendLine("@media (prefers-reduced-motion: reduce) { .eq-spinner rect { animation-delay: 0ms !important; } }");

        // Code editor marks. Only MECHANICS live here: where a caret is is the engine's answer, and
        // its ink rides the node (an inverse slab writes with an ink of its own). What is left is
        // what a window gets from its host — the blink, and the fact that the caret does not show
        // while the surface does not hold the keyboard. The keyboard is held by the surface's
        // input, INSIDE it, which is why these read :focus-within. A sheet's entry is the code engine's
        // document, and its caret is the same mark behind the same kind of door.
        css.AppendLine("@keyframes eq-caret-blink { 0%, 49% { opacity: 1; } 50%, 100% { opacity: 0; } }");
        css.AppendLine($".eq-code-surface:focus-within .eq-code-caret, .eq-sheet-surface:focus-within .eq-code-caret {{ animation: eq-caret-blink {CodeSurface.CaretBlinkMs * 2}ms step-end infinite; }}");
        css.AppendLine(".eq-code-surface:not(:focus-within) .eq-code-caret, .eq-sheet-surface:not(:focus-within) .eq-code-caret { opacity: 0; }");
        // A steady caret for anyone who asked the OS to stop things moving — it still says where
        // you are, which is the whole point of it.
        css.AppendLine("@media (prefers-reduced-motion: reduce) { .eq-code-surface:focus-within .eq-code-caret, .eq-sheet-surface:focus-within .eq-code-caret { animation: none; } }");
        // The input a code surface types through: a real textarea, at the caret — so an input
        // method's candidate window opens where the text goes, and a phone raises its keyboard —
        // that nobody sees and nothing points at. It holds no text: every keystroke that reaches
        // it is taken out as an edit of the document and the textarea is left empty again.
        css.AppendLine(".eq-code-input { position: absolute; width: 1px; padding: 0; margin: 0; border: 0; outline: none; resize: none; overflow: hidden; white-space: pre; opacity: 0; color: transparent; background: transparent; caret-color: transparent; pointer-events: none; z-index: -1; }");

        // Text entry mechanics (spec B9): the input is chrome-less — the container shows focus —
        // and its placeholder is the document's, in the theme's Placeholder (above). Values are
        // tokens; only mechanics live here.
        css.AppendLine(".eq-entry { outline: none; }");
        // A type handed down by a box whose states change it (#3010): a text inherits it as it is, and a field and a
        // control, which the user agent gives a font of their own, are told to. At zero specificity on the control, so
        // the reset's face and a section's scope stay over it.
        css.AppendLine(".eq-entry.eq-type-inherit { font: inherit; letter-spacing: inherit; }");
        css.AppendLine($":where(.{WebLoweringVisitor.PressableReset}:has(.eq-type-inherit)) {{ font: inherit; letter-spacing: inherit; }}");
        // A placeholder the field draws itself: the words stay in the attribute, where assistive technology reads them.
        css.AppendLine(".eq-entry.eq-quiet-placeholder::placeholder { opacity: 0; }");
        // The .eq-field shell FILLS its container and centres what is in it. Without this it was a
        // plain block of content height, so an entry dropped straight into a fixed-height Box —
        // which is what a hand-built field does, and what the framework's own TextInput avoids
        // only because it wraps the entry in a centred Row — sat against the top edge: measured at
        // 0px above and 24px below inside a 44dp box, with the caret and the placeholder up there
        // with it. Centring here fixes every composition instead of asking each one to remember a
        // Row, and a multi-line entry is unaffected (its height is its own, and centring a single
        // child that already fills the line is a no-op).
        css.AppendLine(".eq-field { display: flex; align-items: center; height: 100%; }");
        // A heading is a heading for the OUTLINE, never for the paint: the type role already
        // carries size, weight and line height, and the browser's own h1–h6 rules would add a
        // margin and a font size on top of it. Zeroed here rather than per element, so choosing a
        // level costs nothing in the atomic sheet.
        //
        // `display` is in the list for the reason the others are not enough. A Text has always
        // lowered to a SPAN, which is inline; a heading element is block. Inside a flex or grid
        // parent that difference is erased (a child is blockified either way), but in inline flow
        // it is a line break the author never asked for — the one place where marking up the
        // outline would still have moved the page. Every h1–h6 on a page comes from a Text, so
        // the rule is exactly as scoped as it looks.
        css.AppendLine("h1, h2, h3, h4, h5, h6 { display: inline; margin: 0; font-size: inherit; "
            + "font-weight: inherit; line-height: inherit; }");
        // AUTOFILL. Chrome paints its own background and text colour over an autofilled control,
        // ignoring ours — so a themed field showed a pale rectangle floating inside it, in the one
        // flow (a filled form) where the app looks least finished. Clipping that background to the
        // TEXT makes it invisible while leaving the field's own surface alone, and the fill colour
        // and caret come back to the theme. The state sticks through hover, focus and active, so
        // every one of them has to say it.
        css.AppendLine(".eq-entry:-webkit-autofill, .eq-entry:-webkit-autofill:hover, "
            + ".eq-entry:-webkit-autofill:focus, .eq-entry:-webkit-autofill:active { "
            + "-webkit-background-clip: text; background-clip: text; "
            + "-webkit-text-fill-color: var(--eq-color-text-primary); "
            + "caret-color: var(--eq-color-text-primary); }");
        // A surface's announcement: clipped, NOT display:none — only a rendered region announces as
        // a live region. The entry's description twin is no live region any more, and is `hidden`
        // (#1332): aria-describedby reads it all the same.
        css.AppendLine(".eq-announcement { position: absolute; width: 1px; height: 1px; margin: -1px; border: 0; padding: 0; clip-path: inset(50%); overflow: hidden; white-space: nowrap; }");

        // Loop motion (spec §06, transform and opacity only): ONE keyframe pair per effect reads its
        // per-element endpoints from custom properties the realizers set at the style tail; duration,
        // curve, phase and direction ride the animation shorthand. A scale is about the wrapper's own
        // centre (transform-origin's default), and a fade composites the wrapper's subtree as one
        // group. `prefers-reduced-motion` statically replaces movement — the browser twin of
        // PhotonHost.Settings.ReducedMotion (native renders at rest and stops requesting frames). It is
        // !important because the shorthand it takes away is an atomic class of its own weight, in the page's
        // sheet, which comes after this one: without it every loop kept moving under Reduce Motion.
        css.AppendLine("@keyframes eq-slide-x { 0% { transform: translateX(var(--eq-loop-from)); } 100% { transform: translateX(var(--eq-loop-to)); } }");
        css.AppendLine("@keyframes eq-scale { 0% { transform: scale(var(--eq-loop-from)); } 100% { transform: scale(var(--eq-loop-to)); } }");
        css.AppendLine("@keyframes eq-fade { 0% { opacity: var(--eq-loop-from); } 100% { opacity: var(--eq-loop-to); } }");
        css.AppendLine("@media (prefers-reduced-motion: reduce) { .eq-loop { animation: none !important; } .eq-loop-rest-hidden { visibility: hidden; } }");

        return css.ToString();
    }

    /// <summary>
    /// Every place the page decides its mode, in the order the stylesheet writes them, each one later
    /// outranking the one before: the declared mode (or, with none, the system's under its media
    /// query), then a live <c>data-theme</c> the browser's controller stamps on <c>:root</c>, which
    /// beats both. <c>Attribute</c> is what the <c>:root</c> selector carries; <c>Dark</c> whether the
    /// decision is dark. The one list the themed image pair and the tiles' toggles are written from.
    /// </summary>
    private static IEnumerable<(string? Media, string Attribute, bool Dark)> ModeDecisions(ThemeMode? mode)
    {
        if (mode is { } declared) yield return (null, "", declared == ThemeMode.Dark);
        else yield return ("prefers-color-scheme: dark", "", true);
        yield return (null, "[data-theme=\"dark\"]", true);
        yield return (null, "[data-theme=\"light\"]", false);
    }

    private static void AppendColor(StringBuilder css, List<(string Name, ColorToken Token)> colors, string name, ColorToken token)
    {
        colors.Add((name, token));
        css.AppendLine($"  --eq-color-{name}: {TokenCss.ValueAt(token, ContrastLevel.Standard)};");
    }

    /// <summary>
    /// The pieces that draw a border that states a cutout (#3011), placed by CSS anchor positioning around the child the box
    /// claims, from the box's <c>--eq-cut-*</c> properties. <c>rest</c> is the whole line, shown while the gap is closed, and
    /// <c>start</c> and <c>end</c> are windows on copies of it on each side of the gap, so a closed gap is the plain border;
    /// <c>top</c> and <c>bottom</c> draw that side across the gap, and nothing where the child lies across it. The gap keeps
    /// clear of the corners and the sides, and <c>--eq-cut-p</c> grows it from the start. A browser without anchor
    /// positioning draws the border whole.
    /// </summary>
    private static void CutoutRules(StringBuilder css)
    {
        const string box = "." + WebLoweringVisitor.CutoutBox;
        const string rest = box + " > " + box + "-rest";
        const string start = box + " > " + box + "-start";
        const string end = box + " > " + box + "-end";
        const string top = box + " > " + box + "-top";
        const string bottom = box + " > " + box + "-bottom";
        const string pieces = $"{box} > :is({box}-rest, {box}-start, {box}-end, {box}-top, {box}-bottom)";
        const string windows = $"{box} > :is({box}-start, {box}-end, {box}-top, {box}-bottom)";
        const string outside = "calc(-1 * var(--eq-cut-o))";
        // Where a gap may not start or end: a corner's radius, at most half the box's height, or the side's own width.
        const string radius = "min(var(--eq-cut-x), anchor-size(--eq-cut-box height) / 2)";
        const string first = $"calc(max({radius}, var(--eq-cut-s)) - var(--eq-cut-o))";
        const string last = $"calc(max({radius}, var(--eq-cut-e)) - var(--eq-cut-o))";
        const string length = "var(--eq-cut-p) * (anchor-size(--eq-cut width) + 2 * var(--eq-cut-pad))";
        const string from = "calc(anchor(--eq-cut start) - var(--eq-cut-pad))";
        const string to = $"calc(anchor(--eq-cut start) - var(--eq-cut-pad) + {length})";

        css.AppendLine("@property --eq-cut-p { syntax: \"<number>\"; inherits: true; initial-value: 0; }");
        css.AppendLine($"{box} {{ anchor-scope: --eq-cut, --eq-cut-box; }}");
        // A line under the content (--eq-cut-z) goes no further down than its box; a box with none holds none of its
        // content, so a raised child of it still stands over what follows the box.
        css.AppendLine($".{WebLoweringVisitor.CutoutUnder} {{ isolation: isolate; }}");
        css.AppendLine($".{WebLoweringVisitor.CutoutMark} {{ anchor-name: --eq-cut; }}");
        css.AppendLine($"{pieces} {{ position: absolute; pointer-events: none; z-index: var(--eq-cut-z); "
            + $"top: {outside}; bottom: {outside}; }}");
        // The pieces glide what the box's transition times, less what its collapse moves: a list the box restates, at no
        // specificity of its own, and each cut box states anew, so none is handed down to one inside it.
        css.AppendLine($":where({box}) {{ --eq-cut-glide: {CssCutout.Glided}; }}");
        css.AppendLine($"{pieces}, {pieces} > i {{ transition-property: var(--eq-cut-glide); "
            + "transition-duration: inherit; transition-delay: inherit; transition-timing-function: inherit; }");
        css.AppendLine($"{rest}, {start} > i, {end} > i {{ box-sizing: border-box; "
            + "border-block-width: var(--eq-cut-t) var(--eq-cut-b); border-inline-width: var(--eq-cut-s) var(--eq-cut-e); "
            + "border-block-style: var(--eq-cut-yb); border-inline-style: var(--eq-cut-yi); "
            + "border-block-color: var(--eq-cut-cb); border-inline-color: var(--eq-cut-ci); border-radius: var(--eq-cut-r); }");
        css.AppendLine($"{rest} {{ anchor-name: --eq-cut-box; inset-inline: {outside}; opacity: calc(1 - sign(var(--eq-cut-p))); }}");
        css.AppendLine($"{windows} {{ overflow: hidden; opacity: sign(var(--eq-cut-p)); }}");
        css.AppendLine($"{start} {{ inset-inline-start: {outside}; "
            + $"inset-inline-end: max({last}, min(calc(anchor(--eq-cut start) + var(--eq-cut-pad)), calc(100% - {first}))); }}");
        css.AppendLine($"{end} {{ inset-inline-end: {outside}; inset-inline-start: min(max({to}, {first}), calc(100% - {last})); }}");
        // Each window holds the whole line, long enough that only its own end of it shows.
        css.AppendLine($"{start} > i, {end} > i {{ position: absolute; top: 0; height: 100%; width: 10000px; }}");
        css.AppendLine($"{start} > i {{ inset-inline-start: 0; }}");
        css.AppendLine($"{end} > i {{ inset-inline-end: 0; }}");
        css.AppendLine($"{top}, {bottom} {{ inset-inline-start: min(max({from}, {first}), calc(100% - {last})); "
            + $"inset-inline-end: max(min(calc(anchor(--eq-cut start) + var(--eq-cut-pad) - {length}), calc(100% - {first})), {last}); }}");
        // A side's line across the gap, rounded down to nothing where the child lies across that side.
        css.AppendLine($"{top} {{ bottom: calc(100% - round(down, max(0px, 100% - anchor(--eq-cut top) + var(--eq-cut-o)), "
            + "var(--eq-cut-t)) + var(--eq-cut-o)); }");
        css.AppendLine($"{bottom} {{ top: calc(100% - round(down, max(0px, 100% - anchor(--eq-cut bottom) + var(--eq-cut-o)), "
            + "var(--eq-cut-b)) + var(--eq-cut-o)); }");
        css.AppendLine($"{top} > i, {bottom} > i {{ position: absolute; left: 0; right: 0; box-sizing: border-box; "
            + "border-block-style: var(--eq-cut-yb); border-block-color: var(--eq-cut-cb); }");
        css.AppendLine($"{top} > i {{ top: 0; height: var(--eq-cut-t); border-block-width: var(--eq-cut-t) 0; }}");
        css.AppendLine($"{bottom} > i {{ bottom: 0; height: var(--eq-cut-b); border-block-width: 0 var(--eq-cut-b); }}");
        css.AppendLine($"@supports not (anchor-scope: --eq-cut) {{ {rest} {{ opacity: 1; }} {windows} {{ display: none; }} }}");
    }

    /// <summary>
    /// The hit slop for one kind of pointer: a pressable's target, centred on it and at least
    /// <paramref name="minimum"/> on each side, without moving anything. The pressable is the slop's
    /// containing block, and the child the lift below positions is the containing block of what the
    /// content positions absolutely: the same box, since the pressable is a button with no padding
    /// around one child (a badge on a button anchors to the button either way), and fixed layers are
    /// unaffected by `relative`.
    /// <para>
    /// The target lies UNDER the control's own content, so it answers only where the control draws
    /// nothing: the slop around a small one. It is the `::before`, first in tree order, and the
    /// content is positioned like it, so the content paints and is hit after it, as Flutter's hit test
    /// asks a child before its parent. A target over the content took every hit the content
    /// should have had: under a fine pointer a Button's own box never matched `:hover`, so no button
    /// showed its hover fill, and a Pressable around an IconButton took the inner control's hits
    /// (#430, measured in a browser). The lift has no specificity, so a child that positions itself
    /// (a raised box, a layer of a Stack) keeps its own. A child that draws no box of its own
    /// (`display: contents`: an InView, an Adaptive, a light and dark Image) cannot be positioned,
    /// so the realizers mark the first descendants that draw one, through any chain of such
    /// wrappers, with `eq-lift`, and the lift reaches them (#622).
    /// </para>
    /// </summary>
    private static void HitSlop(StringBuilder css, string pointer, float minimum)
    {
        css.AppendLine($"@media (pointer: {pointer}) {{");
        css.AppendLine("  .eq-pressable { position: relative; }");
        css.AppendLine("  .eq-pressable::before { content: \"\"; position: absolute; top: 50%; left: 50%; "
            + $"width: 100%; height: 100%; min-width: {TokenCss.Px(minimum)}; min-height: {TokenCss.Px(minimum)}; "
            + "transform: translate(-50%, -50%); }");
        css.AppendLine("  :where(.eq-pressable) > *, :where(.eq-lift) { position: relative; }");
        css.AppendLine("}");
    }

    private static string Cubic(Curve curve) =>
        string.Create(CultureInfo.InvariantCulture, $"{curve.X1}, {curve.Y1}, {curve.X2}, {curve.Y2}");
}
