/**
 * What a type style is written as in CSS: the C# `TypeCss` twin, in ONE description that the server's role
 * classes and this runtime's lowering both follow, so the two write the same text byte for byte.
 *
 * Every size is a function of `var(--eq-rem)`, the length 16dp of type becomes at the person's text size, which
 * the theme's stylesheet declares as `1rem`; the browser resolves it, with no script. With `B` the style's size,
 * each scaling lowers to the size `TypeStyle.scaledSize` answers at a factor of the root's font size over 16px:
 *
 * - `platform`: `calc(B/16 * var(--eq-rem))`, since `rem` is linear.
 * - `linear`: `clamp(B(1 − g/2), calc(B(1 − g) + Bg/16 * var(--eq-rem)), Bc)`; `max(floor, calc(…))` when it states
 *   no ceiling; today's `px` for a growth of 0; and no `px` term for a growth of 1.
 * - `stops`: the first stop's size plus one `clamp(0px, calc((var(--eq-rem) − start) * slope), rise)` for each
 *   stretch of the table, stretches on one line written as one and flat ones left out.
 *
 * A size that follows the window grows at its two ends: `clamp(grown(min), Nvw, grown(max))`. The numbers are
 * singles, each operation rounded as C# rounds it, and written to six decimals.
 *
 * A LEAF module: the lowering and the property coverage both read it.
 */

import { floatText, num, px, REM_VARIABLE } from './css-values';
import type { TypeStyleValue } from './nodes';

const f = Math.fround;
const REM = `var(${REM_VARIABLE})`;

/** A number to six decimals: a single's seven significant digits, no trailing zero. */
const six = (value: number): string => floatText(f(value), 6);
/** A length in `px` to six decimals, the unit always written. */
const length = (value: number): string => `${six(value)}px`;
/** A ratio divided in single precision. */
const ratio = (part: number, whole: number): string => six(f(f(part) / f(whole)));
/** A line box as its ratio to the size, never under it, since a browser drops what a 64th of a pixel leaves (C# `LineRatio`). */
const lineRatio = (line: number, size: number): string => {
  const millionths = (f(line) / f(size)) * 1e6;
  const near = Math.round(millionths);
  return six((Math.abs(millionths - near) < 1e-3 ? near : Math.ceil(millionths + 0.25)) / 1e6);
};

type Stop = { scale: number; value: number };

function grows(style: TypeStyleValue): boolean {
  const scaling = style.scaling;
  return !scaling || scaling.kind !== 'linear' || scaling.growth > 0;
}

function sizeOf(style: TypeStyleValue, size: number): string {
  const scaling = style.scaling;
  if (!scaling || scaling.kind === 'platform') return `calc(${six(f(size / 16))} * ${REM})`;
  if (scaling.table) return ramps(scaling.table.map((stop) => ({ scale: stop.scale, value: stop.size })));
  const growth = scaling.growth;
  if (growth === 0) return px(size);
  const floor = f(size * f(1 - f(growth / 2)));
  const fixedPart = f(size * f(1 - growth));
  const slope = f(f(size * growth) / 16);
  const grown = fixedPart === 0 ? `calc(${six(slope)} * ${REM})` : `calc(${length(fixedPart)} + ${six(slope)} * ${REM})`;
  return scaling.ceiling == null
    ? `max(${length(floor)}, ${grown})`
    : `clamp(${length(floor)}, ${grown}, ${length(f(size * scaling.ceiling))})`;
}

function slope(from: Stop, to: Stop): number {
  return f(f(to.value - from.value) / f(16 * f(to.scale - from.scale)));
}

/** Whether two slopes are one line: equal to a millionth of themselves, as the C# twin reads them (`OnTheLine`). */
function onTheLine(first: number, other: number): boolean {
  return Math.abs(f(other - first)) <= f(f(1e-5) * Math.max(1, Math.abs(first)));
}

function ramps(stops: readonly Stop[]): string {
  const written: string[] = [];
  let from = 0;
  while (from < stops.length - 1) {
    if (f(stops[from + 1].value - stops[from].value) === 0) {
      from++;
      continue;
    }
    const first = slope(stops[from], stops[from + 1]);
    let to = from + 1;
    while (to < stops.length - 1 && stops[to + 1].value !== stops[to].value && onTheLine(first, slope(stops[to], stops[to + 1]))) to++;
    const start = stops[from];
    const end = stops[to];
    written.push(
      `clamp(0px, calc((${REM} - ${length(f(16 * start.scale))}) * ${six(slope(start, end))}), ${length(f(end.value - start.value))})`,
    );
    from = to;
  }
  return written.length === 0 ? length(stops[0].value) : `calc(${length(stops[0].value)} + ${written.join(' + ')})`;
}

/** A style's font size (C# `TokenCss.FontSize` twin). */
export function fontSize(style: TypeStyleValue): string {
  const fluid = style.fluid;
  return fluid
    ? `clamp(${sizeOf(style, fluid.min)}, ${num(fluid.percentOfWindow)}vw, ${sizeOf(style, fluid.max)})`
    : sizeOf(style, style.size);
}

/** A style's line height (C# `TokenCss.LineHeight` twin). */
export function lineHeight(style: TypeStyleValue): string {
  if (!(style.size > 0)) return px(style.lineHeight);
  if (style.scaling?.table)
    return ramps(style.scaling.table.map((stop) => ({ scale: stop.scale, value: stop.lineHeight })));
  return style.fluid || grows(style) ? lineRatio(style.lineHeight, style.size) : px(style.lineHeight);
}

/** How far past its box a text of the style still draws where its line limit cuts it (C# `TypeCss.ClipMargin` twin). */
export function clipMargin(style: TypeStyleValue): string {
  if (!(style.size > 0)) return '0em';
  const ratioOf = (stop: { lineHeight: number; size: number }): number => f(f(stop.lineHeight) / f(stop.size));
  const table = style.scaling?.table;
  const line = table ? Math.min(...table.map(ratioOf)) : ratioOf(style);
  return `${num(Math.min(Math.max(f(f(line / 2) - f(0.475)), 0), 0.15))}em`;
}

/** A style's letter spacing (C# `TokenCss.LetterSpacing` twin). */
export function letterSpacing(style: TypeStyleValue): string {
  if (!(style.size > 0)) return px(style.tracking);
  if (style.fluid) return `${ratio(style.tracking, style.size)}em`;
  if (style.scaling?.kind === 'linear' || style.tracking === 0) return px(style.tracking);
  return `${ratio(style.tracking, style.size)}em`;
}
