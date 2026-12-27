/**
 * The style assembly the families share: lengths, borders, radii, padding, sizes, the value formatters, shadows, the
 * state diffs and the background layers, in the C# `HtmlStyle.ToCssString` property order. It imports no family.
 */

import { assertNever } from '../../utils/assert-never';
import type { HtmlNode } from '../../core/types';
import { floatText, hex, motionTime, num, px, tokenValue } from '../css-values';
import { cssUrl, drawingInherits, svgDataUrl, tileArtwork } from '../tile-artwork';
import { getPhotonTheme } from '../photon-context';
import { NO_COLOR, Space, StyleChannels } from '../value-types';
import { atomizeEntries, atomizePseudo } from '../style-atomizer';
import type { BoxStyleValue, ColorTokenValue, ColorValue, CornerRadiiValue, CurveValue, DrawingPatternValue, EdgeInsetsValue, ImagePatternValue, KeyChordValue, LinearGradientValue, PatternValue, RadialGradientValue, ShadowSpecValue, SizeValueValue, SpaceLike, StyleDiffValue, TileLengthValue, TransformValue, TransitionSpecValue } from '../nodes';
import type { BoxAreaValue, TileRepeatValue } from '../enums.generated';
import { spaceVariable } from '../space-steps';
import { Curve, Motion } from '../design-system.generated';

// ---- token → CSS value formatting (mirrors C# TokenCss) ------------------------------------------

/**
 * The C# `BorderSides` flags, by value: Top 1, End 2, Bottom 4, Start 8, All 15. They cross as
 * numbers because that is what a [Flags] enum transpiles to, and both sides read the same bits.
 */
export const BORDER_ALL = 15;

export function sidesAreAll(style: { borderSides?: number }): boolean {
  return (style.borderSides ?? BORDER_ALL) === BORDER_ALL;
}

export function partialBorder(style: { borderWidth?: number; borderSides?: number }): boolean {
  const sides = style.borderSides ?? BORDER_ALL;
  return (style.borderWidth ?? 0) > 0 && sides !== BORDER_ALL && sides !== 0;
}

/**
 * Whether a box draws its start or its end and not both (C# `DrawsOneInlineSide`): then its widths are
 * `border-block-width` and `border-inline-width`, which mirror under `rtl`, and otherwise the physical
 * `border-width`, which reads the same either way (#1568). End is bit 2 and Start bit 8.
 */
function drawsOneInlineSide(sides: number): boolean {
  return ((sides & 8) !== 0) !== ((sides & 2) !== 0);
}

/** One side's width: the box's, or 0 where it draws none. */
function sideWidth(width: number, sides: number, bit: number): string {
  return (sides & bit) !== 0 ? px(width) : '0';
}

/** `border-width` in CSS's own order — top, right, bottom, left — from the logical sides, for a box
 * whose start and end draw alike. */
function sideWidths(width: number, sides: number): string {
  return `${sideWidth(width, sides, 1)} ${sideWidth(width, sides, 2)} ${sideWidth(width, sides, 4)} ${sideWidth(width, sides, 8)}`;
}

/** The two sides of one axis as a logical shorthand writes them (C# `TokenCss.Pair`): one length when equal. */
function pair(first: string, second: string): string {
  return first === second ? first : `${first} ${second}`;
}

/** A partial border's widths in the shape that mirrors (C# twin: the base's three width members and
 * `DiffDeclarations`): the physical shorthand, or the block and inline pairs when one inline side draws alone. */
export function borderWidthEntries(width: number, sides: number): Record<string, string> {
  return drawsOneInlineSide(sides)
    ? {
        'border-block-width': pair(sideWidth(width, sides, 1), sideWidth(width, sides, 4)),
        'border-inline-width': pair(sideWidth(width, sides, 8), sideWidth(width, sides, 2)),
      }
    : { 'border-width': sideWidths(width, sides) };
}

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
export function spaceValue(distance: SpaceLike): string {
  const space = Space.from(distance);
  if (space.isLiteral || space.value === 0) return px(space.value);
  const step = `var(${spaceVariable(space.step)})`;
  return space.value === 1 ? step : `calc(${step} * ${num(space.value)})`;
}

/**
 * A distance less a fixed extent, as a collapsing header pins at (C# `TokenCss.SpaceLess`): px where the distance is a
 * number of dp, `calc(var(--eq-space-s4) - 144px)` where it is a step, whose dp only the cascade knows.
 */
export function spaceLess(distance: SpaceLike, extent: number): string {
  const space = Space.from(distance);
  return space.isLiteral || space.value === 0
    ? px(Math.fround(space.value - extent))
    : `calc(${spaceValue(space)} - ${px(extent)})`;
}

/** A layout's one gap where it is above none (C#: `Gap.Value > 0`), or the two of an axis pair where they differ. */
export function gapValue(first: SpaceLike, second: SpaceLike = first): string | undefined {
  const [run, main] = [Space.from(first), Space.from(second)];
  if (!run.equals(main)) return `${spaceValue(run)} ${spaceValue(main)}`;
  return main.value > 0 ? spaceValue(main) : undefined;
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
  if (!insets) return {};
  const [start, top, end, bottom] = [insets.start, insets.top, insets.end, insets.bottom].map((side) => Space.from(side));
  if ([start, top, end, bottom].every((side) => side.isLiteral && side.value === 0)) return {};
  if (start.equals(end)) {
    return { padding: `${spaceValue(top)} ${spaceValue(end)} ${spaceValue(bottom)} ${spaceValue(start)}` };
  }
  return {
    'padding-block': pair(spaceValue(top), spaceValue(bottom)),
    'padding-inline': pair(spaceValue(start), spaceValue(end)),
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

export function element(tag: string, style: StyleEntries, children: HtmlNode[] = []): HtmlNode {
  return {
    tag,
    attributes: atomicAttrs(style),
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

/** Mirror of C# TokenCss.Gradient: linear-gradient with light-dark() stops; a `via` midpoint
 * lands as the third stop at its percentage position. */
export function gradientValue(gradient: LinearGradientValue): string {
  const direction =
    gradient.direction === 'toBottom'
      ? 'to bottom'
      : gradient.direction === 'toBottomRight'
        ? 'to bottom right'
        : gradient.direction === 'toBottomLeft'
          ? 'to bottom left'
          : 'to right';
  const via = gradient.via
    ? ` ${tokenValue(gradient.via)} ${num((gradient.viaPosition ?? 0.5) * 100)}%,`
    : '';
  return `linear-gradient(${direction}, ${tokenValue(gradient.from)},${via} ${tokenValue(gradient.to)})`;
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
  const timing =
    `${motionTime(spec.durationMs ?? Motion.baseMs)} ${bezier(spec.easing)}` +
    (spec.delayMs && spec.delayMs > 0 ? ` ${motionTime(spec.delayMs)}` : '');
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
  if (channels & StyleChannels.size) properties.push('width', 'height', 'max-width', 'max-height');
  // Without `left`'s properties (C# `TransitionExcept`): the members a box's collapsed look writes follow the scroll
  // exactly, so they stay out of its transition or each frame's value would glide behind the finger (#1558).
  return properties
    .filter((property) => !left?.has(property))
    .map((property) => `${property} ${timing}`)
    .join(', ');
}

/** The C# MotionTransition twin: the transition list of a layer kept mounted while closed. `visibility` rides it on the
 * way OUT alone, where it flips at the fade's end, which is what parks a closed layer outside hit-testing and the focus
 * order without any JS. An opening layer is visible at once, so the browser takes the focus of what is in it (#2913). */
export function motionTransition(motion: TransitionSpecValue, withTransform: boolean, open: boolean): string {
  const timing = `${motionTime(motion.durationMs ?? Motion.baseMs)} ${bezier(motion.easing)}`;
  const list = withTransform ? `opacity ${timing}, transform ${timing}` : `opacity ${timing}`;
  return open ? list : `${list}, visibility ${timing}`;
}

/** Mirror of C# TokenCss.Glow: the elliptical spotlight as a CSS radial-gradient(). */
function glowValue(glow: RadialGradientValue): string {
  return (
    `radial-gradient(${px(glow.radiusX)} ${px(glow.radiusY)} at ` +
    `${num(glow.centerX * 100)}% ${num(glow.centerY * 100)}%, ` +
    `${tokenValue(glow.from)}, ${tokenValue(glow.to)})`
  );
}

/** Fraction → CSS percentage, mirroring C# TokenCss.Percent ("0.##": -0.35 → "-35%"). */
export function pct(fraction: number): string {
  return `${parseFloat((fraction * 100).toFixed(2))}%`;
}

/** One edge of a positioned box: a point, a fraction of the containing box, or both (C# TokenCss.Edge twin). */
export function edge(point: SpaceLike | null | undefined, fraction: number | null | undefined): string | undefined {
  if (point == null && fraction == null) return undefined;
  const at = Space.from(point);
  if (fraction == null) return spaceValue(at);
  if (at.value === 0) return pct(fraction);
  return `calc(${pct(fraction)} ${at.value < 0 ? '-' : '+'} ${spaceValue(at.value < 0 ? at.negate() : at)})`;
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

/** One shadow in the C# `TokenCss.Shadow` spelling. */
function shadowValue(spec: ShadowSpecValue): string {
  return `0 ${px(spec.offsetY)} ${px(spec.blur)} ${px(spec.spread)} ${tokenValue(spec.color)}`;
}

/** The C# `ShadowSpec.IsNone`: no offset, no blur, no spread, so nothing to draw. */
function isNoShadow(spec: ShadowSpecValue): boolean {
  return spec.blur === 0 && spec.offsetY === 0 && spec.spread === 0;
}

/**
 * The C# `ShadowList`: the elevation's shadow, the custom shadow, the custom list, then the inset
 * highlight, in that order, skipping a shadow with nothing to draw. Both producers write the same
 * string, because the class a declaration hashes to is how hydration recognises the server's markup.
 */
export function shadowList(
  elevation: number,
  shadow: ShadowSpecValue | null | undefined,
  shadows: ShadowSpecValue[] | null | undefined,
  inset: ColorTokenValue | null | undefined,
): string | undefined {
  // Most boxes have no shadow at all, and every box asks (C# twin).
  if (elevation <= 0 && !shadow && !(shadows && shadows.length > 0) && !inset) return undefined;
  const parts: string[] = [];
  if (elevation > 0) {
    const spec = getPhotonTheme().elevation(elevation);
    if (spec && !isNoShadow(spec)) parts.push(shadowValue(spec));
  }
  if (shadow && !isNoShadow(shadow)) parts.push(shadowValue(shadow));
  if (shadows) for (const entry of shadows) if (!isNoShadow(entry)) parts.push(shadowValue(entry));
  if (inset) parts.push(`inset 0 1px 0 ${tokenValue(inset)}`);
  // The focus ring's slot leads the list (the C# twin), so a focused control keeps its shadows.
  return parts.length > 0 ? `${RING_SLOT}, ${parts.join(', ')}` : undefined;
}

/**
 * The C# `StateShadowList`: the list while a state is active, or undefined when the state changes no
 * shadow and the base's stands. CSS replaces box-shadow whole, so a state that changes one part
 * writes every part again; its custom shadows replace both of the base's. The ring's slot alone
 * when nothing is left to draw (#504, #508).
 */
function stateShadowList(style: BoxStyleValue, diff: StyleDiffValue): string | undefined {
  if (diff.elevation == null && diff.shadows == null) return undefined;
  const elevation = diff.elevation ?? style.elevation ?? 0;
  const list =
    diff.shadows != null
      ? shadowList(elevation, null, diff.shadows, style.insetHighlight)
      : shadowList(elevation, style.shadow, style.shadows, style.insetHighlight);
  return list ?? RING_SLOT;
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

/** Spec S5 mirror of the C# AppendDiff — identical declaration strings, pseudo-hashed classes. */
export function appendDiff(node: HtmlNode, pseudo: string, diff: StyleDiffValue, style: BoxStyleValue): void {
  appendEntries(node, pseudo, diffEntries(diff, style));
}

/** The declarations of a family, as the classes it hashes them to, after the element's own. */
export function appendEntries(node: HtmlNode, pseudo: string, entries: Record<string, string | undefined>): void {
  const classes = atomizePseudo(pseudo, entries);
  if (classes) {
    const existing = node.attributes['class'];
    node.attributes['class'] = existing ? `${existing} ${classes}` : classes;
  }
}

/** The C# `DiffDeclarations`: the declarations a state's diff carries over the base it changes, in
 * the same order — one builder, so the pseudo path and the simulated path cannot drift apart. */
export function diffEntries(diff: StyleDiffValue, style: BoxStyleValue): Record<string, string | undefined> {
  const entries: Record<string, string | undefined> = {};
  if (diff.background) entries['background-color'] = tokenValue(diff.background);
  if (diff.foreground) entries['color'] = tokenValue(diff.foreground);
  // The border along the edges the BASE draws, in the base's own shape (C# twin, #506): the
  // shorthand for every edge, per-side widths for some, and a width alone in the base's colour.
  if (diff.borderWidth != null) {
    // C#'s base colour is a struct that is never absent: an unset one is transparent black.
    const value = tokenValue(diff.borderColor ?? style.borderColor ?? NO_COLOR);
    if (sidesAreAll(style)) {
      entries['border'] = `${px(diff.borderWidth)} solid ${value}`;
    } else {
      Object.assign(entries, borderWidthEntries(diff.borderWidth, style.borderSides ?? BORDER_ALL));
      entries['border-style'] = 'solid';
      entries['border-color'] = value;
    }
  } else if (diff.borderColor) {
    entries['border-color'] = tokenValue(diff.borderColor);
  }
  const shadows = stateShadowList(style, diff);
  if (shadows !== undefined) entries['box-shadow'] = shadows;
  if (diff.opacity != null) entries['opacity'] = num(diff.opacity);
  // Every list, padded for the gradient's layer: CSS repeats a short list from its start, so the
  // base's lists would otherwise shift by one layer under the state (C# twin).
  if (diff.gradient) {
    for (const [name, value] of Object.entries(backgroundEntries({ ...style, gradient: diff.gradient })))
      if (value !== undefined && !name.startsWith('--')) entries[name] = value;
  }
  if (diff.backdropBlur != null) {
    const filter = diff.backdropBlur > 0 ? `blur(${px(diff.backdropBlur)})` : 'none';
    entries['backdrop-filter'] = filter;
    entries['-webkit-backdrop-filter'] = filter;
  }
  // An identity transform is "none": it is how a state undoes the base's transform.
  if (diff.transform) entries['transform'] = transformValue(diff.transform) ?? 'none';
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

/** The legs a tile's image may vary by, in the order its variants chain (C# `PatternLayers.Legs`). */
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
 * The C# `PatternLayers.Varying`: the layer's image directly when it is the same in every mode and
 * contrast; otherwise one custom property per variant, valid only while the theme's toggles on
 * `:root` select it, read through nested fallbacks — the palette's own decision picks the artwork.
 */
function varyingImage(
  index: number,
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
    const name = `--eq-p${index}-${byMode ? (dark ? 'd' : 'l') : ''}${byContrast ? (more ? 'm' : 's') : ''}`;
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

/** The C# `PatternLayers.Tile`: the entries a drawing tile and an image tile share. */
function tileLayer(pattern: DrawingPatternValue | ImagePatternValue, image: string): BackgroundLayer {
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

/**
 * The C# `PatternLayers` visitor: each kind's layers, switched on `patternKind` and ended by an
 * exhaustive check, so a kind added to the set fails the type check until it is drawn here.
 */
function patternLayers(pattern: PatternValue, index: number, variants: Record<string, string>): BackgroundLayer[] {
  switch (pattern.patternKind) {
    case 'grid': {
      const color = tokenValue(pattern.color);
      const line = px(pattern.lineWidth);
      const cell = px(pattern.cell);
      return ['to right', 'to bottom'].map((direction) => ({
        image: `linear-gradient(${direction}, ${color} ${line}, transparent ${line})`,
        size: `${cell} ${cell}`,
        origin: boxArea(pattern.area, 'padding'),
        clip: boxArea(pattern.clipTo, 'border'),
        attachment: pattern.attachment === 'window' ? 'fixed' : 'scroll',
      }));
    }
    case 'drawing': {
      const tint = pattern.tint ?? getPhotonTheme().textPrimary;
      const inherits = drawingInherits(pattern.artwork);
      const opacity = pattern.opacity ?? 1;
      const documents = new Map<string, string>();
      const image = (dark: boolean, more: boolean): string => {
        const color = inherits ? tokenLeg(tint, dark, more) : { r: 0, g: 0, b: 0, a: 0 };
        const key = hex(color);
        let url = documents.get(key);
        if (url === undefined) {
          url = cssUrl(svgDataUrl(tileArtwork(pattern.artwork, opacity, color)));
          documents.set(key, url);
        }
        return url;
      };
      return [tileLayer(pattern, varyingImage(index, image, variants))];
    }
    case 'image':
      return [
        tileLayer(
          pattern,
          varyingImage(index, (dark) => cssUrl(dark && pattern.darkSource ? pattern.darkSource : pattern.source), variants),
        ),
      ];
    default:
      return assertNever(pattern);
  }
}

/**
 * Mirror of the C# `BackgroundLayers`: every layer above the box's colour in CSS's order, the FIRST
 * on top — the gradient, the glow, then the patterns from the last to the first. Each list is
 * written only when one of its entries is not CSS's default, and then padded for every layer; the
 * size list whenever the box has a pattern. The variants of a layer that differs by mode or contrast
 * are the custom properties it returns beside the lists.
 */
export function backgroundEntries(style: BoxStyleValue): Record<string, string | undefined> {
  const layers: BackgroundLayer[] = [];
  if (style.gradient) layers.push({ image: gradientValue(style.gradient) });
  if (style.glow) layers.push({ image: glowValue(style.glow) });
  const patterns = style.patterns ?? [];
  const variants: Record<string, string> = {};
  for (let index = patterns.length - 1; index >= 0; index--) layers.push(...patternLayers(patterns[index], index, variants));
  const list = (entry: keyof typeof LAYER_DEFAULTS): string | undefined =>
    layers.some((layer) => (layer[entry] ?? LAYER_DEFAULTS[entry]) !== LAYER_DEFAULTS[entry])
      ? layers.map((layer) => layer[entry] ?? LAYER_DEFAULTS[entry]).join(', ')
      : undefined;
  const clips = list('clip');
  return {
    'background-image': layers.length === 0 ? undefined : layers.map((layer) => layer.image).join(', '),
    'background-size': patterns.length > 0 ? layers.map((layer) => layer.size ?? LAYER_DEFAULTS.size).join(', ') : undefined,
    'background-position': list('position'),
    'background-repeat': list('repeat'),
    'background-origin': list('origin'),
    '-webkit-background-clip': clips,
    'background-clip': clips,
    'background-attachment': list('attachment'),
    ...variants,
  };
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
