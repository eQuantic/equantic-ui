import { describe, expect, it } from 'vitest';
import type { HtmlNode } from '../core/types';
import { COLLAPSE_MARKER } from './markers';
import { effectiveStyle } from './style-atomizer';
import { Box, BoxStyle, Pinned } from './vocabulary';

/**
 * A header that collapses, on the client lowering (C# `Pinned.CollapseExtent`, #1558): a sticky header that
 * scrolls away by its collapse range first, so it pins `collapseExtent` above its `offset`, and says how far it
 * may collapse so the runtime can publish the fraction. The C# `ACollapsingHeaderRealizerTests` pin the same
 * literals on the realizer, and the parity fixture compares the two lowerings' class hashes.
 */
describe('a header that collapses pins above its offset', () => {
  const header = (offset: number, collapseExtent: number, float = false): HtmlNode =>
    new Pinned(new Box(new BoxStyle({ height: 200 })), offset, { collapseExtent, float }).render();

  it('by what it collapses', () => {
    const style = effectiveStyle(header(56, 144));

    expect(style).toContain('position: sticky');
    expect(style).toContain('top: -88px');
  });

  it("at the viewport's start when it collapses by its whole offset", () => {
    expect(effectiveStyle(header(0, 144))).toContain('top: -144px');
    expect(effectiveStyle(header(144, 144))).toContain('top: 0');
  });

  it('says how far it collapses, for the runtime to publish the fraction', () => {
    expect(header(0, 144).attributes[COLLAPSE_MARKER]).toBe('144');
    expect(header(0, 72.5).attributes[COLLAPSE_MARKER]).toBe('72.5');
  });

  it('pins at its offset and carries no collapse when it collapses nothing', () => {
    const lowered = header(56, 0);

    expect(effectiveStyle(lowered)).toContain('top: 56px');
    expect(lowered.attributes[COLLAPSE_MARKER]).toBeUndefined();
  });

  // A floating header is fixed to the viewport and scrolls nowhere, so it has nothing to give up.
  it('is fixed where it is when it floats, and collapses nothing', () => {
    const lowered = header(8, 144, true);

    expect(effectiveStyle(lowered)).toContain('position: fixed');
    expect(effectiveStyle(lowered)).toContain('top: 8px');
    expect(lowered.attributes[COLLAPSE_MARKER]).toBeUndefined();
  });
});
