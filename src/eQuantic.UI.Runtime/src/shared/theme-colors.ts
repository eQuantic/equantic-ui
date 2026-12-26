/**
 * The colours a theme answers, as the page declares them (C# `ThemeColors`): the ONE list behind the variable a literal
 * is read back to (`style-atomizer.ts`) and the block a section's scope declares (#2310, #2311). The names and their order
 * are the C# list's, and a fixture both sides read pins the block. A leaf: it reads a theme and imports no lowering.
 */

import { standardTokenValue, tokenValue } from './css-values';
import type { AppTheme, ColorToken } from './value-types';

/** The value the realizer writes, and the theme variable it is read through with its Standard pair as the fallback. */
export type VarEntry = readonly [tokenValue: string, variable: string];

/** A theme's colours, read once. */
export interface ThemeColors {
  /** The declarations a section's scope makes, WHOLE and as one text, which names its class (C# `ThemeColors.Block`). */
  readonly block: string;
  /** The variable each of the theme's literals is read back to, the first name of a value first (C# `ThemeVarMap`). */
  readonly variables: VarEntry[];
  /** The theme's ink, as the realizer writes a token. */
  readonly textPrimary: string;
  /** Whether the theme states its scrollbars, rather than leaving them the platform's (C# `StatesScrollbars`). */
  readonly statesScrollbars: boolean;
}

/** The page's scrollbars in the theme's two colours (C# `ThemeColors.Scrollbars`). */
export const SCROLLBARS = 'var(--eq-color-scrollbar-thumb) var(--eq-color-scrollbar-track)';

/** The colours of the foundation, by the theme's member and the page's name. */
const FOUNDATION: ReadonlyArray<readonly [keyof AppTheme & string, string]> = [
  ['background', 'background'],
  ['surface', 'surface'],
  ['surfaceSubtle', 'surface-subtle'],
  ['surfaceHighlight', 'surface-highlight'],
  ['border', 'border'],
  ['borderStrong', 'border-strong'],
  ['textPrimary', 'text-primary'],
  ['textSecondary', 'text-secondary'],
  ['textMuted', 'text-muted'],
  ['textInverse', 'text-inverse'],
  ['focusRing', 'focus'],
  ['linkColor', 'link'],
  ['scrim', 'scrim'],
];

/** The document's chrome (#1038): what the page draws around the components, so no literal is read back to it. */
const CHROME: ReadonlyArray<readonly [keyof AppTheme & string, string]> = [
  ['selection', 'selection'],
  ['onSelection', 'on-selection'],
  ['placeholder', 'placeholder'],
  ['scrollbarThumb', 'scrollbar-thumb'],
  ['scrollbarTrack', 'scrollbar-track'],
];

const VARIANTS = ['primary', 'secondary', 'destructive', 'success', 'warning', 'info', 'tertiary'];

/** The sub-tokens of a variant (§01). Its hover is derived from two of them (§10) and declared after them. */
const SUB_TOKENS = [['base', 'base'], ['onBase', 'on'], ['pressed', 'pressed'], ['subtle', 'subtle'], ['onSubtle', 'on-subtle']] as const;

const byTheme = new WeakMap<AppTheme, ThemeColors>();
/** The same by their block: a theme made anew at every build with the colours of the last one is the same colours, so what
 * the atomizer keeps for them is found again. */
const byBlock = new Map<string, ThemeColors>();

/** The colours of `theme` (C# `ThemeColors.Of`), read once for each theme object. */
export function colorsOf(theme: AppTheme): ThemeColors {
  let colors = byTheme.get(theme);
  if (!colors) byTheme.set(theme, (colors = read(theme)));
  return colors;
}

function read(theme: AppTheme): ThemeColors {
  const block: string[] = [];
  const variables: VarEntry[] = [];
  const named = new Set<string>();
  const declare = (token: ColorToken | null | undefined, name: string, chrome = false): void => {
    // A colour the theme answers none of is `initial`, so the block never depends on what stands around the section.
    const value = token ? tokenValue(token) : 'initial';
    block.push(`--eq-color-${name}:${value}`);
    if (!token || chrome || named.has(value)) return;
    named.add(value);
    variables.push([value, `var(--eq-color-${name}, ${standardTokenValue(token)})`]);
  };
  for (const [member, name] of FOUNDATION) declare(theme[member] as ColorToken, name);
  for (const [member, name] of CHROME) declare(theme[member] as ColorToken | null | undefined, name, true);
  for (const variant of VARIANTS) {
    const colors = theme.colors(variant);
    for (const [member, name] of SUB_TOKENS) declare(colors[member], `${variant}-${name}`);
    declare(colors.hover, `${variant}-hover`);
  }
  const text = block.join(';');
  let colors = byBlock.get(text);
  if (!colors) {
    const statesScrollbars =
      !theme.scrollbarThumb.equals(theme.textMuted.withOpacity(0.55)) || !theme.scrollbarTrack.equals(theme.surfaceSubtle);
    byBlock.set(text, (colors = { block: text, variables, textPrimary: tokenValue(theme.textPrimary), statesScrollbars }));
  }
  return colors;
}

/**
 * Whether two themes answer the same colours at every level, read token by token (C# `ThemeColors.Same`): a list wraps
 * every styled row in a theme of its own that changes a slot of the row's and no colour, so asking writes no text.
 */
export function sameColors(one: AppTheme, other: AppTheme): boolean {
  if (one === other) return true;
  for (const list of [FOUNDATION, CHROME])
    for (const [member] of list)
      if (!sameToken(one[member] as ColorToken | null | undefined, other[member] as ColorToken | null | undefined)) return false;
  return VARIANTS.every((variant) => {
    const [a, b] = [one.colors(variant), other.colors(variant)];
    return a === b || SUB_TOKENS.every(([member]) => sameToken(a[member], b[member]));
  });
}

function sameToken(a: ColorToken | null | undefined, b: ColorToken | null | undefined): boolean {
  return a === b || (a ? !!b && a.equals(b) : !b);
}
