import { describe, it, expect } from 'vitest';
import { box } from './box';
import { Decimal } from './decimal';
import { is } from './exceptions';
import { maxBy, minBy } from './linq';
import { order as sortOrder } from './list';
import { asReference } from './marks';
import { comparedTo, comparerOf, type Ordering } from './ordering';
import { count, first, last, order, orderBy, skip, take, thenBy, where } from './query';
import type { SortOrder } from './sort';

const by = <T>(ordering: Ordering): SortOrder<T> => sortOrder<T>(ordering, 'comparable');
const number = by<number>('value');
const text = by<string>('text');

/** A key that says when it is read. */
function reading(): { log: string[]; key: (name: string) => (item: number) => number } {
  const log: string[] = [];
  return { log, key: (name) => (item) => (log.push(name + item), item) };
}

// Every answer below was measured on .NET 10; the conformance suite runs the same calls on both sides.
describe('an ordering (#2767, #2991)', () => {
  it("reads every element's first key, then every element's second, each once", () => {
    const { log, key } = reading();
    expect([...thenBy(orderBy([3, 1, 2], key('a'), number), key('b'), number)]).toEqual([1, 2, 3]);
    expect(log.join('')).toBe('a3a1a2b3b1b2');
  });

  it('reads nothing until it is walked, and then the source as it is', () => {
    const { log, key } = reading();
    const source = [3, 1];
    const query = orderBy(source, key('a'), number);
    expect(log).toEqual([]);
    source.push(2);
    expect(query.toArray()).toEqual([1, 2, 3]);
    expect(source).toEqual([3, 1, 2]);
  });

  it('reads no key to be counted, and none of a single element', () => {
    const { log, key } = reading();
    expect(count(orderBy([3, 1], key('a'), number))).toBe(2);
    expect(orderBy([3], key('a'), number).toArray()).toEqual([3]);
    expect(log).toEqual([]);
  });

  it('counts a part of it and finds its first as .NET does, and cuts a part of a part', () => {
    const { log, key } = reading();
    const query = thenBy(orderBy([3, 1, 2], key('a'), number), key('b'), number);
    expect(count(take(query, 2))).toBe(2);
    expect(count(skip(query, 5))).toBe(0);
    expect(log).toEqual([]);
    expect(first(take(query, 1))).toBe(1);
    expect(log.join('')).toBe('a3b3a1b1a2');
    expect(take(skip(query, 1), 1).toArray()).toEqual([2]);
    expect(skip(take(query, 2), 1).toArray()).toEqual([2]);
    expect(skip(take(query, 2), 3).toArray()).toEqual([]);
    expect(take(query, -1).toArray()).toEqual([]);
    expect(last(take(query, 2))).toBe(2);
    expect(last(skip(query, 1))).toBe(3);
  });

  it('finds the first in one walk, and reads a second key only where the first ties', () => {
    const { log, key } = reading();
    expect(first(thenBy(orderBy([3, 1, 2], key('a'), number), key('b'), number))).toBe(1);
    expect(log.join('')).toBe('a3b3a1b1a2');
  });

  it('keeps the order of the source where every key ties, whichever way it goes', () => {
    const rows = [
      { k: 1, n: 'a' },
      { k: 0, n: 'b' },
      { k: 1, n: 'c' },
    ];
    expect(
      orderBy(rows, (row) => row.k, number, true)
        .toArray()
        .map((row) => row.n),
    ).toEqual(['a', 'c', 'b']);
  });

  it('refines an ordering that is held, and leaves it as it was', () => {
    const held = orderBy([1, 2, 3, 4], (n) => n % 2, number);
    expect(thenBy(held, (n) => n, number, true).toArray()).toEqual([4, 2, 3, 1]);
    expect(held.toArray()).toEqual([2, 4, 1, 3]);
    expect(take(held, 1).toArray()).toEqual([2]);
  });

  it('is a source as any other query, and takes one', () => {
    expect(
      where(
        order(
          where([3, 1, 2], (n) => n !== 1),
          number,
          true,
        ),
        (n) => n > 2,
      ).toArray(),
    ).toEqual([3]);
  });

  it('orders text in the current culture, and by the comparer it is handed', () => {
    expect(order(['b', 'B', 'a', 'C'], text).toArray()).toEqual(['a', 'b', 'B', 'C']);
    const ordinal: SortOrder<string> = {
      compare: (a, b) => (a < b ? -1 : a > b ? 1 : 0),
      kind: 'comparer',
      name: 'System.StringComparer',
    };
    expect(order(['b', 'B', 'a', 'C'], ordinal).toArray()).toEqual(['B', 'C', 'a', 'b']);
  });

  it('refuses a null source and a null key by the name .NET gives each', () => {
    expect(() => orderBy(null as never, (n: number) => n, number)).toThrow(/source/);
    expect(() => orderBy([1], null as never, number)).toThrow(/keySelector/);
  });

  it('says why an ordering that came as data takes no second key', () => {
    expect(() => thenBy([1, 2], (n: number) => n, number)).toThrow(/Order it again with OrderBy/);
  });
});

describe('minBy and maxBy', () => {
  it('read each key once, in the order of the source, and keep the first of two equal', () => {
    const { log, key } = reading();
    expect(minBy([3, 1, 2], key('a'), number)).toBe(1);
    expect(log.join('')).toBe('a3a1a2');
    expect(maxBy(['bb', 'aa', 'c'], (word) => word.length, number)).toBe('bb');
  });

  it('pass a null key over while there is another', () => {
    expect(minBy([null, 'b', 'a'], (word: string | null) => word, by<string | null>('text'))).toBe(
      'a',
    );
    expect(maxBy([null, null], (word: null) => word, by<null>('text'))).toBe(null);
  });

  it('answer null for no element where the type takes one, and throw where it does not', () => {
    expect(minBy([] as number[], (n) => n, number, true)).toBe(null);
    expect(() => maxBy([] as number[], (n) => n, number)).toThrow('Sequence contains no elements');
  });
});

describe('the comparer of an ordering', () => {
  it('compares a tuple by its items in turn, each as its own type', () => {
    const compare = comparerOf(['value', 'text']) as (a: unknown, b: unknown) => number;
    expect(compare([9, 'b'], [10, 'a'])).toBeLessThan(0);
    expect(compare([9, 'a'], [9, 'B'])).toBeLessThan(0);
    expect(compare([9, 'a'], [9, 'a'])).toBe(0);
    expect(compare(null, [9, 'a'])).toBeLessThan(0);
  });

  it('is one function for each ordering, a tuple and an enum included', () => {
    expect(comparerOf(['value', { Low: 0, High: 1 }])).toBe(
      comparerOf(['value', { High: 1, Low: 0 }]),
    );
    expect(comparerOf(['value', 'text'])).not.toBe(comparerOf(['text', 'value']));
  });

  it('compares a key held as an object by the type its value shows', () => {
    const compare = comparerOf('boxed') as (a: unknown, b: unknown) => number;
    expect(compare(9, 10)).toBeLessThan(0);
    expect(compare('b', 'B')).toBeLessThan(0);
    expect(compare(Decimal.from('9'), Decimal.from('10'))).toBeLessThan(0);
    expect(compare(null, 1)).toBeLessThan(0);
  });

  it('compares a tuple held as an object by its items in turn, and refuses one of another arity', () => {
    const compare = comparerOf('boxed') as (a: unknown, b: unknown) => number;
    expect(compare([9, 'b'], [10, 'a'])).toBeLessThan(0);
    expect(compare([9, 'a'], [9, 'B'])).toBeLessThan(0);
    expect(compare([9, null], [9, 'a'])).toBeLessThan(0);
    expect(() => compare([9], [9, 'a'])).toThrow(
      "Argument must be of type System.ValueTuple`1[System.Int32]. (Parameter 'other')",
    );
  });

  it('orders a boxed char by its code, alone and in a tuple, and refuses a text beside it', () => {
    const compare = comparerOf('boxed') as (a: unknown, b: unknown) => number;
    const char = (value: string) => box(value, 'System.Char');
    expect(compare(char('a'), char('B'))).toBeGreaterThan(0);
    expect(compare('a', 'B')).toBeLessThan(0);
    expect(compare([1, char('a')], [1, char('B')])).toBeGreaterThan(0);
    expect(() => compare(char('a'), 'a')).toThrow('Object must be of type Char.');
    expect(() => compare('a', char('a'))).toThrow('Object must be of type String.');
    expect(() => compare([1, char('a')], [1, 'a'])).toThrow(
      "Argument must be of type System.ValueTuple`2[System.Int32,System.Char]. (Parameter 'other')",
    );
  });

  it('orders two tuples by the first items that differ, whatever type the objects after them are', () => {
    const compare = comparerOf('boxed') as (a: unknown, b: unknown) => number;
    expect(compare([1, 'x'], [2, 5])).toBeLessThan(0);
    expect(compare([2, [1, 2]], [1, [1, 2, 3]])).toBeGreaterThan(0);
    expect(() => compare([1, 'x'], [1, 5])).toThrow('Argument must be of type');
  });

  it('answers for one object beside itself and for a null, and throws for a list, which is no tuple', () => {
    const compare = comparerOf('boxed') as (a: unknown, b: unknown) => number;
    const one = {};
    expect(compare(one, one)).toBe(0);
    expect(compare(null, one)).toBeLessThan(0);
    expect(() => compare(asReference([1]), asReference([2]))).toThrow(/IComparable/);
    const listed = comparerOf('reference') as (a: unknown, b: unknown) => number;
    expect(() => listed([1], [2])).toThrow(/IComparable/);
    expect(() => listed(() => 1, () => 2)).toThrow(/IComparable/);
    expect(listed('b', 'B')).toBeLessThan(0);
  });

  it('asks a class for the IComparable it declares, the second one too, and takes no method of that name for it', () => {
    class Inch {
      static $interfaces = ['System.IComparable'];
      constructor(readonly v: number) {}
      compareTo(other: unknown): number {
        return other instanceof Inch ? this.v - other.v : 1;
      }
    }
    class Named extends Inch {
      static $interfaces = [];
    }
    for (const ordering of ['boxed', 'reference'] as const) {
      const compare = comparerOf(ordering) as (a: unknown, b: unknown) => number;
      expect(compare(new Inch(1), new Inch(2))).toBeLessThan(0);
      expect(compare({}, new Inch(2))).toBeLessThan(0);
      expect(() => compare(new Named(1), new Named(2))).toThrow(/IComparable/);
      expect(compare(Decimal.from('1'), Decimal.from('2'))).toBeLessThan(0);
    }
  });

  it('refuses two keys of different types, and one that does not compare', () => {
    const compare = comparerOf('boxed') as (a: unknown, b: unknown) => number;
    for (const [a, b] of [
      [1, 'a'],
      [{}, {}],
    ]) {
      let thrown: unknown;
      try {
        compare(a, b);
      } catch (error) {
        thrown = error;
      }
      expect(is(thrown, 'System.ArgumentException')).toBe(true);
    }
  });
});

describe('CompareTo through IComparable<T> (#3290)', () => {
  it('compares a value as its own type does, by what it is', () => {
    expect(comparedTo(2, 10)).toBeLessThan(0);
    expect(comparedTo('b', 'a')).toBeGreaterThan(0);
    expect(comparedTo('a', 'B')).toBeLessThan(0);
    expect(comparedTo(true, false)).toBeGreaterThan(0);
    expect(comparedTo(Decimal.from('9.0'), Decimal.from('9'))).toBe(0);
    expect(comparedTo([1, 'b'], [1, 'a'])).toBeGreaterThan(0);
  });

  it('compares a box by its type with a value that is in none', () => {
    expect(comparedTo(box('b', 'c'), 'a')).toBeGreaterThan(0);
    expect(comparedTo(box('b', 'c'), null)).toBe(1);
  });

  it("orders a Guid's text by its digits, and no other text", () => {
    expect(comparedTo('a', 'B', 'value')).toBeGreaterThan(0);
  });

  it('orders each item of a tuple as its type does, where the value does not show it', () => {
    expect(comparedTo([1, 'a'], [1, 'B'], [undefined, 'value'])).toBeGreaterThan(0);
    expect(comparedTo(['average'], ['high'], [{ low: 0, high: 1, average: 2 }])).toBeGreaterThan(0);
    expect(comparedTo([[2, 'a'], 1], [[2, 'B'], 1], [[undefined, 'value'], undefined])).toBeGreaterThan(0);
    expect(comparedTo([null, 'a'], [null, 'B'], ['value', 'value'])).toBeGreaterThan(0);
    // A char held as the interface is in a box, which says its type, and an object's comparer asks both what they are.
    expect(comparedTo([box('a', 'c')], ['B'], ['value'])).toBeGreaterThan(0);
    expect(comparedTo([box('a', 'c')], [box('B', 'c')], ['boxed'])).toBeGreaterThan(0);
    expect(() => comparedTo([1], ['a'], ['boxed'])).toThrow('Object must be of type Int32.');
    expect(() => comparedTo([{}], [{}], ['reference'])).toThrow('At least one object must implement IComparable.');
  });

  it("calls an app's CompareTo with what it is handed, a null included", () => {
    const weight = { grams: 5, compareTo: (other: { grams: number } | null) => (other === null ? 7 : 5 - other.grams) };
    expect(comparedTo(weight, { grams: 3 })).toBe(2);
    expect(comparedTo(weight, null)).toBe(7);
  });

  it('puts a null below every value, and throws where it is the one that compares', () => {
    expect(comparedTo(0, null)).toBe(1);
    let thrown: unknown;
    try {
      comparedTo(null, 1);
    } catch (error) {
      thrown = error;
    }
    expect(is(thrown, 'System.NullReferenceException')).toBe(true);
  });
});

describe('what a sorted collection of generic code orders by (#3314)', () => {
  const shown = comparerOf('shown');
  const thrownBy = (a: unknown, b: unknown): unknown => {
    try {
      shown(a, b);
    } catch (error) {
      return error;
    }
    return undefined;
  };

  it('orders two values by what each shows it is', () => {
    expect(shown('a', 'B')).toBeLessThan(0);
    expect(shown(Decimal.from('9'), Decimal.from('10'))).toBeLessThan(0);
    expect(shown(NaN, 1)).toBeLessThan(0);
    expect(shown(10n, 9n)).toBeGreaterThan(0);
    expect(shown([1, 'a'], [1, 'B'])).toBeLessThan(0);
  });

  it('puts a null first, alone and in a tuple', () => {
    expect(shown(null, 'a')).toBe(-1);
    expect(shown('a', null)).toBe(1);
    expect(shown(null, undefined)).toBe(0);
    expect(shown([null, 1], ['a', 1])).toBe(-1);
  });

  it('throws for two of a type that does not compare, and not for one beside itself', () => {
    const loose = { n: 1 };
    expect(shown(loose, loose)).toBe(0);
    expect(is(thrownBy(loose, { n: 1 }), 'System.ArgumentException')).toBe(true);
    expect(is(thrownBy(asReference([1]), asReference([1])), 'System.ArgumentException')).toBe(true);
  });

  it('is one comparer inside a tuple the generic code names', () => {
    expect(comparerOf(['shown', 'value'])(['a', 2], ['B', 1])).toBeLessThan(0);
    expect(comparerOf(['shown', 'value'])).toBe(comparerOf(['shown', 'value']));
  });
});
