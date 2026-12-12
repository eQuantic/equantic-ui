/**
 * The app bar that collapses into its toolbar, executed through the transpiled twins (#1558; C# twin:
 * SliverAppBarTests): the header's geometry at the spec's offsets, the toolbar the theme's slot sets, the tree it builds
 * (one title, the toolbar a pinned header nested in the bar) and where each collapse mode puts the background.
 */

import { describe, expect, it } from 'vitest';
import { FlexibleSpaceBar } from './components/FlexibleSpaceBar';
import { SliverAppBar } from './components/SliverAppBar';
import { SliverConstraints } from './components/SliverConstraints';
import { SliverContext } from './components/SliverContext';
import { SliverGeometry } from './components/SliverGeometry';
import { photonTheme } from './design-system.generated';
import { AppThemeExtensions, NavigationTheme } from './theme-slots';
import { SizeValue, Transform2D } from './value-types';
import {
  Box,
  Column,
  Flexible,
  MergeSemantics,
  Pinned,
  Row,
  Spacer,
  Stack,
  StyleDiff,
  Text,
  VisualNode,
} from './vocabulary';

const VIEWPORT = 600;
const context = new SliverContext(photonTheme as never);

const at = (offset: number, overlap = 0, cache = 250) =>
  new SliverConstraints(offset, overlap, VIEWPORT, VIEWPORT + cache, VIEWPORT, cache);

const shape = (geometry: SliverGeometry) => [
  geometry.scrollExtent,
  geometry.paintExtent,
  geometry.firstBuilt,
  geometry.lastBuilt,
  geometry.maxScrollObstructionExtent,
];

const cover = () => new Box(undefined, null) as never;

const bar = (
  options: {
    pinned?: boolean;
    expandedHeight?: number;
    flexibleSpace?: FlexibleSpaceBar | null;
    title?: unknown;
    leading?: unknown;
    actions?: unknown;
    style?: NavigationTheme | null;
  } = {},
) =>
  new SliverAppBar(
    (options.title ?? new Text('Field guide')) as never,
    (options.leading ?? null) as never,
    (options.actions ?? null) as never,
    options.flexibleSpace ?? null,
    options.expandedHeight ?? 200,
    options.pinned ?? true,
    options.style ?? null,
  );

const built = (appBar: SliverAppBar, overlap = 0) =>
  appBar.build(at(0, overlap), context) as unknown as Pinned;
const theBar = (pinned: Pinned) => pinned.child as unknown as Box;
const theStack = (pinned: Pinned) => theBar(pinned).child as unknown as Stack;
const theColumn = (pinned: Pinned) => {
  const stack = theStack(pinned);
  return stack.children[stack.children.length - 1] as unknown as Column;
};
const toolbarRow = (pinned: Pinned) =>
  ((theColumn(pinned).children[0] as unknown as Pinned).child as unknown as Box)
    .child as unknown as Row;

/** Every node of a tree, in document order. */
function walk(node: unknown, found: unknown[] = []): unknown[] {
  found.push(node);
  const any = node as { child?: unknown; children?: unknown[] };
  if (any.child != null) walk(any.child, found);
  for (const child of any.children ?? []) walk(child, found);
  return found;
}

describe('a pinned bar, transpiled', () => {
  it.each([
    [0, 200],
    [100, 100],
    [144, 56],
    [2000, 56],
  ])(
    'at %d it occupies 200 and shows %d, and keeps its 56 toolbar over the start',
    (offset, paint) => {
      expect(shape(bar().layout(at(offset), context))).toEqual([200, paint, 0, 0, 56]);
    },
  );

  it('is a pinned node at the overlap, collapsing by the difference of its heights', () => {
    const pinned = built(bar(), 40);

    expect(pinned).toBeInstanceOf(Pinned);
    expect(pinned.offset).toBe(40);
    expect(pinned.collapseExtent).toBe(144);
    expect(pinned.scrolledStyle ?? null).toBeNull();
  });

  it('has an expanded height below its toolbar as the toolbar, with nothing to collapse', () => {
    const short = bar({ expandedHeight: 40 });

    expect(shape(short.layout(at(0), context))).toEqual([56, 56, 0, 0, 56]);
    expect(built(short).collapseExtent).toBe(0);
  });
});

describe('a bar that is not pinned, transpiled', () => {
  it.each([
    [0, 200, 0, 0],
    [100, 100, 0, 0],
    [144, 56, 0, 0],
    [2000, 0, 0, -1],
  ])(
    'at %d it shows %d and builds from %d to %d, keeping nothing over the start',
    (offset, paint, first, last) => {
      expect(shape(bar({ pinned: false }).layout(at(offset), context))).toEqual([
        200,
        paint,
        first,
        last,
        0,
      ]);
    },
  );

  it('is that pinned node in a box of exactly its height, and a spacer past the cache', () => {
    const box = bar({ pinned: false }).build(at(0, 40), context) as unknown as Box;

    expect((box.style.height as SizeValue).value).toBe(200);
    expect(box.child).toBeInstanceOf(Pinned);
    expect((box.child as unknown as Pinned).offset).toBe(40);
    expect(bar({ pinned: false }).build(at(2000), context)).toBeInstanceOf(Spacer);
  });
});

describe("the theme's toolbar, transpiled", () => {
  const tall = AppThemeExtensions.with(
    photonTheme as never,
    null,
    null,
    null,
    null,
    null,
    null,
    null,
    null,
    null,
    null,
    null,
    null,
    new NavigationTheme({ appBarHeight: 64 }),
  );

  it("collapses to the slot's 64 under a theme that sets it, with no style of its own", () => {
    const themed = new SliverContext(tall);

    expect(shape(bar().layout(at(2000), themed))).toEqual([200, 64, 0, 0, 64]);
    const pinned = bar().build(at(0), themed) as unknown as Pinned;
    expect(pinned.collapseExtent).toBe(136);
    expect(
      ((theColumn(pinned).children[0] as unknown as Pinned).child as unknown as Box).style.height
        ?.value,
    ).toBe(64);
  });

  it("is overridden by the bar's own style", () => {
    const themed = new SliverContext(tall);

    expect(
      bar({ style: new NavigationTheme({ appBarHeight: 72 }) }).layout(at(2000), themed)
        .paintExtent,
    ).toBe(72);
  });
});

describe('the tree of a bar, transpiled', () => {
  it('has a surface that gains its elevation as it collapses, and the toolbar a pinned header nested in it', () => {
    const pinned = built(
      bar({ leading: new Box() as never, flexibleSpace: new FlexibleSpaceBar(cover()) }),
      40,
    );

    expect(theBar(pinned).style.collapsed).toEqual(new StyleDiff({ elevation: 2 }));
    const toolbar = theColumn(pinned).children[0] as unknown as Pinned;
    expect(toolbar).toBeInstanceOf(Pinned);
    expect(toolbar.offset).toBe(40);
    expect(toolbar.collapseExtent).toBe(0);
    expect(((toolbar.child as unknown as Box).style.height as SizeValue).value).toBe(56);
  });

  it.each([false, true])(
    'draws the title once, as the one level-1 heading (flexible space: %s)',
    (flexible) => {
      const pinned = built(bar({ flexibleSpace: flexible ? new FlexibleSpaceBar(cover()) : null }));

      const headings = walk(pinned).filter(
        (node) => node instanceof MergeSemantics && (node.headingLevel ?? 0) > 0,
      ) as MergeSemantics[];
      expect(headings).toHaveLength(1);
      expect(headings[0].headingLevel).toBe(1);
      expect((headings[0].child as Text).content).toBe('Field guide');
      expect(walk(pinned).filter((node) => node instanceof Text)).toHaveLength(1);
    },
  );

  it('puts the title in the toolbar without a flexible space, and under it with one', () => {
    const plain = built(bar());
    const flexible = built(bar({ flexibleSpace: new FlexibleSpaceBar(cover()) }));

    expect(theColumn(plain).children).toHaveLength(1);
    expect(toolbarRow(plain).children[0]).toBeInstanceOf(Flexible);
    expect(toolbarRow(flexible).children[0]).toBeInstanceOf(Spacer);
    expect(theColumn(flexible).children[1]).toBeInstanceOf(Flexible);
  });

  it('sets any title as the bar does: a semantics node around it, drawn as given', () => {
    const own = new Row(0, 'start', 'center', false, null, null, {});
    const plain = new Text('Plain');

    for (const title of [own, plain]) {
      const nodes = walk(built(bar({ title })));
      const headings = nodes.filter((node) => node instanceof MergeSemantics) as MergeSemantics[];
      expect(headings).toHaveLength(1);
      expect(headings[0].headingLevel).toBe(1);
      expect(headings[0].child).toBe(title);
      for (const text of nodes.filter((node) => node instanceof Text) as Text[])
        expect(text.headingLevel).toBe(0);
    }
  });

  it.each([
    [false, 16],
    [true, 72],
  ])(
    'pads the flexible title from the bottom start as Flutter does (a leading: %s)',
    (withLeading, start) => {
      const pinned = built(
        bar({
          flexibleSpace: new FlexibleSpaceBar(cover()),
          leading: withLeading ? (new Box() as never) : null,
        }),
      );

      const region = theColumn(pinned).children[1] as unknown as Flexible;
      const stack = region.child as unknown as Stack;
      expect(stack.align).toBe('bottomStart');
      const padded = stack.children[0] as unknown as Box;
      expect(padded.style.padding?.start).toBe(start);
      expect(padded.style.padding?.bottom).toBe(16);
    },
  );

  it('scales the flexible title from the expanded scale about its bottom start, to no scale collapsed', () => {
    const pinned = built(bar({ flexibleSpace: new FlexibleSpaceBar(cover(), 'parallax', 2) }));

    const padded = (
      (theColumn(pinned).children[1] as unknown as Flexible).child as unknown as Stack
    ).children[0] as unknown as Box;
    const scaled = padded.child as unknown as Box;
    expect(scaled.style.transform).toEqual(Transform2D.scale(2).withFractionalTranslate(0.5, -0.5));
    expect(scaled.style.collapsed).toEqual(new StyleDiff({ transform: Transform2D.scale(1) }));
  });
});

describe('the background of a bar, transpiled', () => {
  const background = (mode: 'parallax' | 'pin' | 'none') =>
    theStack(built(bar({ flexibleSpace: new FlexibleSpaceBar(cover(), mode as never) })))
      .children[0] as unknown as Box;

  it('fills the bar behind the toolbar and fades as the bar collapses', () => {
    const layer = background('pin');

    expect(layer.style.collapsed?.opacity).toBe(0);
    expect(
      theStack(built(bar({ flexibleSpace: new FlexibleSpaceBar(cover()) }))).children,
    ).toHaveLength(2);
    expect(theStack(built(bar({ flexibleSpace: new FlexibleSpaceBar() }))).children).toHaveLength(
      1,
    );
  });

  // The bar's top is at -144 once it has collapsed by 144: the background's top is that and its translate.
  it.each([
    ['pin', -144],
    ['parallax', -36],
    ['none', 0],
  ] as const)('puts the background of mode %s, once collapsed, at %d', (mode, top) => {
    const translate =
      (background(mode).style.collapsed?.transform as Transform2D | undefined)?.translateY ?? 0;

    expect(-144 + translate).toBe(top);
  });

  it('moves it down by three quarters of the collapse for parallax, all of it for none, none for pin', () => {
    expect(background('parallax').style.collapsed?.transform).toEqual(
      Transform2D.translate(0, 108),
    );
    expect(background('none').style.collapsed?.transform).toEqual(Transform2D.translate(0, 144));
    expect(background('pin').style.collapsed?.transform ?? null).toBeNull();
  });
});

describe('what the bar holds, as nodes', () => {
  it('is the nodes it was given', () => {
    const node = new Text('x') as VisualNode;

    expect(bar({ title: node }).title).toBe(node);
  });
});
