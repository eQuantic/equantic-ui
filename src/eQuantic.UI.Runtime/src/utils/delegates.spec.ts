import { setFlagsFromString } from 'node:v8';
import { runInNewContext } from 'node:vm';
import { describe, expect, it } from 'vitest';
import {
  addToEvent,
  boundDelegate,
  combineDelegate,
  delegateOf,
  delegateOfStatic,
  delegateOver,
  removeDelegate,
  removeFromEvent,
} from './delegates';

describe('a delegate of a method', () => {
  class Box {
    n = 1;
    m(): number {
      return this.n;
    }
    other(): number {
      return 2;
    }
  }

  it('is one function for a target and a method', () => {
    const box = new Box();
    expect(boundDelegate(box, box.m)).toBe(boundDelegate(box, box.m));
    expect(boundDelegate(box, box.m)).not.toBe(boundDelegate(box, box.other));
    expect(boundDelegate(box, box.m)).not.toBe(boundDelegate(new Box(), box.m));
  });

  it('runs over its target', () => {
    const box = new Box();
    const read = boundDelegate(box, box.m);
    box.n = 5;
    expect(read()).toBe(5);
  });

  it('is found by a removal when it is made again', () => {
    const box = new Box();
    const added = combineDelegate(null, boundDelegate(box, box.m));
    expect(removeDelegate(added, boundDelegate(box, box.m))).toBeNull();
  });
});

describe('a delegate built from another', () => {
  it('is one function for a source, and never the source', () => {
    const source = (n: number) => n;
    const make = (held: typeof source) => (n: number) => held(n);
    expect(delegateOver(source, make)).toBe(delegateOver(source, make));
    expect(delegateOver(source, make)).not.toBe(source);
  });
});

describe('an event whose implementation the emitter cannot see (#746)', () => {
  it('calls the add and remove accessors the twin wrote', () => {
    const seen: string[] = [];
    const target = {
      $add$rung(handler: () => void) {
        seen.push('add');
        void handler;
      },
      $remove$rung(handler: () => void) {
        seen.push('remove');
        void handler;
      },
    };
    const handler = () => {};

    addToEvent(target, 'rung', handler);
    removeFromEvent(target, 'rung', handler);

    expect(seen).toEqual(['add', 'remove']);
    expect('rung' in target).toBe(false);
  });

  it('composes the invocation list of a field-like event, which has no accessors', () => {
    const target: { rung?: (() => void) | null } = {};
    let count = 0;
    const one = () => (count += 1);
    const ten = () => (count += 10);

    addToEvent(target, 'rung', one);
    addToEvent(target, 'rung', ten);
    target.rung?.();
    removeFromEvent(target, 'rung', one);
    target.rung?.();

    expect(count).toBe(21);
  });
});

describe('a multicast delegate', () => {
  it('runs its handlers in the order they were added, and removes the last occurrence', () => {
    const calls: number[] = [];
    const a = () => calls.push(1);
    const b = () => calls.push(2);

    const composed = removeDelegate(combineDelegate(combineDelegate(combineDelegate(null, a), b), a), a);
    composed?.();

    expect(calls).toEqual([1, 2]);
  });

  const a = () => 1;
  const b = () => 2;
  const c = () => 3;
  const of = (...handlers: (() => number)[]) =>
    handlers.reduce<(() => number) | null>((made, handler) => combineDelegate(made, handler), null);

  it('loses the last run a removed delegate is, whole or not at all (#2984)', () => {
    expect(removeDelegate(of(a, b, c), of(a, b))).toBe(c);
    expect(removeDelegate(of(a, b, c), of(b, c))).toBe(a);
    expect(removeDelegate(of(a, b, c, a, b), of(a, b))).toBe(of(a, b, c));
    expect(removeDelegate(of(a, a, a), of(a, a))).toBe(a);
    expect(removeDelegate(of(a, b), of(a, b))).toBeNull();
    expect(removeDelegate(of(a, b, c), of(a, c))).toBe(of(a, b, c));
    expect(removeDelegate(of(a, b), of(b, a))).toBe(of(a, b));
    expect(removeDelegate(a, of(a, b))).toBe(a);
  });

  it('takes a delegate of several in as the handlers it is', () => {
    expect(combineDelegate(a, of(b, c))).toBe(of(a, b, c));
    expect(removeDelegate(combineDelegate(a, of(b, c)), b)).toBe(of(a, c));
  });

  it('is one function for the handlers it is of, in their order (#3323)', () => {
    expect(of(a, b)).toBe(of(a, b));
    expect(of(a, b)).not.toBe(of(b, a));
    expect(of(a, a)).toBe(of(a, a));
    expect(of(a, a)).not.toBe(of(a, a, a));
    expect(new Set([of(a, b, c), of(a, b, c)]).size).toBe(1);
    expect(of(a, b, c)?.()).toBe(3);
  });

  it('is told by its handlers, and not by the number they add up to', () => {
    // Forty made one after the other: the first and the thirty-second add up to what the second and the first do.
    const row = Array.from({ length: 40 }, (_, i) => () => i);
    const made = () => row.flatMap((one) => row.map((other) => of(one, other)));
    const pairs = made();
    expect(new Set(pairs).size).toBe(1600);
    expect(made().filter((pair, i) => pair !== pairs[i])).toEqual([]);
    expect(pairs[31]?.()).toBe(31);
    expect(pairs[40]?.()).toBe(0);
  });
});

describe('a delegate of a method no twin carries (#3329)', () => {
  const clear = (list: unknown[]) => () => void (list.length = 0);

  it('is one function for a target and a signature', () => {
    const list = [1];
    const made = delegateOf(list, 'void Clear()', clear);
    expect(delegateOf(list, 'void Clear()', clear)).toBe(made);
    expect(delegateOf(list, 'void Reverse()', clear)).not.toBe(made);
    expect(delegateOf([1], 'void Clear()', clear)).not.toBe(made);
    made();
    expect(list).toEqual([]);
  });

  it('is one function for a text, and a delegate of its own for a value .NET boxes', () => {
    const write = (value: unknown) => () => String(value);
    expect(delegateOf('a', 'string Trim()', write)).toBe(delegateOf('a', 'string Trim()', write));
    expect(delegateOf('a', 'string Trim()', write)).not.toBe(
      delegateOf('b', 'string Trim()', write),
    );
    expect(delegateOf('a', 'string Trim()', write)).not.toBe(
      delegateOf('a', 'string ToUpper()', write),
    );
    expect(delegateOf(3, 'string ToString()', write)).not.toBe(
      delegateOf(3, 'string ToString()', write),
    );
    expect(delegateOf(3, 'string ToString()', write)()).toBe('3');
  });

  it('is a delegate of its own over a struct generic code knows by a type parameter', () => {
    class Door {}
    class Gate {
      static $zero = () => new Gate();
    }
    const [door, gate] = [new Door(), new Gate()];
    const close = () => () => undefined;
    expect(delegateOf(door, 'void Dispose()', close, true)).toBe(
      delegateOf(door, 'void Dispose()', close),
    );
    expect(delegateOf(gate, 'void Dispose()', close, true)).not.toBe(
      delegateOf(gate, 'void Dispose()', close, true),
    );
    expect(boundDelegate(door, clear, true)).toBe(boundDelegate(door, clear));
    expect(boundDelegate(gate, clear, true)).not.toBe(boundDelegate(gate, clear, true));
    // Each is over a copy of its own, where a method of the struct may write it.
    const wheel = {
      ran: 0,
      constructor: { $zero: () => wheel },
      $clone: () => ({ ...wheel }),
      run(): number {
        return ++this.ran;
      },
    };
    const run = boundDelegate(wheel, wheel.run, true);
    expect([run(), run(), wheel.ran]).toEqual([1, 2, 0]);
    expect(delegateOf(wheel, 'int Run()', (target) => () => target.run(), true)()).toBe(1);
    expect(wheel.ran).toBe(0);
    // Known by an interface it is the one box C# made of it.
    expect(delegateOf(gate, 'void Dispose()', close)).toBe(
      delegateOf(gate, 'void Dispose()', close),
    );
  });

  it('leaves the refusal of a null target to what makes it', () => {
    const refused = () => {
      throw new Error('refused');
    };
    expect(() => delegateOf(null, 'void Clear()', refused)).toThrow('refused');
    expect(() => delegateOf(null, 'void Clear()', refused)).toThrow('refused');
    expect(() => delegateOf(null, 'void Dispose()', refused, true)).toThrow('refused');
  });

  it('is one over null for an extension, which takes one', () => {
    const count = (text: unknown) => () => (text === null ? 0 : 1);
    const counted = delegateOf(null, 'int Ext.Count(string)', count);
    expect(counted()).toBe(0);
    expect(delegateOf(null, 'int Ext.Count(string)', count)).toBe(counted);
    expect(delegateOf(null, 'int Ext.Length(string)', count)).not.toBe(counted);
  });

  it('is the first one made of a static method', () => {
    const first = (text: string) => parseInt(text, 10);
    expect(delegateOfStatic('int int.Parse(string)', first)).toBe(first);
    expect(delegateOfStatic('int int.Parse(string)', (text: string) => Number(text))).toBe(first);
    expect(delegateOfStatic('long long.Parse(string)', clear)).toBe(clear);
  });
});

describe('what the tables of delegates hold', () => {
  /** The collector of whichever runs the suite: bun, or the Node a machine has, which hands its own out by a flag. */
  const { Bun } = globalThis as { Bun?: { gc(force: boolean): void } };
  if (!Bun) setFlagsFromString('--expose-gc');
  const collect = Bun ? () => Bun.gc(true) : (runInNewContext('gc') as () => void);
  /** How many of `count` delegates are left once nothing holds what `make` answered. */
  const left = async (count: number, make: (i: number) => object) => {
    const held = Array.from({ length: count }, (_, i) => new WeakRef(make(i)));
    // A turn of its own: a weak reference keeps what it was made over until the turn that made it ends.
    for (let turn = 0; turn < 3; turn++) {
      await new Promise((resolve) => setTimeout(resolve, 5));
      collect();
    }
    return held.filter((one) => one.deref() !== undefined).length;
  };

  it('lets a combined delegate go while its handlers live (#3323)', async () => {
    const handlers = Array.from({ length: 100 }, (_, i) => () => i);
    expect(await left(99, (i) => combineDelegate(handlers[i], handlers[i + 1])!)).toBeLessThan(10);
    expect(handlers[7]()).toBe(7);
  });

  it('keeps the delegate still held when another its handlers add up to is let go', async () => {
    const row = Array.from({ length: 40 }, (_, i) => () => i);
    const pair = (i: number) => combineDelegate(row[Math.floor(i / 40)], row[i % 40])!;
    const held = Array.from({ length: 800 }, (_, i) => pair(i * 2));
    expect(await left(800, (i) => pair(i * 2 + 1))).toBeLessThan(80);
    expect(held.filter((one, i) => one !== pair(i * 2))).toEqual([]);
  });

  it('lets a target go, and a delegate over a text (#3329)', async () => {
    const count = (list: unknown) => () => String(list);
    const overLists = await left(100, (i) => {
      const list = [i];
      delegateOf(list, 'int Count()', count);
      return list;
    });
    expect(overLists).toBeLessThan(10);
    expect(await left(100, (i) => delegateOf(`${i}`, 'string Trim()', count))).toBeLessThan(10);
  });
});
