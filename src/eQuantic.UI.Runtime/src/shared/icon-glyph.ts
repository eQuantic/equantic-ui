/**
 * C# `IconGlyph` and `CuratedIcons`, a module of their own: a theme's slot carries a glyph (#814), and the slot readers
 * are loaded by the design system while the vocabulary is still loading, so a glyph may import nothing of it.
 */
import { hashesByValue } from '../utils/hash';
import { iconPaths, iconsMatchingTextDirection } from './icons.generated';

/**
 * C# twin of `CuratedIcons` (Primitives): the curated glyph set behind the `Icons` enum. An enum
 * member lowers to its camelCase name, so resolving one is a lookup in the generated catalogue.
 */
export const CuratedIcons = {
  resolve(glyph: string): IconGlyph {
    return new IconGlyph(glyph, iconPaths[glyph] ?? '', 'fill', '0 0 24 24', 2, false, iconsMatchingTextDirection.has(glyph));
  },
};

/** Mirror of the C# `IconGlyph` record: target-neutral glyph data (write-once icon packs). */
export class IconGlyph {
  name: string;
  path: string;
  style: string;
  viewBox: string;
  strokeWidth: number;
  /** The fill's rule: even-odd where true, nonzero otherwise, as SVG's `fill-rule` (#1210). */
  evenOdd: boolean;
  /** C# `IconGlyph.MatchTextDirection` (Flutter's `IconData.matchTextDirection`): drawn mirrored where
   * its element reads right to left. */
  matchTextDirection: boolean;

  constructor(
    name: string,
    path: string,
    style = 'fill',
    viewBox = '0 0 24 24',
    strokeWidth = 2,
    evenOdd = false,
    matchTextDirection = false,
  ) {
    this.name = name;
    this.path = path;
    this.style = style;
    this.viewBox = viewBox;
    this.strokeWidth = strokeWidth;
    this.evenOdd = evenOdd;
    this.matchTextDirection = matchTextDirection;
  }

  /** C# `implicit operator IconGlyph(Icons glyph)` — a curated glyph IS a glyph. eqc calls this
   * wherever the conversion applies (`Icon(Icons.Search)`), so every twin receives an `IconGlyph`
   * and no constructor has to guess what a string was meant to be. */
  static fromIcons(glyph: string): IconGlyph {
    return CuratedIcons.resolve(glyph);
  }
}

hashesByValue(IconGlyph);
