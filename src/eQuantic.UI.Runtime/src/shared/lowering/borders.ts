/**
 * How the web draws a box's border (#712), the twin of the C# `CssBorder` and `StateBorders`: the same declarations in
 * the same words, since the class a declaration hashes to is how hydration recognises the server's markup.
 */
import { exception } from '../../utils/exceptions';
import { paddingDeclarations } from '../css-distances';
import { pair, px, tokenValue } from '../css-values';
import { invalidArgument } from '../../utils/guards';
import { sectionInEffect, spaceScaleOf } from '../photon-context';
import { Border, BorderSide, ResolvedInsets, Space } from '../value-types';
import type { BoxStyleValue, EdgeInsetsValue } from '../nodes';
import type { BorderLineValue } from '../enums.generated';
import type { ShadowLayer } from './styles';

const f = Math.fround;

/** C# `default(Border)`: a box with none. */
export const NO_BORDER = new Border();

const NO_INSETS = new ResolvedInsets();

/** A padding in dp on the scale of the section it is drawn in, which only a step asks for. */
function measured(padding: EdgeInsetsValue | null | undefined): ResolvedInsets {
  if (!padding) return NO_INSETS;
  const dp = (distance: EdgeInsetsValue['start']): number => {
    const space = Space.from(distance);
    return space.isLiteral ? space.value : spaceScaleOf(sectionInEffect().theme).resolve(space);
  };
  return new ResolvedInsets(dp(padding.start), dp(padding.top), dp(padding.end), dp(padding.bottom));
}

const sameInsets = (a: ResolvedInsets, b: ResolvedInsets): boolean =>
  a.start === b.start && a.top === b.top && a.end === b.end && a.bottom === b.bottom;

/** The CSS word of a line. */
const lineStyle = (line: BorderLineValue): string =>
  line === 'dashed' ? 'dashed' : line === 'dotted' ? 'dotted' : 'solid';

const lineValue = (side: BorderSide): string => `${px(side.width)} ${lineStyle(side.line)} ${tokenValue(side.color)}`;

/** One property of the four sides (C# `BySide`): physical where the start and the end agree, logical where they differ. */
function bySide(
  member: string,
  start: string,
  top: string,
  end: string,
  bottom: string,
  collapse: boolean,
): Record<string, string> {
  if (start !== end) {
    return { [`border-block-${member}`]: pair(top, bottom), [`border-inline-${member}`]: pair(start, end) };
  }
  return { [`border-${member}`]: collapse && top === start && bottom === start ? start : `${top} ${end} ${bottom} ${start}` };
}

/** C# `BoxStyle.RequireCollapsedShape`: each side's width and line, the alignment and the overlay are the box's own. */
export function requireCollapsedShape(border: Border, collapsed: Border): void {
  const alike = (side: BorderSide, other: BorderSide) =>
    side.width === other.width && (side.isNone || side.line === other.line);
  if (
    alike(border.start, collapsed.start) && alike(border.top, collapsed.top) && alike(border.end, collapsed.end)
    && alike(border.bottom, collapsed.bottom) && border.align === collapsed.align && border.overlay === collapsed.overlay
  )
    return;
  throw invalidArgument(
    "A collapsed look's border keeps the box's widths, lines, alignment and overlay: only its colours blend, since "
      + "a border's width moves layout.",
    'Border',
  );
}

/** Whether `excess` on the four sides of `state` is one spread shadow: the same on each, in one colour. */
function isSpread(excess: ResolvedInsets, state: Border): boolean {
  return excess.top === excess.bottom && excess.top === excess.start && excess.top === excess.end
    && state.top.color.equals(state.bottom.color) && state.top.color.equals(state.start.color)
    && state.top.color.equals(state.end.color);
}

/** Whether a state of the box states a border, without which no state draws one with a shadow. */
export function statesABorder(style: BoxStyleValue): boolean {
  return (style.hover?.border ?? style.focus?.border ?? style.pressed?.border ?? style.scrolled?.border
    ?? style.populated?.border) != null;
}

/** The width declarations of the four sides alone (C# `CssBorder.Wide`), one value where they agree and `collapse` asks for it. */
const wide = (widths: ResolvedInsets, collapse: boolean): Record<string, string> =>
  bySide('width', px(widths.start), px(widths.top), px(widths.end), px(widths.bottom), collapse);

/** A border as CSS draws it: CSS's own `border` inside the box, an `outline` where it takes no room. */
export class CssBorder {
  constructor(readonly border: Border) {}

  get isOutline(): boolean {
    return !this.border.isNone && (this.border.overlay || this.border.align !== 'inside');
  }

  /** The widths CSS's border takes: each side's where it is one, none where it is an outline. */
  get widths(): ResolvedInsets {
    const b = this.border;
    return this.isOutline ? NO_INSETS : new ResolvedInsets(b.start.width, b.top.width, b.end.width, b.bottom.width);
  }

  /** The room the border keeps that CSS's border does not take, which the box's padding is written with (C# `Kept`). */
  get kept(): ResolvedInsets {
    return this.keptBeside(this.widths);
  }

  /** The room the border keeps, less `widths` that CSS's border takes of it (C# `KeptBeside`). */
  keptBeside(widths: ResolvedInsets): ResolvedInsets {
    const room = this.border.room;
    return new ResolvedInsets(room.start - widths.start, room.top - widths.top, room.end - widths.end, room.bottom - widths.bottom);
  }

  /** The declarations that draw it, none where it draws nothing. */
  entries(): Record<string, string> {
    const b = this.border;
    if (b.isNone) return {};
    const start = b.start;
    if (this.isOutline) {
      const offset = b.align === 'center' ? f(-start.width / 2) : b.align === 'outside' ? 0 : -start.width;
      return { outline: lineValue(start), 'outline-offset': px(offset) };
    }
    if (b.isUniform) return { border: lineValue(start) };
    const { top, end, bottom } = b;
    // A side of no width takes the first drawn side's line and colour: where the drawn sides agree, one value says all.
    const drawn = !start.isNone ? start : !top.isNone ? top : !end.isNone ? end : bottom;
    const or = (side: BorderSide) => (side.isNone ? drawn : side);
    return {
      ...wide(this.widths, false),
      ...bySide('style', lineStyle(or(start).line), lineStyle(or(top).line), lineStyle(or(end).line), lineStyle(or(bottom).line), true),
      ...bySide('color', tokenValue(or(start).color), tokenValue(or(top).color), tokenValue(or(end).color), tokenValue(or(bottom).color), true),
    };
  }

  /** The colour declarations on the way to `to`'s colours, each mixed from its own (C# `Blending`). */
  blending(to: Border, mix: (to: string, from: string) => string): Record<string, string> {
    const b = this.border;
    if (b.isNone) return {};
    const { start, top, end, bottom } = b;
    const mixed = (from: BorderSide, target: BorderSide) => mix(tokenValue(target.color), tokenValue(from.color));
    if (this.isOutline) return { 'outline-color': mixed(start, to.start) };
    const first = !start.isNone ? mixed(start, to.start) : !top.isNone ? mixed(top, to.top)
      : !end.isNone ? mixed(end, to.end) : mixed(bottom, to.bottom);
    const side = (from: BorderSide, target: BorderSide) => (from.isNone ? first : mixed(from, target));
    return bySide('color', side(start, to.start), side(top, to.top), side(end, to.end), side(bottom, to.bottom), true);
  }
}

/** What a box's states write when their diffs state a border, over the one it has at rest (C# `StateBorders`). */
export class StateBorders {
  private readonly resting: CssBorder;
  private readonly padding: EdgeInsetsValue | null | undefined;
  /** The padding in dp: whether a state's side fits in it is a matter of numbers, and what is written keeps its steps. */
  private readonly own: ResolvedInsets;
  /** Whether CSS draws a border at rest or in a state, which a state that draws none takes away. */
  private readonly bordered: boolean;
  /** Whether a state changes the widths CSS's border takes, and with them the padding, so every state that states a border writes both. */
  readonly holdsPadding: boolean;
  /** Whether a state draws part of its border with an inset shadow, so every state that states one writes the list. */
  readonly usesInsetShadow: boolean;
  /** Whether the box draws a border with an outline at rest or in a state. */
  readonly hasOutline: boolean;
  /** How many layers the slot the inset sides are drawn in holds (C# `SlotLayers`): none where no state needs one, one
   * where each state's sides are one spread, else one a side, the same in every state so that CSS glides between them. */
  readonly slotLayers: number;

  constructor(style: BoxStyleValue) {
    this.resting = new CssBorder(style.border ?? NO_BORDER);
    this.padding = style.padding;
    this.own = measured(style.padding);
    let moves = false;
    let insets = false;
    let outlined = this.resting.isOutline;
    let bordered = !sameInsets(this.resting.widths, NO_INSETS);
    let sides = false;
    for (const diff of [style.hover, style.focus, style.pressed, style.scrolled, style.populated]) {
      const border = diff?.border;
      if (border == null) continue;
      outlined ||= new CssBorder(border).isOutline;
      const widths = this.widthsUnder(border);
      moves ||= !sameInsets(widths, this.resting.widths);
      bordered ||= !sameInsets(widths, NO_INSETS);
      const excess = this.excessOf(border);
      if (sameInsets(excess, NO_INSETS)) continue;
      insets = true;
      sides ||= !isSpread(excess, border);
    }
    this.holdsPadding = moves;
    this.usesInsetShadow = insets;
    this.hasOutline = outlined;
    this.bordered = bordered;
    this.slotLayers = insets ? (sides ? 4 : 1) : 0;
  }

  /** The widths CSS's border takes under `state`: the state's where the padding and the room hold them. */
  widthsUnder(state: Border): ResolvedInsets {
    const resting = this.resting.widths;
    if (state.isNone || new CssBorder(state).isOutline) return resting;
    const room = this.resting.border.room;
    const fits = (width: number, own: number, kept: number, otherwise: number) =>
      width <= f(own + kept) ? width : otherwise;
    return new ResolvedInsets(
      fits(state.start.width, this.own.start, room.start, resting.start),
      fits(state.top.width, this.own.top, room.top, resting.top),
      fits(state.end.width, this.own.end, room.end, resting.end),
      fits(state.bottom.width, this.own.bottom, room.bottom, resting.bottom),
    );
  }

  /** The declarations of `state`'s border, and of the padding that holds the content where a state moves it. */
  entries(state: Border): Record<string, string> {
    const css = new CssBorder(state);
    const entries: Record<string, string> = {};
    if (state.isNone || css.isOutline) {
      if (this.holdsPadding) Object.assign(entries, wide(this.resting.widths, true));
      if (!sameInsets(this.resting.widths, NO_INSETS)) entries['border-color'] = 'transparent';
      if (css.isOutline) Object.assign(entries, css.entries());
    } else {
      const widths = this.widthsUnder(state);
      if (sameInsets(widths, NO_INSETS) && this.bordered) entries['border-width'] = '0';
      else {
        const sized = (side: BorderSide, width: number) => new BorderSide(width, side.color, side.line);
        const drawn = new Border(
          sized(state.start, widths.start), sized(state.top, widths.top),
          sized(state.end, widths.end), sized(state.bottom, widths.bottom),
        );
        Object.assign(entries, new CssBorder(drawn).entries());
      }
    }
    if (this.hasOutline && !css.isOutline) entries['outline'] = 'none';
    if (!this.holdsPadding) return entries;
    return Object.assign(entries, paddingDeclarations(this.padding, this.resting.keptBeside(this.widthsUnder(state))));
  }

  /**
   * The layers of the slot under `state`, and at rest where there is none (C# `Slot`): `slotLayers` of them, the first on
   * top, null for a blank one. One spread where the four sides need the same, a layer offset from each side otherwise, the
   * start's and the end's mirrored with the reading direction. A dashed or a dotted side cannot be drawn so, and is refused.
   */
  slot(state?: Border): (ShadowLayer | null)[] {
    const layers = new Array<ShadowLayer | null>(this.slotLayers).fill(null);
    if (state == null || this.slotLayers === 0) return layers;
    const excess = this.excessOf(state);
    if (sameInsets(excess, NO_INSETS)) return layers;
    const sides: [number, BorderSide][] = [
      [excess.start, state.start], [excess.top, state.top], [excess.end, state.end], [excess.bottom, state.bottom],
    ];
    if (sides.some(([width, side]) => width > 0 && side.line !== 'solid')) {
      throw exception(
        'System.InvalidOperationException',
        "A state's dashed or dotted border is wider than the box's padding and resting border, which the web "
          + 'cannot draw without moving the content: give the box that much padding, or a resting border.',
      );
    }
    const inset = (offsetX: number, offsetY: number, spread: number, side: BorderSide): ShadowLayer => ({
      inner: true, offsetX, offsetY, blur: 0, spread, color: tokenValue(side.color), mirrors: true,
    });
    if (isSpread(excess, state)) {
      layers[0] = inset(0, 0, excess.top, state.top);
      return layers;
    }
    if (excess.top > 0) layers[0] = inset(0, excess.top, 0, state.top);
    if (excess.end > 0) layers[1] = inset(-excess.end, 0, 0, state.end);
    if (excess.bottom > 0) layers[2] = inset(0, -excess.bottom, 0, state.bottom);
    if (excess.start > 0) layers[3] = inset(excess.start, 0, 0, state.start);
    return layers;
  }

  private excessOf(state: Border): ResolvedInsets {
    if (state.isNone || new CssBorder(state).isOutline) return NO_INSETS;
    const widths = this.widthsUnder(state);
    return new ResolvedInsets(
      f(state.start.width - widths.start),
      f(state.top.width - widths.top),
      f(state.end.width - widths.end),
      f(state.bottom.width - widths.bottom),
    );
  }
}
