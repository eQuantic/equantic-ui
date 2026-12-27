/**
 * A border that states a cutout (C# twin: `WebLoweringVisitor.Cutout.cs` and `CssCutout`, #3011): the box claims the
 * `BorderCutout` under it, draws no border of its own, keeps the border's room as padding, and states the line as custom
 * properties, from which the pieces of the shell's sheet draw it around the marked child.
 */
import type { HtmlNode } from '../../core/types';
import { exception } from '../../utils/exceptions';
import { cornerList, pair, px, tokenValue } from '../css-values';
import type { BoxStyleValue, CornerRadiiValue, EdgeInsetsValue } from '../nodes';
import { Border, BorderSide, EdgeInsets, StyleChannels } from '../value-types';
import { transitionList, type GlideTimings } from './glide-timings';
import type { BorderLineValue } from '../enums.generated';
import type { CutoutClaim } from './registry';

/** The class of a box whose border states a cutout; each piece's is this one with its name. */
export const CUTOUT_BOX = 'eq-cut';

/** The class of a cut-out box that draws a line under its content, which it holds in itself. */
export const CUTOUT_UNDER = 'eq-cut-under';

/** The class of the `BorderCutout` a box claims. */
export const CUTOUT_MARK = 'eq-cut-mark';

const f = Math.fround;

/** What a piece of the line glides, each with the family of the box's channels that times it (C# `CssCutout.Glided`). */
const GLIDED_LINE: readonly (readonly [channel: number, property: string])[] = [
  [StyleChannels.colors, 'border-color'],
  [StyleChannels.size, 'border-width'],
  [StyleChannels.corners, 'border-radius'],
];

/**
 * The pieces' own `transition` (C# `CssCutout.Glide`), which the box states for them since each channel of it has a motion of
 * its own (#2728), without what its collapsed look moves (#1558), which follows the scroll. Nothing where nothing of the line
 * glides, and the sheet's `none` stands.
 */
export function cutoutGlide(glides: GlideTimings, moved: ReadonlySet<string> | undefined): Record<string, string> {
  const list = transitionList(glides, GLIDED_LINE, moved);
  return list === undefined ? {} : { '--eq-cut-glide': list };
}

/** The part of a box's style that states a border, at rest or in a state: the plain shape and the twin's alike. */
type StatingBorders = Pick<BoxStyleValue, 'border' | 'hover' | 'focus' | 'pressed' | 'scrolled' | 'populated'>;

const statedBorders = (style: StatingBorders) => [style.border, style.hover?.border, style.focus?.border,
  style.pressed?.border, style.scrolled?.border, style.populated?.border];

/** C# `BoxStyle.StatesCutout`: whether the border states one at rest or in any state. */
export function statesCutout(style: StatingBorders): boolean {
  return statedBorders(style).some((border) => border?.cutout === true);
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
export function holdsALineUnder(style: StatingBorders): boolean {
  return statedBorders(style).some(isUnder);
}

/** The four sides as they are written: one of no width takes a drawn side's line and colour (C# `Sides`). */
function sidesOf(border: Border): { start: BorderSide; top: BorderSide; end: BorderSide; bottom: BorderSide } {
  const { start, top, end, bottom } = border;
  const drawn = !start.isNone ? start : !top.isNone ? top : !end.isNone ? end : bottom;
  const or = (side: BorderSide) => (side.isNone ? drawn : side);
  return { start: or(start), top: or(top), end: or(end), bottom: or(bottom) };
}

/** C# `CssCutout.Declarations`: the custom properties that draw the line of `border`, in its order. */
export function cutoutDeclarations(border: Border): Record<string, string> {
  const { start, top, end, bottom } = sidesOf(border);
  // How far the line reaches outside the box, centred on its edge or outside it: four sides alike.
  const width = border.top.width;
  const outside = border.overlay ? 0 : border.align === 'outside' ? width : border.align === 'center' ? f(width / 2) : 0;
  return {
    '--eq-cut-t': cutLength(border.top.width),
    '--eq-cut-b': cutLength(border.bottom.width),
    '--eq-cut-s': cutLength(border.start.width),
    '--eq-cut-e': cutLength(border.end.width),
    '--eq-cut-yb': pair(lineStyle(top.line), lineStyle(bottom.line)),
    '--eq-cut-yi': pair(lineStyle(start.line), lineStyle(end.line)),
    '--eq-cut-cb': pair(tokenValue(top.color), tokenValue(bottom.color)),
    '--eq-cut-ci': pair(tokenValue(start.color), tokenValue(end.color)),
    '--eq-cut-o': cutLength(outside),
    // Inside the box's edge it is under the content, as CSS paints a border; any other is over it, as an outline.
    '--eq-cut-z': isUnder(border) ? '-1' : 'auto',
    '--eq-cut-p': border.cutout ? '1' : '0',
  };
}

/** C# `CssCutout.Blending`: the line's colours on their way to `to`'s, where the pieces read them (#1558). */
export function cutoutBlending(resting: Border, to: Border, mix: (to: string, from: string) => string): Record<string, string> {
  if (resting.isNone) return {};
  const from = sidesOf(resting);
  const target = sidesOf(to);
  const mixed = (start: BorderSide, towards: BorderSide) => mix(tokenValue(towards.color), tokenValue(start.color));
  return {
    '--eq-cut-cb': pair(mixed(from.top, target.top), mixed(from.bottom, target.bottom)),
    '--eq-cut-ci': pair(mixed(from.start, target.start), mixed(from.end, target.end)),
  };
}

/** A round corner grown by how far the active border reaches outside the box, read where the line is drawn. */
const grown = (radius: number): string => (radius > 0 ? `calc(${px(radius)} + var(--eq-cut-o))` : '0px');

/** The corners as the pieces round them, read by the direction where one differs from the one across, as the box's own
 * are (#814), and the largest of them, which is the same in both. */
function writtenCorners(all: readonly string[]): Record<string, string> {
  const [topStart, topEnd, bottomEnd, bottomStart] = all;
  const alike = all.every((corner) => corner === topStart);
  return {
    '--eq-cut-r': cornerList(topStart, topEnd, bottomEnd, bottomStart),
    '--eq-cut-x': alike ? topStart : `max(${all.join(', ')})`,
  };
}

const inOrder = (corners: CornerRadiiValue | null | undefined): number[] =>
  [corners?.topStart ?? 0, corners?.topEnd ?? 0, corners?.bottomEnd ?? 0, corners?.bottomStart ?? 0];

/** C# `CssCutout.Corners`: the line's corners, from the radii the box draws. */
export function cutoutCorners(corners: CornerRadiiValue | null | undefined): Record<string, string> {
  return writtenCorners(inOrder(corners).map(grown));
}

/** C# `CssCutout.Corners` of a blend: each corner on its way from the box's radii to `to`, as `blend` writes it. */
export function cutoutCornerBlend(
  from: CornerRadiiValue,
  to: CornerRadiiValue,
  blend: (start: number, end: number) => string,
): Record<string, string> {
  const ends = inOrder(to);
  return writtenCorners(inOrder(from).map((start, at) => {
    const end = ends[at];
    if (start === end) return grown(end);
    const radius = blend(start, end);
    // A corner that is square at one end stays square there.
    const reach = start > 0 && end > 0 ? 'var(--eq-cut-o)' : `sign(${radius}) * var(--eq-cut-o)`;
    return `calc(${radius} + ${reach})`;
  }));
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
