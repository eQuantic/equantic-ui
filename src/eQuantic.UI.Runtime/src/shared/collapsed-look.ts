/**
 * A box's `collapsed` look as the declarations that draw it (C# `CollapsedLook`, #1558).
 *
 * The look a box blends into as the header around it collapses, written so the BROWSER blends it: each member the diff
 * names is a declaration of the box's own that interpolates, from the box's RESTING value, on the one number the
 * collapsing header publishes, `--eq-collapse` (0 to 1, written by the runtime's per-frame pass beside the one that
 * marks a header scrolled). Nothing is built again and nothing is scrubbed: these are ordinary rules, so a control's
 * hover, focus and press on the same member still win by their weight.
 *
 * - a number or a length is `calc(from + (to - from) * var(--eq-collapse, 0))`;
 * - a colour is `color-mix(in srgb, to <fraction>%, from)`, which blends premultiplied, as Photon does;
 * - a transform is its components, translate then rotate then scale, as the web already lowers them;
 * - a shadow list is paired by position and padded with transparent shadows of no size, as CSS pads two it
 *   interpolates, the focus ring's slot leading both.
 *
 * It starts at the RESTING value and not at the header's scrolled one, because the lowering cannot know whether the
 * scrolled rule applies: Photon does the same, so the two agree. A member the diff does not name is not written, and a
 * member a SIMULATED state sets is the state's: the state is already written into the resting declarations and a real
 * one beats the collapse member by member.
 *
 * The C# twin writes the same strings, because the class a declaration hashes to is how hydration recognises the
 * server's markup. A module under the lowering, as the families are: it imports the style assembly and no family.
 */

import { num, tokenValue } from './css-values';
import { blendedFill, px, RING_SLOT, solidColor, transformValue } from './lowering/styles';
import type { BoxStyleValue, CornerRadiiValue, ShadowSpecValue, StyleDiffValue, TransformValue } from './nodes';
import { getPhotonTheme } from './photon-context';
import { StateCorners } from './state-corners';
import { CornerRadii, NO_COLOR } from './value-types';

/** The header's published fraction; 0 where no collapsing header publishes one, which is the resting look. */
const FRACTION = 'var(--eq-collapse, 0)';

/** The members of a diff that interpolate and write a declaration. A gradient does not, and a border width moves layout. */
interface Members {
  readonly background?: StyleDiffValue['background'];
  readonly foreground?: StyleDiffValue['foreground'];
  readonly borderColor?: StyleDiffValue['borderColor'];
  readonly elevation?: StyleDiffValue['elevation'];
  readonly shadows?: StyleDiffValue['shadows'];
  readonly opacity?: StyleDiffValue['opacity'];
  readonly backdropBlur?: StyleDiffValue['backdropBlur'];
  readonly transform?: StyleDiffValue['transform'];
  readonly cornerRadius?: StyleDiffValue['cornerRadius'];
}

/** One layer of a shadow list, its colour already CSS. The inset one is the highlight's: no spread. */
interface Layer {
  readonly inset: boolean;
  readonly offsetY: number;
  readonly blur: number;
  readonly spread: number;
  readonly color: string;
}

/** The CSS properties a collapsed look writes, which the box's own transition leaves out. */
export function collapsedProperties(collapsed: StyleDiffValue): Set<string> {
  const properties = new Set<string>();
  if (collapsed.background) properties.add('background-color');
  if (collapsed.foreground) properties.add('color');
  if (collapsed.borderColor) properties.add('border-color');
  if (collapsed.elevation != null || collapsed.shadows != null) properties.add('box-shadow');
  if (collapsed.opacity != null) properties.add('opacity');
  if (collapsed.backdropBlur != null) properties.add('backdrop-filter');
  if (collapsed.transform) properties.add('transform');
  if (collapsed.cornerRadius != null) properties.add('border-radius');
  return properties;
}

/** How a blend that starts from the inherited colour ends. */
const INHERITED = ', currentcolor)';

/**
 * `color`, the colour a collapsed look wrote, starting from `ink` where it started from the one the box inherits (C#
 * `CollapsedLook.From`). A section's own root says its ink at rest (#2310), and there `currentcolor` is the colour from
 * outside the section, at every fraction of the header.
 */
export function collapsedFrom(color: string, ink: string): string {
  return color.endsWith(INHERITED) ? `${color.slice(0, -INHERITED.length)}, ${ink})` : color;
}

/**
 * The declarations of a collapsed look, in the order `diffEntries` writes a state's. `shown` are the diffs of the
 * states a picture shows (a simulated hover, focus, press): a member one of them sets is left to it, and the two
 * members of a box's shadow, its elevation and its shadows, are one declaration and leave together.
 */
export function collapsedDeclarations(
  style: BoxStyleValue,
  collapsed: StyleDiffValue,
  shown: readonly StyleDiffValue[],
): Record<string, string | undefined> {
  const taken = (member: keyof StyleDiffValue): boolean => shown.some((state) => state[member] != null);
  const shadowTaken = taken('elevation') || taken('shadows');
  const named: Members = {
    background: taken('background') ? undefined : collapsed.background,
    foreground: taken('foreground') ? undefined : collapsed.foreground,
    borderColor: taken('borderColor') ? undefined : collapsed.borderColor,
    elevation: shadowTaken ? undefined : collapsed.elevation,
    shadows: shadowTaken ? undefined : collapsed.shadows,
    opacity: taken('opacity') ? undefined : collapsed.opacity,
    backdropBlur: taken('backdropBlur') ? undefined : collapsed.backdropBlur,
    transform: taken('transform') ? undefined : collapsed.transform,
    cornerRadius: taken('cornerRadius') ? undefined : collapsed.cornerRadius,
  };

  const entries: Record<string, string | undefined> = {};
  // A collapsed look's fill is one colour, blended where the resting fill's own colour is (C# twin).
  if (named.background && solidColor(named.background)) {
    const to = tokenValue(solidColor(named.background)!);
    Object.assign(entries, blendedFill(style.background, (from) => mix(to, from)));
  }
  // No foreground of its own is the one the box inherits, which only `currentcolor` can name.
  if (named.foreground) {
    entries['color'] = mix(tokenValue(named.foreground), style.foreground ? tokenValue(style.foreground) : 'currentcolor');
  }
  if (named.borderColor) {
    // The border's colour is the one a box that draws a border says; one that draws none has only the text's.
    const resting = style.borderWidth && style.borderWidth > 0
      ? tokenValue(style.borderColor ?? NO_COLOR)
      : 'currentcolor';
    entries['border-color'] = mix(tokenValue(named.borderColor), resting);
  }
  if (named.elevation != null || named.shadows != null) {
    const list = shadowBlend(style, named);
    if (list !== undefined) entries['box-shadow'] = list;
  }
  if (named.opacity != null) {
    const resting = style.opacity != null && style.opacity < 1 ? style.opacity : 1;
    entries['opacity'] = blend(resting, named.opacity, '', num);
  }
  if (named.backdropBlur != null) {
    const resting = style.backdropBlur && style.backdropBlur > 0 ? style.backdropBlur : 0;
    const filter =
      resting === named.backdropBlur
        ? resting > 0 ? `blur(${px(resting)})` : 'none'
        : `blur(${blend(resting, named.backdropBlur, 'px', px)})`;
    entries['backdrop-filter'] = filter;
    entries['-webkit-backdrop-filter'] = filter;
  }
  if (named.transform) entries['transform'] = transformBlend(style.transform, named.transform);
  if (named.cornerRadius != null) {
    const corners = new StateCorners(style);
    entries['border-radius'] = cornerBlend(corners.resting ?? new CornerRadii(), corners.of(collapsed)!);
  }
  return entries;
}

/** C# `CornerBlend`: each corner on its way from the box's own to the collapsed one, one value where the four travel
 * alike, in CSS's order (#2569). */
function cornerBlend(from: CornerRadiiValue, to: CornerRadiiValue): string {
  const [topLeft, topRight, bottomRight, bottomLeft] = (['topLeft', 'topRight', 'bottomRight', 'bottomLeft'] as const).map(
    (corner) => blend(from[corner], to[corner], 'px', px),
  );
  return topLeft === topRight && topRight === bottomRight && bottomRight === bottomLeft
    ? topLeft
    : `${topLeft} ${topRight} ${bottomRight} ${bottomLeft}`;
}


/** `from + (to - from) * fraction`: one calc, or the value itself where the two agree and nothing moves. */
function blend(from: number, to: number, unit: string, constant: (value: number) => string): string {
  return from === to ? constant(to) : `calc(${term(from, to, unit)})`;
}

/** The terms of a blend, to sit inside a calc: the resting value and the way it travels. */
function term(from: number, to: number, unit: string): string {
  return `${num(from)}${unit} + ${num(Math.fround(to - from))}${unit} * ${FRACTION}`;
}

/** A colour on its way from `from` to `to`: sRGB, premultiplied, the fraction of the header as the percentage. */
function mix(to: string, from: string): string {
  return to === from ? to : `color-mix(in srgb, ${to} calc(${FRACTION} * 100%), ${from})`;
}

/** The components of a transform, neutral where it is absent. */
interface Components {
  readonly x: number;
  readonly y: number;
  readonly fractionX: number;
  readonly fractionY: number;
  readonly rotation: number;
  readonly scaleX: number;
  readonly scaleY: number;
}

function componentsOf(transform: TransformValue | null | undefined): Components {
  return {
    x: transform?.translateX ?? 0,
    y: transform?.translateY ?? 0,
    fractionX: transform?.translateFractionX ?? 0,
    fractionY: transform?.translateFractionY ?? 0,
    rotation: transform?.rotationDegrees ?? 0,
    scaleX: transform?.scaleX ?? 1,
    scaleY: transform?.scaleY ?? 1,
  };
}

/**
 * The transform from the box's own to the collapsed one, component by component, in the one order the web lowers
 * them (translate, rotate, scale): a component neither side has is left out, and a transform the two share is
 * written as the resting one is. An identity one is `none`, which is how a state undoes the base's transform.
 */
function transformBlend(resting: TransformValue | null | undefined, collapsed: TransformValue): string {
  const from = componentsOf(resting);
  const to = componentsOf(collapsed);
  if (Object.keys(from).every((key) => from[key as keyof Components] === to[key as keyof Components]))
    return transformValue(collapsed) ?? 'none';

  const parts: string[] = [];
  if (from.x !== 0 || from.y !== 0 || from.fractionX !== 0 || from.fractionY !== 0
    || to.x !== 0 || to.y !== 0 || to.fractionX !== 0 || to.fractionY !== 0)
    parts.push(`translate(${axis(from.x, to.x, from.fractionX, to.fractionX)}, ${axis(from.y, to.y, from.fractionY, to.fractionY)})`);
  if (from.rotation !== 0 || to.rotation !== 0)
    parts.push(`rotate(${blend(from.rotation, to.rotation, 'deg', (value) => `${num(value)}deg`)})`);
  if (from.scaleX !== 1 || from.scaleY !== 1 || to.scaleX !== 1 || to.scaleY !== 1)
    parts.push(`scale(${blend(from.scaleX, to.scaleX, '', num)}, ${blend(from.scaleY, to.scaleY, '', num)})`);
  return parts.length > 0 ? parts.join(' ') : 'none';
}

/**
 * One axis of a translation: units, a percentage of the box's own size (CSS reads a translate percentage against the
 * element itself, which is what a fraction means), or their sum; each part travelling when its two ends differ.
 */
function axis(fromUnits: number, toUnits: number, fromFraction: number, toFraction: number): string {
  if (fromFraction === 0 && toFraction === 0) return blend(fromUnits, toUnits, 'px', px);
  const fromPercent = Math.fround(fromFraction * 100);
  const toPercent = Math.fround(toFraction * 100);
  const percent = (value: number): string => `${num(value)}%`;
  if (fromUnits === 0 && toUnits === 0) return blend(fromPercent, toPercent, '%', percent);
  if (fromUnits === toUnits && fromPercent === toPercent) return `calc(${percent(toPercent)} + ${px(toUnits)})`;
  const units = fromUnits === toUnits ? px(toUnits) : term(fromUnits, toUnits, 'px');
  const fraction = fromPercent === toPercent ? percent(toPercent) : term(fromPercent, toPercent, '%');
  return `calc(${units} + ${fraction})`;
}

/** The layers of a box's shadow, in the order its `box-shadow` is written: the C# `ShadowLayer.Of`. */
function layersOf(
  elevation: number,
  shadow: ShadowSpecValue | null | undefined,
  shadows: readonly ShadowSpecValue[] | null | undefined,
  inset: BoxStyleValue['insetHighlight'],
): Layer[] {
  const layers: Layer[] = [];
  const add = (spec: ShadowSpecValue): void => {
    if (spec.blur === 0 && spec.offsetY === 0 && spec.spread === 0) return;
    layers.push({ inset: false, offsetY: spec.offsetY, blur: spec.blur, spread: spec.spread, color: tokenValue(spec.color) });
  };
  if (elevation > 0) {
    const depth = getPhotonTheme().elevation(elevation);
    if (depth) add(depth);
  }
  if (shadow) add(shadow);
  if (shadows) for (const entry of shadows) add(entry);
  if (inset) layers.push({ inset: true, offsetY: 1, blur: 0, spread: 0, color: tokenValue(inset) });
  return layers;
}

/**
 * The box's shadow list on its way to the collapsed one, paired by position and padded as CSS pads two lists it
 * interpolates: the shorter gets transparent shadows of no size, an inset one where the other's is. The collapsed
 * list is what the diff makes of the box's own, as a state's is (the C# `StateShadowList`). Undefined where neither
 * list has a shadow: the ring's slot alone is not a look to blend.
 */
function shadowBlend(style: BoxStyleValue, named: Members): string | undefined {
  const elevation = named.elevation ?? style.elevation ?? 0;
  const resting = layersOf(style.elevation ?? 0, style.shadow, style.shadows, style.insetHighlight);
  const collapsed =
    named.shadows != null
      ? layersOf(elevation, null, named.shadows, style.insetHighlight)
      : layersOf(elevation, style.shadow, style.shadows, style.insetHighlight);
  const count = Math.max(resting.length, collapsed.length);
  if (count === 0) return undefined;

  const nothing = (like: Layer): Layer => ({ inset: like.inset, offsetY: 0, blur: 0, spread: 0, color: 'transparent' });
  const parts: string[] = [RING_SLOT];
  for (let index = 0; index < count; index++) {
    const to = collapsed[index] ?? nothing(resting[index]);
    const from = resting[index] ?? nothing(to);
    const y = blend(from.offsetY, to.offsetY, 'px', px);
    const blur = blend(from.blur, to.blur, 'px', px);
    const color = mix(to.color, from.color);
    parts.push(
      to.inset
        ? `inset 0 ${y} ${blur} ${color}`
        : `0 ${y} ${blur} ${blend(from.spread, to.spread, 'px', px)} ${color}`,
    );
  }
  return parts.join(', ');
}
