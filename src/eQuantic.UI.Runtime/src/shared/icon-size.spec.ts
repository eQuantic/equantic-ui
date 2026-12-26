/**
 * An icon is drawn at the size its language states (#2571): the twins of `Icon`, `Spinner` and `ContentStyle` take any
 * finite size above zero and refuse what is no size, with the exception the C# side refuses it with
 * (`VocabularyRefusalConformanceTests` compares the two whole).
 */

import { describe, expect, it } from 'vitest';
import type { HtmlNode } from '../core/types';
import { thrownType } from '../utils/test-thrown-type';
import { ContentStyle } from './content-style';
import { lowerVisualNode } from './lowering';
import { effectiveStyle } from './style-atomizer';
import { ambientLoweringContext } from './photon-context';
import type { VisualNodeValue } from './nodes';
import { Icon, IconGlyph, Spinner } from './vocabulary';

const lower = (node: unknown): HtmlNode =>
  lowerVisualNode(node as VisualNodeValue, ambientLoweringContext());
const glyph = () => IconGlyph.fromIcons('search');

describe('an icon takes any size above zero', () => {
  for (const size of [11, 18, 22.5, 40]) {
    it(`draws an icon and a spinner of ${size}`, () => {
      for (const node of [new Icon(glyph(), size), new Spinner(size)]) {
        const style = effectiveStyle(lower(node));
        expect(style).toContain(`width: ${size}px`);
        expect(style).toContain(`height: ${size}px`);
      }
    });
  }

  it('takes it as a box’s icon size', () => {
    expect(new ContentStyle({ iconSize: 18 }).iconSize).toBe(18);
  });

  for (const size of [0, -1, Number.NaN, Number.POSITIVE_INFINITY]) {
    it(`refuses ${size} on the icon, the spinner and the box’s look`, () => {
      for (const build of [
        () => new Icon(glyph(), size),
        () => new Spinner(size),
        () => new ContentStyle({ iconSize: size }),
      ]) {
        expect(thrownType(build)).toBe('System.ArgumentOutOfRangeException');
        expect(build).toThrow("An icon's size is a finite number of dp above zero.");
      }
    });
  }
});
