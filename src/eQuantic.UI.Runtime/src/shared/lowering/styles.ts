/**
 * The style assembly the families share: lengths, borders, radii, padding, sizes, the value formatters, shadows, the
 * state diffs and the background layers, in the C# `HtmlStyle.ToCssString` property order. It imports no family.
 */

import { StateCorners } from '../state-corners';
import { assertNever } from '../../utils/assert-never';
import type { HtmlNode } from '../../core/types';
import { BORDER_INSET_VARIABLE, floatText, hex, motionTime, num, pair, px, tokenValue } from '../css-values';
import { CssBorder, NO_BORDER, StateBorders, statesABorder } from './borders';
import { cutoutCorners, cutoutDeclarations, statesCutout } from './cutout';
import { cssUrl, dataUrlText, drawingInherits, svgDataUrl, tileArtwork } from '../tile-artwork';
import { getPhotonTheme, sectionInEffect } from '../photon-context';
import type { Brush, DrawingPattern, GradientLine, GradientStop, GridPattern, ImagePattern, LayeredBrush, LinearGradient, RadialExtent, RadialGradient, SolidBrush } from '../vocabulary';
import { Space, StyleChannels, cssFontWeight, isWellFormedFace, type Border } from '../value-types';
import { MONO_STACK, faceStack } from '../face-stacks';
import { CONTROL_FOCUS, CONTROL_PRESSED, HEADER_SCROLLED, NODE_POPULATED, atomizeEntries, atomizePseudo } from '../style-atomizer';
import { fontSize, letterSpacing, lineHeight } from '../type-css';
import type { BoxStyleValue, ColorTokenValue, ColorValue, CornerRadiiValue, CurveValue, EdgeInsetsValue, KeyChordValue, ShadowSpecValue, SizeValueValue, StyleDiffValue, TileLengthValue, TransformValue, TransitionSpecValue, TypeStyleValue, VectorDrawingValue } from '../nodes';
import type { BoxAreaValue, TileRepeatValue } from '../enums.generated';
import { INHERITED_INK, INK_VARIABLE } from '../markers';
import { spaceVariable } from '../space-steps';
import { Curve, Motion } from '../design-system.generated';

// ---- token → CSS value formatting (mirrors C# TokenCss) ------------------------------------------

export { px };

/**
 * What a rung of a scale is declared as (C# `TokenCss.SpaceRung`): its px, a zero rung too. A step is written
 * `calc(var(--eq-space-s4) * 2)`, where a unitless `0` is a number and the declaration is invalid.
 */
export function rungValue(dp: number): string {
  return `${floatText(Math.fround(dp), 2)}px`;
}

/**
 * A distance as the CSS length that reaches the page (C# `TokenCss.Space`): a literal its px, a step the variable the
 * nearest scale declares, `var(--eq-space-s4)`, with `calc(… * factor)` where it is repeated or negated, and `0` where it
 * is no distance. Character for character the C# writer's: the atomic class of a declaration is a hash of this text.
 */
export function spaceValue(distance: Space | number): string {
  const space = Space.from(distance);
  if (space.isLiteral || space.value === 0) return px(space.value);
  const step = `var(${spaceVariable(space.step)})`;
  return space.value === 1 ? step : `calc(${step} * ${num(space.value)})`;
}

/** Mirrors C# TokenCss.Transform: translate → rotate → scale, only non-neutral parts. */
export function transformValue(t: TransformValue): string | undefined {
  const tx = t.translateX ?? 0;
  const ty = t.translateY ?? 0;
  const fx = t.translateFractionX ?? 0;
  const fy = t.translateFractionY ?? 0;
  const rot = t.rotationDegrees ?? 0;
  const sx = t.scaleX ?? 1;
  const sy = t.scaleY ?? 1;
  const parts: string[] = [];
  if (tx !== 0 || ty !== 0 || fx !== 0 || fy !== 0)
    parts.push(`translate(${offsetValue(tx, fx)}, ${offsetValue(ty, fy)})`);
  if (rot !== 0) parts.push(`rotate(${num(rot)}deg)`);
  if (sx !== 1 || sy !== 1)
    parts.push(sx === sy ? `scale(${num(sx)})` : `scale(${num(sx)}, ${num(sy)})`);
  return parts.length > 0 ? parts.join(' ') : undefined;
}

/** One axis of a translation (C# `TokenCss.Offset`): units, a percentage of the element's own size,
 * or their sum. */
function offsetValue(units: number, fraction: number): string {
  if (fraction === 0) return px(units);
  const percent = `${num(Math.fround(fraction * 100))}%`;
  return units === 0 ? percent : `calc(${percent} + ${px(units)})`;
}

export function radiusValue(radii: CornerRadiiValue): string {
  const { topLeft, topRight, bottomRight, bottomLeft } = radii;
  return topLeft === topRight && topRight === bottomRight && bottomRight === bottomLeft
    ? px(topLeft)
    : `${px(topLeft)} ${px(topRight)} ${px(bottomRight)} ${px(bottomLeft)}`;
}

/**
 * A padding's declarations (C# `TokenCss.Padding`, `PaddingBlock`, `PaddingInline`): the physical
 * shorthand when its start and end are equal, so it reads the same in both directions and the classes of
 * a symmetric padding never move; `padding-block` and `padding-inline` when they differ, so it mirrors
 * under `rtl` (#1568); nothing for none.
 */
export function paddingEntries(insets: EdgeInsetsValue | null | undefined): Record<string, string | undefined> {
  if (!insets || isZeroInsets(insets)) return {};
  if (insets.start === insets.end) {
    return { padding: `${px(insets.top)} ${px(insets.end)} ${px(insets.bottom)} ${px(insets.start)}` };
  }
  return {
    'padding-block': pair(px(insets.top), px(insets.bottom)),
    'padding-inline': pair(px(insets.start), px(insets.end)),
  };
}

/**
 * A FIXED size does not shrink — the C# `WebRealizer.Rigid` twin. CSS disagrees by default: a flex
 * item's `flex-shrink` is 1, so a box with `width: 68px` beside an overflowing sibling is quietly
 * squeezed and everything inside it moves. Photon never does that, so neither does the web.
 * (The code editor's gutter was the symptom: line numbers slid left on exactly the lines whose code
 * ran past the viewport, and slid back when a scroll took those lines out of the window.)
 */
export function rigid(
  width: SizeValueValue | undefined,
  height: SizeValueValue | undefined,
): string | undefined {
  return width?.kind === 'fixed' || height?.kind === 'fixed' ? '0' : undefined;
}

/** A cap as a SizeValue, whichever shape the payload used. */
export function asSize(cap: SizeValueValue | number | undefined): SizeValueValue | undefined {
  if (cap === undefined || cap === null) return undefined;
  if (typeof cap === 'number') return cap > 0 ? ({ kind: 'fixed', value: cap } as SizeValueValue) : undefined;
  return cap;
}

/**
 * A size on ONE axis — the C# `Size` twin. The axis matters for exactly one kind: the window is
 * `100vh` down and `100vw` across, and every other kind reads the same either way.
 */
export function sizeValue(size: SizeValueValue | undefined, vertical = false): string | undefined {
  if (!size) return undefined;
  switch (size.kind) {
    case 'fixed':
      return px(size.value);
    case 'fill':
      return '100%';
    // The window, less an inset. `calc` rather than a bare `vh` because the inset is the point:
    // "as tall as the window allows, minus the bar above me" is a cap no constant can express.
    case 'windowMinus':
      return size.value > 0
        ? `calc(100${vertical ? 'vh' : 'vw'} - ${px(size.value)})`
        : `100${vertical ? 'vh' : 'vw'}`;
    default:
      return undefined; // hug = auto
  }
}

// ---- style string assembly — the C# HtmlStyle.ToCssString property ORDER, subset used -------------

export type StyleEntries = Partial<Record<string, string | undefined>>;

export function element(tag: string, style: StyleEntries, children: HtmlNode[] = [], semanticClass?: string): HtmlNode {
  return {
    tag,
    attributes: atomicAttrs(style, semanticClass),
    events: {},
    children,
  };
}

/**
 * STYLE-SEMANTICS-PLAN §2: regular declarations become sorted atomic classes (rules memoized in the
 * registry); only the custom-property tail stays inline. `semanticClass` (eq-type-*, eq-spinner…)
 * goes FIRST — the same merge order the C# AtomizeTree uses, so hydration compares equal strings.
 */
export function atomicAttrs(style: StyleEntries, semanticClass?: string): Record<string, string> {
  const atomized = atomizeEntries(style);
  const cls = semanticClass
    ? atomized.class
      ? `${semanticClass} ${atomized.class}`
      : semanticClass
    : atomized.class;
  const attributes: Record<string, string> = {};
  if (cls) attributes['class'] = cls;
  if (atomized.style) attributes['style'] = atomized.style;
  return attributes;
}

/** Prepend a semantic class to an already-atomized element (the post-element() assignment sites). */
export function prependClass(node: HtmlNode, semanticClass: string): void {
  const existing = node.attributes['class'];
  node.attributes['class'] = existing ? `${semanticClass} ${existing}` : semanticClass;
}

/** Mirror of C# TokenCss.Bezier: the curve's own data, its four points in the record's order. */
export function bezier(easing: CurveValue | undefined): string {
  const c = easing ?? Curve.standard;
  return `cubic-bezier(${num(c.x1)}, ${num(c.y1)}, ${num(c.x2)}, ${num(c.y2)})`;
}

/**
 * Mirror of C# TokenCss.Transition (spec S6) — one entry per covered channel, all sharing the
 * duration/easing/delay. The channel → property mapping is NORMATIVE and must stay byte-identical
 * to the C# side: SSR emits these declarations and hydration re-derives them, so class identity
 * (and therefore a repaint-free handover) depends on the exact string.
 */
export function transitionValue(spec: TransitionSpecValue, left?: ReadonlySet<string>): string {
  const timing = timingOf(spec);
  const properties: string[] = [];
  const channels = spec.channels ?? 0;
  if (channels & StyleChannels.colors)
    properties.push(
      'background-color',
      'background-image',
      'border-color',
      'color',
      'fill',
      'stroke',
    );
  if (channels & StyleChannels.opacity) properties.push('opacity');
  if (channels & StyleChannels.transform) properties.push('transform');
  if (channels & StyleChannels.shadow) properties.push('box-shadow');
  if (channels & StyleChannels.filters) properties.push('filter', 'backdrop-filter');
  // The corners are geometry too (C# twin, #2569).
  if (channels & StyleChannels.size) properties.push('width', 'height', 'max-width', 'max-height', 'border-radius');
  // Without `left`'s properties (C# `TransitionExcept`): the members a box's collapsed look writes follow the scroll
  // exactly, so they stay out of its transition or each frame's value would glide behind the finger (#1558).
  return properties
    .filter((property) => !left?.has(property))
    .map((property) => `${property} ${timing}`)
    .join(', ');
}

/** The `outline-color` entry beside `transitionValue`'s, or undefined where the spec does not name Colors: what a
 * border drawn with an outline glides its colour by (C# `OutlineColorTransition`, #712). */
export function outlineColorTransition(spec: TransitionSpecValue): string | undefined {
  return (spec.channels ?? 0) & StyleChannels.colors
    ? `outline-color ${timingOf(spec)}`
    : undefined;
}

/** A transition's duration, curve and delay (C# `Timing`). */
function timingOf(spec: TransitionSpecValue): string {
  return (
    `${motionTime(spec.durationMs ?? Motion.baseMs)} ${bezier(spec.easing)}` +
    (spec.delayMs && spec.delayMs > 0 ? ` ${motionTime(spec.delayMs)}` : '')
  );
}

/**
 * The list for the sizes alone, or undefined where the spec does not name Size: what the slot of a box a state resizes
 * glides (#2569), which draws no corner and no colour (C# `SizeTransition`).
 */
export function sizeTransition(spec: TransitionSpecValue): string | undefined {
  return (spec.channels ?? 0) & StyleChannels.size
    ? transitionValue({ ...spec, channels: StyleChannels.size }, new Set(['border-radius']))
    : undefined;
}

/**
 * A state's side, written as what it adds to the resting one over the slot the box fills (#2569). The resting size
 * glides on the slot and the state's on the box, so the two add up, as Photon's two tracks do; a length here glided
 * toward a 100% that was gliding too, and fell under both ends on the way (C# `OverItsSlot`).
 */
function overItsSlot(side: number, resting: number): string {
  if (side === resting) return '100%';
  return side > resting ? `calc(100% + ${px(side - resting)})` : `calc(100% - ${px(resting - side)})`;
}

/** The C# MotionTransition twin: the transition list of a layer kept mounted while closed. `visibility` rides it on the
 * way OUT alone, where it flips at the fade's end, which is what parks a closed layer outside hit-testing and the focus
 * order without any JS. An opening layer is visible at once, so the browser takes the focus of what is in it (#2913). */
export function motionTransition(motion: TransitionSpecValue, withTransform: boolean, open: boolean): string {
  const timing = `${motionTime(motion.durationMs ?? Motion.baseMs)} ${bezier(motion.easing)}`;
  const list = withTransform ? `opacity ${timing}, transform ${timing}` : `opacity ${timing}`;
  return open ? list : `${list}, visibility ${timing}`;
}

/** Fraction → CSS percentage, mirroring C# TokenCss.Percent ("0.##": -0.35 → "-35%"). */
export function pct(fraction: number): string {
  return `${parseFloat((fraction * 100).toFixed(2))}%`;
}

/** One edge of a positioned box: a point, a fraction of the containing box, or both (C# TokenCss.Edge twin). */
export function edge(point: number | null | undefined, fraction: number | null | undefined): string | undefined {
  if (point == null && fraction == null) return undefined;
  if (fraction == null) return px(point as number);
  if (point == null || point === 0) return pct(fraction);
  return `calc(${pct(fraction)} ${point < 0 ? '-' : '+'} ${px(Math.abs(point))})`;
}

/** A shift by fractions of the box's own size, or none (C# TokenCss.Shift twin): across, toward the END,
 * through the `--eq-inline` the token sheet sets to 1 under `ltr` and -1 under `rtl` (#1568). */
export function shift(x: number, y: number): string | undefined {
  return x === 0 && y === 0
    ? undefined
    : `translate(${x === 0 ? '0' : towardEnd(pct(x))}, ${y === 0 ? '0' : pct(y)})`;
}

/** A horizontal length measured toward the END of the direction where its element sits (C# TokenCss.TowardEnd twin):
 * `--eq-inline` is 1 under `ltr` and -1 under `rtl`, so the same string follows a direction that changes. */
export function towardEnd(length: string): string {
  return `calc(var(--eq-inline, 1) * ${length})`;
}

/** The C# PointerCursor member names (camelCase over the wire) → the CSS keywords they mirror. */
export function cssCursor(cursor: string): string {
  switch (cursor) {
    case 'colResize':
      return 'col-resize';
    case 'rowResize':
      return 'row-resize';
    case 'notAllowed':
      return 'not-allowed';
    default:
      return cursor; // pointer, text, crosshair — already the CSS keyword
  }
}

/** One more declaration on an already-lowered node, as its own atomic class. */
export function appendAtomic(node: HtmlNode, entries: StyleEntries): void {
  const atomized = atomizeEntries(entries);
  if (!atomized.class) return;
  const existing = node.attributes['class'];
  node.attributes['class'] = existing ? `${existing} ${atomized.class}` : atomized.class;
}

/** The focus ring's place in a shadow list: the C# `TokenCss.RingSlot` (#508). */
export const RING_SLOT = 'var(--eq-ring, 0 0 #0000)';
/** The position in a box's shadow list its states' inset border is drawn in (C# `TokenCss.BorderSlot`, #712). */
export const BORDER_SLOT = `var(${BORDER_INSET_VARIABLE})`;

/**
 * `RING_SLOT` as wide as the ring it holds, two shadows, for a box with an inner shadow: CSS does not interpolate two
 * lists whose kinds differ at one position (C# `TokenCss.WideRingSlot`, #2482).
 */
export const WIDE_RING_SLOT = 'var(--eq-ring, 0 0 #0000, 0 0 #0000)';

/** One layer of a box's `box-shadow` list, its colour already CSS (C# `ShadowLayer`). */
export interface ShadowLayer {
  readonly inner: boolean;
  readonly offsetX: number;
  readonly offsetY: number;
  readonly blur: number;
  readonly spread: number;
  readonly color: string;
  /** An offset read toward the end under either direction: a border's start or end side (#712). */
  readonly mirrors?: boolean;
}

/** A layer of no size and no colour, outer or inner: what CSS pads a shorter list with (C# `ShadowLayer.Blank`). */
export function blankLayer(inner: boolean): ShadowLayer {
  return { inner, offsetX: 0, offsetY: 0, blur: 0, spread: 0, color: 'transparent' };
}

/** The C# `ShadowSpec.IsNone`: no offset, no blur, no spread, so nothing to draw. */
function isNoShadow(spec: ShadowSpecValue): boolean {
  return spec.offsetX === 0 && spec.offsetY === 0 && spec.blur === 0 && spec.spread === 0;
}

/** The layer as CSS writes it: `x y blur spread colour`, after `inset` for an inner one (C# `ShadowLayer.Css`). */
function layerCss(layer: ShadowLayer): string {
  const x = layer.mirrors && layer.offsetX !== 0 ? towardEnd(px(layer.offsetX)) : px(layer.offsetX);
  return `${layer.inner ? 'inset ' : ''}${x} ${px(layer.offsetY)} ${px(layer.blur)} ${px(layer.spread)} ${layer.color}`;
}

/** The C# `ShadowLayer.Of`: the box's own shadows, then its elevation's, the outer layers first and then the inner. */
export function shadowLayers(elevation: number, shadows: readonly ShadowSpecValue[] | null | undefined): ShadowLayer[] {
  const outer: ShadowLayer[] = [];
  const inner: ShadowLayer[] = [];
  const add = (list: readonly ShadowSpecValue[] | null | undefined): void => {
    if (!list) return;
    for (const spec of list) {
      if (isNoShadow(spec)) continue;
      (spec.inner ? inner : outer).push({
        inner: !!spec.inner,
        offsetX: spec.offsetX,
        offsetY: spec.offsetY,
        blur: spec.blur,
        spread: spec.spread,
        color: tokenValue(spec.color),
      });
    }
  };
  add(shadows);
  if (elevation > 0) add(getPhotonTheme().elevation(elevation));
  return [...outer, ...inner];
}

/** What every `box-shadow` list of one box is written to (C# `ShadowSlots`). */
export interface ShadowSlots {
  readonly hasInner: boolean;
  readonly outer: number;
  /** Whether the lists hold the position a state's inset border is drawn in (#712). */
  readonly borderSlot: boolean;
}

/** The slots of a box: what its own list and the lists its states and its collapsed look write in its place call for. */
export function slotsOf(style: BoxStyleValue): ShadowSlots {
  let hasInner = false;
  let outer = 0;
  const count = (layers: ShadowLayer[]): void => {
    let outers = 0;
    for (const layer of layers) {
      if (layer.inner) hasInner = true;
      else outers++;
    }
    outer = Math.max(outer, outers);
  };
  count(shadowLayers(style.elevation ?? 0, style.shadows));
  for (const diff of [style.hover, style.focus, style.pressed, style.scrolled, style.collapsed, style.populated])
    if (diff && (diff.elevation != null || diff.shadows != null))
      count(shadowLayers(diff.elevation ?? style.elevation ?? 0, diff.shadows ?? style.shadows));
  // A box whose states draw part of their border with an inset shadow holds the slot in every list, inner layers a
  // custom property carries (C# twin, #712). A cut-out box draws its states' borders by its pieces and declares no
  // slot, and a list reading a property nothing declares is dropped whole (#3011).
  const borderSlot = !statesCutout(style) && new StateBorders(style).slotLayers > 0;
  return { hasInner: hasInner || borderSlot, outer, borderSlot };
}

/** The list as CSS writes it (C# `ShadowSlots.Css`): the ring's slot, the outer layers, the blank ones the box's other
 * lists call for, the border's slot, then the inner layers. */
function slotsCss(slots: ShadowSlots, layers: ShadowLayer[]): string {
  const parts = [slots.hasInner ? WIDE_RING_SLOT : RING_SLOT];
  const outer = layers.filter((layer) => !layer.inner);
  parts.push(...outer.map(layerCss));
  if (slots.hasInner)
    for (let blank = outer.length; blank < slots.outer; blank++) parts.push(layerCss(blankLayer(false)));
  if (slots.borderSlot) parts.push(BORDER_SLOT);
  parts.push(...layers.filter((layer) => layer.inner).map(layerCss));
  return parts.join(', ');
}

/** The declaration of the slot at rest, for a box whose states draw inset sides, and none otherwise (C# twin). */
export function borderSlotEntry(style: BoxStyleValue): StyleEntries {
  if (!statesABorder(style)) return {};
  const borders = new StateBorders(style);
  return borders.slotLayers > 0 ? { [BORDER_INSET_VARIABLE]: borderSlotValue(borders) } : {};
}

/** What the border's slot holds under `state`, or at rest where there is none (C# `SlotValue`). */
export function borderSlotValue(borders: StateBorders, state?: Border): string {
  return borders.slot(state).map((layer) => layerCss(layer ?? blankLayer(true))).join(', ');
}

/** A list of shadows as a box-shadow value, the first on top, `none` for a list with none (C# `TokenCss.Shadows`). */
export function shadowsValue(shadows: readonly ShadowSpecValue[]): string {
  const layers = shadows.filter((spec) => !isNoShadow(spec)).map((spec) =>
    layerCss({ ...spec, inner: !!spec.inner, color: tokenValue(spec.color) }),
  );
  return layers.length > 0 ? layers.join(', ') : 'none';
}

/**
 * The C# `ShadowList`: the ring's slot, then the outer layers and the inner ones, each the box's own before its
 * elevation's, a shadow with nothing to draw left out. Both producers write the same string, because the class a
 * declaration hashes to is how hydration recognises the server's markup.
 */
export function shadowList(style: BoxStyleValue): string | undefined {
  // Most boxes have no shadow and no state that draws one, and every box asks (C# twin).
  const bare = (style.elevation ?? 0) <= 0 && !(style.shadows && style.shadows.length > 0);
  if (bare && !statesABorder(style)) return undefined;
  const layers = shadowLayers(style.elevation ?? 0, style.shadows);
  // The focus ring's slot leads the list (the C# twin), so a focused control keeps its shadows.
  const slots = slotsOf(style);
  return layers.length > 0 || slots.borderSlot ? slotsCss(slots, layers) : undefined;
}

/**
 * The C# `StateShadowList`: the list while a state is active, or undefined when the state changes no
 * shadow and the base's stands. CSS replaces box-shadow whole, so a state that changes one part
 * writes every part again; its own shadows replace the base's. The ring's slot alone
 * when nothing is left to draw (#504, #508). What a state's border draws with a shadow is not here: it is the
 * border's slot, a custom property the list reads (#712).
 */
function stateShadowList(style: BoxStyleValue, diff: StyleDiffValue): string | undefined {
  if (diff.elevation == null && diff.shadows == null) return undefined;
  const layers = shadowLayers(diff.elevation ?? style.elevation ?? 0, diff.shadows ?? style.shadows);
  return slotsCss(slotsOf(style), layers);
}

/** A StyleDiff's set members, written over the given entries — what a simulated state does. */
export function applyDiff(
  entries: Record<string, string | undefined>,
  diff: StyleDiffValue,
  style: BoxStyleValue,
): void {
  Object.assign(entries, diffEntries(diff, style));
}

/** `over`'s members laid over `under`'s, each one it sets replacing the other's (C# `LaidOver`, #1769). */
export function laidOver(under: StyleDiffValue, over: StyleDiffValue): StyleDiffValue {
  const laid: Record<string, unknown> = { ...under };
  for (const [member, value] of Object.entries(over)) if (value !== undefined && value !== null) laid[member] = value;
  return laid as StyleDiffValue;
}

/** The letter of the custom properties a state's varying image reads (C# `VariantsOf`): one per state, since two
 * states can apply at once. */
export function variantsOf(pseudo: string): string {
  switch (pseudo) {
    case CONTROL_FOCUS:
      return 'f';
    case CONTROL_PRESSED:
      return 'a';
    case HEADER_SCROLLED:
      return 'c';
    default:
      return pseudo.startsWith(NODE_POPULATED) ? 'p' : 'h';
  }
}

/** The four declarations a type is, on a box whose states change the one it hands down (C# `TypeDeclarations`, #3010). */
export function typeEntries(type: TypeStyleValue): StyleEntries {
  return {
    'font-size': fontSize(type),
    'line-height': lineHeight(type),
    'font-weight': String(cssFontWeight(type.weight)),
    'letter-spacing': letterSpacing(type),
    // A face or a slant the type names; one it leaves unnamed stays what it is under the state (C# twin).
    ...(isWellFormedFace(type.family?.name)
      ? { 'font-family': faceStack(type.family!.name, type.mono === true) }
      : type.mono === true
        ? { 'font-family': MONO_STACK }
        : {}),
    ...(type.italic === true ? { 'font-style': 'italic' } : {}),
  };
}

/** Whether a state of the box changes the type it hands down (C# `StyleDiff.ChangesType`, #3010). */
export function changesType(style: BoxStyleValue): boolean {
  return (style.hover?.type ?? style.focus?.type ?? style.pressed?.type ?? style.scrolled?.type ?? style.populated?.type) != null;
}

/** C# `TokenCss.TypeTransition`: the type's four properties where the spec names the geometry, else nothing. */
export function typeTransition(spec: TransitionSpecValue): string | undefined {
  return (spec.channels ?? 0) & StyleChannels.size
    ? ['font-size', 'line-height', 'letter-spacing', 'font-weight'].map((property) => `${property} ${timingOf(spec)}`).join(', ')
    : undefined;
}

/** C# `TokenCss.CutoutTransition`: the entry for a gap's progress, under the geometry channel (#3011). */
export function cutoutTransition(spec: TransitionSpecValue): string | undefined {
  return (spec.channels ?? 0) & StyleChannels.size ? `--eq-cut-p ${timingOf(spec)}` : undefined;
}

/**
 * The declarations of a family, as the classes it hashes them to, after the element's own (C# `AppendDiff`, spec S5).
 * `inks` where the element says no colour at rest: a foreground among them is then handed to a section below through the
 * cascade ({@link handsItsInk}).
 */
export function appendEntries(node: HtmlNode, pseudo: string, entries: Record<string, string | undefined>, inks = false): void {
  const classes = atomizePseudo(pseudo, inks ? handsItsInk(entries) : entries);
  if (classes) {
    const existing = node.attributes['class'];
    node.attributes['class'] = existing ? `${existing} ${classes}` : classes;
  }
}

/** `entries`, and beside a foreground among them the variable a section below reads it by (C# `InkVariable`, #2310). */
export function handsItsInk(entries: Record<string, string | undefined>): Record<string, string | undefined> {
  return entries['color'] === undefined ? entries : { ...entries, [INK_VARIABLE]: INHERITED_INK };
}

/** The C# `DiffDeclarations`: the declarations a state's diff carries over the base it changes, in
 * the same order — one builder, so the pseudo path and the simulated path cannot drift apart. */
export function diffEntries(diff: StyleDiffValue, style: BoxStyleValue, variants = 's'): Record<string, string | undefined> {
  const entries: Record<string, string | undefined> = {};
  if (diff.foreground) entries['color'] = tokenValue(diff.foreground);
  // The type the box hands down while the state is active (#3010): the texts under it inherit it.
  if (diff.type) Object.assign(entries, typeEntries(diff.type));
  // The state's border in place of the box's, in the room the resting one keeps (C# `StateBorders`, #712).
  const borders = new StateBorders(style);
  const cut = statesCutout(style);
  const stateWidths = !cut && diff.border != null ? borders.widthsUnder(diff.border) : null;
  // A cut-out box's border is its custom properties, at rest and in every state that states one (C# twin).
  if (diff.border != null) Object.assign(entries, cut ? cutoutDeclarations(diff.border) : borders.entries(diff.border));
  // A box whose states draw inset sides: every state that states a border writes the slot, blank where it needs none, so
  // that the later of two states holds it, and a state of shadows alone leaves it as it is (C# twin).
  if (!cut && diff.border != null && borders.slotLayers > 0) entries[BORDER_INSET_VARIABLE] = borderSlotValue(borders, diff.border);
  const shadows = stateShadowList(style, diff);
  if (shadows !== undefined) entries['box-shadow'] = shadows;
  if (diff.opacity != null) entries['opacity'] = num(diff.opacity);
  // A state's fill replaces the base's whole: CSS replaces each background property on its own, so every list it
  // writes is written again for the state's layers (C# twin, #2528).
  if (diff.background) {
    const bordered = drawsBorder(style) || (stateWidths !== null && draws(stateWidths));
    Object.assign(entries, replacingEntries(diff.background, [style.background, ...stateFills(style)], bordered, variants));
  } else if (stateWidths !== null && draws(stateWidths) && !drawsBorder(style)) {
    // A border only the state draws: the resting gradient runs under it, as under one the box always has (C# twin).
    const origins = listed(backgrounds(style.background, true).layers, 'origin');
    if (origins !== undefined) entries['background-origin'] = origins;
  }
  if (diff.backdropBlur != null) {
    const filter = diff.backdropBlur > 0 ? `blur(${px(diff.backdropBlur)})` : 'none';
    entries['backdrop-filter'] = filter;
    entries['-webkit-backdrop-filter'] = filter;
  }
  // An identity transform is "none": it is how a state undoes the base's transform.
  if (diff.transform) entries['transform'] = transformValue(diff.transform) ?? 'none';
  const corners = new StateCorners(style).of(diff);
  if (corners) {
    entries['border-radius'] = radiusValue(corners);
    // A cut-out box's line has the box's corners, which a state changes with no word of the line (C# twin, #3011).
    if (cut) Object.assign(entries, cutoutCorners(corners));
  }
  // The box's own rectangle, centred in its slot (#2569): a state's side needs both of the box's stated (C# twin).
  if (diff.width != null) entries['width'] = overItsSlot(diff.width, style.width!.value);
  if (diff.height != null) entries['height'] = overItsSlot(diff.height, style.height!.value);
  return entries;
}

/** One layer of a box's CSS background: its entry in each `background-*` list (C# `BackgroundLayer`). */
interface BackgroundLayer {
  image: string;
  size?: string;
  repeat?: string;
  position?: string;
  origin?: string;
  clip?: string;
  attachment?: string;
}

/** CSS's own initial value of each list, which a list padded for another layer repeats. */
const LAYER_DEFAULTS = {
  size: 'auto',
  repeat: 'repeat',
  position: '0% 0%',
  origin: 'padding-box',
  clip: 'border-box',
  attachment: 'scroll',
} as const;

/** The legs an image may vary by, in the order its variants chain (C# `BrushLayers.Legs`). */
const LEGS: readonly (readonly [dark: boolean, more: boolean])[] = [
  [false, false],
  [false, true],
  [true, false],
  [true, true],
];

/** A token's leg, as the C# `ColorToken.Resolve` picks it. */
function tokenLeg(token: ColorTokenValue, dark: boolean, more: boolean): ColorValue {
  return dark ? (more ? token.moreDark : token.dark) : more ? token.moreLight : token.light;
}

/** A fraction as the C# `TokenCss.Percent` writes it from a float: `(fraction * 100).ToString("0.##")`. */
function floatPercent(fraction: number): string {
  return `${floatText(Math.fround(Math.fround(fraction) * 100), 2)}%`;
}

/**
 * The C# `BrushLayers.Varying`: the layer's image directly when it is the same in every mode and
 * contrast; otherwise one custom property per variant, valid only while the theme's toggles on
 * `:root` select it, read through nested fallbacks — the palette's own decision picks the artwork.
 */
function varyingImage(
  index: number,
  prefix: string,
  image: (dark: boolean, more: boolean) => string,
  variants: Record<string, string>,
): string {
  const images = LEGS.map(([dark, more]) => image(dark, more));
  const byMode = images[0] !== images[2] || images[1] !== images[3];
  const byContrast = images[0] !== images[1] || images[2] !== images[3];
  if (!byMode && !byContrast) return images[0];
  const names: string[] = [];
  LEGS.forEach(([dark, more], leg) => {
    if ((!byMode && dark) || (!byContrast && more)) return;
    const name = `--eq-${prefix}${index}-${byMode ? (dark ? 'd' : 'l') : ''}${byContrast ? (more ? 'm' : 's') : ''}`;
    const toggles =
      (byMode ? `var(--eq-on-${dark ? 'dark' : 'light'}) ` : '') + (byContrast ? `var(--eq-on-${more ? 'more' : 'std'}) ` : '');
    variants[name] = toggles + images[leg];
    names.push(name);
  });
  let chain = `var(${names[names.length - 1]})`;
  for (let i = names.length - 2; i >= 0; i--) chain = `var(${names[i]}, ${chain})`;
  return chain;
}

function boxArea(area: BoxAreaValue | undefined, standard: BoxAreaValue): string {
  switch (area ?? standard) {
    case 'border':
      return 'border-box';
    case 'content':
      return 'content-box';
    default:
      return 'padding-box';
  }
}

function tileRepeat(repeat: TileRepeatValue | undefined): string {
  switch (repeat ?? 'repeat') {
    case 'once':
      return 'no-repeat';
    case 'spaced':
      return 'space';
    case 'fitted':
      return 'round';
    default:
      return 'repeat';
  }
}

function tileLength(length: TileLengthValue): string {
  return length.isAuto ? 'auto' : length.isFraction ? floatPercent(length.value) : px(length.value);
}

function tilePosition(anchor: number, offset: number): string {
  if (offset === 0) return floatPercent(anchor);
  return offset > 0
    ? `calc(${floatPercent(anchor)} + ${px(offset)})`
    : `calc(${floatPercent(anchor)} - ${px(-offset)})`;
}

/** The C# `BrushLayers.Tile`: the entries a drawing tile and an image tile share. */
function tileLayer(pattern: DrawingPattern | ImagePattern, image: string): BackgroundLayer {
  const fit = pattern.fit;
  const anchor = pattern.anchor ?? { x: 0, y: 0 };
  const offset = pattern.offset ?? { x: 0, y: 0 };
  const across = tileRepeat(pattern.horizontalRepeat);
  const down = tileRepeat(pattern.verticalRepeat);
  return {
    image,
    size:
      fit === 'contain' ? 'contain'
        : fit === 'cover' ? 'cover'
          : fit === 'stretch' ? '100% 100%'
            : `${tileLength(pattern.width)} ${tileLength(pattern.height)}`,
    repeat: across === down ? across : `${across} ${down}`,
    position: `${tilePosition(anchor.x, offset.x)} ${tilePosition(anchor.y, offset.y)}`,
    origin: boxArea(pattern.area, 'padding'),
    clip: boxArea(pattern.clipTo, 'border'),
    attachment: pattern.attachment === 'window' ? 'fixed' : 'scroll',
  };
}

/** A fill as the lowering reads it: a brush, a bare token being the solid C#'s conversion made. */
type Fill = Brush | ColorTokenValue;

/** A brush that paints by itself: every kind but the layered one. */
type PaintedBrush = SolidBrush | LinearGradient | RadialGradient | GridPattern | DrawingPattern | ImagePattern;

/** The colour of a fill of one colour, or undefined for any other (C#'s `is SolidBrush`). */
export function solidColor(fill: Fill): ColorTokenValue | undefined {
  if (!('brushKind' in fill)) return fill;
  return fill.brushKind === 'solid' ? (fill as SolidBrush).color : undefined;
}

/** A fill's layers in the order they are painted: a layered brush's own, or the brush itself. */
function fillLayers(fill: Fill): readonly PaintedBrush[] {
  if (!('brushKind' in fill)) return [{ brushKind: 'solid', color: fill } as unknown as SolidBrush];
  return (fill.brushKind === 'layered' ? (fill as LayeredBrush).layers : [fill]) as PaintedBrush[];
}

/** A linear gradient's line as CSS names it (C# `BrushLayers.Toward`): a side or a corner, or an angle. */
function toward(line: GradientLine): string {
  switch (line.kind) {
    case 'angle':
      return `${num(line.degrees)}deg`;
    case 'between':
      if (line.start.y === line.end.y) return line.end.x > line.start.x ? 'to right' : 'to left';
      return line.end.y > line.start.y ? 'to bottom' : 'to top';
    case 'direction':
      return SIDES[line.direction];
    default:
      return assertNever(line.kind, 'gradient line kind');
  }
}

const SIDES = {
  toRight: 'to right',
  toBottom: 'to bottom',
  toBottomRight: 'to bottom right',
  toBottomLeft: 'to bottom left',
  toLeft: 'to left',
  toTop: 'to top',
  toTopRight: 'to top right',
  toTopLeft: 'to top left',
} as const;

/**
 * A fraction as a gradient's numbers take it, to four decimals (C# `OpacityGradientCss.Percent`): the float product
 * the C# writes, since the double product of two floats is exact and `num` narrows it to the float, one rounding.
 */
export function gradientFraction(fraction: number): string {
  return `${num(Math.fround(fraction) * 100)}%`;
}

/** A gradient's stops as written (C# `BrushLayers.Stops`), one stop written twice. */
function writtenStops(stops: readonly GradientStop[]): string {
  const written = stops.map((stop) =>
    stop.offset == null ? tokenValue(stop.color) : `${tokenValue(stop.color)} ${gradientFraction(stop.offset)}`);
  if (written.length === 1) written.push(written[0]);
  return written.join(', ');
}

/** The stops of a line between two points on one axis, placed on the side the line runs toward (C# `AlongAxis`). */
function alongAxis(gradient: LinearGradient): string {
  const line = gradient.line;
  const horizontal = line.start.y === line.end.y;
  let [start, end] = horizontal ? [line.start.x, line.end.x] : [line.start.y, line.end.y];
  if (end < start) [start, end] = [Math.fround(1 - start), Math.fround(1 - end)];
  const length = Math.fround(end - start);
  const written = gradient.resolved.map((stop) =>
    `${tokenValue(stop.color)} ${gradientFraction(Math.fround(start + Math.fround(stop.offset! * length)))}`);
  if (written.length === 1) written.push(written[0]);
  return written.join(', ');
}

/** A line between two points on a diagonal, as an SVG image with no size of its own (C# `BrushLayers.Picture`). */
function gradientPicture(gradient: LinearGradient, dark: boolean, more: boolean): string {
  const line = gradient.line;
  const stops = gradient.resolved;
  const first = Math.min(0, stops[0].offset!);
  const last = Math.max(1, stops[stops.length - 1].offset!);
  const span = last - first;
  const at = (from: number, to: number, offset: number): string => `${num((from + Math.fround(to - from) * offset) * 100)}%`;
  let svg = '<svg xmlns="http://www.w3.org/2000/svg"><linearGradient id="g" gradientUnits="userSpaceOnUse"'
    + ` x1="${at(line.start.x, line.end.x, first)}" y1="${at(line.start.y, line.end.y, first)}"`
    + ` x2="${at(line.start.x, line.end.x, last)}" y2="${at(line.start.y, line.end.y, last)}">`;
  for (const [offset, color] of straight(stops, dark, more)) {
    svg += `<stop offset="${num((offset - first) / span)}" stop-color="${hex({ ...color, a: 255 })}"`;
    if (color.a !== 255) svg += ` stop-opacity="${num(color.a / 255)}"`;
    svg += '/>';
  }
  svg += '</linearGradient><rect width="100%" height="100%" fill="url(#g)"/></svg>';
  return cssUrl(`data:image/svg+xml,${dataUrlText(svg)}`);
}

type Point2 = readonly [offset: number, color: ColorValue];

/** The points a straight mix draws the premultiplied one with, within half a level (C# `BrushLayers.Straight`). */
function straight(stops: readonly GradientStop[], dark: boolean, more: boolean): Point2[] {
  const points: Point2[] = [];
  const same = (a: ColorValue, b: ColorValue): boolean => a.r === b.r && a.g === b.g && a.b === b.b && a.a === b.a;
  for (let i = 0; i + 1 < stops.length; i++) {
    let from = tokenLeg(stops[i].color, dark, more);
    let to = tokenLeg(stops[i + 1].color, dark, more);
    if (from.a === 0 && to.a > 0) from = { ...to, a: 0 };
    if (to.a === 0 && from.a > 0) to = { ...from, a: 0 };
    const [a, b] = [stops[i].offset!, stops[i + 1].offset!];
    const previous = points[points.length - 1];
    if (!previous || previous[0] !== a || !same(previous[1], from)) points.push([a, from]);
    if (from.a !== to.a && !same({ ...from, a: 0 }, { ...to, a: 0 })) halve(points, a, b, from, to, 0, 1, 6);
    points.push([b, to]);
  }
  if (points.length === 0) {
    const only = tokenLeg(stops[0].color, dark, more);
    points.push([stops[0].offset!, only], [stops[0].offset!, only]);
  }
  return points;
}

/** The C# `BrushLayers.Halve`. */
function halve(points: Point2[], a: number, b: number, from: ColorValue, to: ColorValue, t0: number, t1: number, depth: number): void {
  const middle = (t0 + t1) / 2;
  const low = premultiplied(from, to, t0);
  const high = premultiplied(from, to, t1);
  const exact = premultiplied(from, to, middle);
  const close = (l: number, h: number, e: number): boolean => Math.abs((l + h) / 2 - e) <= 0.5;
  if (depth === 0 || (close(low.r, high.r, exact.r) && close(low.g, high.g, exact.g) && close(low.b, high.b, exact.b))) return;
  halve(points, a, b, from, to, t0, middle, depth - 1);
  points.push([a + (b - a) * middle, exact]);
  halve(points, a, b, from, to, middle, t1, depth - 1);
}

/** The C# `BrushLayers.Premultiplied`. */
function premultiplied(from: ColorValue, to: ColorValue, t: number): ColorValue {
  const fromAlpha = from.a / 255;
  const toAlpha = to.a / 255;
  const alpha = fromAlpha + (toAlpha - fromAlpha) * t;
  const byteAlpha = Math.floor(from.a + (to.a - from.a) * t + 0.5);
  if (alpha <= 0) return { r: 0, g: 0, b: 0, a: byteAlpha };
  const channel = (a: number, b: number): number =>
    Math.min(Math.max(Math.floor((a * fromAlpha + (b * toAlpha - a * fromAlpha) * t) / alpha + 0.5), 0), 255);
  return { r: channel(from.r, to.r), g: channel(from.g, to.g), b: channel(from.b, to.b), a: byteAlpha };
}

/** A gradient's layer (C# `BrushLayers.Gradient`): laid in its area, a border box under a box that draws a border. */
function gradientLayer(gradient: LinearGradient | RadialGradient, image: string, bordered: boolean): BackgroundLayer {
  const area = gradient.area ?? 'border';
  return {
    image,
    origin: area === 'border' ? (bordered ? 'border-box' : LAYER_DEFAULTS.origin) : boxArea(area, 'border'),
    clip: boxArea(gradient.clipTo, 'border'),
  };
}

/**
 * The C# `BrushLayers` visitor: each kind's layers, switched on `brushKind` and ended by an exhaustive check, so a
 * kind added to the set fails the type check until it is drawn here. A layered brush is its layers (`fillLayers`),
 * which `backgrounds` writes the last first.
 */
function brushLayers(
  brush: PaintedBrush,
  index: number,
  variants: Record<string, string>,
  prefix: string,
  bordered: boolean,
): BackgroundLayer[] {
  switch (brush.brushKind) {
    case 'solid': {
      return [{ image: colorImage(tokenValue(brush.color)), clip: boxArea(brush.clipTo, 'border') }];
    }
    case 'linear': {
      const line = brush.line;
      if (line.kind === 'between' && line.start.x !== line.end.x && line.start.y !== line.end.y) {
        const picture = varyingImage(index, prefix, (dark, more) => gradientPicture(brush, dark, more), variants);
        return [{ ...gradientLayer(brush, picture, bordered), size: '100% 100%' }];
      }
      const written = line.kind === 'between' ? alongAxis(brush) : writtenStops(brush.stops);
      return [gradientLayer(brush, `linear-gradient(${toward(line)}, ${written})`, bordered)];
    }
    case 'radial':
      return [gradientLayer(brush,
        `radial-gradient(${gradientExtentName(brush.extent)} at ${gradientFraction(brush.center.x)} ${gradientFraction(brush.center.y)}, ${writtenStops(brush.stops)})`,
        bordered)];
    case 'grid': {
      const color = tokenValue(brush.color);
      const line = px(brush.lineWidth);
      const cell = px(brush.cell);
      return ['to right', 'to bottom'].map((direction) => ({
        image: `linear-gradient(${direction}, ${color} ${line}, transparent ${line})`,
        size: `${cell} ${cell}`,
        origin: boxArea(brush.area, 'padding'),
        clip: boxArea(brush.clipTo, 'border'),
        attachment: brush.attachment === 'window' ? 'fixed' : 'scroll',
      }));
    }
    case 'drawing': {
      const tint = brush.tint ?? sectionInEffect().colors.textPrimary;
      const inherits = drawingInherits(brush.artwork as unknown as VectorDrawingValue);
      const opacity = brush.opacity ?? 1;
      const documents = new Map<string, string>();
      const image = (dark: boolean, more: boolean): string => {
        const color = inherits ? tokenLeg(tint, dark, more) : { r: 0, g: 0, b: 0, a: 0 };
        const key = hex(color);
        let url = documents.get(key);
        if (url === undefined) {
          url = cssUrl(svgDataUrl(tileArtwork(brush.artwork as unknown as VectorDrawingValue, opacity, color)));
          documents.set(key, url);
        }
        return url;
      };
      return [tileLayer(brush, varyingImage(index, prefix, image, variants))];
    }
    case 'image':
      return [
        tileLayer(
          brush,
          varyingImage(index, prefix, (dark) => cssUrl(dark && brush.darkSource ? brush.darkSource : brush.source), variants),
        ),
      ];
    default:
      return assertNever(brush);
  }
}

/** The extent of a radial gradient, as CSS names it, a fill's and a mask's (C# `OpacityGradientCss.Extent`). */
export function gradientExtentName(extent: RadialExtent): string {
  switch (extent.kind) {
    case 'fraction':
      return `${gradientFraction(extent.x)} ${gradientFraction(extent.y)}`;
    case 'dp':
      return `${px(extent.x)} ${px(extent.y)}`;
    case 'closestSide':
      return 'closest-side';
    case 'farthestSide':
      return 'farthest-side';
    case 'closestCorner':
      return 'closest-corner';
    case 'farthestCorner':
      return 'farthest-corner';
    case 'closestSideCircle':
      return 'circle closest-side';
    case 'farthestSideCircle':
      return 'circle farthest-side';
    case 'closestCornerCircle':
      return 'circle closest-corner';
    case 'farthestCornerCircle':
      return 'circle farthest-corner';
    default:
      return assertNever(extent.kind, 'radial extent kind');
  }
}

/** A fill laid out as CSS backgrounds (C# `BackgroundLayers`). */
interface Backgrounds {
  readonly color?: string;
  readonly colorClip: string;
  /** The bottom colour where it is written as an image, clipped otherwise than the layer above it. */
  readonly imageColor?: string;
  readonly layers: BackgroundLayer[];
  readonly variants: Record<string, string>;
  readonly sized: boolean;
}

function backgrounds(fill: Fill | null | undefined, bordered: boolean, prefix = 'p'): Backgrounds {
  const variants: Record<string, string> = {};
  if (fill == null) return { colorClip: LAYER_DEFAULTS.clip, layers: [], variants, sized: false };
  const brushes = fillLayers(fill);
  let color: string | undefined;
  let colorClip: string = LAYER_DEFAULTS.clip;
  let first = 0;
  const bottom = brushes[0];
  if (bottom.brushKind === 'solid' && (brushes.length === 1 || boxArea(brushes[1].clipTo, 'border') === boxArea(bottom.clipTo, 'border'))) {
    color = tokenValue(bottom.color);
    colorClip = boxArea(bottom.clipTo, 'border');
    first = 1;
  }
  const imageColor = first === 0 && bottom.brushKind === 'solid' ? tokenValue(bottom.color) : undefined;
  const layers: BackgroundLayer[] = [];
  let index = brushes.slice(first).filter((brush) => brush.brushKind !== 'solid').length;
  for (let i = brushes.length - 1; i >= first; i--) {
    if (brushes[i].brushKind !== 'solid') index--;
    layers.push(...brushLayers(brushes[i], index, variants, prefix, bordered));
  }
  const patterned = brushes.some((brush) => brush.brushKind === 'grid' || brush.brushKind === 'drawing' || brush.brushKind === 'image');
  const sized = patterned || layers.some((layer) => (layer.size ?? LAYER_DEFAULTS.size) !== LAYER_DEFAULTS.size);
  return { color, colorClip, imageColor, layers, variants, sized };
}

function every(layers: readonly BackgroundLayer[], entry: keyof typeof LAYER_DEFAULTS): string {
  return layers.map((layer) => layer[entry] ?? LAYER_DEFAULTS[entry]).join(', ');
}

/** A list written only when one of its entries is not CSS's default, and then in full. */
function listed(layers: readonly BackgroundLayer[], entry: keyof typeof LAYER_DEFAULTS): string | undefined {
  return layers.some((layer) => (layer[entry] ?? LAYER_DEFAULTS[entry]) !== LAYER_DEFAULTS[entry]) ? every(layers, entry) : undefined;
}

function clipList(laid: Backgrounds): string | undefined {
  if (laid.layers.length === 0) return laid.colorClip !== LAYER_DEFAULTS.clip ? laid.colorClip : undefined;
  return listed(laid.layers, 'clip');
}

/**
 * Mirror of the C# `BackgroundLayers.WriteInto`: the bottom colour, then every list, and the custom properties of an
 * image that varies.
 */
export function backgroundEntries(fill: Fill | null | undefined, bordered = false): Record<string, string | undefined> {
  const laid = backgrounds(fill, bordered);
  const layers = laid.layers;
  const clips = clipList(laid);
  return {
    'background-color': laid.color,
    'background-image': layers.length === 0 ? undefined : layers.map((layer) => layer.image).join(', '),
    'background-size': laid.sized ? every(layers, 'size') : undefined,
    'background-position': listed(layers, 'position'),
    'background-repeat': listed(layers, 'repeat'),
    'background-origin': listed(layers, 'origin'),
    '-webkit-background-clip': clips,
    'background-clip': clips,
    'background-attachment': listed(layers, 'attachment'),
    ...laid.variants,
  };
}

/** A colour as an image, which is how a layer of one colour stacks above another (C# `BrushLayers.ColorImage`). */
function colorImage(color: string): string {
  return `linear-gradient(${color}, ${color})`;
}

/**
 * Mirror of the C# `BackgroundLayers.Blending`: `blend` of the fill's bottom colour, written where that colour is, the
 * `background-color` or the bottom image of a colour clipped otherwise than the layer above it.
 */
export function blendedFill(fill: Fill | null | undefined, blend: (from: string) => string): Record<string, string> {
  const laid = backgrounds(fill, false);
  if (laid.imageColor === undefined) return { 'background-color': blend(laid.color ?? 'transparent') };
  const above = laid.layers.slice(0, -1).map((layer) => layer.image);
  return { 'background-image': [...above, colorImage(blend(laid.imageColor))].join(', ') };
}

/** The fill each state of a box states, or nothing where it states none (C# `StateFills`). */
export function stateFills(style: BoxStyleValue): (Fill | null | undefined)[] {
  return [style.hover, style.focus, style.pressed, style.scrolled, style.populated].map((state) => state?.background);
}

/**
 * Mirror of the C# `BackgroundLayers.Replacing`: what a state writes so its fill replaces the box's others. A fill with
 * no image layer clears an image only where one of the others has one, and writes a clip only where it or one of them
 * states one.
 */
function replacingEntries(
  fill: Fill,
  others: readonly (Fill | null | undefined)[],
  bordered: boolean,
  variants: string,
): Record<string, string | undefined> {
  const laid = backgrounds(fill, bordered, variants);
  const layers = laid.layers;
  const entries: Record<string, string | undefined> = {
    'background-color': laid.color ?? 'transparent',
    ...laid.variants,
  };
  if (layers.length === 0) {
    const drawn = others.map((other) => backgrounds(other, bordered));
    if (drawn.some((other) => other.layers.length > 0)) entries['background-image'] = 'none';
    if (laid.colorClip !== LAYER_DEFAULTS.clip || drawn.some((other) => clipList(other) !== undefined)) {
      entries['-webkit-background-clip'] = laid.colorClip;
      entries['background-clip'] = laid.colorClip;
    }
    return entries;
  }
  entries['background-image'] = layers.map((layer) => layer.image).join(', ');
  entries['background-size'] = every(layers, 'size');
  entries['background-repeat'] = every(layers, 'repeat');
  entries['background-position'] = every(layers, 'position');
  entries['background-origin'] = every(layers, 'origin');
  entries['-webkit-background-clip'] = every(layers, 'clip');
  entries['background-clip'] = every(layers, 'clip');
  entries['background-attachment'] = every(layers, 'attachment');
  return entries;
}

const draws = (widths: EdgeInsetsValue): boolean =>
  widths.start !== 0 || widths.top !== 0 || widths.end !== 0 || widths.bottom !== 0;

/** Whether the box draws a CSS border, under which CSS starts a gradient again (C# `DrawsBorder`): an outline is none. */
export function drawsBorder(style: BoxStyleValue): boolean {
  return draws(new CssBorder(style.border ?? NO_BORDER).widths);
}

/** The chord's wire form — the C# WebRealizer.ChordId twin (fixed modifier order). */
export function chordId(chord: KeyChordValue | undefined): string {
  if (!chord) return '';
  const modifiers = chord.modifiers ?? 0;
  const parts: string[] = [];
  if (modifiers & 4) parts.push('command');
  if (modifiers & 8) parts.push('control');
  if (modifiers & 2) parts.push('alt');
  if (modifiers & 1) parts.push('shift');
  parts.push((chord.key ?? '').toLowerCase());
  return parts.join('+');
}

/**
 * The C# `SimulatedState` flags, by value — a [Flags] enum crosses as its number.
 */
export const SIMULATED_HOVERED = 1;

export const SIMULATED_PRESSED = 2;

export const SIMULATED_FOCUSED = 4;

function isZeroInsets(insets: EdgeInsetsValue): boolean {
  return insets.start === 0 && insets.top === 0 && insets.end === 0 && insets.bottom === 0;
}

export function isZeroRadii(radii: CornerRadiiValue): boolean {
  return (
    radii.topLeft === 0 && radii.topRight === 0 && radii.bottomRight === 0 && radii.bottomLeft === 0
  );
}

/** The text control `node` holds, an `input` or a `textarea`, or null (C# twin: `TextControlIn`). */
export function textControlOf(node: HtmlNode): HtmlNode | null {
  if (node.tag === 'input' || node.tag === 'textarea') return node;
  for (const child of node.children) {
    const found = textControlOf(child);
    if (found) return found;
  }
  return null;
}

/** The class of everything drawn that is no text: an icon, a drawing, a canvas that listens to nothing, a picture, a
 * spinner, a camera's preview. The theme's stylesheet gives it the pointer (#2871); the C# twin is `WebLoweringVisitor.Ink`. */
export const INK = 'eq-ink';

/** The class every pressable carries, enabled or not, whose rule in the theme's stylesheet neutralizes the
 * user agent's button (#2283); the C# twin is `WebLoweringVisitor.PressableReset`. */
export const PRESSABLE_RESET = 'eq-press';

/** The class of a press that holds one control and nothing else, whose rule makes it as wide as that control (#2763); the
 * C# twin is `WebLoweringVisitor.PressableAround`. */
export const PRESSABLE_AROUND = 'eq-press-around';

/**
 * The one control a pressable's content IS (C# twin: `ControlAtRoot`, #2319): the element another pressable lowers to at
 * the content's root, through boxes that only hold it, which Photon reads as that pressable. A `<button>`, or the span
 * of a pressable that yielded to a control of its own, whatever role it states beside the class every pressable
 * carries; never a tree item, nor a link or a drawing's input shape, which are no pressable: a link would navigate as
 * well, and a shape's keyboard runs its own press alone. Only an enabled one: a disabled span swallows no click, so a
 * control a reader hears as disabled would still run the press around it. Null when the content says anything besides
 * that control, text of its own or a name, or holds more than one thing.
 */
export function controlAtRoot(node: HtmlNode): HtmlNode | null {
  let at: HtmlNode | undefined = node;
  while (at) {
    if (at.tag === 'button' || yieldedPressable(at)) return enabled(at) ? at : null;
    if (at.tag === 'a' || at.textContent || at.attributes['role'] || at.attributes['aria-label'] || at.attributes['aria-labelledby'])
      return null;
    if (at.children.length !== 1) return null;
    at = at.children[0];
  }
  return null;
}

/** The span a pressable lowers to when it yields to a control inside it, whatever role it states but a tree item's
 * (C# twin: `YieldedPressable`, #2319). */
function yieldedPressable(node: HtmlNode): boolean {
  const role = node.attributes['role'];
  return (
    node.tag === 'span' &&
    role !== undefined &&
    role !== 'treeitem' &&
    (node.attributes['class'] ?? '').split(' ').includes(PRESSABLE_RESET)
  );
}

/** Whether a control takes a press: neither a disabled button nor a span that says it is disabled (C# twin). */
function enabled(node: HtmlNode): boolean {
  return !('disabled' in node.attributes) && node.attributes['aria-disabled'] !== 'true';
}

/** The control a pressable around it lent its name and its state to (#2319): the anchor's own control when the anchor
 * is a pressable that wraps one and took no role, the element the keyboard is in and a reader hears. */
export function lentControlOf(anchor: HtmlNode): HtmlNode | null {
  if (anchor.tag !== 'span' || anchor.attributes['role'] || anchor.children.length !== 1) return null;
  if (!(anchor.attributes['class'] ?? '').split(' ').includes('eq-pressable')) return null;
  return controlAtRoot(anchor.children[0]);
}

/** The element an anchored node's lowering made the combobox, its trigger's (C# twin: `ComboboxIn`, #2061). */
export function comboboxOf(node: HtmlNode): HtmlNode | null {
  if (node.attributes['role'] === 'combobox') return node;
  for (const child of node.children) {
    const found = comboboxOf(child);
    if (found) return found;
  }
  return null;
}
