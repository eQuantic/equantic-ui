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

  it('leaves the refusal of a null target to what makes it', () => {
    const refused = () => {
      throw new Error('refused');
    };
    expect(() => delegateOf(null, 'void Clear()', refused)).toThrow('refused');
    expect(delegateOf(null, 'int Ext.Count(string)', () => () => 0)()).toBe(0);
  });

  it('is the first one made of a static method', () => {
    const first = (text: string) => parseInt(text, 10);
    expect(delegateOfStatic('int int.Parse(string)', first)).toBe(first);
    expect(delegateOfStatic('int int.Parse(string)', (text: string) => Number(text))).toBe(first);
    expect(delegateOfStatic('long long.Parse(string)', clear)).toBe(clear);
  });
});
