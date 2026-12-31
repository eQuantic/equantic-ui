import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import { bagEntries, bagSize, Dictionary, dictionary, keyText } from './dictionary';
import { pair } from './tuples';
import { dec } from './decimal';
import { dateTime, TimeSpan } from './datetime';
import { equals } from './equals';
import { tupleText } from './plain-text';
import { mapGet } from './overflow';

// Every order below was measured on .NET 10: a dictionary enumerates by slot, and an insertion takes
// the slot freed last.
const keysOf = <K>(d: Dictionary<K, unknown>): K[] => d.keys();

describe('Dictionary — enumeration by slot, as .NET enumerates', () => {
  it('keeps insertion order for integer keys, which a plain object sorted', () => {
    const d = dictionary<number, number>();
    d.set(3, 30);
    d.set(1, 10);
    expect(d.keys()).toEqual([3, 1]);
    expect(d.values()).toEqual([30, 10]);
  });

  it('keeps insertion order for keys that look like integers', () => {
    const d = dictionary<string, number>([
      ['2', 2],
      ['1', 1],
    ]);
    expect(d.keys()).toEqual(['2', '1']);
  });

  it('gives a new key the slot a removal freed', () => {
    const d = dictionary<string, number>([
      ['a', 1],
      ['b', 2],
      ['c', 3],
    ]);
    d.delete('a');
    d.set('d', 4);
    expect(keysOf(d)).toEqual(['d', 'b', 'c']);
  });

  it('reuses the slot freed last first', () => {
    const abc = (): Dictionary<string, number> =>
      dictionary<string, number>([
        ['a', 1],
        ['b', 2],
        ['c', 3],
      ]);
    const first = abc();
    first.delete('b');
    first.delete('a');
    first.set('x', 0).set('y', 0);
    expect(keysOf(first)).toEqual(['x', 'y', 'c']);
    const second = abc();
    second.delete('a');
    second.delete('b');
    second.set('x', 0).set('y', 0);
    expect(keysOf(second)).toEqual(['y', 'x', 'c']);
  });

  it('keeps a key in its slot when its value is written again', () => {
    const d = dictionary<string, number>([
      ['a', 1],
      ['b', 2],
    ]);
    d.set('a', 10);
    expect([...d].map(([k, v]) => `${k}=${v}`)).toEqual(['a=10', 'b=2']);
  });

  it('enumerates a copy compacted, in the order of what it copies', () => {
    const d = dictionary<string, number>([
      ['a', 1],
      ['b', 2],
      ['c', 3],
    ]);
    d.delete('a');
    const copy = dictionary(d);
    copy.set('a', 1);
    expect(keysOf(copy)).toEqual(['b', 'c', 'a']);
  });

  it('starts from the first slot after Clear', () => {
    const d = dictionary<string, number>([
      ['a', 1],
      ['b', 2],
    ]);
    d.delete('a');
    d.clear();
    d.set('z', 1).set('y', 2);
    expect(keysOf(d)).toEqual(['z', 'y']);
    expect(d.size).toBe(2);
  });

  it('counts what it holds, freed slots aside', () => {
    const d = dictionary<number, number>([
      [1, 1],
      [2, 2],
    ]);
    d.delete(1);
    expect(d.size).toBe(1);
    expect(d.delete(1)).toBe(false);
  });
});

describe('Dictionary — keys found by identity', () => {
  it('keeps each key in its own type', () => {
    const d = dictionary<number, string>([
      [3, 'c'],
      [1, 'a'],
    ]);
    let total = 0;
    for (const key of d.keys()) total += key;
    expect(total).toBe(4);
  });

  it('finds NaN as NaN, the way a double equals itself in .NET', () => {
    const d = dictionary<number, string>([[NaN, 'nan']]);
    expect(d.get(NaN)).toBe('nan');
  });

  it('tells a number from the string of its digits', () => {
    const d = dictionary<unknown, string>([[1, 'number']]);
    expect(d.has('1')).toBe(false);
  });

  it('finds a long by its value', () => {
    const d = dictionary<bigint, string>([[9007199254740993n, 'big']]);
    expect(d.get(9007199254740993n)).toBe('big');
  });

  it('finds a class instance by reference', () => {
    const one = { id: 1 };
    const d = dictionary<object, string>([[one, 'one']]);
    expect(d.has({ id: 1 })).toBe(false);
    expect(d.get(one)).toBe('one');
  });

  it('holds "__proto__" as any other key', () => {
    const d = dictionary<string, number>([['__proto__', 1]]);
    expect(d.get('__proto__')).toBe(1);
    expect(d.keys()).toEqual(['__proto__']);
  });
});

describe('Dictionary — keys found by value', () => {
  const pt = (x: number, y: number) => ({ x, y });

  it('finds a record key by value, not by reference', () => {
    const d = dictionary<{ x: number; y: number }, string>(null, true);
    d.set(pt(1, 2), 'a');
    expect(d.get(pt(1, 2))).toBe('a');
    expect(d.has(pt(9, 9))).toBe(false);
  });

  it('writes an equal key over the one there, in its slot', () => {
    const d = dictionary<{ x: number; y: number }, number>(null, true);
    d.set(pt(1, 2), 10);
    d.set(pt(5, 5), 50);
    d.set(pt(1, 2), 20);
    expect(d.size).toBe(2);
    expect(d.values()).toEqual([20, 50]);
  });

  it('frees the slot of an equal key and reuses it', () => {
    const d = dictionary<{ x: number; y: number }, number>(
      [
        [pt(1, 1), 1],
        [pt(2, 2), 2],
      ],
      true,
    );
    expect(d.delete(pt(1, 1))).toBe(true);
    expect(d.delete(pt(1, 1))).toBe(false);
    d.set(pt(3, 3), 3);
    expect(d.keys()).toEqual([pt(3, 3), pt(2, 2)]);
  });

  it('compares a tuple element by element', () => {
    const d = dictionary<[number, number], string>([[[1, 2], 'a']], true);
    expect(d.get([1, 2])).toBe('a');
    expect(d.get([2, 1])).toBeUndefined();
  });

  it('finds a decimal and a date by their own equals', () => {
    const decimals = dictionary<unknown, string>([[dec('1.50'), 'd']], true);
    expect(decimals.get(dec('1.5'))).toBe('d');
    const dates = dictionary<unknown, number>([[dateTime.of(2026, 1, 1), 1]], true);
    expect(dates.get(dateTime.of(2026, 1, 1))).toBe(1);
  });
});

describe("Dictionary — keys found by their own equality ('own')", () => {
  /** A record's twin: a class with its own `equals`, and the `getHashCode` eqc writes beside it. */
  class Point {
    constructor(
      readonly x: number,
      readonly y: number,
    ) {}
    equals(other: unknown): boolean {
      return other instanceof Point && other.x === this.x && other.y === this.y;
    }
    getHashCode(): number {
      return Math.imul(this.x, 31) + this.y;
    }
  }
  /** A class that overrides Equals and not GetHashCode (CS0659): .NET's table never compares two of
   *  them, since they hash by their identities. */
  class Unhashed {
    constructor(readonly v: number) {}
    equals(other: unknown): boolean {
      return other instanceof Unhashed && other.v === this.v;
    }
  }
  /** A class that keeps object's Equals: no `equals` of its own. */
  class Plain {
    constructor(readonly v: number) {}
  }

  it('finds a key whose value has an equals by that equals, as object keys a record in .NET', () => {
    const d = dictionary<unknown, string>(null, 'own');
    d.set(new Point(1, 2), 'a');
    d.set(new Point(1, 2), 'b');
    expect(d.size).toBe(1);
    expect(d.get(new Point(1, 2))).toBe('b');
    expect(d.delete(new Point(1, 2))).toBe(true);
    expect(d.size).toBe(0);
  });

  it('finds a key whose equals has no hash beside it only as itself, as .NET hashes it by its identity', () => {
    const d = dictionary<unknown, number>(null, 'own');
    const first = new Unhashed(1);
    d.set(first, 1);
    d.set(new Unhashed(1), 2);
    expect(d.size).toBe(2);
    expect(d.get(first)).toBe(1);
  });

  it('finds an instance with no equals of its own by reference', () => {
    const d = dictionary<unknown, number>(null, 'own');
    const first = new Plain(1);
    d.set(first, 1);
    d.set(new Plain(1), 2);
    expect(d.size).toBe(2);
    expect(d.get(first)).toBe(1);
  });

  it('keeps a primitive key in its own type, NaN found as NaN', () => {
    const d = dictionary<unknown, number>(null, 'own');
    d.set(1, 1);
    d.set('1', 2);
    d.set(NaN, 3);
    expect(d.size).toBe(3);
    expect(d.get(1)).toBe(1);
    expect(d.get(NaN)).toBe(3);
  });

  it('finds a decimal and a date by their own equals', () => {
    const d = dictionary<unknown, number>(null, 'own');
    d.set(dec('1.0'), 1);
    d.set(dec('1'), 2);
    d.set(dateTime.of(2026, 1, 2), 3);
    expect(d.size).toBe(2);
    expect(d.get(dec('1.00'))).toBe(2);
    expect(d.has(dateTime.of(2026, 1, 2))).toBe(true);
  });

  it("compares a tuple and an anonymous type by their members, having no twin to carry an equals", () => {
    const d = dictionary<unknown, number>(null, 'own');
    d.set([1, 'a'], 1);
    d.set({ x: 1 }, 2);
    expect(d.get([1, 'a'])).toBe(1);
    expect(d.get({ x: 1 })).toBe(2);
    expect(d.size).toBe(2);
  });

  it('tells a value from one of another kind, as Equals(object) does', () => {
    const date = dateTime.of(2026, 1, 2);
    const span = new TimeSpan(date.ticks);
    expect(dec('1').equals(date)).toBe(false);
    expect(span.equals(date)).toBe(false);
    expect(date.equals(span)).toBe(false);
    const d = dictionary<unknown, string>(null, 'own');
    d.set(date, 'date');
    d.set(span, 'span');
    d.set(dec('1'), 'one');
    expect(d.size).toBe(3);
    expect(d.get(new TimeSpan(date.ticks))).toBe('span');
  });

  it('tells an anonymous type from a record with the same members, as their Equals does', () => {
    const d = dictionary<unknown, number>(null, 'own');
    d.set({ x: 1, y: 2 }, 1);
    d.set(new Point(1, 2), 2);
    expect(d.size).toBe(2);
  });

  it('finds a value by its own equality when ContainsValue is asked so', () => {
    const d = dictionary<string, unknown>([
      ['p', new Point(1, 2)],
      ['q', new Plain(1)],
    ]);
    expect(d.containsValue(new Point(1, 2), 'own')).toBe(true);
    expect(d.containsValue(new Plain(1), 'own')).toBe(false);
    expect(d.containsValue(new Point(1, 2))).toBe(false);
  });
});

describe('Dictionary — a change while its pairs are walked', () => {
  const modified = 'Collection was modified; enumeration operation may not execute.';
  const three = () =>
    dictionary<number, number>([
      [1, 1],
      [2, 2],
      [3, 3],
    ]);

  it('ends the walk a new key breaks into, as .NET\'s enumerator does, where it never ended', () => {
    const d = three();
    let steps = 0;
    expect(() => {
      for (const [key] of d) {
        d.set(key + 10, 0);
        if (++steps > 50) break;
      }
    }).toThrow(modified);
    expect(steps).toBe(1);
  });

  it('ends it for a key added on the last step, and for one that takes a freed slot', () => {
    const last = three();
    expect(() => {
      for (const [key] of last) if (key === 3) last.set(99, 0);
    }).toThrow(modified);
    const freed = three();
    freed.delete(1);
    expect(() => {
      for (const [key] of freed) if (key === 3) freed.set(99, 0);
    }).toThrow(modified);
  });

  it('lets an overwrite, a removal and Clear run on, as .NET does', () => {
    const d = three();
    for (const [key, value] of d) d.set(key, value * 10);
    expect(d.values()).toEqual([10, 20, 30]);
    for (const [key] of d) if (key === 2) d.delete(key);
    expect(d.keys()).toEqual([1, 3]);
    let seen = 0;
    for (const _ of d) {
      seen++;
      d.clear();
    }
    expect(seen).toBe(1);
    expect(d.size).toBe(0);
  });
});

describe('Dictionary — a null key', () => {
  it('is refused by every member, with .NET\'s words', () => {
    const d = dictionary<string | null, number>([['a', 1]]);
    const refusal = "Value cannot be null. (Parameter 'key')";
    expect(() => d.has(null)).toThrow(refusal);
    expect(() => d.get(null)).toThrow(refusal);
    expect(() => d.set(null, 1)).toThrow(refusal);
    expect(() => d.delete(null)).toThrow(refusal);
    expect(() => d.tryAdd(null, 1)).toThrow(refusal);
    expect(() => dictionary<string | null, number>([[null, 1]])).toThrow(refusal);
    expect(dictionary<string | null, number>(null, true).has('a')).toBe(false);
    expect(() => dictionary<string | null, number>(null, true).has(null)).toThrow(refusal);
    expect(d.size).toBe(1);
  });
});

describe('Dictionary — TryAdd and ContainsValue', () => {
  it('adds a key that is not there and keeps the value of one that is', () => {
    const d = dictionary<string, number>([['a', 1]]);
    expect(d.tryAdd('a', 2)).toBe(false);
    expect(d.tryAdd('b', 3)).toBe(true);
    expect(d.get('a')).toBe(1);
    expect(d.size).toBe(2);
    expect(() => d.tryAdd(null as unknown as string, 0)).toThrow("Value cannot be null. (Parameter 'key')");
  });

  it('finds a value as SameValueZero, or by value when asked', () => {
    const d = dictionary<string, unknown>([
      ['n', NaN],
      ['p', { x: 1 }],
    ]);
    expect(d.containsValue(NaN)).toBe(true);
    expect(d.containsValue({ x: 1 })).toBe(false);
    expect(d.containsValue({ x: 1 }, true)).toBe(true);
    d.delete('n');
    expect(d.containsValue(NaN)).toBe(false);
  });
});

describe('Dictionary — the pairs it enumerates', () => {
  it('destructures a pair and reads its key and value', () => {
    const d = dictionary<number, string>([
      [3, 'c'],
      [1, 'a'],
    ]);
    const seen: string[] = [];
    for (const [key, value] of d) seen.push(`${key}${value}`);
    expect(seen).toEqual(['3c', '1a']);
    expect([...d].map((kv) => kv.key * 10)).toEqual([30, 10]);
    expect([...d].map((kv) => kv.value)).toEqual(['c', 'a']);
  });

  it('compares two pairs by value, as a KeyValuePair does', () => {
    expect(equals(pair(1, 'a'), pair(1, 'a'))).toBe(true);
    expect(equals(pair(1, 'a'), pair(1, 'b'))).toBe(false);
  });

  it('equals only itself, as a .NET dictionary does', () => {
    const d = dictionary<number, number>([[1, 1]]);
    expect(equals(d, d)).toBe(true);
    expect(equals(d, dictionary<number, number>([[1, 1]]))).toBe(false);
    expect(equals(dictionary(), dictionary())).toBe(false);
  });
});

describe('Dictionary — the JSON it writes', () => {
  // A JSON object lists every integer-like name first, ascending, whatever order its text had, and a
  // page parses one before any code sees it (#437). The pairs keep the order the dictionary
  // enumerates in, and each key is written as a value of its type: a long, a decimal and a date by
  // their own toJSON, a bool as true or false, as the server writes them.
  it('writes its pairs in slot order, each key as a value of its type', () => {
    const d = dictionary<unknown, number>([
      ['b', 1],
      [3, 2],
      [true, 3],
      [9007199254740993n, 4],
      [dec('1.50'), 5],
      [dateTime.of(2026, 1, 2), 6],
    ]);
    expect(JSON.stringify(d)).toBe(
      '[["b",1],[3,2],[true,3],["9007199254740993",4],["1.50",5],["2026-01-02T00:00:00",6]]',
    );
  });

  it('writes a key the slot a removal freed took where the dictionary enumerates it', () => {
    const d = dictionary<number, string>([
      [3, 'c'],
      [1, 'a'],
      [2, 'b'],
    ]);
    d.delete(1);
    d.set(5, 'e');
    expect(JSON.stringify(d)).toBe('[[3,"c"],[5,"e"],[2,"b"]]');
  });

  // JSON has no number for NaN or the infinities, and JSON.stringify writes null for one: the key is
  // written as its text, which .NET reads back and writes the same way (DictionaryWireTests).
  it('writes a NaN or an infinite number key as its text', () => {
    const d = dictionary<number, string>([
      [NaN, 'n'],
      [Infinity, 'p'],
      [-Infinity, 'm'],
      [1.5, 'x'],
    ]);
    expect(JSON.stringify(d)).toBe('[["NaN","n"],["Infinity","p"],["-Infinity","m"],[1.5,"x"]]');
  });

  it('writes "__proto__" as a key like any other', () => {
    expect(JSON.stringify(dictionary<string, number>([['__proto__', 1]]))).toBe('[["__proto__",1]]');
  });

  // The bytes a Server Action receives for these arguments, which the server's own test posts
  // (ServerActionDictionaryTests): the two halves are held to one text.
  it('writes the arguments of a Server Action as the server reads them', () => {
    const body = JSON.stringify({
      actionId: 'eQuantic.UI.Server.Tests.ServerActionDictionaryTests+OrderActions/Echo',
      arguments: [
        dictionary<number, string>([
          [3, 'c'],
          [1, 'a'],
        ]),
        dictionary<string, number>([
          ['b', 1],
          ['10', 2],
          ['9', 3],
        ]),
      ],
    });
    expect(body).toBe(readFileSync('src/utils/__fixtures__/action-arguments.json', 'utf8').trim());
  });

  it('writes a key the way .NET writes it in a message', () => {
    expect(keyText(true)).toBe('True');
    expect(keyText(3)).toBe('3');
  });
});

describe('bagEntries / bagSize — a DOM bag in either form', () => {
  it('walks a dictionary and a plain object alike', () => {
    const d = dictionary<string, string>([
      ['b', '2'],
      ['a', '1'],
    ]);
    expect([...bagEntries(d)].map(([k, v]) => k + v)).toEqual(['b2', 'a1']);
    expect([...bagEntries({ b: '2', a: '1' })].map(([k, v]) => k + v)).toEqual(['b2', 'a1']);
    expect(bagSize(d)).toBe(2);
    expect(bagSize({ a: '1' })).toBe(1);
  });

  it('adds a new key, refuses one already there, and chains as an initializer writes it', () => {
    const d = dictionary<string, number>([['a', 1]]);
    expect(() => d.add('a', 2)).toThrow('An item with the same key has already been added. Key: a');
    expect(() => dictionary([['a', 1], ['a', 2]])).toThrow('Key: a');
    expect(dictionary<string, number>().set('a', 1).set('a', 2).get('a')).toBe(2);
    expect(dictionary<string, number>().add('a', 1).add('b', 2).size).toBe(2);
  });

  it('writes a key as its type does in what it refuses, a missing one included', () => {
    const tuple = dictionary<unknown, number>([[[1, true], 1]], true, undefined, [
      (v) => tupleText(v),
    ]);
    expect(() => tuple.add([1, true], 2)).toThrow('Key: (1, True)');
    expect(() => mapGet(tuple, [2, false])).toThrow("The given key '(2, False)' was not present");
    const sized = dictionary<string, number>(4, false, undefined, [(v) => String(v).toUpperCase()]);
    expect(() => sized.add('red', 1).add('red', 2)).toThrow('Key: RED');
  });

  it('writes a double as one where the type says so, and an integer with no sign on its zero', () => {
    const doubles = dictionary<number, number>(null, undefined, undefined, ['double'])
      .add(-0, 1)
      .add(1e21, 1);
    expect(() => doubles.add(-0, 2)).toThrow('Key: -0');
    expect(() => doubles.add(1e21, 2)).toThrow('Key: 1E+21');
    expect(() => dictionary<number, number>().add(-0, 1).add(-0, 2)).toThrow(/Key: 0$/);
  });
});

describe('dictionary refuses a null source by the name the compiler hands it (#726)', () => {
  it('refuses a named null, and reads an unnamed one as no source', () => {
    expect(() => dictionary(null, undefined, 'dictionary')).toThrow("Value cannot be null. (Parameter 'dictionary')");
    expect(() => dictionary(undefined, true, 'collection')).toThrow("(Parameter 'collection')");
    expect(dictionary(null, true).size).toBe(0);
    expect(dictionary([['a', 1]], undefined, 'collection').get('a')).toBe(1);
  });
});
