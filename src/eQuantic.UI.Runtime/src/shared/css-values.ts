/**
 * The smallest CSS spellings, in a LEAF module.
 *
 * They live here rather than in `lowering` because more than one module needs them and `lowering`
 * is not a leaf: the canvas painter imports them, `lowering` imports the painter, and a cycle
 * through `lowering` is how this runtime has broken three times — "Class extends value undefined"
 * at load, with every spec in the suite failing at once and nothing pointing at the cause.
 */

import type { ColorTokenValue, ColorValue, CurveValue } from './nodes';
import { Curve } from './design-system.generated';

/** The length 16dp of type becomes at the person's text size, which every size a style sets is a function of (C# `TokenCss.RemVariable`). */
export const REM_VARIABLE = '--eq-rem';

/**
 * The custom property a box's states draw their inset sides in (C# `TokenCss.BorderInsetVariable`, #712): a position of
 * its own in the box's shadow list, which a state's border writes and a state's shadow does not, so a focus ring drawn
 * there stays under a press that raises the box. A box with the position declares it blank at rest.
 */
export const BORDER_INSET_VARIABLE = '--eq-border-inset';

/** The properties a cut-out box draws its border from (C# `TokenCss.CutoutVariables`, #3011), rest and states alike. */
export const CUTOUT_VARIABLES: readonly string[] = [
  't', 'b', 's', 'e', 'yb', 'yi', 'cb', 'ci', 'o', 'r', 'x', 'z', 'p', 'pad', 'glide',
].map((name) => `--eq-cut-${name}`);

/**
 * A float as C#'s `ToString("0.##")`, with as many `#` as `places`, writes it, which the server's
 * `TokenCss` does and an atomic class is named from: its seven significant digits, a tie among them going
 * to the even digit, those rounded half away from zero to `places` decimals, no trailing zero, and the
 * sign kept on a zero. The double the float widens to rounds elsewhere: `toFixed` read 1.005f as
 * 1.00499999523… and wrote 1, where the server writes 1.01, so the two sides minted different classes
 * (#729). Past seven digits .NET's own rounding shows: 16777216f is 16777220.
 */
export function floatText(value: number, places: number): string {
  if (!Number.isFinite(value)) return String(value);
  if (Number.isInteger(value) && !Object.is(value, -0) && Math.abs(value) < 1e7)
    return String(value);
  let texts = written[places];
  if (texts === undefined || texts.size === TEXTS_KEPT) texts = written[places] = new Map();
  const known = texts.get(value);
  if (known !== undefined) return known;
  const text = workedOut(value, places);
  texts.set(value, text);
  return text;
}

/**
 * The texts worked out, by how many places they were asked with. A page writes the same few sizes at every render,
 * and each cost its rounding again: a third of a key in a long line of code (#3116). An animation asks for values that
 * never come back, so what is kept starts over once it is this many. A zero is kept only as the negative one, the
 * other being whole.
 */
const written: Map<number, string>[] = [];
const TEXTS_KEPT = 4096;

/** The text of a value that is not a whole number .NET writes as it is, rounded as {@link floatText} says. */
function workedOut(value: number, places: number): string {
  const negative = value < 0 || Object.is(value, -0);
  // Thirty digits past the first say whether what follows the seventh is exactly a half.
  const [mantissa, exponent] = Math.abs(value).toExponential(30).split('e');
  const significand = mantissa.replace('.', '');
  const rest = significand.slice(7);
  let digits = BigInt(significand.slice(0, 7));
  if (rest === '5'.padEnd(rest.length, '0') ? digits % 2n === 1n : rest > '5') digits += 1n;
  const shift = Number(exponent) - 6 + places;
  const scale = 10n ** BigInt(Math.abs(shift));
  const scaled = shift >= 0 ? digits * scale : (digits + scale / 2n) / scale;
  const text = scaled.toString().padStart(places + 1, '0');
  const fraction = text.slice(-places).replace(/0+$/, '');
  return `${negative ? '-' : ''}${text.slice(0, -places)}${fraction === '' ? '' : `.${fraction}`}`;
}

/** The two sides of one axis as a logical shorthand writes them (C# `TokenCss.Pair`): one length when equal. */
export function pair(first: string, second: string): string {
  return first === second ? first : `${first} ${second}`;
}

/** dp → px, 1:1 on the web, two decimals — mirrors C# `TokenCss.Px`; a zero is written without a unit. */
export function px(dp: number): string {
  if (dp === 0) return '0';
  return `${floatText(Math.fround(dp), 2)}px`;
}

/** Bare invariant number — mirrors C# `TokenCss.Number` ("0.####"). */
export function num(value: number): string {
  return floatText(Math.fround(value), 4);
}

/** The time a transition takes, or waits before it starts, and none under Reduce Motion (#2673): the C# `TokenCss.MotionTime` twin. */
export function motionTime(ms: number): string {
  return `calc(${num(ms)}ms * var(--eq-motion, 1))`;
}

/** `#rrggbb`, or `#rrggbbaa` when the colour is translucent — the C# `TokenCss.Hex` twin. */
export function hex(color: ColorValue): string {
  const channel = (v: number): string => v.toString(16).padStart(2, '0');
  const base = `#${channel(color.r)}${channel(color.g)}${channel(color.b)}`;
  return color.a === 255 ? base : base + channel(color.a);
}

/**
 * A token as CSS: one hex when both modes agree, else `light-dark(…)` so the BROWSER answers.
 * Nothing here resolves a mode — that is the cascade's job on this target, and the reason a colour
 * authored once follows the theme without the realizer being told which one is on.
 *
 * A token with a More pair is written with both pairs, each behind the contrast toggle that selects
 * it, as the C# `TokenCss.Value` writes it (#1951): the theme's stylesheet flips the toggles under
 * `prefers-contrast: more`.
 */
export function tokenValue(token: ColorTokenValue): string {
  const standard = pairValue(token.light, token.dark);
  return token.differsAtMore
    ? `var(--eq-on-more, ${standard}) var(--eq-on-std, ${pairValue(token.moreLight, token.moreDark)})`
    : standard;
}

/** A token's Standard pair alone — the C# `TokenCss.ValueAt(token, Standard)`: where no `var()` is read. */
export function standardTokenValue(token: ColorTokenValue): string {
  return pairValue(token.light, token.dark);
}

function pairValue(lightLeg: ColorValue, darkLeg: ColorValue): string {
  const light = hex(lightLeg);
  const dark = hex(darkLeg);
  return light === dark ? light : `light-dark(${light}, ${dark})`;
}

/**
 * The C# `[Flags] KeyModifiers` an event is carrying: shift 1, alt 2, command 4.
 *
 * `command` is the PLATFORM key — ⌘ on Apple, Ctrl elsewhere — so `ctrlKey` answers it, which is
 * the same resolution the shortcut controller makes. `Control` (8) is deliberately not reported:
 * the flag means "literally Control on every platform", and a browser cannot tell that apart from
 * the command key it just answered. One expression, every caller — the key path and the canvas
 * pointer disagreeing about ⌘ would be a difference nobody could explain.
 */
export function modifiersOf(event: {
  shiftKey?: boolean;
  altKey?: boolean;
  metaKey?: boolean;
  ctrlKey?: boolean;
}): number {
  return (
    (event.shiftKey ? 1 : 0) | (event.altKey ? 2 : 0) | (event.metaKey || event.ctrlKey ? 4 : 0)
  );
}

/** Mirror of C# TokenCss.Bezier: the curve's own data, its four points in the record's order. */
export function bezier(easing: CurveValue | undefined): string {
  const c = easing ?? Curve.standard;
  return `cubic-bezier(${num(c.x1)}, ${num(c.y1)}, ${num(c.x2)}, ${num(c.y2)})`;
}

/** The four corners as `border-radius` takes them, from the four stated from the start (C# `TokenCss.CornerList`): one
 * value where the four are alike, and a corner that differs from the one across is read by the direction. */
export function cornerList(topStart: string, topEnd: string, bottomEnd: string, bottomStart: string): string {
  const [a, b, c, d] = [
    across(topStart, topEnd),
    across(topEnd, topStart),
    across(bottomEnd, bottomStart),
    across(bottomStart, bottomEnd),
  ];
  return a === b && b === c && c === d ? a : `${a} ${b} ${c} ${d}`;
}

/** A corner that is `ltr` where the text runs left to right and `rtl` where it runs right to left, by the sign the
 * theme's stylesheet writes where a direction is said (`--eq-inline`). A zero keeps its unit there: inside `calc` a
 * bare `0` is a number, and a number added to a length drops the declaration. */
function across(ltr: string, rtl: string): string {
  if (ltr === rtl) return ltr;
  const [left, right] = [ltr === '0' ? '0px' : ltr, rtl === '0' ? '0px' : rtl];
  return `calc((${left} + ${right}) / 2 + var(--eq-inline, 1) * (${left} - ${right}) / 2)`;
}
