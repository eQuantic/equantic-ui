import { describe, expect, it } from 'vitest';
import { Drawing, Pressable, StyleDiff, VectorDrawing, VectorPaint, VectorShape } from './vocabulary';
import type { HtmlNode } from '../core/types';
import { withPatch } from '../utils/with-patch';

/**
 * The shapes of a drawing as inputs on the web (#674). The tree both producers write is pinned by the
 * component parity fixture; what is pinned here is what the client alone does with it: the press a
 * click makes, and the hover a path cannot draw refused as C# refuses it. The press of a key is `dom/press-keys.spec.ts`'s.
 */
describe('a drawing whose shapes are inputs', () => {
  const map = (pressed: string[]) =>
    new Drawing(
      new VectorDrawing(0, 0, 100, 100, [
        withPatch(new VectorShape('M0 0 L100 0 L0 100 Z', VectorPaint.solid({ r: 0, g: 0, b: 0, a: 255 }), undefined, undefined,
          undefined, undefined), { label: 'Porto', onPressed: () => pressed.push('Porto') }),
        new VectorShape('M0 0 L100 100', VectorPaint.none, VectorPaint.inherit, 1),
      ]),
      200,
    ).render() as HtmlNode;

  it('presses a shape on a click', () => {
    const pressed: string[] = [];
    const path = map(pressed).children[0] as HtmlNode;

    path.events['click']!(new MouseEvent('click'));

    expect(pressed).toEqual(['Porto']);
  });

  it('keeps a shape with nothing to do a picture, and the group in a reader\'s reach', () => {
    const svg = map([]);
    const line = svg.children[1] as HtmlNode;

    expect(svg.attributes['role']).toBe('group');
    expect(svg.attributes['aria-hidden']).toBeUndefined();
    expect(line.attributes['role']).toBeUndefined();
    expect(line.attributes['tabindex']).toBeUndefined();
    expect(Object.keys(line.events)).toEqual([]);
  });

  it('makes a pressable around it yield, as it yields to a button inside it', () => {
    const drawing = new Drawing(
      new VectorDrawing(0, 0, 100, 100, [
        withPatch(new VectorShape('M0 0 L100 0 L0 100 Z', VectorPaint.none, undefined, undefined, undefined, undefined), {
          onPressed: () => {},
        }),
      ]),
      200,
    );

    const outer = new Pressable(drawing, () => {}).render() as HtmlNode;

    expect(outer.tag, 'a button may not hold the shapes that are buttons').toBe('span');
    expect(outer.attributes['role']).toBe('button');
  });

  it('refuses a hover a path cannot draw, in the words C# uses', () => {
    expect(
      () =>
        withPatch(new VectorShape('M0 0 L1 1', VectorPaint.none, undefined, undefined, undefined, undefined), {
          hover: new StyleDiff({ elevation: 2 }),
        }),
    ).toThrow(/fill \(Background, one colour\)/);
  });
});
