import { describe, expect, it } from 'vitest';
import { StatelessComponent } from '../core/component';
import type { HtmlNode } from '../core/types';
import { TableScroll } from './components/TableScroll';
import { UniformTableSpans } from './components/UniformTableSpans';
import { photonTheme } from './design-system.generated';
import type { VisualNodeValue } from './nodes';
import { effectiveStyle } from './style-atomizer';
import { TableViewCell, TableViewport } from './table-nodes';
import { SizeValue } from './value-types';
import {
  AdaptiveNode,
  Anchored,
  Box,
  BoxStyle,
  Column,
  Flexible,
  Grid,
  GridTrack,
  Hoverable,
  Link,
  Pressable,
  Row,
  SafeArea,
  ScrollView,
  Stack,
  Text,
  Theme,
} from './vocabulary';
import { lowerVisualNode } from './lowering';
import { ambientLoweringContext } from './photon-context';

/**
 * The client half of the write-once Link: a real `<a href>` the SPA router intercepts (guards and
 * prefetch apply for free), UA chrome neutralized by the generated .eq-link — identical DOM to the
 * C# SSR realizer, so hydration adopts it untouched.
 */
describe('link lowering (navigation semantics)', () => {
  const lower = (node: Link) => lowerVisualNode(node, ambientLoweringContext());

  it('lowers to a real anchor with the child inside', () => {
    const html = lower(new Link('/users/2', new Text('Open', 'label')))!;

    expect(html.tag).toBe('a');
    expect(html.attributes['href']).toBe('/users/2');
    // `eq-link` plus the atomic class that declares the anchor a hit target — a transparent row
    // above it now carries `pointer-events: none`, which inherits.
    expect(html.attributes['class']).toContain('eq-link');
    expect(effectiveStyle(html)).toContain('pointer-events: auto');
    expect(html.children).toHaveLength(1);
  });

  // The router reads this off the anchor to decide where the new page starts (C# twin).
  it('marks a link that keeps the reader position', () => {
    expect(
      lower(new Link('/a', new Text('a', 'label')))!.attributes['data-eq-keep-position'],
    ).toBeUndefined();
    expect(
      lower(new Link('/a', new Text('a', 'label'), null, false, false, true))!.attributes[
        'data-eq-keep-position'
      ],
    ).toBe('');
  });

  // An app-internal link invites the router to warm it on hover; an external one does not (C# twin).
  it('invites prefetch for app links only', () => {
    expect(lower(new Link('/docs/b', new Text('b', 'label')))!.attributes['data-prefetch']).toBe(
      '',
    );
    expect(
      lower(new Link('https://example.test/x', new Text('x', 'label')))!.attributes[
        'data-prefetch'
      ],
    ).toBeUndefined();
  });

  it('carries the accessible label for icon-only links', () => {
    const html = lower(new Link('/x', new Box(new BoxStyle({})), 'Home'))!;
    expect(html.attributes['aria-label']).toBe('Home');
  });
});

/** C# twin: the width cases of `LinkRealizerTests`, the same trees by the same names (#3252). */
describe("a link's width", () => {
  class Built extends StatelessComponent {
    constructor(private readonly node: unknown) {
      super();
    }

    build(): VisualNodeValue {
      return this.node as VisualNodeValue;
    }
  }

  const holding = <T extends { add(child: never): void }>(node: T, child: unknown): T => {
    node.add(child as never);
    return node;
  };
  const inARow = (child: unknown) => holding(new Row(0), child);
  const inAColumn = (child: unknown) =>
    holding(new Column(0, { width: SizeValue.fill } as never), child);
  const inAGrid = (child: unknown) =>
    holding(new Grid([GridTrack.flex(), GridTrack.flex()]), child);
  const inABox = (child: unknown) =>
    new Box(new BoxStyle({ width: SizeValue.fixed(240) }), child as never);
  const inATable = (child: unknown) =>
    holding(
      new TableViewport(
        new UniformTableSpans(4, 28),
        new UniformTableSpans(4, 96),
        new TableScroll(),
      ),
      new TableViewCell(1, 1, child as never),
    );
  /** What states a width of its own, 60. */
  const drawn = () =>
    new Box(new BoxStyle({ width: SizeValue.fixed(60), height: SizeValue.fixed(24) }));
  /** A link around a row, which is as wide as what it holds until something gives it a width. */
  const around = (child: unknown = inARow(drawn())) => new Link('/one', child as never);
  const component = (node: unknown) => new Built(node);

  /** The declarations of the one link in a tree. */
  const styleOfTheLink = (tree: unknown): string[] => {
    const links: HtmlNode[] = [];
    const walk = (node: HtmlNode) => {
      if (node.tag === 'a') links.push(node);
      node.children.forEach(walk);
    };
    walk(lowerVisualNode(tree as never, ambientLoweringContext())!);
    expect(links).toHaveLength(1);
    return effectiveStyle(links[0]).split('; ');
  };

  const line = () => new Text('Terms', 'bodyM', null, 1);
  const opened = () =>
    new Anchored(new Text('Open'), around() as never, 'bottomStart', null, 4, true);

  it.each<[string, () => unknown]>([
    ['in a box', () => inABox(around())],
    ['in a box in a column', () => inAColumn(new Box(new BoxStyle({}), around() as never))],
    ['in a box, around a line of text', () => inABox(around(line()))],
    ['in a box, through a wrapper', () => inABox(new Hoverable(around() as never, () => {}))],
    ['in a box, through a component', () => inABox(component(around()))],
    ['in a box, through an adaptive node', () => inABox(new AdaptiveNode(around() as never))],
    ['in a stack', () => holding(new Stack(), around())],
    ['in a scroller', () => new ScrollView(around() as never)],
    ['in the panel of an anchor in a column', () => inAColumn(opened())],
    ['around what states its width, in a column', () => inAColumn(around(drawn()))],
    [
      'around a control, in a column',
      () => inAColumn(around(new Pressable(drawn() as never, () => {}, 'Press'))),
    ],
  ])('is that of what it holds, and never past its room: %s', (_, tree) => {
    const style = styleOfTheLink(tree());
    expect(style).toContain('width: fit-content');
    expect(style).toContain('max-width: 100%');
  });

  it.each<[string, () => unknown]>([
    ['in a column', () => inAColumn(around())],
    ['in a row', () => inARow(around())],
    ['in a grid', () => inAGrid(around())],
    ['in a share', () => inARow(new Flexible(around() as never))],
    ["in a table's cell", () => inATable(around())],
    [
      'in a scroller its content fills',
      () => new ScrollView(around() as never, 'vertical', { fillViewport: true } as never),
    ],
    ['in a column, through a wrapper', () => inAColumn(new Hoverable(around() as never, () => {}))],
    ['in a column, through a safe area', () => inAColumn(new SafeArea(around() as never))],
    ['in a column, through a component', () => inAColumn(component(around()))],
    ['in a column, through an adaptive node', () => inAColumn(new AdaptiveNode(around() as never))],
    [
      'in a column, through a theme',
      () => inAColumn(new Theme({ ...photonTheme } as never, around() as never)),
    ],
    [
      'in a column, through an anchor',
      () => inAColumn(new Anchored(around() as never, new Text('The tip'))),
    ],
    ['in a grid, through a component', () => inAGrid(component(around()))],
    ['in a column, around text', () => inAColumn(around(new Text('Terms', 'bodyM')))],
  ])('is left to what gives it one: %s', (_, tree) => {
    expect(styleOfTheLink(tree()).filter((declared) => declared.startsWith('width:'))).toEqual([]);
  });

  it('is its room around what fills it, which a component says only once it has built', () => {
    const card = () =>
      new Box(
        new BoxStyle({ width: SizeValue.fill, maxWidth: SizeValue.fixed(180) } as never),
        new Text('Card', 'bodyM'),
      );
    for (const child of [card, () => component(card())])
      for (const tree of [inABox(around(child())), inAColumn(around(child()))]) {
        const style = styleOfTheLink(tree);
        expect(style).toContain('width: 100%');
        expect(style).toContain('max-width: 180px');
      }
  });

  it('is no more than the greatest width of what it holds', () => {
    const capped = new Box(
      new BoxStyle({ maxWidth: SizeValue.fixed(180) } as never),
      new Text('Card', 'bodyM'),
    );
    const style = styleOfTheLink(inABox(around(capped)));
    expect(style).toContain('width: fit-content');
    expect(style).toContain('max-width: min(180px, 100%)');
  });
});
