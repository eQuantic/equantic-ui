import { describe, expect, it } from 'vitest';
import {
  addToEvent,
  boundDelegate,
  closedDelegate,
  combineDelegate,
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

describe('a delegate of a generic method', () => {
  const said = (zero: () => unknown, one: unknown): string => `${String(zero())} ${String(one)}`;
  const int = (): number => 0;

  it('is called with the zeros of its type arguments in front of its own', () => {
    expect(closedDelegate(said, 'int', int)(...([4] as unknown as Parameters<typeof said>))).toBe('0 4');
  });

  it('is one function for a method and its type arguments', () => {
    expect(closedDelegate(said, 'int', int)).toBe(closedDelegate(said, 'int', () => 0));
    expect(closedDelegate(said, 'int', int)).not.toBe(closedDelegate(said, 'bool', () => false));
    expect(closedDelegate(said, 'int', int)).not.toBe(closedDelegate(said, 'double', int));
    expect(closedDelegate(said, 'int', int)).not.toBe(closedDelegate((zero: () => unknown) => zero(), 'int', int));
  });

  it('is the one named where generic code names none, whichever is made first', () => {
    const first = (zero: () => unknown): unknown => zero();
    const named = closedDelegate(first, 'int', int);
    expect(closedDelegate(first, null, int)).toBe(named);
    const later = (zero: () => unknown): unknown => zero();
    const unnamed = closedDelegate(later, null, int);
    expect(closedDelegate(later, null, int)).toBe(unnamed);
    expect(closedDelegate(later, 'int', int)).toBe(unnamed);
    expect(closedDelegate(later, 'double', int)).not.toBe(unnamed);
    expect(closedDelegate(later, null, () => false)).not.toBe(unnamed);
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
});
