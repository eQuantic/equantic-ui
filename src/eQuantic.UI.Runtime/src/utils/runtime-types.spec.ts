import { describe, expect, it } from 'vitest';
import { closing } from './closures';
import { exception, is } from './exceptions';
import { CancellationToken, CancellationTokenSource } from './cancellation';
import { LinkedList, LinkedListNode, Queue, Stack } from './collections';
import { dictionary } from './dictionary';
import { hashSet } from './hash-set';
import { named, of, same, saysItIs } from './runtime-types';
import { sortedDictionary, sortedList, sortedSet } from './sorted';
import { stringBuilder } from './string-builder';

class Node {}
class A extends Node {}
class B extends Node {}
class Box<T> {
  constructor(readonly value?: T) {}
}

describe('a runtime type compares as .NET compares it', () => {
  it('is the class a value was built as, never its base', () => {
    expect(same(of(new A()), of(new A()))).toBe(true);
    expect(same(of(new A()), of(new B()))).toBe(false);
    expect(same(of(new A()), named(Node))).toBe(false);
    expect(same(named(A), of(new A()))).toBe(true);
  });

  it('tells two closed types of one generic class apart, and takes an unmarked one for either', () => {
    const ints = closing(new Box(1), 'int');
    const strings = closing(new Box('a'), 'string');
    expect(same(of(ints), of(strings))).toBe(false);
    expect(same(of(ints), of(closing(new Box(2), 'int')))).toBe(true);
    expect(same(of(ints), of(new Box(3)))).toBe(true);
    expect(same(of(ints), named(Box, 'string'))).toBe(false);
  });

  it('is an exception by the .NET type it carries', () => {
    const argument = exception('System.ArgumentException', 'bad');
    expect(same(of(argument), 'System.ArgumentException')).toBe(true);
    expect(same(of(argument), 'System.Exception')).toBe(false);
    expect(same(of(argument), of(new A()))).toBe(false);
  });

  it('throws the NullReferenceException for a null receiver', () => {
    let thrown: unknown;
    try {
      of(null);
    } catch (error) {
      thrown = error;
    }
    expect(is(thrown, 'System.NullReferenceException')).toBe(true);
  });
});

describe('a value says which of .NET\'s types it is', () => {
  const said: [string, unknown][] = [
    ['System.Collections.Generic.Dictionary`2', dictionary()],
    ['System.Collections.Generic.SortedDictionary`2', sortedDictionary()],
    ['System.Collections.Generic.SortedList`2', sortedList()],
    ['System.Collections.Generic.HashSet`1', hashSet(false)],
    ['System.Collections.Generic.SortedSet`1', sortedSet()],
    ['System.Collections.Generic.Queue`1', new Queue()],
    ['System.Collections.Generic.Stack`1', new Stack()],
    ['System.Collections.Generic.LinkedList`1', new LinkedList()],
    ['System.Collections.Generic.LinkedListNode`1', new LinkedListNode(1)],
    ['System.Text.StringBuilder', stringBuilder()],
    ['System.Threading.CancellationTokenSource', new CancellationTokenSource()],
    ['System.Threading.CancellationToken', CancellationToken.none],
    ['System.Threading.CancellationTokenRegistration', CancellationToken.none.register(() => {})],
  ];

  it.each(said)('%s is asked for by its name, and no other value is one', (name, value) => {
    expect(said.filter(([, other]) => saysItIs(other, name)).map(([, other]) => other)).toEqual([value]);
  });

  it('is asked of anything at all', () => {
    for (const value of [null, undefined, 'x', 1, 1n, true, [], new Set(), new Map(), {}, () => 1, new A()])
      expect(said.some(([name]) => saysItIs(value, name))).toBe(false);
  });
});
