/**
 * Twin of the C# `ReferenceTones` (#989, 7d): the tones a formula's references are drawn in when a theme names none,
 * each a hue of the theme's data series with only its lightness moved, in OKLCH, until the 8-bit colour reads at 4.5:1
 * against the cell. The browser derives them as Photon does, because a `Theme` section built in the browser carries no
 * list a server resolved and the same theme must draw the same tones on both targets.
 *
 * The arithmetic is the C#'s step for step (`Primitives/Color.cs` and `Primitives/Theme/ReferenceTones.cs`), down to the
 * order of the operations and the banker's rounding of a channel to 8 bits, so every leg of every tone is the same
 * byte. `reference-tones.spec.ts` holds it to the fixture the C# derivation wrote, over the shipped themes and a sweep
 * of hues (`ReferenceTonesTwinTests`).
 */

import { round as dotnetRound } from '../utils/dotnet-math';
import type { ColorValue } from './nodes';
import { ColorToken } from './value-types';

interface Oklab {
  l: number;
  a: number;
  b: number;
}

/** A derivation's question and its answer: the hues are a copy, so a list the caller changes later cannot change it. `used`
 * is when it last answered, which decides the one a full cache gives up. */
interface Derived {
  hues: readonly ColorToken[];
  surface: ColorToken;
  tones: readonly ColorToken[];
  used: number;
}

/** How many derivations are kept (C# `ReferenceTones.Kept`): a page's sheets stand under a few themes. */
const Kept = 8;

/** The derivations kept. Every build of a sheet's views asks for the tones of the same series over the same surface, and a
 * theme whose series is built anew for each question, or two sheets under two themes, would otherwise walk the lightness
 * again in every frame. */
let kept: readonly Derived[] = [];

/** The count of answers given, which stamps each one's use. */
let clock = 0;

/** The contrast a reference's text reaches against its cell: WCAG 2's AA for body text. */
const MinimumTextContrast = 4.5;

/** The relative luminance above which a surface reads dark text (C# `DarkTextAbove`). */
const DarkTextAbove = 0.18;

/** How far the lightness moves at each step of the walk (C# `LightnessStep`). */
const LightnessStep = 0.001;

function linear(channel: number): number {
  const c = channel / 255;
  return c <= 0.04045 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4);
}

/** A linear channel as an 8-bit sRGB one, clamped into the gamut: `Math.Round` is the banker's one, as in C#. */
function byte(value: number): number {
  const c = Math.min(Math.max(value, 0), 1);
  const encoded = c <= 0.0031308 ? 12.92 * c : 1.055 * Math.pow(c, 1 / 2.4) - 0.055;
  return dotnetRound(encoded * 255);
}

function relativeLuminance(color: ColorValue): number {
  return 0.2126 * linear(color.r) + 0.7152 * linear(color.g) + 0.0722 * linear(color.b);
}

/** WCAG 2's contrast ratio between two colours as painted (alpha ignored), from 1 to 21. */
function contrastWith(color: ColorValue, other: ColorValue): number {
  const mine = relativeLuminance(color);
  const theirs = relativeLuminance(other);
  return (Math.max(mine, theirs) + 0.05) / (Math.min(mine, theirs) + 0.05);
}

function oklab(color: ColorValue): Oklab {
  const r = linear(color.r);
  const g = linear(color.g);
  const b = linear(color.b);
  const l = Math.cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
  const m = Math.cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
  const s = Math.cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
  return {
    l: 0.2104542553 * l + 0.793617785 * m - 0.0040720468 * s,
    a: 1.9779984951 * l - 2.428592205 * m + 0.4505937099 * s,
    b: 0.0259040371 * l + 0.7827717662 * m - 0.808675766 * s,
  };
}

/** The linear sRGB channels of an OKLab colour, unclamped: a channel outside 0..1 is outside the gamut. */
function linearOf(lightness: number, a: number, b: number): [number, number, number] {
  let l = lightness + 0.3963377774 * a + 0.2158037573 * b;
  let m = lightness - 0.1055613458 * a - 0.0638541728 * b;
  let s = lightness - 0.0894841775 * a - 1.291485548 * b;
  l = l * l * l;
  m = m * m * m;
  s = s * s * s;
  return [
    4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s,
    -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s,
    -0.0041960863 * l - 0.7034186147 * m + 1.707614701 * s,
  ];
}

function inGamut(lightness: number, chroma: number, angle: number): boolean {
  const slack = 1e-7;
  const [r, g, b] = linearOf(lightness, chroma * Math.cos(angle), chroma * Math.sin(angle));
  return r >= -slack && r <= 1 + slack && g >= -slack && g <= 1 + slack && b >= -slack && b <= 1 + slack;
}

/**
 * The colour at OKLCH `lightness`, its OKLCH hue kept and its chroma its own, or the largest sRGB holds at that
 * lightness where its own leaves the gamut, written in 8 bits, its alpha kept.
 */
function withOklchLightness(color: ColorValue, lightness: number): ColorValue {
  const { a, b } = oklab(color);
  let chroma = Math.sqrt(a * a + b * b);
  const angle = Math.atan2(b, a);
  if (!inGamut(lightness, chroma, angle)) {
    // The largest chroma inside the gamut, halved toward it: forty halvings leave less than a trillionth.
    let inside = 0;
    let outside = chroma;
    for (let i = 0; i < 40; i++) {
      const middle = (inside + outside) / 2;
      if (inGamut(lightness, middle, angle)) inside = middle;
      else outside = middle;
    }
    chroma = inside;
  }
  const [red, green, blue] = linearOf(lightness, chroma * Math.cos(angle), chroma * Math.sin(angle));
  return { r: byte(red), g: byte(green), b: byte(blue), a: color.a };
}

/** The tone of one leg: `hue` when it reads against `surface`, else the first lightness walked from its own that does. */
function tone(hue: ColorValue, surface: ColorValue): ColorValue {
  if (contrastWith(hue, surface) >= MinimumTextContrast) return hue;
  const step = relativeLuminance(surface) > DarkTextAbove ? -LightnessStep : LightnessStep;
  for (let lightness = oklab(hue).l; lightness >= 0 && lightness <= 1; lightness += step) {
    const walked = withOklchLightness(hue, lightness);
    if (contrastWith(walked, surface) >= MinimumTextContrast) return walked;
  }
  return step < 0 ? { r: 0, g: 0, b: 0, a: hue.a } : { r: 255, g: 255, b: 255, a: hue.a };
}

function sameColor(a: ColorValue, b: ColorValue): boolean {
  return a.r === b.r && a.g === b.g && a.b === b.b && a.a === b.a;
}

function sameToken(a: ColorToken, b: ColorToken): boolean {
  return (
    sameColor(a.light, b.light) &&
    sameColor(a.dark, b.dark) &&
    sameColor(a.moreLight, b.moreLight) &&
    sameColor(a.moreDark, b.moreDark) &&
    sameColor(a.mediumLight, b.mediumLight) &&
    sameColor(a.mediumDark, b.mediumDark)
  );
}

/** Whether a kept derivation answers this question: the same surface and the same hues, by value. */
function answers(known: Derived, hues: readonly ColorToken[], surface: ColorToken): boolean {
  if (known.hues.length !== hues.length || !sameToken(known.surface, surface)) return false;
  for (let i = 0; i < hues.length; i++) if (!sameToken(known.hues[i], hues[i])) return false;
  return true;
}

export class ReferenceTones {
  /** The contrast a reference's text reaches against its cell: WCAG 2's AA for body text. */
  static readonly minimumTextContrast = MinimumTextContrast;

  /**
   * A tone for each of `hues`, in their order, each leg (light, dark, and the two at each of `ContrastLevel.More` and `ContrastLevel.Medium`) derived
   * against the same leg of `surface`.
   */
  static derive(hues: readonly ColorToken[], surface: ColorToken): readonly ColorToken[] {
    for (const known of kept)
      if (answers(known, hues, surface)) {
        known.used = ++clock;
        return known.tones;
      }
    const tones = hues.map((hue) =>
      ColorToken.fromLegs(
        tone(hue.light, surface.light),
        tone(hue.dark, surface.dark),
        tone(hue.moreLight, surface.moreLight),
        tone(hue.moreDark, surface.moreDark),
        tone(hue.mediumLight, surface.mediumLight),
        tone(hue.mediumDark, surface.mediumDark),
      ),
    );
    const derived: Derived = { hues: [...hues], surface, tones, used: ++clock };
    // A full cache gives up the derivation that answered longest ago.
    const dropped = kept.length < Kept ? null : kept.reduce((oldest, known) => (known.used < oldest.used ? known : oldest));
    kept = [...kept.filter((known) => known !== dropped), derived];
    return tones;
  }
}
