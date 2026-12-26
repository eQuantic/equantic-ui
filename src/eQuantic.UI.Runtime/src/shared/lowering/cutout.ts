/**
 * A border that states a cutout (C# twin: `WebLoweringVisitor.Cutout.cs` and `CssCutout`, #3011): the box claims the
 * `BorderCutout` under it, draws no border of its own, keeps the border's room as padding, and states the line as custom
 * properties, from which the pieces of the shell's sheet draw it around the marked child.
 */
import type { HtmlNode } from '../../core/types';
import { exception } from '../../utils/exceptions';
import { pair, px, tokenValue } from '../css-values';
import type { BoxStyleValue, CornerRadiiValue, EdgeInsetsValue } from '../nodes';
import { Border, BorderSide, EdgeInsets } from '../value-types';
import type { BorderLineValue } from '../enums.generated';
import type { CutoutClaim } from './registry';

/** The class of a box whose border states a cutout; each piece's is this one with its name. */
export const CUTOUT_BOX = 'eq-cut';

/** The class of a cut-out box that draws a line under its content, which it holds in itself. */
export const CUTOUT_UNDER = 'eq-cut-under';

/** The class of the `BorderCutout` a box claims. */
export const CUTOUT_MARK = 'eq-cut-mark';

const f = Math.fround;

/** C# `BoxStyle.StatesCutout`: whether the border states one at rest or in any state. */
export function statesCutout(style: BoxStyleValue): boolean {
  return [style.border, style.hover?.border, style.focus?.border, style.pressed?.border, style.scrolled?.border,
    style.populated?.border].some((border) => border?.cutout === true);
}

const lineStyle = (line: BorderLineValue): string =>
  line === 'dashed' ? 'dashed' : line === 'dotted' ? 'dotted' : 'solid';

/** C# `CssCutout.Length`: always with its unit, since `calc(-1 * 0)` is a number and the property reading it is dropped. */
export const cutLength = (dp: number): string => (dp === 0 ? '0px' : px(dp));

/** C# `CssCutout.Padding`: the box's own padding and the room the border keeps. */
export function cutoutPadding(border: Border, own: EdgeInsetsValue): EdgeInsets {
  const room = border.room;
  return new EdgeInsets(f(own.start + room.start), f(own.top + room.top), f(own.end + room.end), f(own.bottom + room.bottom));
}

const isUnder = (border: Border | null | undefined): boolean =>
  !!border && !border.isNone && !border.overlay && border.align === 'inside';

/** C# `CssCutout.HoldsALineUnder`: whether the box draws a line inside its edge, at rest or in a state. */
export function holdsALineUnder(style: BoxStyleValue): boolean {
  return [style.border, style.hover?.border, style.focus?.border, style.pressed?.border, style.scrolled?.border,
    style.populated?.border].some(isUnder);
}

/** C# `CssCutout.Declarations`: the custom properties that draw `border` on a box of `corners`, in its order. */
export function cutoutDeclarations(border: Border, corners: CornerRadiiValue | null | undefined): Record<string, string> {
  const { start, top, end, bottom } = border;
  const drawn = !start.isNone ? start : !top.isNone ? top : !end.isNone ? end : bottom;
  const or = (side: BorderSide) => (side.isNone ? drawn : side);
  // How far the line reaches outside the box, centred on its edge or outside it: four sides alike.
  const outside = border.overlay ? 0 : border.align === 'outside' ? top.width : border.align === 'center' ? f(top.width / 2) : 0;
  const grown = (radius: number) => (radius > 0 ? f(radius + outside) : 0);
  const topLeft = grown(corners?.topLeft ?? 0);
  const topRight = grown(corners?.topRight ?? 0);
  const bottomRight = grown(corners?.bottomRight ?? 0);
  const bottomLeft = grown(corners?.bottomLeft ?? 0);
  return {
    '--eq-cut-t': cutLength(top.width),
    '--eq-cut-b': cutLength(bottom.width),
    '--eq-cut-s': cutLength(start.width),
    '--eq-cut-e': cutLength(end.width),
    '--eq-cut-yb': pair(lineStyle(or(top).line), lineStyle(or(bottom).line)),
    '--eq-cut-yi': pair(lineStyle(or(start).line), lineStyle(or(end).line)),
    '--eq-cut-cb': pair(tokenValue(or(top).color), tokenValue(or(bottom).color)),
    '--eq-cut-ci': pair(tokenValue(or(start).color), tokenValue(or(end).color)),
    '--eq-cut-o': cutLength(outside),
    '--eq-cut-r':
      topLeft === topRight && topRight === bottomRight && bottomRight === bottomLeft
        ? px(topLeft)
        : `${px(topLeft)} ${px(topRight)} ${px(bottomRight)} ${px(bottomLeft)}`,
    '--eq-cut-x': cutLength(Math.max(topLeft, topRight, bottomRight, bottomLeft)),
    // Inside the box's edge it is under the content, as CSS paints a border; any other is over it, as an outline.
    '--eq-cut-z': isUnder(border) ? '-1' : 'auto',
    '--eq-cut-p': border.cutout ? '1' : '0',
  };
}

/** The five pieces that draw a cut-out box's line, each holding its own copy of it but the first (C# `CutoutPieces`). */
export function cutoutPieces(): HtmlNode[] {
  const piece = (name: string, children: HtmlNode[]): HtmlNode => ({
    tag: 'i',
    attributes: { class: `${CUTOUT_BOX}-${name}` },
    events: {},
    children,
  });
  return [
    piece('rest', []),
    ...['start', 'end', 'top', 'bottom'].map((name) => piece(name, [{ tag: 'i', attributes: {}, events: {}, children: [] }])),
  ];
}

/** Refuses a box that states a cutout and claimed none (C# `NothingToMakeWayFor`). */
export function requireClaim(claim: CutoutClaim): void {
  if (claim.claimed) return;
  throw exception(
    'System.InvalidOperationException',
    'A border states Border.Cutout and its box holds no BorderCutout to make way for: wrap the child that sits on the '
      + 'border in BorderCutout, or leave Cutout false.',
  );
}
