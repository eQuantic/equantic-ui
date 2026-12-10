/**
 * The lowering of text and of the entry that edits it (C# twin: `WebLoweringVisitor.Text.cs`).
 */

import { round as dotnetRound } from '../../utils/dotnet-math';
import type { EventHandler, HtmlNode } from '../../core/types';
import { num, tokenValue } from '../css-values';
import { controlLowered } from '../naming-parts';
import { cssFontWeight, isWellFormedFace } from '../value-types';
import { hashDeclaration } from '../style-atomizer';
import type { ContentStyleValue, TextEntryNode, TextNode, TypeStyleValue } from '../nodes';
import type { TextEntryKindValue } from '../enums.generated';
import { writtenDestination } from '../../utils/link-scheme';
import { declareFamily } from '../face-declarations';
import type { LoweringContext, LoweringStrategy } from './registry';
import { element, gradientValue, prependClass, px, textControlOf, transitionValue, type StyleEntries } from './styles';
import { warmsOnHover } from './interaction';

/**
 * The stacking PLANES, because CSS gives you one number and a page needs three (the C#
 * `PinnedLayer` / `FloatingChromeLayer` twins).
 *
 * CONTENT is elevation 1–5 — the design system's own scale, and the only one an author names.
 * CHROME is above all of it: a pinned header is not a raised card. Photon needs none of this, since
 * paint order IS child order there.
 *
 * Chrome is TWO bands: a floating header and a pinned rail would otherwise tie on one number and
 * let document order decide, which is how a rail painted over an open mega menu.
 */
/**
 * The paragraph as PLAIN text: its content, or the runs joined — the C# `Text.PlainContent` twin.
 * A Text built from runs carries an EMPTY content, so anything that asks the field directly gets
 * nothing and silently decides as if the paragraph were empty.
 */
function plainContent(text: TextNode): string {
  return text.spans && text.spans.length > 0
    ? text.spans.map((run) => run.content).join('')
    : text.content;
}

/** Each kind's keyboard (`inputmode`) and autofill (`autocomplete`), `text` having neither (C# twin). A signed
 * number asks for the text keyboard: no `inputmode` opens a pad with a minus on an iPhone, and the text
 * keyboard's numbers page has it on iOS and Android alike. */
const ENTRY_KINDS: Readonly<Record<TextEntryKindValue, readonly [string | null, string | null]>> = {
  text: [null, null],
  email: ['email', 'email'],
  phone: ['tel', 'tel'],
  url: ['url', 'url'],
  number: ['numeric', null],
  decimal: ['decimal', null],
  signedNumber: ['text', null],
  signedDecimal: ['text', null],
};

/** C# twin (`WriteKind`): what a single-line entry's kind says to the browser, in the server's order.
 * `inputmode` and not `type`, but for the telephone: `type="email"` and `type="number"` refuse the
 * selection API `caretAtEnd` and `selectAll` call, and a number input writes only the invariant point.
 * A value is no prose: no spelling, no capitals and no autocorrection, which Safari applies until it reads
 * `autocorrect="off"`. */
function writeKind(input: HtmlNode, kind: TextEntryKindValue, obscure: boolean): void {
  const [mode, autofill] = ENTRY_KINDS[kind];
  if (mode === null) return;
  input.attributes['inputmode'] = mode;
  if (autofill !== null && !obscure) input.attributes['autocomplete'] = autofill;
  input.attributes['spellcheck'] = 'false';
  input.attributes['autocapitalize'] = 'none';
  input.attributes['autocorrect'] = 'off';
}

/** Spec B9/B10 mirror: the REAL chrome-less <input> — identical DOM to the C# SSR realizer, plus
 * the client-only handlers (input → onChanged, Enter → onSubmit, focus/blur → onFocusChanged). */
export function lowerTextEntry(node: TextEntryNode, context: LoweringContext): HtmlNode {
  // C# twin: >1 line IS a textarea — its value is CONTENT, not an attribute.
  const lines = node.lines ?? 1;
  const multiline = lines > 1;
  const input = element(multiline ? 'textarea' : 'input', {
    // A field takes the keyboard and the pointer, and says so: `none` inherits, and any row above
    // it may now be transparent.
    'pointer-events': 'auto',
    width: '100%',
    padding: '0',
    background: 'none',
    border: 'none',
    color: tokenValue(context.textPrimary),
    ...(multiline ? { resize: 'vertical' } : {}),
  });
  prependClass(input, `eq-entry eq-type-${node.role.toLowerCase()}`);
  if (multiline) {
    input.attributes['rows'] = String(lines);
    if (node.value.length > 0) input.children = [textLeaf(node.value)];
  } else {
    const kind = node.kind ?? 'text';
    input.attributes['type'] = node.obscure === true ? 'password' : kind === 'phone' ? 'tel' : 'text';
    input.attributes['value'] = node.value;
    writeKind(input, kind, node.obscure === true);
  }
  if (node.placeholder != null) input.attributes['placeholder'] = node.placeholder;
  // The accessible NAME — a placeholder vanishes under text, so it never substitutes for one.
  if (node.label) input.attributes['aria-label'] = node.label;
  // C# twin: the attribute marks intent; the client also FOCUSES on mount — a dialog opened later
  // never gets the browser's parse-time autofocus.
  const selectOnFocus = node.selectOnFocus === true;
  if (node.autofocus === true) {
    input.attributes['autofocus'] = '';
    // …with the caret at the end of what it holds, where Flutter's autofocused TextField and Photon's put
    // it: the code editor's go-to field opens holding ":" and what is typed goes after it (#1083). An entry
    // that selects on focus selects it all instead: a rename field opens with the name ready to replace.
    input.events['eq:mounted'] = ((element: HTMLInputElement) => {
      element.focus();
      if (selectOnFocus) selectAll(element);
      else caretAtEnd(element);
    }) as unknown as EventHandler;
  }
  if (node.disabled === true) {
    input.attributes['disabled'] = '';
  } else {
    const onChanged = node.onChanged;
    if (onChanged) {
      // The reconciler's input/change convention: the wrapper extracts the element value and calls
      // the handler with it — exactly the C# Action<string> shape.
      input.events['input'] = onChanged as unknown as EventHandler;
    }
    const onSubmit = node.onSubmit;
    if (onSubmit) {
      input.events['keydown'] = ((e: KeyboardEvent) => {
        if (e.key === 'Enter') onSubmit();
      }) as unknown as EventHandler;
    }
    const onFocusChanged = node.onFocusChanged;
    if (onFocusChanged || selectOnFocus) {
      // A press inside the entry puts the caret where it pressed, as every platform's field does: only the
      // keyboard arriving (Tab, a script's focus) selects it all.
      let pressed = false;
      if (selectOnFocus) input.events['pointerdown'] = (() => (pressed = true)) as EventHandler;
      input.events['focus'] = ((event: FocusEvent) => {
        if (selectOnFocus && !pressed) selectAll(event.target as HTMLInputElement);
        pressed = false;
        onFocusChanged?.(true);
      }) as unknown as EventHandler;
      if (onFocusChanged) input.events['blur'] = (() => onFocusChanged(false)) as EventHandler;
    }
  }
  if (node.invalid === true) input.attributes['aria-invalid'] = 'true';

  // C# twin: the STABLE .eq-field shell — input + the HIDDEN description twin, the field's
  // description through aria-describedby and no line of the page: the component that draws the
  // message draws it in a LiveRegion of its own, announced once and read once (#1332). Present
  // (empty) from the first paint so the shape never flips (a presence-flip would replace the
  // <input> and drop focus mid-edit). The id is the content's FNV hash — the atomizer's identity
  // rule, deterministic across SSR and client.
  const description = element('span', {});
  prependClass(description, 'eq-desc');
  description.attributes['hidden'] = '';
  if (node.description) {
    const descriptionId = `eq-desc-${hashDeclaration(node.description)}`;
    description.attributes['id'] = descriptionId;
    description.children.push(textLeaf(node.description));
    input.attributes['aria-describedby'] = descriptionId;
  }
  const host = element('div', {});
  prependClass(host, 'eq-field');
  host.children.push(input, description);
  return host;
}

/** A style's font size: px, or `clamp(min, Nvw, max)` when it follows the window (C# TokenCss.FontSize twin). */
function fontSize(style: TypeStyleValue): string {
  const fluid = style.fluid;
  return fluid ? `clamp(${px(fluid.min)}, ${num(fluid.percentOfWindow)}vw, ${px(fluid.max)})` : px(style.size);
}

/** A style's letter spacing: px, or `em` at its ratio when the size follows the window (C# TokenCss.LetterSpacing twin). */
function letterSpacing(style: TypeStyleValue): string {
  return style.fluid && style.size > 0 ? `${num(style.tracking / style.size)}em` : px(style.tracking);
}

/** A style's line height: px, or its ratio unitless when the size follows the window (C# TokenCss.LineHeight twin). */
function lineHeight(style: TypeStyleValue): string {
  return style.fluid && style.size > 0 ? num(style.lineHeight / style.size) : px(style.lineHeight);
}

export function textLeaf(content: string): HtmlNode {
  return { tag: '#text', attributes: {}, events: {}, children: [], textContent: content };
}

/**
 * The monospaced face, behind `--eq-font-mono`: the theme's code face (C# `IAppTheme.MonoFamily`),
 * which the theme's stylesheet declares on `:root` when the theme names one, in front of the stack.
 *
 * A mono Text lands on an atomic class, and an atomic class beats a `body { font-family }` rule, so
 * the face reaches it through the variable: the class name is a content hash that moves between
 * builds, which is no hook at all.
 *
 * The measurer reads the SAME variable (see photon-context) — measuring with a different face than
 * the one that draws is how a code editor's caret ends up beside the character it is on.
 */
const MONO_STACK =
  "var(--eq-font-mono, ui-monospace, 'SFMono-Regular', Menlo, Consolas, monospace)";

const SANS_STACK = 'var(--eq-font-family, system-ui, -apple-system, sans-serif)';

/**
 * A NAMED face in front of the stack the page would have used anyway — byte-for-byte the C# twin
 * (`TokenCss.Face`), because the atomic class name is a hash of this string and a difference of one
 * character is SSR and hydration disagreeing on the class.
 *
 * Quoted always: the common case has a space in it ("IBM Plex Sans"), and an unquoted family is a
 * parse error that takes the whole declaration with it.
 */
/**
 * Mono as the NODE said it, which is the only half the client can know: a mono ROLE rides its
 * `.eq-type-*` class, because the lowering's component context is opaque and cannot be asked for
 * the theme's type scale. C# twin: `WebRealizer.LowerText`.
 */
function nodeMono(text: TextNode): boolean {
  return text.mono === true || text.styleOverride?.mono === true;
}

function faceStack(family: string, mono: boolean): string {
  // QUOTES, does not sanitise — `isWellFormedFace` is what makes quoting sufficient, and the C#
  // twin carries the identical note.
  return `"${family}", ` + (mono ? MONO_STACK : SANS_STACK);
}

/** A text as drawn under the look in effect: every member resolved (C# `Text.Under`, #1577). */
interface ResolvedText extends TextNode {
  role: string;
  maxLines: number;
  align: string;
}

/**
 * The look a paragraph is drawn in under `around`: its own role, line limit and alignment where it
 * names them, else the box's, else `bodyL`, no limit and the start. Its own style override, else the
 * box's type when the text took the box's role: a style was written for its role, so a text that
 * names its own role keeps that role's type whole.
 */
function underContent(text: TextNode, around: ContentStyleValue | null | undefined): ResolvedText {
  return {
    ...text,
    role: text.role ?? around?.role ?? 'bodyL',
    styleOverride: text.styleOverride ?? (text.role == null ? around?.type : null),
    maxLines: text.maxLines ?? around?.maxLines ?? 0,
    align: text.align ?? around?.align ?? 'start',
  } as ResolvedText;
}

export function lowerText(held: TextNode, context: LoweringContext): HtmlNode {
  // From here on `text` is the paragraph as drawn, and `held` the one the tree holds.
  const text = underContent(held, context.content);
  // A family the node names that ships files is declared in the document the first time text is set
  // in it (#1056), as the server declares it in the head of a page it renders.
  if (isWellFormedFace(text.styleOverride?.family?.name)) declareFamily(text.styleOverride!.family);
  const style: StyleEntries = {
    // A BLOCK, wherever it sits (C# twin, #495): a Text is never inline in the vocabulary, and as an
    // inline span inside a block parent it sat on the parent's line box and its body-font strut. The
    // multi-line clamp below replaces it with the box the clamp needs.
    display: 'block',
    // No colour of its own: it inherits the box's foreground or the document's (C# twin, #614).
    color: text.color ? tokenValue(text.color) : undefined,
    // Line alignment inside the paragraph (C# twin) — wrapped lines of a centered headline
    // must center too.
    'text-align': text.align === 'center' ? 'center' : text.align === 'end' ? 'end' : undefined,
    // Authored \n is a HARD break (pre-line keeps normal wrapping between them) — C# twin.
    // Mono text is CODE (indentation survives); plain text only keeps its newlines.
    // plainContent, not content: a paragraph built from RUNS has an empty content, so reading the
    // field instead of what the node says lost the break entirely (C# twin's PlainContent).
    'white-space':
      text.mono === true || text.styleOverride?.mono === true
        ? 'pre-wrap'
        : plainContent(text).includes('\n')
          ? 'pre-line'
          : undefined,
    // The face the node or its ROLE named, in front of the stack. Without this the server rendered
    // the brand and the client re-rendered the system font on the first state change — and measured
    // it differently too, which the comment above MONO_STACK already calls a caret beside the
    // character it is on.
    // Only what the NODE named — a ROLE's face rides its `.eq-type-*` class, which this element
    // already carries, so both sides agree by emitting nothing for it. Byte-identical to the C#
    // twin, because the atomic class name is a hash of this string.
    'font-family': isWellFormedFace(text.styleOverride?.family?.name)
      ? faceStack(text.styleOverride.family!.name, nodeMono(text))
      : nodeMono(text)
        ? MONO_STACK
        : undefined,
    'font-variant-numeric': text.tabular === true ? 'tabular-nums' : undefined,
    // The slant (C# twin): the node's own, or the ROLE's when the theme cuts that role italic.
    'font-style':
      text.italic === true || text.styleOverride?.italic === true ? 'italic' : undefined,
    // Spec S6 (C# twin): recolors glide instead of flipping.
    transition: text.transition ? transitionValue(text.transition) : undefined,
  };

  // Gradient text — mirrors the C# realizer, including keeping `color` as the readable fallback
  // for a browser without background-clip:text. Property ORDER follows HtmlStyle.ToCssString.
  if (text.gradient) {
    style['background-image'] = gradientValue(text.gradient);
    style['-webkit-background-clip'] = 'text';
    style['background-clip'] = 'text';
    style['-webkit-text-fill-color'] = 'transparent';
  }

  // Single line → shaping-style ellipsis (spec A8).
  if (text.maxLines === 1) {
    // A line keeps its spaces, as Photon and Flutter's Text keep them (C# twin): nowrap collapses
    // runs of spaces. `pre` refuses to wrap just the same, so the ellipsis contract holds. A line
    // break in a single line still folds into it, as nowrap folds it; mono keeps `pre` throughout.
    style['white-space'] = nodeMono(text) || !plainContent(text).includes('\n') ? 'pre' : 'nowrap';
    style.overflow = 'hidden';
    style['text-overflow'] = 'ellipsis';
    // The other two need the BLOCK every Text is (C# twin): they are inert on an inline box.
  } else if (text.maxLines > 1) {
    // MULTI-LINE clamp (C# twin): exactly N lines, then an ellipsis — what keeps a grid of cards
    // on one baseline when the copy is not the site's to control.
    style.display = '-webkit-box';
    style['-webkit-box-orient'] = 'vertical';
    style['-webkit-line-clamp'] = `${text.maxLines}`;
    style.overflow = 'hidden';
  }

  // System table override (e.g. Button labels) — inline styles beat the role class.
  if (text.styleOverride) {
    const override = text.styleOverride;
    // A size that follows the window is a `clamp()` and its line box a ratio (#652, C# twin).
    style['font-size'] = fontSize(override);
    style['line-height'] = lineHeight(override);
    const weight = cssFontWeight(override.weight);
    style['font-weight'] = String(weight);
    style['letter-spacing'] = letterSpacing(override);
  }

  // RICH runs (C# twin): inline spans with their own color/mono face; wrapping stays
  // paragraph-level. When absent the plain content is the single leaf.
  const children =
    text.spans && text.spans.length > 0
      ? text.spans.map((run) => {
          // An <a> when the run links, a <span> otherwise — both inline, so the paragraph still
          // wraps between WORDS. Mirrors the C# realizer exactly: a server emitting an anchor and a
          // client emitting a span is a hydration mismatch on every linked sentence.
          const runNode = element(
            run.destination ? 'a' : 'span',
            {
              color: run.color ? tokenValue(run.color) : undefined,
              'font-family': run.mono === true ? MONO_STACK : undefined,
              'font-weight': run.weight ? String(cssFontWeight(run.weight)) : undefined,
              'font-style': run.italic === true ? 'italic' : undefined,
              // SIZE only — no line-height: a run keeps the paragraph's line box (C# twin).
              // The browser has no Dynamic Type factor, so the C# `ScaledSize(typeScale)` reduces
              // to the 0.5dp snap it ends with; snapping here keeps the two class strings equal.
              // Missing on THIS side until the slant axis landed, and it showed: the server sized
              // inline code at 13.5 and hydration re-sized it to the paragraph's own size, so
              // every `code` span on a documentation page grew the moment the page booted.
              'font-size': run.styleOverride
                ? px(dotnetRound(run.styleOverride.size * 2) / 2)
                : undefined,
            },
            [textLeaf(run.content)],
          );
          if (run.destination) {
            // A run that links is a link (C# twin): the language rides its href and an
            // app-internal one warms on hover, as a Link's does (#505).
            // One whose scheme an href never carries is no href, and the run stays a run (#1286).
            const destination = writtenDestination(run.destination);
            if (destination !== null) {
              runNode.attributes = { ...runNode.attributes, href: destination };
              if (warmsOnHover(destination)) runNode.attributes['data-prefetch'] = '';
            }
          }
          return runNode;
        })
      : [textLeaf(text.content)];
  // The OUTLINE, not the type scale — the C# WebRealizer's twin. `h1`–`h6` when the author placed
  // this text in the document's structure, a span when they did not, and the token sheet cancels
  // the UA margin and size so the choice moves nothing on screen.
  // A hydration payload is a plain object that may predate this field or carry anything at all,
  // and a lowering that threw would cost the page. So the tag is only taken from a level HTML
  // actually has, and everything else — absent, 7, negative, not a number — is the span it was
  // before. The Text CLASS throws on the same values, because there the caller is code.
  const level = text.headingLevel;
  const heading = typeof level === 'number' && Number.isInteger(level) && level >= 1 && level <= 6;
  const node = element(heading ? `h${level}` : 'span', style, children);
  prependClass(node, `eq-type-${text.role.toLowerCase()}`);
  // Drawn and never read, unless a run of it links somewhere (C# twin).
  if (text.excludeFromSemantics && !text.spans?.some((run) => run.destination))
    node.attributes['aria-hidden'] = 'true';
  return node;
}

/** Puts the caret of a text control at the end of its text; a control with no selection keeps none. */
/** Selects all of an entry's text, the caret at its end (`TextEntry.SelectOnFocus`). */
function selectAll(element: HTMLInputElement | HTMLTextAreaElement): void {
  try {
    element.setSelectionRange(0, element.value.length);
  } catch {
    // An input whose type has no selection (a number, an email) throws, and has nothing to select.
  }
}

function caretAtEnd(element: HTMLInputElement | HTMLTextAreaElement): void {
  const end = element.value.length;
  try {
    element.setSelectionRange(end, end);
  } catch {
    // An input whose type has no selection (a number, an email) throws, and has no caret to place.
  }
}

/**
 * C# twin: `WebLoweringVisitor.Text.cs`, `LowerText`.
 */
export const textStrategy: LoweringStrategy<'text'> = { lower: (node, context) => lowerText(node, context) };

/**
 * C# twin: `WebLoweringVisitor.Text.cs`, `LowerTextEntry`.
 */
export const textEntryStrategy: LoweringStrategy<'textEntry'> = {
  lower: (node, context) => lowerTextEntry(node, context),
  settle: (node, lowered, mark) => controlLowered(mark, textControlOf(lowered) ?? lowered, !!node.label),
};
