import { describe, expect, it } from 'vitest';
import { arrayIndex, arraySet } from './array-element';

describe('an element of an array', () => {
  it('is written where the array has it, and answers the value', () => {
    const names = ['a', 'b'];
    expect(arraySet(names, 1, 'c')).toBe('c');
    expect(names).toEqual(['a', 'c']);
  });

  it('is refused outside the array, which keeps its length', () => {
    const names = ['a'];
    for (const at of [1, -1, 5n]) {
      expect(() => arraySet(names, at, 'c')).toThrow('Index was outside the bounds of the array.');
      expect(() => arrayIndex(names, at)).toThrow('Index was outside the bounds of the array.');
    }
    expect(names).toEqual(['a']);
  });

  it('is a place a long subscript names as the number it is', () => {
    expect(arrayIndex(['a', 'b'], 1n)).toBe(1);
  });

  it('is refused off an array that is not there', () => {
    expect(() => arraySet(null as unknown as string[], 0, 'c')).toThrow('Object reference not set');
  });

  it('is a byte of the bytes a file hands over', () => {
    const bytes = new Uint8Array(2);
    expect(arraySet(bytes, 1, 7)).toBe(7);
    expect([...bytes]).toEqual([0, 7]);
    expect(() => arraySet(bytes, 2, 7)).toThrow('Index was outside the bounds of the array.');
  });
});
