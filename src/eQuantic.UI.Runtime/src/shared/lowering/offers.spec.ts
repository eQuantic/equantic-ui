import { describe, expect, it } from 'vitest';
import '../runtime-exports'; // registers the element engine, as a page's boot does
import type { HtmlNode } from '../../core/types';
import { spaceScaleOf } from '../photon-context';
import { photonTheme } from '../design-system.generated';
import { effectiveStyle } from '../style-atomizer';
import { Space } from '../value-types';
import { Positioned, Text } from '../vocabulary';
import { lowerOffers } from './offers';

/**
 * A note is written where it stands as CSS, and raised over the page by the same place in dp (`surface-rooms.ts`): a step of
 * the theme's scale is its variable in the one and its dp in the other (#2468).
 */
describe('where a note of a surface stands', () => {
  it('is the scale\'s variable in its style, and the scale\'s dp in what raises it', () => {
    const element = (tag: string): HtmlNode => ({ tag, attributes: {}, events: {}, children: [] });
    const surface = element('div');
    const note = new Positioned(new Text('a note'), 10, null, null, new Space('s4', 1));

    const places = lowerOffers({ notes: [note] } as never, surface, element('textarea'), { textPrimary: photonTheme.textPrimary }, 'r', 'x');

    const dp = spaceScaleOf(photonTheme).resolve(new Space('s4', 1));
    expect(dp).toBeGreaterThan(0);
    expect(places).toEqual([{ x: dp, y: 10 }]);
    expect(effectiveStyle(surface.children[0])).toContain('left: var(--eq-space-s4)');
  });
});
