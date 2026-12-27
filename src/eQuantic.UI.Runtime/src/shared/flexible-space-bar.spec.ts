/**
 * What the flexible space of a collapsing bar is asked for, executed through the transpiled twin (#1558; C# twin:
 * FlexibleSpaceBarTests): Flutter's defaults, what it holds, and the title scale it refuses where it is written.
 */

import { describe, expect, it } from 'vitest';
import { FlexibleSpaceBar } from './components/FlexibleSpaceBar';
import { SizeValue } from './value-types';
import { Box, BoxStyle } from './vocabulary';

describe('a flexible space, transpiled', () => {
  it("defaults to Flutter's own: a parallax background and a title one and a half times larger", () => {
    const space = new FlexibleSpaceBar();

    expect(space.background).toBeNull();
    expect(space.collapseMode).toBe('parallax');
    expect(space.expandedTitleScale).toBe(1.5);
  });

  it('holds what it was given', () => {
    const cover = new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill }));

    const space = new FlexibleSpaceBar(cover as never, 'none', 2);

    expect(space.background).toBe(cover);
    expect(space.collapseMode).toBe('none');
    expect(space.expandedTitleScale).toBe(2);
  });

  it('allows a scale of one, which is no scale', () => {
    expect(new FlexibleSpaceBar(null, 'parallax', 1).expandedTitleScale).toBe(1);
  });

  it.each([0.99, 0, -1, Number.NaN, Number.POSITIVE_INFINITY])(
    'refuses an expanded title scale of %s where it is written',
    (scale) => {
      expect(() => new FlexibleSpaceBar(null, 'parallax', scale)).toThrow();
    },
  );
});
