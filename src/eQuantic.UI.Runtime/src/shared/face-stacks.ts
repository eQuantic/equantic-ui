/**
 * The font stacks the lowering writes and the measurer measures, and the value a face variable is declared
 * with (C# twins on `TokenCss`). A leaf, with no import: the lowering and the component context both read it,
 * and the context may not import the lowering, which reaches it back through the atomizer.
 */

/** The stack behind `--eq-font-family`, character for character the C# `TokenCss.SansFallback`. */
export const SANS_FALLBACK = 'system-ui, -apple-system, sans-serif';

/**
 * The stack behind `--eq-font-mono`, character for character the C# `TokenCss.MonoFallback`, quotes included:
 * what a page paints code with when its theme names no code face, which is the common case, not the edge.
 */
export const MONO_FALLBACK = "ui-monospace, 'SFMono-Regular', Menlo, Consolas, monospace";

/** The theme's text face variable (C# `TokenCss.FontFamilyVariable`). */
export const FONT_FAMILY_VARIABLE = '--eq-font-family';

/** The theme's code face variable (C# `TokenCss.FontMonoVariable`). */
export const FONT_MONO_VARIABLE = '--eq-font-mono';

/** The proportional stack, behind the text face variable (C# `TokenCss.SansStack`). */
export const SANS_STACK = `var(${FONT_FAMILY_VARIABLE}, ${SANS_FALLBACK})`;

/**
 * The monospaced face, behind the code face variable: the theme's code face (C# `IAppTheme.MonoFamily`),
 * which the theme's stylesheet declares on `:root` when the theme names one, and a section's scope where its
 * theme names another (#2300), in front of the stack (C# `TokenCss.MonoStack`).
 *
 * A mono Text lands on an atomic class, and an atomic class beats a `body { font-family }` rule, so the face
 * reaches it through the variable: the class name is a content hash that moves between builds, which is no
 * hook at all. The measurer reads the SAME variable (see photon-context): measuring with a different face than
 * the one that draws is how a code editor's caret ends up beside the character it is on.
 */
export const MONO_STACK = `var(${FONT_MONO_VARIABLE}, ${MONO_FALLBACK})`;

/**
 * The value of a face variable: the face a theme names in front of the stack behind the variable, or that
 * stack alone for a theme that names none, the platform's face. Character for character the C#
 * `TokenCss.FaceVariable`, which writes the theme's `:root` declarations: a section's scope declares its
 * variables as atomic classes (#2300), whose names are hashes of this text.
 *
 * `name` is a family `isWellFormedFace` passed, or null: this QUOTES, it does not sanitise.
 */
export function faceVariable(name: string | null, mono: boolean): string {
  const fallback = mono ? MONO_FALLBACK : SANS_FALLBACK;
  return name === null ? fallback : `"${name}", ${fallback}`;
}

/**
 * A NAMED face in front of the stack the page would have used anyway — byte-for-byte the C# twin
 * (`TokenCss.Face`), because the atomic class name is a hash of this string and a difference of one
 * character is SSR and hydration disagreeing on the class.
 *
 * Quoted always: the common case has a space in it ("IBM Plex Sans"), and an unquoted family is a
 * parse error that takes the whole declaration with it.
 */
export function faceStack(family: string, mono: boolean): string {
  // QUOTES, does not sanitise — `isWellFormedFace` is what makes quoting sufficient, and the C#
  // twin carries the identical note.
  return `"${family}", ` + (mono ? MONO_STACK : SANS_STACK);
}
