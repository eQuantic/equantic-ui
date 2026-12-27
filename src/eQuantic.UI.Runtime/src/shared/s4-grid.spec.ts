import { describe, it, expect } from 'vitest';
import { lowerVisualNode } from './lowering';
import { effectiveStyle } from './style-atomizer';
import { photonTheme } from './design-system.generated';
import { SizeValue } from './value-types';
import { Box, BoxStyle, Grid, GridTrack, Stack } from './vocabulary';
import type { LoweringContext } from './lowering';
import type { VisualNodeValue } from './nodes';
import { equals } from '../utils/equals';
import { thrownType } from '../utils/test-thrown-type';

const ctx: LoweringContext = { textPrimary: photonTheme.textPrimary };

/** Spec S4 client lowering — the LITERAL strings the C# S4GridRealizerTests pin. */
describe('S4 grid lowering (C# cross-pin)', () => {
  it('lowers to CSS grid with tracks, gap pair and spans', () => {
    const grid = new Grid([GridTrack.flex(1), GridTrack.flex(3), GridTrack.fixed(240)], 12, 16, 'stretch', {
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

  it("where an item shorter than its row stands is the grid's align-items, and a stretch writes none (#3172)", () => {
    const aligned = (cross?: string) =>
      /align-items: ([a-z-]+)/.exec(effectiveStyle(lowerVisualNode(new Grid([GridTrack.flex()], 0, null, cross) as unknown as VisualNodeValue, ctx)))?.[1];
    expect(['start', 'center', 'end', 'stretch', undefined].map(aligned)).toEqual(['flex-start', 'center', 'flex-end', undefined, undefined]);
  });

  it('an item whose content fills is stretched, whatever the grid asks for (#3172)', () => {
    const sized = (height: SizeValue) => new Box(new BoxStyle({ height }));
    const held = (height: SizeValue, own: SizeValue = SizeValue.hug) => new Box(new BoxStyle({ height: own }), sized(height) as never);
    const layered = (height: SizeValue) => {
      const stack = new Stack();
      stack.add(sized(height) as never);
      return stack;
    };
    const self = (item: unknown, cross: string) => {
      const grid = new Grid([GridTrack.flex()], 0, null, cross);
      grid.add(item as never);
      return /align-self: ([a-z-]+)/.exec(effectiveStyle(lowerVisualNode(grid as unknown as VisualNodeValue, ctx).children[0]))?.[1];
    };

    expect(self(held(SizeValue.fill), 'center')).toBe('stretch');
    expect(self(held(SizeValue.fill), 'start')).toBe('stretch');
    expect(self(held(SizeValue.fill), 'stretch')).toBeUndefined();
    expect(self(held(SizeValue.fixed(24)), 'center')).toBeUndefined();
    expect(self(held(SizeValue.fill, SizeValue.fixed(60)), 'center')).toBeUndefined();
    expect(self(layered(SizeValue.fixed(24)), 'center')).toBeUndefined();
    expect(self(layered(SizeValue.fill), 'center')).toBe('stretch');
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
    const grid = new Grid([GridTrack.autoFill(210)], 10, null, 'stretch', { width: { kind: 'fill', value: 0 } as never });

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
