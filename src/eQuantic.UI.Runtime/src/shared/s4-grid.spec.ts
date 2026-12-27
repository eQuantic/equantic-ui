import { describe, it, expect } from 'vitest';
import { lowerVisualNode } from './lowering';
import { effectiveStyle } from './style-atomizer';
import { photonTheme } from './design-system.generated';
import { Grid, GridTrack } from './vocabulary';
import type { LoweringContext } from './lowering';
import type { VisualNodeValue } from './nodes';
import { equals } from '../utils/equals';
import { thrownType } from '../utils/test-thrown-type';

const ctx: LoweringContext = { textPrimary: photonTheme.textPrimary };

/** Spec S4 client lowering — the LITERAL strings the C# S4GridRealizerTests pin. */
describe('S4 grid lowering (C# cross-pin)', () => {
  it('lowers to CSS grid with tracks, gap pair and spans', () => {
    const grid = new Grid([GridTrack.flex(1), GridTrack.flex(3), GridTrack.fixed(240)], 12, 16, {
      width: { kind: 'fill', value: 0 } as never,
    });
    const box = { nodeKind: 'box', style: { height: { kind: 'fixed', value: 40 } } };
    grid.add({ ...box, gridSpan: 2 } as unknown as VisualNodeValue as never);
    grid.add(box as never);

    const node = lowerVisualNode(grid as unknown as VisualNodeValue, ctx);
    const style = effectiveStyle(node);
    expect(style).toContain('display: grid');
    expect(style).toContain('grid-template-columns: minmax(0, 1fr) minmax(0, 3fr) 240px');
    expect(style).toContain('gap: 16px 12px');
    expect(effectiveStyle(node.children[0])).toContain('grid-column: span 2');
    expect(effectiveStyle(node.children[1])).not.toContain('grid-column');
  });

  it('auto tracks lower to auto; equal gaps collapse', () => {
    const grid = new Grid([GridTrack.auto, GridTrack.flex()], 8);
    const style = effectiveStyle(lowerVisualNode(grid as unknown as VisualNodeValue, ctx));
    expect(style).toContain('grid-template-columns: auto minmax(0, 1fr)');
    expect(style).toContain('gap: 8px');
  });

  // Which cells take their width from what they hold is their place among the columns, which no selector reads (#2938).
  it.each([
    ['auto flex', '1 1 1', 'yes no yes'],
    ['auto flex', '2 1 1', 'no yes no'],
    ['auto flex auto', '1 1 2 1', 'yes no no yes'],
    ['auto auto', '2 1', 'yes yes'],
    ['flex flex', '1 1', 'no no'],
    ['fill', '1 1', 'no no'],
    ['', '1', 'yes'],
  ])('names the cells of an auto column: %s, spans %s', (columns, spans, own) => {
    const track: Record<string, () => GridTrack> = { auto: () => GridTrack.auto, flex: () => GridTrack.flex(), fill: () => GridTrack.autoFill(80) };
    const grid = new Grid(columns.split(' ').filter(Boolean).map((column) => track[column]()));
    for (const span of spans.split(' ')) grid.add({ nodeKind: 'text', content: 'x', role: 'bodyM', gridSpan: Number(span) } as never);

    const cells = lowerVisualNode(grid as unknown as VisualNodeValue, ctx).children;
    expect(cells.map((cell) => ((cell.attributes['class'] ?? '').split(' ').includes('eq-own-width') ? 'yes' : 'no')).join(' ')).toBe(own);
  });

  it('a flexible track lowers to a minmax of its minimum, and 0 with none (#2722)', () => {
    const grid = new Grid([GridTrack.flex(2, 64.5), GridTrack.flex(1, 0), GridTrack.fixed(40)], 10);
    const style = effectiveStyle(lowerVisualNode(grid as unknown as VisualNodeValue, ctx));
    expect(style).toContain('grid-template-columns: minmax(64.5px, 2fr) minmax(0, 1fr) 40px');
  });

  it('weights under 1 are written in proportion, the least of them as 1fr (#2722)', () => {
    const grid = new Grid([GridTrack.flex(0.5, 64), GridTrack.flex(0.3, 64), GridTrack.flex(0.2, 64), GridTrack.flex(0)], 0);
    const style = effectiveStyle(lowerVisualNode(grid as unknown as VisualNodeValue, ctx));
    expect(style).toContain('grid-template-columns: minmax(64px, 2.5fr) minmax(64px, 1.5fr) minmax(64px, 1fr) minmax(0, 0fr)');
  });

  it('refuses a flexible minimum that is no width, as C# does (#2722)', () => {
    for (const min of [-1, Infinity, NaN]) {
      expect(() => GridTrack.flex(1, min)).toThrow(/finite minimum of at least 0dp/);
      expect(thrownType(() => GridTrack.flex(1, min))).toBe('System.ArgumentOutOfRangeException');
    }
  });

  it('two flexible tracks are equal when their weights and their minimums are, as in C# (#2722)', () => {
    expect(equals(GridTrack.flex(1, 64), GridTrack.flex(1, 64))).toBe(true);
    expect(equals(GridTrack.flex(1, 64), GridTrack.flex(1, 200))).toBe(false);
    expect(equals(GridTrack.flex(), GridTrack.flex(1, 64))).toBe(false);
    expect(equals(GridTrack.flex(1, 0), GridTrack.flex())).toBe(true);
  });

  it('an auto-fill track lowers to a repeat of a minmax', () => {
    const grid = new Grid([GridTrack.autoFill(210)], 10, null, { width: { kind: 'fill', value: 0 } as never });

    const style = effectiveStyle(lowerVisualNode(grid as unknown as VisualNodeValue, ctx));
    expect(style).toContain('grid-template-columns: repeat(auto-fill, minmax(min(210px, 100%), 1fr))');
  });

  it('refuses an auto-fill track beside another, as the C# constructor does', () => {
    expect(() => new Grid([GridTrack.autoFill(210), GridTrack.fixed(40)])).toThrow(/whole column list/);
    expect(() => GridTrack.autoFill(210, 0.5)).toThrow(/weight of at least 1/);
    expect(() => GridTrack.autoFill(210, Infinity)).toThrow(/weight of at least 1/);
    expect(() => GridTrack.autoFill(Infinity)).toThrow(/minimum of at least 1dp/);
    expect(() => GridTrack.autoFill(0.000001)).toThrow(/minimum of at least 1dp/);
  });
});
