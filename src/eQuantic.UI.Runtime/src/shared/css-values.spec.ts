/**
 * The text of a number in a style is worked out once and remembered (#3116): what it is, the C# `TokenCss` holds and
 * `float-seams.spec.ts` compares. Here, that asking again answers the same and works nothing out.
 */
import { afterEach, describe, expect, it, vi } from 'vitest';
import { floatText, num, px } from './css-values';

/** How many times a text is worked out: each reads the value's thirty digits once. */
const workedOut = () => vi.spyOn(Number.prototype, 'toExponential');

afterEach(() => vi.restoreAllMocks());

describe('the text of a float', () => {
  it('is worked out once, however many times a page asks for it', () => {
    const spy = workedOut();
    const asked = () => [px(11.51), px(-0.51), num(1.23451), floatText(Math.fround(1.23451), 6)];

    const first = asked();
    expect(spy).toHaveBeenCalledTimes(4);
    for (let render = 0; render < 100; render++) expect(asked()).toEqual(first);

    expect(spy).toHaveBeenCalledTimes(4);
    expect(first).toEqual(['11.51px', '-0.51px', '1.2345', '1.23451']);
  });

  it('keeps a negative zero apart from a zero, and one count of places from another', () => {
    for (let ask = 0; ask < 2; ask++) {
      expect([floatText(-0, 2), floatText(0, 2), floatText(-0, 2)]).toEqual(['-0', '0', '-0']);
      expect([floatText(0.125, 2), floatText(0.125, 4), floatText(0.125, 2)]).toEqual(['0.13', '0.125', '0.13']);
      expect([floatText(NaN, 2), floatText(-Infinity, 2)]).toEqual(['NaN', '-Infinity']);
    }
  });

  it('is the same after an animation asked for more values than are kept, and the store starts over', () => {
    const values = Array.from({ length: 10_000 }, (_, i) => Math.fround(i / 1000 + 0.0005));
    const first = values.map((value) => floatText(value, 4));
    const spy = workedOut();

    expect(values.map((value) => floatText(value, 4))).toEqual(first);

    expect(spy.mock.calls.length, 'a store that kept them all would work none out').toBeGreaterThan(5_000);
    expect(first[1]).toBe('0.0015');
  });
});
