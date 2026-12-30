import { describe, it, expect } from 'vitest';
import { sortedDictionary, sortedList, sortedSet } from './sorted';
import { dictionary } from './dictionary';
import { pair } from './tuples';
import { hashSet, hashSetOf } from './hash-set';
import { contains as queryContains, where } from './query';
import type { Equality } from './key-equality';
import { sequenceOf } from './marks';
import { COLLECTION } from './slots';
import {
  Queue,
  queue,
  Stack,
  stack,
  LinkedList,
  linkedList,
  linkedListNode,
  remove,
  add,
  clear,
  contains,
  count,
  item,
  setItem,
} from './collections';

describe('Queue<T> — FIFO', () => {
  it('enqueues and dequeues in order', () => {
    const q = queue<number>();
    q.enqueue(1);
    q.enqueue(2);
    q.enqueue(3);
    expect(q.dequeue()).toBe(1);
    expect(q.dequeue()).toBe(2);
    expect(q.count).toBe(1);
  });

  it('peeks the front without removing', () => {
    const q = queue<number>();
    q.enqueue(5);
    expect(q.peek()).toBe(5);
    expect(q.count).toBe(1);
  });

  it('toArray is front-first', () => {
    const q = queue<number>();
    q.enqueue(10);
    q.enqueue(20);
    q.enqueue(30);
    expect(q.toArray()).toEqual([10, 20, 30]);
  });

  it('throws on empty dequeue/peek', () => {
    expect(() => queue<number>().dequeue()).toThrow();
    expect(() => queue<number>().peek()).toThrow();
  });

  it('seeds from an iterable', () => {
    expect(new Queue([1, 2, 3]).dequeue()).toBe(1);
  });
});

describe('Stack<T> — LIFO', () => {
  it('pushes and pops in reverse', () => {
    const s = stack<number>();
    s.push(1);
    s.push(2);
    s.push(3);
    expect(s.pop()).toBe(3);
    expect(s.pop()).toBe(2);
    expect(s.count).toBe(1);
  });

  it('peeks the top', () => {
    const s = stack<number>();
    s.push(10);
    s.push(20);
    expect(s.peek()).toBe(20);
    expect(s.count).toBe(2);
  });

  it('toArray is top-first (LIFO), matching .NET', () => {
    const s = stack<number>();
    s.push(10);
    s.push(20);
    s.push(30);
    expect(s.toArray()).toEqual([30, 20, 10]);
  });

  it('contains', () => {
    const s = stack<string>();
    s.push('a');
    s.push('b');
    expect(s.contains('a')).toBe(true);
    expect(s.contains('z')).toBe(false);
  });

  it('throws on empty pop/peek', () => {
    expect(() => stack<number>().pop()).toThrow();
    expect(() => new Stack<number>().peek()).toThrow();
  });
});

describe('LinkedList<T> — doubly-linked', () => {
  it('addLast / addFirst order and count', () => {
    const l = linkedList<number>();
    l.addLast(2);
    l.addLast(3);
    l.addFirst(1);
    expect(l.toArray()).toEqual([1, 2, 3]);
    expect(l.count).toBe(3);
  });

  it('first/last nodes expose value and links', () => {
    const l = new LinkedList<number>([10, 20, 30]);
    expect(l.first!.value).toBe(10);
    expect(l.last!.value).toBe(30);
    expect(l.first!.next!.value).toBe(20);
    expect(l.last!.previous!.value).toBe(20);
    expect(l.first!.previous).toBeNull();
    expect(l.last!.next).toBeNull();
  });

  it('removeFirst / removeLast', () => {
    const l = new LinkedList<number>([1, 2, 3]);
    l.removeFirst();
    l.removeLast();
    expect(l.toArray()).toEqual([2]);
  });

  it('remove(value) by structural equality, returns found', () => {
    const l = new LinkedList<number>([1, 2, 3]);
    expect(l.remove(2)).toBe(true);
    expect(l.remove(9)).toBe(false);
    expect(l.toArray()).toEqual([1, 3]);
  });

  it('contains / clear', () => {
    const l = new LinkedList<string>(['a', 'b']);
    expect(l.contains('a')).toBe(true);
    expect(l.contains('z')).toBe(false);
    l.clear();
    expect(l.count).toBe(0);
    expect(l.first).toBeNull();
  });

  it('throws on remove from empty', () => {
    expect(() => linkedList<number>().removeFirst()).toThrow();
    expect(() => linkedList<number>().removeLast()).toThrow();
  });
});

// ICollection<KeyValuePair<K, V>>.Remove, which reaches the runtime's remove with a dictionary. A C#
// case needs a KeyValuePair built by hand, which does not cross yet (#433), so the dictionary shapes
// are held here, on the pairs a dictionary itself yields (found in review, #421).
describe('remove over a dictionary, as ICollection<KeyValuePair<K, V>> removes', () => {
  it('removes the pair only when its key is there with an equal value', () => {
    const map = new Map<number, string>([[1, 'a']]);
    expect(remove(map as never, { key: 1, value: 'b' } as never)).toBe(false);
    expect(remove(map as never, { key: 2, value: 'a' } as never)).toBe(false);
    expect(map.size).toBe(1);
    expect(remove(map as never, { key: 1, value: 'a' } as never)).toBe(true);
    expect(map.size).toBe(0);
  });

  it("does the same on the runtime's dictionary, a pair it enumerates included", () => {
    const dict = dictionary<string, number>([
      ['a', 1],
      ['b', 2],
    ]);
    expect(remove(dict as never, { key: 'b', value: 3 } as never)).toBe(false);
    expect(remove(dict as never, { key: 'c', value: 2 } as never)).toBe(false);
    expect(remove(dict as never, [...dict][1] as never)).toBe(true);
    expect(dict.keys()).toEqual(['a']);
  });

  it('does the same on the sorted dictionary', () => {
    const sorted = sortedDictionary<number, string>();
    sorted.set(1, 'a');
    sorted.set(2, 'b');
    expect(remove(sorted as never, { key: 2, value: 'x' } as never)).toBe(false);
    expect(remove(sorted as never, { key: 2, value: 'b' } as never)).toBe(true);
    expect(sorted.size).toBe(1);
    expect(sorted.has(2)).toBe(false);
  });
});

// ICollection<T>'s Add and Clear, which reach the runtime with whichever collection the interface holds
// when the call runs (#593): an array's push and splice were all they had.
describe("ICollection<T>'s Add and Clear, as the collection behind the interface answers them", () => {
  it('adds as each collection adds its own: appended, a value a set holds ignored, a linked list last', () => {
    const list = [1];
    add(list, 2);
    expect(list).toEqual([1, 2]);
    const set = hashSetOf([1]);
    add(set, 2);
    add(set, 1);
    expect([...set]).toEqual([1, 2]);
    const linked = linkedList([1]);
    add(linked, 2);
    expect(linked.toArray()).toEqual([1, 2]);
    const sorted = sortedSet([3]);
    add(sorted, 1);
    add(sorted, 3);
    expect(sorted.toArray()).toEqual([1, 3]);
  });

  it("adds a dictionary's pair, and refuses a key already there in each dictionary's words", () => {
    const dict = dictionary<string, number>();
    add(dict, pair('a', 1));
    expect(dict.get('a')).toBe(1);
    expect(() => add(dict, pair('a', 2))).toThrow('An item with the same key has already been added. Key: a');
    const sorted = sortedDictionary<number, string>();
    add(sorted, pair(2, 'b'));
    add(sorted, pair(1, 'a'));
    expect(sorted.keys()).toEqual([1, 2]);
    expect(() => add(sortedList<number, string>([[2, 'b']]), pair(2, 'c'))).toThrow("Key: 2 (Parameter 'key')");
  });

  it('clears each in place, and a twin through its own members', () => {
    const list = [1, 2];
    clear(list);
    expect(list).toEqual([]);
    const set = hashSetOf([1]);
    clear(set);
    expect(set.size).toBe(0);
    const linked = linkedList([1, 2]);
    clear(linked);
    expect(linked.count).toBe(0);
    const held: number[] = [];
    const twin = {
      add: (item: number) => held.push(item),
      clear: () => (held.length = 0),
      get count() {
        return held.length;
      },
    };
    add(twin, 7);
    expect(count(twin)).toBe(1);
    clear(twin);
    expect(count(twin)).toBe(0);
  });
});

// A list face's indexer (IList<T>, IReadOnlyList<T>), which reaches the runtime with whichever list the
// face holds when it runs (#586): a subscript was all it had, which a twin does not answer.
describe("a list face's indexer, as the list behind the face answers it", () => {
  it('reads and writes an array or an array-like by subscript, a twin by item and setItem', () => {
    const array = [1, 2, 3];
    expect(item(array, 1)).toBe(2);
    expect(setItem(array, 1, 5)).toBe(5);
    expect(array).toEqual([1, 5, 3]);
    const held = [7, 8, 9];
    const twin = {
      item: (index: number) => held[index],
      setItem: (index: number, value: number) => {
        held[index] = Math.min(value, 10);
      },
      get count() {
        return held.length;
      },
    };
    expect(item(twin, 2)).toBe(9);
    expect(setItem(twin, 0, 42)).toBe(42);
    expect(held[0]).toBe(10);
    expect(count(twin)).toBe(3);
    const typed = new Float64Array([1, 2]);
    expect(item(typed, 1)).toBe(2);
    expect(setItem(typed, 0, 3)).toBe(3);
    expect(typed[0]).toBe(3);
  });

  it('counts a twin by its own count, never by a length or a size beside it', () => {
    const polyline = {
      item: (index: number) => [3, 4][index],
      get length() {
        return 12.5;
      },
      get size() {
        return 7;
      },
      get count() {
        return 2;
      },
    };
    expect(count(polyline)).toBe(2);
    expect(count(new Float64Array([1, 2, 3]))).toBe(3);
    expect(count(new Set([1, 2]))).toBe(2);
  });

  // The count of a twin is the app's getter, which .NET runs once for one `xs.Count` (#3058).
  it("reads a twin's count once", () => {
    const reads: string[] = [];
    const twin = {
      get count() {
        reads.push('count');
        return 2;
      },
      get size() {
        reads.push('size');
        return 7;
      },
    };
    expect(count(twin)).toBe(2);
    expect(reads).toEqual(['count']);
  });

  // A read or a call through null throws .NET's NullReferenceException in its words: the count of null
  // was none, 0 where `xs.Count` throws, and the others threw JavaScript's own TypeError. A
  // null-conditional and a pattern test the receiver before they reach any of them.
  it('refuses a null as .NET does, for a count, a read, a write, an Add and a Clear', () => {
    const message = 'Object reference not set to an instance of an object.';
    expect(() => count(null)).toThrow(message);
    expect(() => count(undefined)).toThrow(message);
    expect(() => item(null as unknown as number[], 0)).toThrow(message);
    expect(() => setItem(null as unknown as number[], 0, 1)).toThrow(message);
    expect(() => add(null, 1)).toThrow(message);
    expect(() => clear(null)).toThrow(message);
  });
});

describe('Queue<T> and Stack<T> CopyTo, as .NET writes and refuses it (#723)', () => {
  it('writes front to back, and from the top, from the index handed', () => {
    const q = queue([1, 2, 3]);
    q.dequeue();
    q.enqueue(4);
    const into = [0, 0, 0, 0, 0];
    q.copyTo(into, 1);
    expect(into).toEqual([0, 2, 3, 4, 0]);
    const s = stack([1, 2, 3]);
    const top = [0, 0, 0, 0];
    s.copyTo(top, 1);
    expect(top).toEqual([0, 3, 2, 1]);
  });

  it('refuses an index past the array, a room too small and a null array, in each one’s words', () => {
    const q = queue([1, 2, 3]);
    expect(() => q.copyTo([0, 0, 0, 0, 0], 6)).toThrow(
      "Index was out of range. Must be non-negative and less than or equal to the size of the collection. (Parameter 'arrayIndex')",
    );
    expect(() => q.copyTo([0, 0, 0, 0, 0], 6)).not.toThrow('Actual value');
    expect(() => stack([1]).copyTo([0, 0], 3)).toThrow("(Parameter 'arrayIndex')\nActual value was 3.");
    expect(() => q.copyTo([0, 0, 0, 0, 0], 3)).toThrow('Offset and length were out of bounds');
    expect(() => q.copyTo(null, 0)).toThrow("(Parameter 'array')");
    expect(() => queue<number>().copyTo([0, 0], 2)).not.toThrow();
  });
});

describe('the queue, stack and linked list factories, as their constructors build and refuse (#726)', () => {
  it('builds nothing for no argument and for a capacity, and refuses a negative capacity', () => {
    expect(queue().count + stack(4).count).toBe(0);
    expect(() => queue(-1)).toThrow("capacity ('-1') must be a non-negative value. (Parameter 'capacity')");
    expect(() => stack(-1)).toThrow("(Parameter 'capacity')");
  });

  it('refuses a null collection by its name, and reads a string by its UTF-16 chars', () => {
    expect(() => queue(null)).toThrow("Value cannot be null. (Parameter 'collection')");
    expect(() => stack(undefined as never)).toThrow("(Parameter 'collection')");
    expect(() => linkedList(null)).toThrow("(Parameter 'collection')");
    expect(queue('a\u{1F600}b').count).toBe(4);
    expect(linkedList('ab').count).toBe(2);
  });
});

describe('a change while a queue, a stack or a linked list is walked (#765)', () => {
  const coreLib = 'Collection was modified; enumeration operation may not execute.';
  const collections = 'Collection was modified after the enumerator was instantiated.';

  /** What a walk saw before it ended, and what it ended with; a walk that runs on is cut at 20. */
  function walk<T>(source: Iterable<T>, step: (value: T) => void): string {
    let seen = '';
    try {
      for (const value of source) {
        seen += String(value);
        if (seen.length > 20) return `${seen}: ran on`;
        step(value);
      }
      return seen;
    } catch (error) {
      return `${seen}|${(error as Error).message}`;
    }
  }

  it('ends a queue walk at the step after any enqueue, dequeue or clear, the last included', () => {
    const q = () => queue([1, 2, 3]);
    const enqueued = q();
    expect(walk(enqueued, (v) => enqueued.enqueue(v))).toBe(`1|${coreLib}`);
    const dequeued = q();
    expect(walk(dequeued, () => dequeued.dequeue())).toBe(`1|${coreLib}`);
    const cleared = q();
    expect(walk(cleared, (v) => v === 3 && cleared.clear())).toBe(`123|${coreLib}`);
    const read = q();
    expect(walk(read, (v) => read.peek() + Number(read.contains(v)) + read.count)).toBe('123');
  });

  it('ends a stack walk from the top, in System.Collections words', () => {
    const s = () => stack([1, 2, 3]);
    const pushed = s();
    expect(walk(pushed, (v) => pushed.push(v))).toBe(`3|${collections}`);
    const popped = s();
    expect(walk(popped, () => popped.pop())).toBe(`3|${collections}`);
    const cleared = s();
    expect(walk(cleared, (v) => v === 1 && cleared.clear())).toBe(`321|${collections}`);
  });

  it('ends a linked list walk at a node added or removed, and reads a value written in place', () => {
    const l = () => linkedList([1, 2, 3]);
    const appended = l();
    expect(walk(appended, (v) => appended.addLast(v))).toBe(`1|${collections}`);
    const prepended = l();
    expect(walk(prepended, (v) => prepended.addFirst(v))).toBe(`1|${collections}`);
    const removed = l();
    expect(walk(removed, (v) => v === 1 && removed.remove(3))).toBe(`1|${collections}`);
    const missed = l();
    expect(walk(missed, () => missed.remove(9))).toBe('123');
    const written = l();
    expect(walk(written, (v) => v === 1 && (written.last!.value = 9))).toBe('129');
  });
});

describe("the members .NET's queue, stack and linked list have beyond the basics (#866)", () => {
  it('takes and looks with undefined for nothing, as TryDequeue, TryPeek and TryPop answer false', () => {
    const q = queue([1, 2]);
    expect([q.tryPeek(), q.tryDequeue(), q.tryDequeue(), q.tryDequeue(), q.tryPeek()]).toEqual([1, 1, 2, undefined, undefined]);
    const s = stack([1, 2]);
    expect([s.tryPeek(), s.tryPop(), s.tryPop(), s.tryPop(), s.tryPeek()]).toEqual([2, 2, 1, undefined, undefined]);
  });

  it("keeps .NET's capacity: each one's growth, a sequence's, EnsureCapacity and TrimExcess", () => {
    const q = queue<number>(1);
    const s = stack<number>(1);
    const grown: string[] = [];
    for (let i = 0; i < 4; i++) {
      q.enqueue(i);
      s.push(i);
      grown.push(`${q.capacity}/${s.capacity}`);
    }
    expect(grown).toEqual(['1/1', '5/2', '5/4', '5/4']);
    expect([queue([1, 2, 3]).capacity, queue('abcde').capacity, queue(stack([1, 2, 3])).capacity, queue([]).capacity]).toEqual([3, 8, 4, 0]);
    const e = queue<number>();
    expect([e.ensureCapacity(3), e.ensureCapacity(10), e.ensureCapacity(11)]).toEqual([4, 10, 20]);
    const t = queue<number>();
    for (let i = 0; i < 5; i++) t.enqueue(i);
    t.trimExcess();
    expect(t.capacity).toBe(5);
    t.trimExcess(9);
    expect(t.capacity).toBe(9);
    expect(() => t.trimExcess(4)).toThrow("capacity ('4') must be greater than or equal to '5'.");
  });

  it('sizes by a count only a class that says it is an ICollection<T> has', () => {
    // An IReadOnlyList<T> of the app's own: a count, its elements and a CopyTo, and no ICollection<T> (#3064).
    class Counted {
      readonly count = 3;
      copyTo() {}
      *[Symbol.iterator]() {
        yield* [1, 2, 3];
      }
    }
    // One of the app's own, which eqc writes the name on, whatever other members it has.
    class Copied extends Counted {
      static readonly $interfaces = [COLLECTION];
      pop() {}
    }
    expect([queue(new Counted()).capacity, stack(new Counted()).capacity]).toEqual([4, 4]);
    expect([queue(new Copied()).capacity, stack(new Copied()).capacity]).toEqual([3, 3]);
  });

  // .NET runs the app's getter once for a copy sized by it, never for a sequence it walks, and reads no other
  // member that happens to be a number (#3058).
  it('reads a count once, and only off a collection .NET asks it of', () => {
    const reads: string[] = [];
    class Counted {
      get count() {
        reads.push('count');
        return 3;
      }
      get size() {
        reads.push('size');
        return 100;
      }
      *[Symbol.iterator]() {
        yield* [1, 2, 3];
      }
    }
    class Copied extends Counted {
      static readonly $interfaces = [COLLECTION];
    }
    const asked = (build: (source: Counted) => unknown, source: Counted) => {
      reads.length = 0;
      build(source);
      return reads.join();
    };
    const builds = [queue<number>, stack<number>, (source: Counted) => hashSet<number>(false, source)];
    expect(builds.map((build) => asked(build, new Copied()))).toEqual(['count', 'count', 'count']);
    expect(builds.map((build) => asked(build, new Counted()))).toEqual(['', '', '']);
    // A linked list adds each element as it walks.
    expect(asked(linkedList<number>, new Copied())).toBe('');
    expect(queue(new Copied()).capacity).toBe(3);
    expect(queue(new Counted()).capacity).toBe(4);
    class Empty extends Copied {
      override get count() {
        reads.push('count');
        return 0;
      }
      override *[Symbol.iterator]() {}
    }
    expect(builds.map((build) => asked(build, new Empty()))).toEqual(['count', 'count', 'count']);
    expect(queue(new Empty()).capacity).toBe(0);
  });

  it('links a node of its own after, before and at the ends, and lets go of one it removes', () => {
    const l = linkedList([2]);
    const one = linkedListNode(1);
    expect([one.list, one.next, one.previous]).toEqual([null, null, null]);
    l.addNodeBefore(l.first, one);
    l.addNodeAfter(l.last, linkedListNode(3));
    l.addNodeFirst(linkedListNode(0));
    l.addAfter(l.last, 4);
    expect([...l]).toEqual([0, 1, 2, 3, 4]);
    expect(one.list).toBe(l);
    expect(l.find(3)!.next!.value).toBe(4);
    expect(l.findLast(9)).toBeNull();
    l.removeNode(one);
    expect([one.list, one.next, one.previous, [...l]]).toEqual([null, null, null, [0, 2, 3, 4]]);
    expect(() => l.removeNode(one)).toThrow('The LinkedList node does not belong to current LinkedList.');
    expect(() => l.addNodeLast(l.first)).toThrow('The LinkedList node already belongs to a LinkedList.');
    const kept = l.first!;
    l.clear();
    expect([kept.list, kept.next]).toEqual([null, null]);
  });
});

// A collection's own answer, whatever face it is held as (#3315).
describe('contains', () => {
  class Bag {
    static readonly $interfaces = [COLLECTION];
    walked = 0;
    contains(value: number): boolean {
      return value === 42;
    }
    *[Symbol.iterator]() {
      this.walked++;
      yield 1;
    }
  }
  class Shelf {
    contains(value: number): boolean {
      return value === 42;
    }
    *[Symbol.iterator]() {
      yield 1;
    }
  }

  it('asks a collection of the app’s, and walks a sequence that is none', () => {
    const bag = new Bag();
    expect([contains(bag, 42), contains(bag, 1), queryContains(bag, 42), bag.walked]).toEqual([true, false, true, 0]);
    expect([queryContains(new Shelf(), 42), queryContains(new Shelf(), 1)]).toEqual([false, true]);
    expect([queryContains(queue([1]), 1), queryContains('ab', 'b'), queryContains(where([1, 2], (n) => n > 1), 1)]).toEqual([true, true, false]);
  });

  // An ICollection<string> is no ICollection<object>, whatever it is handed on as.
  it('walks a collection of another type than the sequence says', () => {
    class Words extends Bag {
      static override readonly $interfaces = [COLLECTION, `${COLLECTION}[System.String]`];
    }
    expect([queryContains(new Words(), 42, false, 'System.Object'), queryContains(new Words(), 1, false, 'System.Object')]).toEqual([false, true]);
    expect([queryContains(new Words(), 42, false, 'System.String'), queryContains(new Words(), 42)]).toEqual([true, true]);
    expect(queryContains(new Bag(), 42, false, 'System.Object')).toBe(true);
  });

  // Neither the runtime's own nor a generic class of the app's says what it holds, but where C# hands it on as a sequence of a base.
  it('walks one handed on as a sequence of a base, and asks it as a sequence of its own', () => {
    const byRank = sortedSet<{ rank: number }>([{ rank: 1 }], (a, b) => a.rank - b.rank);
    for (const [held, sought] of [
      [byRank, { rank: 1 }],
      [new Bag(), 42],
    ] as const) {
      expect([queryContains(held, sought, false, 'System.Object'), queryContains(held, sought, false, null)]).toEqual([true, true]);
      expect(sequenceOf(held, 'App.Item')).toBe(held);
      expect([queryContains(held, sought, false, 'System.Object'), queryContains(held, sought, false, null)]).toEqual([false, false]);
      expect([queryContains(held, sought, false, 'App.Item'), queryContains(held, sought)]).toEqual([true, true]);
      // Each such conversion goes further from what it holds.
      sequenceOf(held, 'App.Base');
      expect([queryContains(held, sought, false, 'App.Item'), queryContains(held, sought, false, 'App.Base')]).toEqual([true, false]);
    }
    expect([sequenceOf(null, 'App.Item'), sequenceOf('ab', 'App.Item')]).toEqual([null, 'ab']);
  });

  it('walks a collection that writes no Contains here', () => {
    const bytes = new Uint8Array([7, 9]);
    expect([contains(bytes, 9), contains(bytes, 8)]).toEqual([true, false]);
    class Match {
      index = 1;
    }
    const match = new Match();
    const matches = { count: 1, [Symbol.iterator]: () => [match][Symbol.iterator]() };
    expect([contains(matches, match, 'own'), contains(matches, new Match(), 'own')]).toEqual([true, false]);
  });

  it('finds in a queue, a stack and a linked list by the equality it is told', () => {
    const one = { id: 1 };
    const byId = (a: { id: number } | null, b: { id: number } | null) => a?.id === b?.id;
    const asked = [queue([one]), stack([one]), linkedList([one])];
    expect(asked.map((held) => [held.contains(one), held.contains({ id: 1 }), held.contains({ id: 1 }, byId as Equality)])).toEqual([
      [true, false, true],
      [true, false, true],
      [true, false, true],
    ]);
    const linked = linkedList([one, { id: 2 }]);
    expect([contains(linked, { id: 1 }), contains(linked, { id: 1 }, byId as Equality)]).toEqual([false, true]);
    expect([linked.find({ id: 1 }), linked.findLast({ id: 1 }, byId as Equality)?.value]).toEqual([null, one]);
    expect([remove(linked, { id: 1 }), linked.remove({ id: 2 }), linked.count]).toEqual([false, false, 2]);
    expect([remove(linked, { id: 1 }, byId as Equality), linked.count]).toEqual([true, 1]);
  });

  it('finds in a sorted set by its order, and in a dictionary by its key', () => {
    const order = (a: { rank: number }, b: { rank: number }) => a.rank - b.rank;
    const byRank = sortedSet<{ rank: number }>([{ rank: 1 }], order);
    expect([contains(byRank, { rank: 1 }), contains(byRank, { rank: 2 })]).toEqual([true, false]);
    expect(contains(dictionary([['a', 1]]), pair('a', 1), true)).toBe(true);
    const ranked = sortedDictionary([[{ rank: 1 }, 1]], order);
    expect([contains(ranked, pair({ rank: 1 }, 1)), contains(ranked, pair({ rank: 1 }, 2)), contains(ranked, pair({ rank: 2 }, 1))]).toEqual([true, false, false]);
    expect([contains(ranked.keys(), { rank: 1 }), queryContains(ranked.keys(), { rank: 2 })]).toEqual([true, false]);
  });

  it('reads a null collection, and refuses a null source by its name', () => {
    expect(() => contains(null, 1)).toThrow(TypeError);
    expect(() => queryContains(null, 1)).toThrow("Value cannot be null. (Parameter 'source')");
  });
});
