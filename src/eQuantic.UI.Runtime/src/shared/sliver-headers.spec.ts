/**
 * The header slivers' arithmetic, executed through the transpiled twins (#1558; C# twin: SliverHeaderTests): a header
 * that occupies its maximum extent and collapses to its minimum, a group that builds nothing past the cache, and the
 * overlap each sliver is handed. No layout is involved, so these run on the twins alone, as the C# side runs on the
 * components alone: the two sides answer the same numbers.
 */

import { describe, expect, it } from 'vitest';
import { SliverConstraints } from './components/SliverConstraints';
import { SliverGeometry } from './components/SliverGeometry';
import { SliverList } from './components/SliverList';
import { SliverMainAxisGroup } from './components/SliverMainAxisGroup';
import { SliverPersistentHeader } from './components/SliverPersistentHeader';
import { Sliver } from './components/Sliver';
import { Box, BoxStyle, Pinned, Spacer, StyleDiff, Text } from './vocabulary';

const VIEWPORT = 600;
const text = (value: string) => new Text(value, 'bodyM') as never;

/** The constraints of a sliver that starts at the viewport's top, scrolled by `offset`. */
const at = (offset: number, overlap = 0, cache = 250) =>
  new SliverConstraints(offset, overlap, VIEWPORT, VIEWPORT + cache, VIEWPORT, cache);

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
    expect(shape(bar().layout(at(offset)))).toEqual([200, paint, 0, 0, 56]);
  });

  it('is built as a pinned node at the overlap it was given, collapsing by the difference of its extents', () => {
    const node = bar().build(at(0, 40)) as unknown as Pinned;

    expect(node).toBeInstanceOf(Pinned);
    expect(node.offset).toBe(40);
    expect(node.collapseExtent).toBe(144);
    expect(((node.child as Box).style as BoxStyle).height?.value).toBe(200);
  });
});

describe('a header that is not pinned, transpiled', () => {
  const bar = () => new SliverPersistentHeader(text('Bar'), 200, 56);

  it('leaves the build once its extent is past the cache, and the view writes a spacer in its place', () => {
    expect(shape(bar().layout(at(2000)))).toEqual([200, 0, 0, -1, 0]);
    const spacer = bar().build(at(2000)) as unknown as Spacer;
    expect(spacer).toBeInstanceOf(Spacer);
    expect(spacer.fixedLength).toBe(200);
  });

  it('is a pinned node in a box of exactly its extent when it builds, so it has no room to move', () => {
    const box = bar().build(at(0)) as unknown as Box;

    expect(box).toBeInstanceOf(Box);
    expect((box.style as BoxStyle).height?.value).toBe(200);
    expect(box.child).toBeInstanceOf(Pinned);
  });
});

describe('the headers before a sliver, transpiled', () => {
  /** A sliver that records what it was handed. */
  class Probe extends Sliver {
    seen: SliverConstraints | null = null;
    layout(constraints: SliverConstraints) {
      this.seen = constraints;
      return new SliverGeometry(100, 0);
    }
    build() {
      return Spacer.fixed(100) as never;
    }
  }

  it('are the overlap of a sliver after them, the group the header is in included', () => {
    const probe = new Probe();
    const group = new SliverMainAxisGroup([new SliverPersistentHeader(text('Header'), 40, null, true), probe]);

    group.layout(at(0, 56));

    expect(probe.seen?.overlap).toBe(96);
  });
});

describe('a group, transpiled', () => {
  const section = (index: number) =>
    new SliverMainAxisGroup([
      new SliverPersistentHeader(text(`Header ${index}`), 40, null, true),
      new SliverList(10, (i) => text(`Row ${index}.${i}`), 50),
    ]);

  it('answers the sum of its slivers, their geometries as its inner, and keeps nothing over the end', () => {
    const geometry = section(0).layout(at(0));

    expect([geometry.scrollExtent, geometry.firstBuilt, geometry.lastBuilt, geometry.maxScrollObstructionExtent]).toEqual([
      540, 0, 0, 0,
    ]);
    expect(geometry.inner?.map(shape)).toEqual([
      [40, 40, 0, 0, 40],
      [500, 500, 0, 9, 0],
    ]);
  });

  it('builds nothing past the cache, and keeps its extent', () => {
    const group = section(0);

    expect(shape(group.layout(at(2000)))).toEqual([540, 0, 0, -1, 0]);
    expect(group.layout(at(2000)).inner ?? null).toBeNull();
    expect(group.layout(new SliverConstraints(0, 0, 0, 0, VIEWPORT, 250)).lastBuilt).toBe(-1);
  });
});

describe('the vocabulary of a collapse, refused where it is written', () => {
  it('a header collapses by a distance of zero or more', () => {
    expect(new Pinned(text('Bar') as never, 0, { collapseExtent: 144 }).collapseExtent).toBe(144);
    expect(() => new Pinned(text('Bar') as never, 0, { collapseExtent: -1 })).toThrow(/CollapseExtent/);
    expect(() => new Pinned(text('Bar') as never, 0, { collapseExtent: Number.NaN })).toThrow(/CollapseExtent/);
  });

  it('a collapsed look cannot set a gradient or a border width', () => {
    expect(new BoxStyle({ collapsed: new StyleDiff({ opacity: 0 }) }).collapsed?.opacity).toBe(0);
    expect(() => new BoxStyle({ collapsed: new StyleDiff({ borderWidth: 2 }) })).toThrow(/BorderWidth/);
    expect(
      () => new BoxStyle({ collapsed: new StyleDiff({ gradient: { from: 'a', to: 'b' } as never }) }),
    ).toThrow(/Gradient/);
  });
});
