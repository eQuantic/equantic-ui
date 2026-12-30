import { effectiveStyle } from './style-atomizer';
import { describe, expect, it } from 'vitest';
import type { HtmlNode } from '../core/types';
import { ListView } from './components/ListView';
import { photonTheme } from './design-system.generated';
import { AdaptiveNode, Box, Column, Flexible, Group, Positioned, Row, ScrollView, Stack, Text, Theme } from './vocabulary';

describe('ScrollView (spec A6) client lowering', () => {
  it('vertical: overflow auto on the axis, hidden cross (the C# cross-pin)', () => {
    const node = new ScrollView(new Text('content'), 'vertical', { height: 100 }).render();
    expect(effectiveStyle(node)).toContain('height: 100px');
    expect(effectiveStyle(node)).toContain('overflow-x: hidden; overflow-y: auto');
  });

  it('horizontal flips the axes', () => {
    const node = new ScrollView(new Text('row'), 'horizontal').render();
    expect(effectiveStyle(node)).toContain('overflow-x: auto; overflow-y: hidden');
  });
});

/**
 * How tall a view that states no height is (#2697): the C# cross-pin (`ScrollViewRealizerTests`), case by case. Where a
 * browser puts each is `view-heights.spec.ts`'s.
 */
describe('a scroll view that states no height', () => {
  const unsized = () => new ScrollView(new Box({ height: { kind: 'fixed', value: 20 } } as never));
  const list = () => new ListView(2, 40, () => new Box({} as never));
  const holding = (container: Row | Column | Stack, child: unknown) => {
    container.add(child as never);
    return container;
  };
  const everyIn = (node: HtmlNode): HtmlNode[] => [node, ...node.children.flatMap(everyIn)];
  const viewIn = (node: HtmlNode): string => {
    const views = everyIn(node).map((each) => effectiveStyle(each)).filter((style) => style.includes('overflow-y: auto'));
    expect(views).toHaveLength(1);
    return views[0];
  };
  const WHOLE = /(?<!-)height: 100%/;

  it.each<[string, () => { render(): HtmlNode }]>([
    ['a column', () => holding(new Column(0), unsized())],
    ['a row', () => holding(new Row(0), unsized())],
    ['a stack', () => holding(new Stack(), unsized())],
    ['a theme in a stack', () => holding(new Stack(), new Theme(photonTheme as never, unsized() as never))],
    ['a component in a stack', () => holding(new Stack(), list())],
    ['a component in a theme in a stack', () => holding(new Stack(), new Theme(photonTheme as never, list() as never))],
  ])('hugs its content in %s', (_, place) => {
    const view = viewIn(place().render());
    expect(view).toContain('max-height: 100%');
    expect(view).not.toMatch(WHOLE);
  });

  it('gives way in the cell of a layer, through a theme', () => {
    const cellOf = (layer: unknown) => effectiveStyle(holding(new Stack(), layer).render().children[0]);
    const themed = (child: unknown) => new Theme(photonTheme as never, child as never);
    expect(cellOf(themed(unsized()))).toBe(cellOf(unsized()));
    expect(cellOf(unsized())).toContain('min-height: 0');
    const sized = () => new Box({ height: { kind: 'fixed', value: 80 } } as never, unsized() as never);
    expect(cellOf(themed(sized()))).toBe(cellOf(sized()));
    expect(cellOf(sized())).not.toContain('min-height');
  });

  it.each<[string, () => { render(): HtmlNode }]>([
    ['nothing', unsized],
    ['a box', () => new Box({} as never, unsized() as never)],
    ['a share of a column', () => holding(new Column(0), new Flexible(unsized() as never))],
    ['a share of a row', () => holding(new Row(0), new Flexible(unsized() as never))],
    ['two edges of a stack', () => holding(new Stack(), new Positioned(unsized() as never, 12, null, 18, null))],
  ])('takes the height %s decides', (_, place) => {
    const view = viewIn(place().render());
    expect(view).toMatch(WHOLE);
    expect(view).not.toContain('max-height');
  });

  it('keeps a height it states wherever it is', () => {
    const sized = (height: unknown) => new ScrollView(new Box({} as never), 'vertical', { height } as never);
    const fixed = viewIn(holding(new Column(0), sized({ kind: 'fixed', value: 80 })).render());
    expect(fixed).toContain('height: 80px');
    expect(fixed).not.toContain('max-height');
    const filled = viewIn(holding(new Stack(), sized({ kind: 'fill' })).render());
    expect(filled).toMatch(WHOLE);
    expect(filled).not.toContain('max-height');
  });

  it('has its share stop at a row, and no other share does', () => {
    const shareIn = (line: Row | Column, child: unknown) =>
      effectiveStyle(holding(line, new Flexible(child as never)).render().children[0]);
    expect(shareIn(new Row(0), unsized())).toContain('max-height: 100%');
    expect(shareIn(new Row(0), new Group(unsized() as never, {})), 'through a wrapper').toContain('max-height: 100%');
    expect(shareIn(new Row(0), new AdaptiveNode(new Box({} as never) as never, null, unsized() as never)), 'in the last arm').toContain('max-height: 100%');
    expect(shareIn(new Row(0), new AdaptiveNode(unsized() as never, null, new Box({} as never) as never)), 'in the first arm').toContain('max-height: 100%');
    expect(shareIn(new Row(0), new Box({} as never, unsized() as never)), 'the box is sized by itself').not.toContain('max-height');
    expect(shareIn(new Row(0), new ScrollView(new Box({} as never), 'vertical', { height: 80 } as never))).not.toContain('max-height');
    expect(shareIn(new Column(0), unsized())).not.toContain('max-height');
  });
});
