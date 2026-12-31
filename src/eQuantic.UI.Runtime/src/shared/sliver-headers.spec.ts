/**
 * The header slivers' arithmetic, executed through the transpiled twins (#1558; C# twin: SliverHeaderTests): a header
 * that occupies its maximum extent and collapses to its minimum, a group that builds nothing past the cache, and the
 * overlap each sliver is handed. No layout is involved, so these run on the twins alone, as the C# side runs on the
 * components alone: the two sides answer the same numbers.
 */

import { describe, expect, it } from 'vitest';
import { withPatch } from '../utils/with-patch';
import { SliverConstraints } from './components/SliverConstraints';
import { SliverContext } from './components/SliverContext';
import { SliverGeometry } from './components/SliverGeometry';
import { SliverList } from './components/SliverList';
import { SliverMainAxisGroup } from './components/SliverMainAxisGroup';
import { SliverPersistentHeader } from './components/SliverPersistentHeader';
import { Sliver } from './components/Sliver';
import { photonTheme } from './design-system.generated';
import { Box, BoxStyle, Column, GridPattern, Pinned, SolidBrush, Spacer, StyleDiff, Text } from './vocabulary';
import { Border, SizeValue, Space } from './value-types';

const VIEWPORT = 600;
/** The view's width, the extent across its axis every sliver is handed. */
const WIDTH = 600;
const context = new SliverContext(photonTheme as never);
const text = (value: string) => new Text(value, 'bodyM') as never;

/** The constraints of a sliver that starts at the viewport's top, scrolled by `offset`, with `paint` left to paint. */
const at = (offset: number, overlap = 0, cache = 250, paint = VIEWPORT) =>
  new SliverConstraints(offset, overlap, paint, VIEWPORT + cache, VIEWPORT, cache, WIDTH);

/** The constraints of a sliver that starts where no viewport remains to paint and `remainingCache` of the cache does. */
const below = (remainingCache: number) =>
  new SliverConstraints(0, 0, 0, remainingCache, VIEWPORT, 250, WIDTH);

const shape = (geometry: SliverGeometry) => [
  geometry.scrollExtent,
  geometry.paintExtent,
  geometry.firstBuilt,
  geometry.lastBuilt,
  geometry.maxScrollObstructionExtent,
];

describe('a pinned header, transpiled', () => {
  const bar = () => new SliverPersistentHeader(text('Bar'), 200, 56, true);

  it.each([
    [0, 200],
    [100, 100],
    [144, 56],
    [2000, 56],
  ])('at %d it occupies 200 and shows %d, and keeps 56 over the start', (offset, paint) => {
    expect(shape(bar().layout(at(offset), context))).toEqual([200, paint, 0, 0, 56]);
  });

  it.each([
    [0, 100, 100],
    [0, 0, 0],
    [2000, 30, 30],
  ])(
    'at %d with %d left to paint it shows %d, however far it has collapsed',
    (offset, remaining, paint) => {
      expect(bar().layout(at(offset, 0, 250, remaining), context).paintExtent).toBe(paint);
    },
  );

  it('is built as a pinned node at the overlap it was given, collapsing by the difference of its extents', () => {
    const node = bar().build(at(0, 40), context) as unknown as Pinned;

    expect(node).toBeInstanceOf(Pinned);
    expect(node.offset).toEqual(Space.fromFloat(40));
    expect(node.collapseExtent).toBe(144);
    expect(((node.child as Box).style as BoxStyle).height?.value).toBe(200);
  });
});

describe('a header that is not pinned, transpiled', () => {
  const bar = () => new SliverPersistentHeader(text('Bar'), 200, 56);

  it('leaves the build once its extent is past the cache, and the view writes a spacer in its place', () => {
    expect(shape(bar().layout(at(2000), context))).toEqual([200, 0, 0, -1, 0]);
    const spacer = bar().build(at(2000), context) as unknown as Spacer;
    expect(spacer).toBeInstanceOf(Spacer);
    expect(spacer.fixedLength).toEqual(Space.fromFloat(200));
  });

  it.each([
    [0, 100, 100],
    [0, 0, 0],
    [100, 600, 100],
    [150, 30, 30],
  ])('at %d with %d left to paint it shows %d', (offset, remaining, paint) => {
    expect(bar().layout(at(offset, 0, 250, remaining), context).paintExtent).toBe(paint);
  });

  it('builds nothing where no cache remains, whatever its extent', () => {
    expect(bar().layout(below(0), context).lastBuilt).toBe(-1);
    expect(bar().layout(below(1), context).lastBuilt).toBe(0);
    expect(bar().build(below(0), context)).toBeInstanceOf(Spacer);
  });

  it('is a pinned node in a box of exactly its extent when it builds, so it has no room to move', () => {
    const box = bar().build(at(0), context) as unknown as Box;

    expect(box).toBeInstanceOf(Box);
    expect((box.style as BoxStyle).height?.value).toBe(200);
    expect(box.child).toBeInstanceOf(Pinned);
  });
});

describe('the headers before a sliver, transpiled', () => {
  /** A sliver that records what it was handed. */
  class Probe extends Sliver {
    seen: SliverConstraints | null = null;
    contexts: SliverContext[] = [];
    layout(constraints: SliverConstraints, handed: SliverContext) {
      this.seen = constraints;
      this.contexts.push(handed);
      return new SliverGeometry(100, 0);
    }
    build(_constraints: SliverConstraints, handed: SliverContext) {
      this.contexts.push(handed);
      return Spacer.fixed(100) as never;
    }
  }

  it('are the overlap of a sliver after them, the group the header is in included', () => {
    const probe = new Probe();
    const group = new SliverMainAxisGroup([
      new SliverPersistentHeader(text('Header'), 40, null, true),
      probe,
    ]);

    group.layout(at(0, 56), context);

    expect(probe.seen?.overlap).toBe(96);
  });

  it('are handed, as the constraints are, the context their group was handed, to lay out and to build', () => {
    const probe = new Probe();
    const handed = new SliverContext(photonTheme as never);

    new SliverMainAxisGroup([probe]).layout(at(0), handed);
    new SliverMainAxisGroup([probe]).build(at(0), handed);

    expect(probe.contexts).toHaveLength(3);
    expect(probe.contexts.every((seen) => seen === handed)).toBe(true);
  });
});

describe('a group, transpiled', () => {
  const section = (index: number) =>
    new SliverMainAxisGroup([
      new SliverPersistentHeader(text(`Header ${index}`), 40, null, true),
      new SliverList(10, (i) => text(`Row ${index}.${i}`), 50),
    ]);

  it('answers the sum of its slivers, their geometries as its inner, and keeps nothing over the end', () => {
    const geometry = section(0).layout(at(0), context);

    expect([
      geometry.scrollExtent,
      geometry.firstBuilt,
      geometry.lastBuilt,
      geometry.maxScrollObstructionExtent,
    ]).toEqual([540, 0, 0, 0]);
    expect(geometry.inner?.map(shape)).toEqual([
      [40, 40, 0, 0, 40],
      [500, 500, 0, 9, 0],
    ]);
  });

  it('builds nothing past the cache, and keeps its extent', () => {
    const group = section(0);

    expect(shape(group.layout(at(2000), context))).toEqual([540, 0, 0, -1, 0]);
    expect(group.layout(at(2000), context).inner ?? null).toBeNull();
    expect(group.layout(new SliverConstraints(0, 0, 0, 0, VIEWPORT, 250, WIDTH), context).lastBuilt).toBe(
      -1,
    );
    const column = group.build(at(2000), context) as unknown as Column;
    expect(column.width).toEqual(SizeValue.fill);
  });

  it.each([
    [0, 100, 100],
    [0, 0, 0],
    [100, 600, 440],
    [500, 600, 40],
  ])('at %d with %d left to paint it shows %d', (offset, remaining, paint) => {
    expect(section(0).layout(at(offset, 0, 250, remaining), context).paintExtent).toBe(paint);
  });

  it('builds up to the edge of the cache', () => {
    // It ends at 540: with 250 of cache, its last point is in the cache while the offset is below 790.
    expect(section(0).layout(at(789), context).lastBuilt).toBe(0);
    expect(section(0).layout(at(789), context).inner?.length).toBe(2);
    expect(section(0).layout(at(790), context).lastBuilt).toBe(-1);
    expect(section(0).layout(at(790), context).inner ?? null).toBeNull();
  });
});

describe('a header whose extents cannot be held, transpiled', () => {
  const refusal = (make: () => unknown) => {
    try {
      make();
    } catch (error) {
      return error as Error & { paramName?: string };
    }
    throw new Error('the header was not refused');
  };

  it.each([
    [
      'a negative maximum',
      () => new SliverPersistentHeader(text('Bar'), -1),
      'maxExtent',
      /extent is zero or more/,
    ],
    [
      'a maximum that is not a number',
      () => new SliverPersistentHeader(text('Bar'), Number.NaN),
      'maxExtent',
      /extent is zero or more/,
    ],
    [
      'a negative minimum',
      () => new SliverPersistentHeader(text('Bar'), 100, -1),
      'minExtent',
      /extent is zero or more/,
    ],
    [
      'a minimum above the maximum',
      () => new SliverPersistentHeader(text('Bar'), 100, 101),
      'minExtent',
      /at most its maxExtent/,
    ],
  ])('is refused where it is written: %s', (_name, make, parameter, message) => {
    const error = refusal(make);

    expect(error.message).toMatch(message);
    expect(error.paramName).toBe(parameter);
  });

  it('holds a minimum equal to the maximum, and one of zero', () => {
    expect(new SliverPersistentHeader(text('Bar'), 100, 100).minExtent).toBe(100);
    expect(new SliverPersistentHeader(text('Bar'), 100, 0).minExtent).toBe(0);
    expect(new SliverPersistentHeader(text('Bar'), 0).maxExtent).toBe(0);
  });
});

describe('the vocabulary of a collapse, refused where it is written', () => {
  it('a header collapses by a distance of zero or more', () => {
    expect(new Pinned(text('Bar') as never, 0, { collapseExtent: 144 }).collapseExtent).toBe(144);
    expect(() => new Pinned(text('Bar') as never, 0, { collapseExtent: -1 })).toThrow(
      /CollapseExtent/,
    );
    expect(() => new Pinned(text('Bar') as never, 0, { collapseExtent: Number.NaN })).toThrow(
      /CollapseExtent/,
    );
    expect(
      () => new Pinned(text('Bar') as never, 0, { collapseExtent: Number.POSITIVE_INFINITY }),
    ).toThrow(/CollapseExtent/);
    expect(
      () => new Pinned(text('Bar') as never, 0, { collapseExtent: Number.NEGATIVE_INFINITY }),
    ).toThrow(/CollapseExtent/);
  });

  it('a collapsed look cannot set a fill that is not one plain colour, or a border width', () => {
    expect(new BoxStyle({ collapsed: new StyleDiff({ opacity: 0 }) }).collapsed?.opacity).toBe(0);
    expect(
      () => new BoxStyle({ border: new Border(1, photonTheme.border), collapsed: new StyleDiff({ border: new Border(2, photonTheme.border) }) }),
    ).toThrow(/Border/);
    expect(
      () =>
        new BoxStyle({ collapsed: new StyleDiff({ background: new GridPattern(8, photonTheme.border) }) }),
    ).toThrow(/Background/);
    // Where a fill is laid or clipped does not blend, so a colour saying either is refused too (#2528).
    for (const placed of [{ area: 'padding' }, { clipTo: 'content' }] as const) {
      expect(
        () => new BoxStyle({ collapsed: new StyleDiff({ background: withPatch(new SolidBrush(photonTheme.border), placed) }) }),
      ).toThrow(/Background/);
    }
  });
});
