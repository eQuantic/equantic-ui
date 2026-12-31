/**
 * The client twin of the C# StyleAtomizer (docs/STYLE-SEMANTICS-PLAN.md §2): every regular style
 * declaration becomes one deduplicated ATOMIC RULE; markup carries sorted class names. The hash,
 * the theme-variable rewrite and the class format are byte-identical to the C# side, so SSR markup
 * and client lowering agree by CLASS IDENTITY and hydration never repaints. Rules inserted at
 * runtime (dynamic values) are memoized forever — a repeated value is a Set hit, never a rewrite.
 * Custom properties (`--*`) are tier 3: per-element inputs that stay inline by design, but for the ones a
 * subtree redeclares on its root (`SUBTREE_VARIABLES`): the theme's two face variables (#2300), its spacing
 * variables (#2448) and the length type is a function of (#343).
 */

import type { AppTheme } from './value-types';
import { sectionInEffect } from './photon-context';
import { colorsOf, type VarEntry } from './theme-colors';
import { COLLAPSE_MARKER, PINNED_MARKER, SCROLLED_MARKER } from './markers';
import { TAKES_THE_PRESS } from '../dom/press-owner';
import { createStyleElement } from '../utils/page-nonce';
import type { HtmlNode } from '../core/types';
import { reachedInto, writeByRule } from './lowered-records';
import { FONT_FAMILY_VARIABLE, FONT_MONO_VARIABLE } from './face-stacks';
import { BORDER_INSET_VARIABLE, REM_VARIABLE } from './css-values';
import { SPACE_STEPS, spaceVariable } from './space-steps';

/**
 * The custom properties atomized like any declaration (C# `StyleAtomizer.SubtreeVariables`): the ones a subtree
 * redeclares on its child's own element: the theme's text and code face variables and its ten spacing variables, which
 * a section's scope writes (#2300, #2448), and the length type is a function of, which a bridge at a stated text size writes (#343). A parent's
 * inline tail on that element would be replayed whole over the child's own when the child is lowered again
 * alone (lowered-records.ts), and a class is replayed by its place in the set. Every other `--*` stays inline.
 */
export const SUBTREE_VARIABLES: readonly string[] = [
  FONT_FAMILY_VARIABLE,
  FONT_MONO_VARIABLE,
  ...SPACE_STEPS.map(spaceVariable),
  REM_VARIABLE,
  // The slot a state's inset border is drawn in (#712): declared blank at rest and written by a state's rule, which an
  // inline declaration would outrank.
  BORDER_INSET_VARIABLE,
];

/** FNV-1a 32-bit over UTF-16 code units, base36 — the exact C# `StyleAtomizer.Hash`. */
export function hashDeclaration(text: string): string {
  return hashName(hashState(text), 0);
}

/**
 * What the hash holds after it read `text`, going on from `state` (C# `StyleAtomizer.HashState`). A key is read once,
 * however many names it proposes: two keys that share a hash share every probe too, so keys written to collide walk past
 * each other's names one by one, and a walk that read its key again at every step cost the square of their number (#1947).
 */
export function hashState(text: string, state = 0x811c9dc5): number {
  for (let i = 0; i < text.length; i++) {
    state ^= text.charCodeAt(i);
    // 32-bit FNV prime multiply without BigInt: split to keep precision.
    state = (state + ((state << 1) + (state << 4) + (state << 7) + (state << 8) + (state << 24))) >>> 0;
  }
  return state;
}

/** The name the text behind `state` proposes on `probe`, in base 36 (C# `StyleAtomizer.HashName`): the hash of the text,
 * and past probe 0 the hash of the text, `\u0004` and the probe's number. */
export function hashName(state: number, probe: number): string {
  return (probe === 0 ? state : hashState(`\u0004${probe}`, state)).toString(36);
}

/**
 * The name a key PROPOSES for its atomic declaration on `probe` — the exact C# `StyleAtomizer.AtomicClass`: `eq-` and the
 * hash of the key (its declaration after its pseudo or scroll family), whose {@link hashState} is `state`. Probe 0 is the key's own hash; probe n is the hash
 * of the key, `\u0004` and n. A hash only proposes: `own` hands a name out only for the declaration it was minted for
 * (#1947). The names that start `eq-v` and a gate's kind (`c`, `m` or `x`) are the adaptive gates' alone, so a hash that
 * starts as one does is written after an underscore, which base 36 never spells: no declaration is named as a gate is,
 * nor looks like one. `height:38px`, whose hash is `vc191n`, was read as a compact gate's name, and its box as one that
 * draws none (#2133).
 */
export function atomicClass(state: number, probe: number): string {
  const hash = hashName(state, probe);
  return /^v[cmx]/.test(hash) ? `eq-_${hash}` : `eq-${hash}`;
}

// ---- a literal read back to its theme variable (mirror of C# ThemeVarMap.Rewrite) ------------------

/**
 * Whether the character at `after` extends a colour literal that ended just before it. Substring replacement is
 * WRONG for hex colors: they are variable-length, so an opaque token (`#ffffff`) is a PREFIX of its own translucent
 * form (`#ffffff0a`). Replacing the prefix strands the alpha OUTSIDE the var — `var(--x, #ffffff)0a` — which is
 * invalid CSS, so the browser drops the declaration and the style silently vanishes. A match only counts when the
 * next character cannot extend the color literal. Mirrors C# ThemeVarMap.ExtendsLiteral.
 */
function extendsLiteral(value: string, after: number): boolean {
  return after < value.length && /[0-9a-fA-F]/.test(value[after]);
}

/** The entries in the order a composite value tries them at each position: the colours written with a More pair
 * before the plain ones, each group in the order the theme's roles registered (C# ThemeVarMap's `_steppedFirst`). */
const steppedFirst = new WeakMap<VarEntry[], VarEntry[]>();

function inSteppedOrder(entries: VarEntry[]): VarEntry[] {
  let ordered = steppedFirst.get(entries);
  if (!ordered) {
    const stepped = (entry: VarEntry): boolean => entry[0].startsWith('var(--eq-on-more');
    ordered = [...entries.filter(stepped), ...entries.filter((entry) => !stepped(entry))];
    steppedFirst.set(entries, ordered);
  }
  return ordered;
}

function rewrite(value: string, entries: VarEntry[]): string {
  if (!value.includes('light-dark(') && !value.startsWith('#') && !value.includes('var(--eq-on-more')) return value;
  // A value that IS a token's is its variable, before any token is looked for inside it: a colour written with its
  // More pair holds its Standard pair, which can be another role's whole value (C# ThemeVarMap.Rewrite). A value that
  // holds no token passes through as it is, before it is read position by position.
  let holdsOne = false;
  for (const [token, variable] of entries) {
    if (value === token) return variable;
    holdsOne ||= value.includes(token);
  }
  if (!holdsOne) return value;
  // A composite value is read ONCE, start to end (#2009): at each position the colours written with a More pair are
  // tried before the plain ones, and a replacement is passed over whole, so no later entry matches inside the
  // fallback an earlier one just wrote (C# ThemeVarMap.Rewrite).
  const ordered = inSteppedOrder(entries);
  let out = '';
  let index = 0;
  while (index < value.length) {
    let matched = false;
    for (const [token, variable] of ordered) {
      if (!value.startsWith(token, index)) continue;
      const after = index + token.length;
      if (extendsLiteral(value, after)) continue;
      out += variable;
      index = after;
      matched = true;
      break;
    }
    if (!matched) out += value[index++];
  }
  return out;
}

/**
 * Where each hash's walk stands: the one way a registry that owns its names takes the next free name of a key's probe
 * sequence (the C# `NameProbes`, #1947). Two keys that share a hash share every probe, and a registry never frees a
 * name, so a key goes on from the probe the last one with its hash stopped at and is given the name a walk from probe 0
 * would find: n keys that share a hash take n steps between them, not the square of their number.
 */
export class NameProbes {
  private readonly next = new Map<number, number>();

  /** Takes, in `taken`, the first name of the sequence of `state` it does not hold. `propose` spells a probe's name. */
  take(state: number, propose: (state: number, probe: number) => string, taken: Set<string>): string {
    let probe = this.next.get(state) ?? 0;
    let name: string;
    do name = propose(state, probe++);
    while (taken.has(name));
    this.next.set(state, probe);
    taken.add(name);
    return name;
  }
}

// ---- the rule registry (insert-once CSSOM) --------------------------------------------------------

/**
 * The classes the lowerings and the theme's stylesheet write by hand whose name a hash can also spell (the C#
 * `HandWrittenClasses`): owned before a page names anything, so an atomic declaration offered one takes its next name.
 */
export const HAND_WRITTEN_CLASSES: readonly string[] = [
  'eq-box', 'eq-desc', 'eq-entry', 'eq-field', 'eq-ink', 'eq-layer', 'eq-lift', 'eq-link', 'eq-loop', 'eq-press', 'eq-shape',
  'eq-slot',
];

/**
 * The declarations the theme's stylesheet selects an element by (the C# `SelectedDeclarations`): each owns the name its hash
 * proposes before a page names anything, so a rule of the stylesheet finds what says it and nothing else.
 */
export const SELECTED_DECLARATIONS: readonly string[] = [
  'align-items:center', 'align-items:flex-end', 'align-items:flex-start', 'align-self:center', 'align-self:flex-end',
  'align-self:flex-start', 'align-self:stretch', 'display:contents', 'display:flex', 'display:grid', 'display:inline-block',
  'flex-direction:column', 'justify-self:start', 'max-width:100%', 'min-width:0', 'position:absolute', 'position:fixed',
  'width:100%', 'width:fit-content',
];
const selected = new Map(SELECTED_DECLARATIONS.map((declaration) => [declaration, atomicClass(hashState(declaration), 0)]));
/** The names owned before a page names anything. */
const OWNED = [...HAND_WRITTEN_CLASSES, ...selected.values()];

/** Every name that is taken: the ones owned from the start, the served rules' and the ones this registry inserted, gates included. */
const known = new Set(OWNED);
/**
 * class → the OWNER of the name: the declaration the name was minted for, after its family (`prop:value` at rest, the
 * family, `\u0001` and the declaration under a state or a scroll) — the lookup behind {@link effectiveStyle}, and the
 * registry's own check that a name is one declaration's alone (C# `StyleSink._rules`). Written only by the owner, and
 * survives document swaps (jsdom test remounts).
 */
const ruleTexts = new Map<string, string>();
/** The same, read from the declaration: {@link ruleTexts}' owner to the class it was given (C# `StyleSink._names`). */
const names = new Map<string, string>();
/** The rules the server wrote, each with its name taken out, to that name: whose a served name is, read once. */
const served = new Map<string, string>();
let probes = new NameProbes();
let sheet: CSSStyleSheet | null = null;
let adopted = false;

/**
 * The top-level rules of a stylesheet's text, split where the braces close at depth zero. A served rule is
 * `.name{…}`, an `@media` with its rules inside, or a gate's two rules written one after the other. No value holds a
 * brace: the C# `DataUrl.Css` escapes a source's, a family's name is refused with one, and the rest is what the
 * lowering spells.
 */
function topLevelRules(text: string): string[] {
  const rules: string[] = [];
  let depth = 0;
  let start = 0;
  for (let i = 0; i < text.length; i++) {
    const code = text.charCodeAt(i);
    if (code === 123) depth++;
    else if (code === 125 && depth > 0 && --depth === 0) {
      rules.push(text.slice(start, i + 1));
      start = i + 1;
    }
  }
  return rules;
}

/** A class of the SDK's in a selector, whole. */
const CLASS = /\.(eq-[0-9a-z_-]+)/g;

/**
 * Adopts a served rule: its name is known, and its text with the name taken out, which is what {@link own} asks for, leads
 * to it. The name is the last class of the selector in every family {@link stateSelector} writes, and both are read from
 * the selector alone, since a source can spell a class too. Asked by content, the name of a key is one lookup, however
 * many served names share its hash. A gate's rules are known by name and never asked for by content: the first of them
 * reads as a plain `display` rule, and its class shows and hides by the window's width.
 */
function adopt(rule: string): void {
  const open = rule.indexOf('{', rule.startsWith('@media') ? rule.indexOf('{') + 1 : 0);
  const selector = rule.slice(0, open);
  const name = [...selector.matchAll(CLASS)].pop()?.[1];
  if (!name) return;
  known.add(name);
  if (!isAdaptiveGate(name)) served.set(selector.replace(CLASS, (all, spelled) => (spelled === name ? '.' : all)) + rule.slice(open), name);
}

/**
 * The text a `<style>` element holds for a rule: every `</` written `\3c /` so the HTML parser cannot end the element
 * early, which CSS reads as the same two characters (the C# `StyleElementText.Of`, #1295).
 */
function inStyleElement(rule: string): string {
  return rule.split('</').join('\\3c /');
}

function registry(): CSSStyleSheet | null {
  if (typeof document === 'undefined') return null;
  if (sheet) return sheet;

  // Adopt the SSR-emitted rules once, and BEFORE the first name is decided: a served name is the server's key's, and
  // the registry reads whose it is from the rule, so it never gives it to another key.
  let el = document.getElementById('eq-atomic') as HTMLStyleElement | null;
  if (el && !adopted) {
    adopted = true;
    topLevelRules(el.textContent ?? '').forEach(adopt);
  }
  if (!el) {
    el = createStyleElement('eq-atomic');
  }
  sheet = el.sheet;
  return sheet;
}

/**
 * The name of `key`, which the registry hands out only for the declaration it was minted for (#1947): the C#
 * `StyleSink.Own`. The hash only proposes a name. A key the registry met before is handed the name it was given, and one
 * the server named, whose rule is among the served ones, gets the server's name, whatever order either side met the keys
 * in. A new key takes the first name of its probe sequence that no rule holds, so the first key to reach a name keeps it,
 * and a name another key holds, here or in the served sheet, is never reused.
 *
 * `family` is the key's state (`null` at rest, a pseudo or control state, or `scrolled` for a pinned header's own rule).
 */
function own(key: string, family: string | null, declaration: string): string {
  registry();
  const owner = family === null ? declaration : `${family}\u0001${declaration}`;
  const given = names.get(owner);
  if (given !== undefined) return given;
  let className = served.get(inStyleElement(atomicRuleText('', family, declaration)));
  if (className === undefined) {
    className = selected.get(owner) ?? probes.take(hashState(key), atomicClass, known);
    insertRule(className, family, declaration);
  }
  names.set(owner, className);
  ruleTexts.set(className, owner);
  return className;
}

/**
 * A hashed rule's text, the ONE writer both the insert and the ownership check use — the exact C# `StyleSink.Css` of
 * one rule: at rest `.name{declaration}`, under a scroll `.name[data-eq-scrolled]{declaration}`, and under a state its
 * {@link stateSelector}, a hover inside `@media (hover: hover)` (§10). `family` is `null` at rest and `scrolled` for a
 * pinned header's own rule, which is not {@link HEADER_SCROLLED}, a box's rule under such a header.
 */
export function atomicRuleText(className: string, family: string | null, declaration: string): string {
  if (family === null) return `.${className}{${declaration}}`;
  if (family === SCROLLED) return `.${className}[${SCROLLED_MARKER}]{${declaration}}`;
  const rule = `${stateSelector(family, className)}{${declaration}}`;
  // §10: hover never fires on touch, and a touch browser's tap leaves a STICKY emulated :hover behind, so the family
  // only exists for devices that can hover. The gate wraps the rule, never the hash: the class string stays identical.
  return family === ':hover' || family === CONTROL_HOVER || family === NODE_HOVER ? `@media (hover: hover){${rule}}` : rule;
}

function insertRule(className: string, family: string | null, declaration: string): void {
  const target = registry();
  if (!target) return;
  try {
    const index = target.insertRule(atomicRuleText(className, family, declaration), target.cssRules.length);
    if (family !== null) return;
    // A declaration the parser DROPS leaves an empty rule behind — the style silently vanishes.
    // Say so: this is the only place that knows the raw declaration.
    const inserted = target.cssRules[index] as CSSStyleRule | undefined;
    // jsdom's CSS parser predates light-dark()/color-mix and drops them wholesale — warning
    // there would drown every spec run in noise the browser never produces.
    const isJsdom = typeof navigator !== 'undefined' && navigator.userAgent.includes('jsdom');
    if (!isJsdom && inserted && inserted.style.length === 0 && declaration.length > 0) {
      console.warn(
        `[eQuantic.UI] atomic rule dropped by the CSS parser: .${className}{${declaration}}`,
      );
    }
  } catch (error) {
    // An unparsable RULE must never take the app down; the element just misses that rule.
    if (family === null) console.warn(`[eQuantic.UI] atomic rule rejected: .${className}{${declaration}}`, error);
  }
}

/**
 * The class each property and value was atomized to under a theme's variables, so a declaration a render writes
 * again (every row of a table, every render of a page) is a lookup rather than a rewrite and a hash of its text
 * (#2284: a re-render of BenchBoard's grid spent about a fifth of its time hashing the same declarations). A
 * declaration found here has had its rule ensured: what the registry knows is forgotten only with this.
 */
let atomizedByTheme = new WeakMap<VarEntry[], Map<string, Map<string, string>>>();

function atomizedUnder(vars: VarEntry[]): Map<string, Map<string, string>> {
  let atomized = atomizedByTheme.get(vars);
  if (!atomized) atomizedByTheme.set(vars, (atomized = new Map()));
  return atomized;
}

/** Test hook: forget everything (jsdom re-mounts between specs). */
export function resetAtomizerForTests(): void {
  atomizedByTheme = new WeakMap();
  known.clear();
  for (const name of OWNED) known.add(name);
  ruleTexts.clear();
  names.clear();
  served.clear();
  probes = new NameProbes();
  sheet = null;
  adopted = false;
}

/**
 * TEST SEAM: reconstitute an element's effective declarations from its atomic classes plus the
 * inline tail — `"prop: value; prop: value"`, the shape the pre-atomic specs asserted against.
 * Production code never calls this; specs assert INTENT (what the element resolves to) instead of
 * pinning class hashes.
 */
export function effectiveStyle(node: { attributes: Record<string, string | undefined> }): string {
  const parts: string[] = [];
  for (const cls of (node.attributes['class'] ?? '').split(' ')) {
    const rule = ruleTexts.get(cls);
    if (!rule) continue;
    // Pseudo-variant declarations (\u0001-tagged) only apply under their pseudo-class — the
    // resting style this helper describes does not include them.
    if (rule.includes('\u0001')) continue;
    const colon = rule.indexOf(':');
    parts.push(`${rule.slice(0, colon)}: ${resolveVars(rule.slice(colon + 1))}`);
  }
  parts.sort();
  if (node.attributes['style']) parts.push(node.attributes['style']);
  return parts.join('; ');
}

/**
 * TEST SEAM, effectiveStyle's twin for a STATE: the declarations an element takes while one family
 * applies (`':hover'`, {@link CONTROL_FOCUS}, {@link CONTROL_PRESSED}), resolved as effectiveStyle
 * resolves them. Specs assert what a pressed box turns into, not the hash of the rule that does it.
 */
export function stateStyle(node: { attributes: Record<string, string | undefined> }, family: string): string {
  const parts: string[] = [];
  for (const cls of (node.attributes['class'] ?? '').split(' ')) {
    const rule = ruleTexts.get(cls);
    if (!rule) continue;
    const tag = rule.indexOf('\u0001');
    if (tag < 0 || rule.slice(0, tag) !== family) continue;
    const declaration = rule.slice(tag + 1);
    const colon = declaration.indexOf(':');
    parts.push(`${declaration.slice(0, colon)}: ${resolveVars(declaration.slice(colon + 1))}`);
  }
  parts.sort();
  return parts.join('; ');
}

/** Collapse `var(--x, fallback)` to the fallback — the value the browser computes when the token
 * stylesheet defines --x to the same color (specs assert computed intent, not plumbing). */
function resolveVars(value: string): string {
  let out = value;
  let from = 0;
  for (;;) {
    const start = out.indexOf('var(', from);
    if (start < 0) return out;
    // The fraction a collapsing header publishes is the runtime's, not a token a stylesheet defines: it stays.
    if (out.startsWith('var(--eq-collapse', start)) {
      from = start + 4;
      continue;
    }
    let depth = 0;
    let comma = -1;
    let end = -1;
    for (let i = start + 4; i < out.length; i++) {
      const ch = out[i];
      if (ch === '(') depth++;
      else if (ch === ')') {
        if (depth === 0) {
          end = i;
          break;
        }
        depth--;
      } else if (ch === ',' && depth === 0 && comma < 0) comma = i;
    }
    if (end < 0 || comma < 0) return out;
    out = out.slice(0, start) + out.slice(comma + 2, end) + out.slice(end + 1);
  }
}

/**
 * Merge ONE extra declaration into an already-atomized element (the align-self path: the parent
 * decides a child declaration after the child lowered). The atomic segment of the class attribute is
 * re-sorted with the new class so it stays byte-identical to the C# post-pass, which atomizes
 * everything in a single sorted batch. Semantic (non-registry) classes keep their leading position.
 */
export function mergeAtomicDeclaration(
  node: { attributes: Record<string, string | undefined> },
  prop: string,
  value: string,
  colors?: AppTheme,
): void {
  mergeAtomicClass(node, atomizeEntries({ [prop]: value }, colors).class);
}

/** The merge itself, of a class the registry already named: a declaration's, or a section's colours ({@link blockClass}). */
export function mergeAtomicClass(node: { attributes: Record<string, string | undefined> }, added: string): void {
  if (!added) return;
  const existing = (node.attributes['class'] ?? '').split(' ').filter(Boolean);
  const semantic = existing.filter((c) => !ruleTexts.has(c));
  const atomic = existing.filter((c) => ruleTexts.has(c));
  // A declaration already present needs nothing done to it. A node can be handed the same one
  // twice — a painted box that is also a drag surface gets `pointer-events: auto` from both —
  // and appending it again produced a duplicate class the C# side never writes, so the two trees
  // stopped matching over a declaration they agreed on.
  if (!atomic.includes(added)) atomic.push(added);
  atomic.sort();
  node.attributes['class'] = [...semantic, ...atomic].join(' ');
}

/**
 * The class of a whole block of declarations, one rule at rest (C# `StyleSink.ClassForBlock`, #2310): a section's colours,
 * sixty variables always declared together, so an element carries one name for them and two sections with the same colours
 * share it. Owned by its text as a single declaration is.
 */
export function blockClass(declarations: string): string {
  return own(declarations, null, declarations);
}

/** The class on `element` that is a section's block of colours, or undefined where it carries none. */
export function colorBlockOf(element: Element): string | undefined {
  return [...element.classList].find((cls) => ruleTexts.get(cls)?.startsWith('--eq-color-'));
}

/** Whether `cls` is an atomic class this registry wrote, rather than a semantic one. */
export function isAtomicClass(cls: string): boolean {
  return ruleTexts.has(cls);
}

/**
 * The value of ONE resting declaration an atomized element carries, or undefined: the read half of
 * mergeAtomicDeclaration, for a parent that joins its own value to the one its child already has (a
 * draggable's glide to its box's transition list, #511). A state's or the scrolled variant's
 * declaration is not the resting one, and is skipped as effectiveStyle skips it.
 */
export function atomicDeclaration(
  node: { attributes: Record<string, string | undefined> },
  prop: string,
): string | undefined {
  // A parent that reads what its child lowered to decides from it: the child is not lowered alone.
  reachedInto(node as HtmlNode);
  return restingDeclaration(node, prop);
}

/** The same read inside a rule its record keeps (`writeByRule`), which asks it again of the next root: it marks nothing. */
export function restingDeclaration(node: { attributes: Record<string, string | undefined> }, prop: string): string | undefined {
  for (const cls of (node.attributes['class'] ?? '').split(' ')) {
    const rule = ruleTexts.get(cls);
    if (rule && !rule.includes('\u0001') && rule.startsWith(`${prop}:`)) return rule.slice(prop.length + 1);
  }
  return undefined;
}

/** Take ONE resting declaration off an atomized element, for a parent that decides its child has none. */
export function removeAtomicDeclaration(node: { attributes: Record<string, string | undefined> }, prop: string): void {
  const kept = (node.attributes['class'] ?? '').split(' ').filter((cls) => {
    const rule = ruleTexts.get(cls);
    return !(rule && !rule.includes('\u0001') && rule.startsWith(`${prop}:`));
  });
  node.attributes['class'] = kept.join(' ');
}

/**
 * Replace ONE resting declaration of an atomized element: the class that carried the old value
 * goes, and the new one is merged in as mergeAtomicDeclaration merges it, so the class attribute is
 * the one the C# post-pass writes for the same final style. It takes the place of whatever the element
 * says, so it is a rule for the element's component too: lowered alone, its new root may say another value
 * where the old one said this one already, which left no difference to do again (#2309).
 */
export function replaceAtomicDeclaration(
  node: { attributes: Record<string, string | undefined> },
  prop: string,
  value: string,
): void {
  writeByRule(node as HtmlNode, (root) => {
    removeAtomicDeclaration(root, prop);
    mergeAtomicDeclaration(root, prop, value);
  });
}

/**
 * Spec S6 gate names — the range is IN the name (`eq-vc600` = compact until 600, `eq-vx1024` =
 * expanded from 1024), which is what lets a design bring its own breakpoints with no shared
 * registry: both twins derive the identical name and CSS from the same thresholds.
 * Byte-identical to the C# `AdaptiveGates`.
 *
 * A threshold need not be whole, so it travels as ten-thousandths of a dp and the NAME spells its
 * point as an underscore (`eq-vc703_7037`): a dot in a selector opens a second class, and
 * `.eq-vc703.7037` named no gate at all — the browser dropped every rule of it (#669).
 */
export function gateCompactUntil(until: number): string {
  return `eq-vc${gateName(until)}`;
}

export function gateMediumFrom(from: number, until: number): string {
  return until > 0 ? `eq-vm${gateName(from)}-${gateName(until)}` : `eq-vm${gateName(from)}`;
}

export function gateExpandedFrom(from: number): string {
  return `eq-vx${gateName(from)}`;
}

/** A dp in the units a threshold travels in (the C# `AdaptiveGates.Scale`). */
const GATE_SCALE = 10000;

/**
 * The threshold in ten-thousandths of a dp, rounded from the value's exact binary form — the C#
 * twin's integer, computed from the same single (eqc writes a float constant through `Math.fround`).
 * Halves round away from zero, as `MidpointRounding.AwayFromZero` does.
 */
function gateUnits(dp: number): number {
  return Math.sign(dp) * Math.round(Math.abs(dp) * GATE_SCALE);
}

/** The threshold as text, its point spelled `point` (the C# `AdaptiveGates.Spell` twin). */
function spellGateUnits(units: number, point: string): string {
  if (units < 0) return `-${spellGateUnits(-units, point)}`;
  const whole = Math.floor(units / GATE_SCALE);
  const fraction = units % GATE_SCALE;
  return fraction === 0
    ? `${whole}`
    : `${whole}${point}${String(fraction).padStart(4, '0').replace(/0+$/, '')}`;
}

/**
 * A threshold as a NAME spells it, or null when the text is not one: digits, then an underscore and at
 * most four more when the threshold is not whole, spelled exactly as `spellGateUnits` spells it back (no
 * leading zero, no trailing one). A class that merely starts as a gate's name does reads as none.
 */
function readGateName(spelled: string): number | null {
  if (!/^\d+(_\d{1,4})?$/.test(spelled)) return null;
  const units = readGateUnits(spelled);
  return spellGateUnits(units, '_') === spelled ? units : null;
}

/** A threshold as a NAME spells it — the inverse of `spellGateUnits` with an underscore. */
function readGateUnits(spelled: string): number {
  const point = spelled.indexOf('_');
  if (point < 0) return Number(spelled) * GATE_SCALE;
  return (
    Number(spelled.slice(0, point)) * GATE_SCALE + Number(spelled.slice(point + 1).padEnd(4, '0'))
  );
}

function gateName(dp: number): string {
  return spellGateUnits(gateUnits(dp), '_');
}

/** A threshold as the media condition's length. */
function gatePx(units: number): string {
  return `${spellGateUnits(units, '.')}px`;
}

/**
 * WHERE a gate shows its arm, derived from its NAME: the media condition its CSS writes, and whether
 * the arm is on screen inside that condition or outside it. The compact arm is the one that shows
 * by default and hides from its threshold up, so its condition is the one it is hidden under.
 */
function gateCondition(gate: string): { media: string; shownOutside: boolean } | null {
  // Only a name the gates' writers spell: `eq-vc600`, `eq-vm600-840`, `eq-vm600`, `eq-vx840`. Anything
  // else that starts `eq-v` and a kind (an atomic class's hash, #2133) is no gate, and has no condition.
  const named = /^eq-v([cmx])([^-]+)(?:-([^-]+))?$/.exec(gate);
  if (!named) return null;
  const [, kind, from, until] = named;
  if (until !== undefined && kind !== 'm') return null;
  const first = readGateName(from);
  const second = until === undefined ? 0 : readGateName(until);
  if (first === null || second === null) return null;
  if (kind === 'c') return { media: `(min-width: ${gatePx(first)})`, shownOutside: true };
  // A middle range closes 0.02dp short of the next threshold (the C# `Below`).
  if (kind === 'm' && second > 0)
    return {
      media: `(min-width: ${gatePx(first)}) and (max-width: ${gatePx(second - 200)})`,
      shownOutside: false,
    };
  if (kind === 'm' || kind === 'x')
    return { media: `(min-width: ${gatePx(first)})`, shownOutside: false };
  return null;
}

/** The media condition under which a window is at least `dp` wide, spelled as the gates spell it, so a
 *  reader of the window's width and the gates' CSS cross a threshold at the same width (#1783). */
export function adaptiveThresholdMedia(dp: number): string {
  return `(min-width: ${gatePx(gateUnits(dp))})`;
}

/** Whether a class is an Adaptive arm's gate (`eq-vc600`, `eq-vm600-840`, `eq-vx840`). */
export function isAdaptiveGate(className: string): boolean {
  return gateCondition(className) !== null;
}

/** The adaptive gates a `class` attribute names. Most name none, and those are told without taking the list apart. */
export function adaptiveGatesIn(classes: string): string[] {
  return classes.includes('eq-v') ? classes.split(/\s+/).filter(isAdaptiveGate) : [];
}

/** The gate's rules, derived from its NAME (the C# AdaptiveGates.Css twin: joined, the same blob). */
export function adaptiveGateRules(gate: string): string[] {
  const condition = gateCondition(gate);
  if (!condition) return [];
  return condition.shownOutside
    ? [`.${gate}{display:contents}`, `@media ${condition.media}{.${gate}{display:none}}`]
    : [`.${gate}{display:none}`, `@media ${condition.media}{.${gate}{display:contents}}`];
}

/**
 * Whether the arm behind `gate` is on screen NOW. It asks the browser the same media condition the
 * gate's CSS applies, never the layout: a geometry test would force a layout flush, and would answer
 * "hidden" for everything outside a real browser. Without `matchMedia` nothing can hide an arm,
 * so every arm counts as shown — which is what an environment with no CSS actually renders.
 */
export function adaptiveGateOpen(gate: string): boolean {
  const condition = gateCondition(gate);
  if (!condition || typeof window === 'undefined' || typeof window.matchMedia !== 'function') {
    return true;
  }
  return window.matchMedia(condition.media).matches !== condition.shownOutside;
}

/** Ensure a size-class gate's rules exist in the registry (idempotent; adopted from SSR). */
export function ensureAdaptiveGate(gate: string): void {
  const target = registry();
  if (known.has(gate)) return;
  known.add(gate);
  if (!target) return;
  for (const rule of adaptiveGateRules(gate)) {
    try {
      target.insertRule(rule, target.cssRules.length);
    } catch {
      /* gates must never take the app down */
    }
  }
}

// ---- the public seam ------------------------------------------------------------------------------

export interface AtomizedStyle {
  /** Sorted atomic class names for the regular declarations ('' when none). */
  class: string;
  /** The inline residue — custom-property tail only (undefined when none). */
  style?: string;
}

/**
 * A class goes on the element once. The two spellings of a vendor pair hash to ONE class (see
 * `declarationFor`), and the element listed it twice, once per spelling. The C# twin is
 * `StyleAtomizer.AddOnce`; the attribute is compared as one string when the page hydrates.
 */
function addOnce(classes: string[], className: string): void {
  if (!classes.includes(className)) classes.push(className);
}

/** The family of a CONTROL's hover (C# `StyleSink.ControlHover`, #614). */
export const CONTROL_HOVER = 'hover';

/** The family of a CONTROL's focus (C# `StyleSink.ControlFocus`). */
export const CONTROL_FOCUS = 'focus';

/** The family of a CONTROL's press (C# `StyleSink.ControlPressed`). */
export const CONTROL_PRESSED = 'pressed';

/** The three families of a box whose control is a `Control` (C# `StyleSink.NodeHover` and its two, #2602). */
export const NODE_HOVER = 'node-hover';
export const NODE_FOCUS = 'node-focus';
export const NODE_PRESSED = 'node-pressed';

/** The class of an enabled `Control`'s host (C# `StyleSink.ControlMarker`). */
export const CONTROL_MARKER = 'eq-control';

/**
 * The class of a disabled `Control`'s host, which no family selects: it only stops the control around it, whose focus
 * and press are not the ones in it (C# `StyleSink.DisabledControlMarker`).
 */
export const DISABLED_CONTROL_MARKER = 'eq-control-disabled';

/** The family of a box's `populated` diff, written with its control's depth (C# `StyleSink.NodePopulated`, #3010). */
export const NODE_POPULATED = 'node-populated-';

/** The class of a control that says it is populated (C# `StyleSink.PopulatedMarker`). */
export const POPULATED_MARKER = 'eq-populated';

/** The class of a control that says it is not populated, whatever its entries hold (C# `UnpopulatedMarker`). */
export const UNPOPULATED_MARKER = 'eq-unpopulated';

/** An entry that shows a value: no placeholder shown, or the browser filled it in (C# `ShownValue`). */
const SHOWN_VALUE = '.eq-entry:is(:not(:placeholder-shown), :autofill)';
const ANY_CONTROL = `:is(.${CONTROL_MARKER}, .${DISABLED_CONTROL_MARKER})`;

/** The classes of a `Control`'s host (C# `StyleSink.ControlClasses`). */
export function controlClasses(disabled: boolean, depth: number, populated: boolean | null | undefined): string {
  let classes = disabled ? DISABLED_CONTROL_MARKER : CONTROL_MARKER;
  if (depth > 1) classes += ` ${CONTROL_MARKER}-${depth}`;
  if (populated != null) classes += populated ? ` ${POPULATED_MARKER}` : ` ${UNPOPULATED_MARKER}`;
  return classes;
}

/** The control at `depth` that is populated (C# `StyleSink.PopulatedControl`, which says why). */
function populatedControl(depth: number): string {
  const host = depth === 1 ? ANY_CONTROL : `.${CONTROL_MARKER}-${depth}`;
  const deeper = Array<string>(depth + 1).fill(ANY_CONTROL).join(' ');
  return `${host}:is(.${POPULATED_MARKER}, :not(.${UNPOPULATED_MARKER}):has(${SHOWN_VALUE}:not(${deeper} *)))`;
}

/**
 * The classes under which a copy of `drawn` stays populated away from its control, or none where the nearest is not: those
 * of a host at that control's depth, which is all a box in `drawn` reads. A disabled one, which no hover, focus or press
 * reads.
 */
export function populatedAround(drawn: Element): readonly string[] {
  const host = drawn.parentElement?.closest(ANY_CONTROL);
  const depth = Number(/\beq-control-(\d+)/.exec(host?.className ?? '')?.[1] ?? 1);
  return host?.matches(populatedControl(depth)) ? controlClasses(true, depth, true).split(' ') : [];
}

const FOCUSED_NODE = `.${CONTROL_MARKER}:has(:focus-visible):not(:has(${ANY_CONTROL} :focus-visible))`;
const PRESSED_NODE = `.${CONTROL_MARKER}:active:not(:has(${ANY_CONTROL}:active))`;

/**
 * The family of a HEADER's scroll: a box's `scrolled` diff applies while the nearest pinned header
 * around it carries SCROLLED_MARKER (C# `StyleSink.HeaderScrolled`, #1769). Not `scrolled`, the
 * header's own rule's hash (atomizeScrolled): one class names one rule.
 */
export const HEADER_SCROLLED = 'header-scrolled';

/**
 * The family of a HEADER's collapse: a box's `collapsed` diff, each member written as a declaration that interpolates
 * on the `--eq-collapse` its collapsing header publishes (collapsed-look.ts), applying under a header that carries
 * COLLAPSE_MARKER (C# `StyleSink.HeaderCollapsed`, #1558).
 */
export const HEADER_COLLAPSED = 'header-collapsed';

/**
 * The C# `StyleSink.StateSelector`: a hover is the box's own pseudo-class, and a focus and a press
 * are its control's, selecting every box inside an enabled control in that state and not a box of a
 * control nested in it (#616). Specificity orders them (hover 0,2,0 under focus 0,3,0 under pressed
 * 0,4,0), never their order in the sheet; the nesting rule rides in a `:where()`, which weighs nothing.
 * A header's scroll is (0,1,1), over the resting class and under all three, and is the nearest
 * header's: exact for a header nested in another, as the C# twin says (#1769).
 */
export function stateSelector(family: string, className: string): string {
  // (0,1,3), over the header's scroll and collapse and under the control's hover, focus and press (C# twin, #3010).
  if (family.startsWith(NODE_POPULATED))
    return `html body :where(${populatedControl(Number(family.slice(NODE_POPULATED.length)))}) .${className}:not(eq-none)`;
  // (0,2,0), the weight of the box's own :hover it stands for (C# twin, #614).
  if (family === CONTROL_HOVER)
    return (
      `:where(.eq-pressable:hover) .${className}.${className}` +
      `:not(:where(.eq-pressable:not(:hover) .${className}))`
    );
  if (family === CONTROL_FOCUS)
    return `.eq-pressable:focus-visible .${className}:not(:where(.eq-pressable:focus-visible .eq-pressable .${className}))`;
  if (family === CONTROL_PRESSED)
    return (
      `.eq-pressable.eq-pressable:active:not(:where(:has(:is(${TAKES_THE_PRESS}):active))) .${className}` +
      `:not(:where(.eq-pressable:not(:active) .${className}))`
    );
  // The same three of a control of several nodes (C# twin, #2602).
  if (family === NODE_HOVER)
    return (
      `:where(.${CONTROL_MARKER}:hover) .${className}.${className}` +
      `:not(:where(.${CONTROL_MARKER}:not(:hover) .${className}))`
    );
  if (family === NODE_FOCUS)
    return (
      `:where(${FOCUSED_NODE}) .${className}.${className}.${className}` +
      `:not(:where(${FOCUSED_NODE} .${CONTROL_MARKER} .${className}))`
    );
  if (family === NODE_PRESSED)
    return (
      `:where(${PRESSED_NODE}) .${className}.${className}.${className}.${className}` +
      `:not(:where(${PRESSED_NODE} .${CONTROL_MARKER} .${className}))`
    );
  if (family === HEADER_SCROLLED)
    return (
      `html :where([${SCROLLED_MARKER}]) .${className}` +
      `:not(:where([${SCROLLED_MARKER}] [${PINNED_MARKER}]:not([${SCROLLED_MARKER}]) .${className}))`
    );
  // (0,1,2), as the C# twin: over the header's scroll (0,1,1) and under every state, and under a collapsing header
  // only. Ordinary rules, so a hover wins, which an animation scrubbed by the fraction could not allow.
  if (family === HEADER_COLLAPSED) return `html body :where([${COLLAPSE_MARKER}]) .${className}`;
  return `.${className}${family}`;
}

/** Spec S5: pseudo-variant rules of the same atomic family — `.eq-x:hover{decl}`; the pseudo is
 * part of the hash so hover/base variants of one declaration are distinct classes. The class stays in the
 * map tagged with its family (the C# sink's own \u0001 convention): mergeAtomicDeclaration classifies it as
 * atomic, but effectiveStyle describes the RESTING style and skips the tagged family. */
export function atomizePseudo(pseudo: string, entries: Record<string, string | undefined>): string {
  const vars = colorsOf(sectionInEffect().colors).variables;
  const classes: string[] = [];
  for (const name of Object.keys(entries)) {
    const value = entries[name];
    if (value === undefined) continue;
    const rewritten = rewrite(value, vars);
    const declaration = declarationFor(name, rewritten);
    addOnce(classes, own(`${pseudo}|${declaration}`, pseudo, declaration));
  }
  classes.sort();
  return classes.join(' ');
}

/** `value`, a colour, as the variable it is among the colours of `colors`, or as it is where it is none of them. */
export function asVariable(value: string, colors: AppTheme): string {
  return rewrite(value, colorsOf(colors).variables);
}

/**
 * What an atomized element says of `prop` under the state `family`, said again as `change` makes it of its value: the class
 * of the new declaration takes the place of the old one's. Nothing where the element says none.
 */
export function restateUnder(
  node: { attributes: Record<string, string | undefined> },
  family: string,
  prop: string,
  change: (value: string) => string,
): void {
  const owned = `${family}\u0001${prop}:`;
  const classes = (node.attributes['class'] ?? '').split(' ');
  if (!classes.some((cls) => ruleTexts.get(cls)?.startsWith(owned))) return;
  node.attributes['class'] = classes
    .map((cls) => {
      const rule = ruleTexts.get(cls);
      if (!rule?.startsWith(owned)) return cls;
      const declaration = declarationFor(prop, change(rule.slice(owned.length)));
      return own(`${family}|${declaration}`, family, declaration);
    })
    .join(' ');
}

/** The family of a pinned header's OWN scroll-linked rule (C# `StyleSink.ClassForScrolled`). */
const SCROLLED = 'scrolled';

/**
 * SCROLL-LINKED variant (Pinned.ScrolledStyle) — the C# ClassForScrolled twin: `scrolled|` in the
 * hash, rules gated by the header's own SCROLLED_MARKER, which the runtime sets from the surface the
 * header pins to (scrolled-pinned.ts, #506). TAGGED in the map, for the reason the pseudo family is: a
 * scroll-linked declaration is not the resting style, so effectiveStyle skips it.
 */
export function atomizeScrolled(entries: Record<string, string | undefined>): string {
  const vars = colorsOf(sectionInEffect().colors).variables;
  const classes: string[] = [];
  for (const name of Object.keys(entries)) {
    const value = entries[name];
    if (value === undefined) continue;
    const rewritten = rewrite(value, vars);
    const declaration = declarationFor(name, rewritten);
    addOnce(classes, own(`scrolled|${declaration}`, SCROLLED, declaration));
  }
  classes.sort();
  return classes.join(' ');
}

/**
 * A vendor prefix is not a declaration of its own — it is the SAME declaration written for another
 * engine, and the two belong in one rule.
 *
 * Alone in an atomic class, `-webkit-backdrop-filter` is dropped whole by engines that only take the
 * standard name (measured: `insertRule` leaves an empty rule in Chromium), so the class existed, sat
 * on the element and did nothing. Written as a pair, whichever name an engine knows survives and the
 * rule is never empty. Both spellings produce the same text, so the pair costs ONE class.
 *
 * The C# `StyleSink.Declaration` twin pairs the identical text — the classes are cross-pinned by hash.
 */
const VENDOR_PAIRS: Record<string, string> = {
  'backdrop-filter': '-webkit-backdrop-filter',
  '-webkit-backdrop-filter': 'backdrop-filter',
};

export function declarationFor(name: string, value: string): string {
  const twin = VENDOR_PAIRS[name];
  if (!twin) return `${name}:${value}`;
  // Prefixed FIRST, standard last: an engine that understands both must land on the standard.
  const prefixed = name.startsWith('-') ? name : twin;
  const standard = name.startsWith('-') ? twin : name;
  return `${prefixed}:${value};${standard}:${value}`;
}

/**
 * Convert a style-entries object into atomic classes (rules ensured in the registry) plus the
 * inline custom-property residue. Values are rewritten against the variables of `colors`, the theme whose
 * colours are in effect where the element is lowered (the nearest section's, the active theme's outside
 * every one, #2310), so the generated rules match the SSR ones for theme-sourced colors.
 */
export function atomizeEntries(entries: Record<string, string | undefined>, colors: AppTheme = sectionInEffect().colors): AtomizedStyle {
  const vars = colorsOf(colors).variables;
  const classes: string[] = [];
  const custom: string[] = [];
  const atomized = atomizedUnder(vars);

  for (const name of Object.keys(entries)) {
    const value = entries[name];
    if (value === undefined) continue;
    if (name.startsWith('--') && !SUBTREE_VARIABLES.includes(name)) {
      custom.push(`${name}: ${value}`);
      continue;
    }
    let byValue = atomized.get(name);
    let className = byValue?.get(value);
    if (className === undefined) {
      const rewritten = rewrite(value, vars);
      const declaration = declarationFor(name, rewritten);
      className = own(declaration, null, declaration);
      if (!byValue) atomized.set(name, (byValue = new Map()));
      byValue.set(value, className);
    }
    addOnce(classes, className);
  }

  classes.sort();
  return { class: classes.join(' '), style: custom.length > 0 ? custom.join('; ') : undefined };
}
