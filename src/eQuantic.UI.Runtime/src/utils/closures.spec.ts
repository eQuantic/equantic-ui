import { describe, expect, it } from 'vitest';
import { closed, closing, prototypeOf, statics } from './closures';

/** A static generic class's twin, as eqc writes one: statics reached through `this` (#1855). */
class Cache {
  static size = 4;
  static n = 0;
  static $slots: { items: number[] } | null = null;
  static $failure: unknown = null;
  static inits = 0;

  static $init(): { items: number[] } {
    if (this.$slots === null) {
      Cache.inits++;
      this.$slots = { items: [] };
    }
    return this.$slots;
  }

  static get items(): number[] {
    return this.$init().items;
  }

  static bump(): number {
    return ++this.n;
  }
}

/** A generic class's twin, as eqc writes one whose code asks the zero of its type argument (#2961). */
class Ring {
  last: unknown;
  constructor() {
    this.last = this.$zeroOfRingT();
  }
  zero(): unknown {
    return this.$zeroOfRingT();
  }
  static of(): Ring {
    return new this();
  }
  $zeroOfRingT(): unknown {
    return null;
  }
}

/** A class over it, closed by its own declaration. */
class Whole extends Ring {
  $zeroOfRingT(): unknown {
    return 7;
  }
}

/** Two structs a type argument may be, of one shape and of two classes. */
class Cell {
  constructor(public value = 0) {}
}
class Slot {
  constructor(public value = 0) {}
}

const zeros = (zero: () => unknown): { $zeroOfRingT: () => unknown } => ({ $zeroOfRingT: zero });

describe('closed', () => {
  it('answers the zeros of its type arguments in the constructor and in every method', () => {
    const ring = new (closed(Ring, 'int', zeros(() => 0)))();
    expect([ring.last, ring.zero()]).toEqual([0, 0]);
    expect([new Ring().last, new Ring().zero()]).toEqual([null, null]);
  });

  it('is one class per closed type, made once, whatever makes its zeros', () => {
    expect(closed(Ring, 'int', zeros(() => 0))).toBe(closed(Ring, 'int', zeros(() => 0)));
    expect(closed(Ring, 'int', zeros(() => 0))).not.toBe(closed(Ring, 'bool', zeros(() => false)));
  });

  it('is told by the zeros themselves where nothing names the closed type', () => {
    const of = (zero: () => unknown): typeof Ring => closed(Ring, null, zeros(zero));
    expect(of(() => 0)).toBe(of(() => 0));
    expect(of(() => 0)).not.toBe(of(() => 0n));
    expect(of(() => 0)).not.toBe(of(() => '0'));
    expect(of(() => null)).not.toBe(of(() => 'null'));
    expect(of(() => [0, null])).toBe(of(() => [0, null]));
    expect(of(() => [0, null])).not.toBe(of(() => [0, 0]));
    expect(of(() => new Cell())).toBe(of(() => new Cell()));
    expect(of(() => new Cell())).not.toBe(of(() => new Slot()));
    expect(of(() => new Cell())).not.toBe(of(() => new Cell(1)));
  });

  it('tells apart zeros the browser holds alike: data by its names, a pair from a tuple, a struct by its closed type', () => {
    const of = (zero: () => unknown): typeof Ring => closed(Ring, null, zeros(zero));
    const pair = (): unknown => Object.defineProperties([0, 0], { key: { get: () => 0 }, value: { get: () => 0 } });
    expect(of(() => ({ r: 0, g: 0 }))).toBe(of(() => ({ r: 0, g: 0 })));
    expect(of(() => ({ r: 0, g: 0 }))).not.toBe(of(() => ({ x: 0, y: 0 })));
    expect(of(pair)).toBe(of(pair));
    expect(of(pair)).not.toBe(of(() => [0, 0]));
    expect(of(() => closing(new Cell(), 'int'))).toBe(of(() => closing(new Cell(), 'int')));
    expect(of(() => closing(new Cell(), 'int'))).not.toBe(of(() => closing(new Cell(), 'double')));
  });

  it('makes a value of the twin, whose constructor it names and whose prototype it is read by', () => {
    const ring = new (closed(Ring, 'int', zeros(() => 0)))();
    expect(ring).toBeInstanceOf(Ring);
    expect(ring.constructor).toBe(Ring);
    expect(prototypeOf(ring)).toBe(Ring.prototype);
    expect(prototypeOf(new Ring())).toBe(Ring.prototype);
    expect(prototypeOf(new Whole())).toBe(Whole.prototype);
    expect(Object.keys(ring)).toEqual(['last']);
  });

  it('leaves a class closed by its declaration its own answer, and hands a static the class it is called on', () => {
    expect(new Whole().last).toBe(7);
    expect(closed(Ring, 'int', zeros(() => 0)).of().last).toBe(0);
  });
});

describe('statics', () => {
  it('answers the zeros of its type arguments, each closed type its own', () => {
    class Store {
      static $slots: { last: unknown } | null = null;
      static $failure: unknown = null;
      static $zeroOfStoreT: () => unknown;
      static get last(): unknown {
        return (this.$slots ??= { last: this.$zeroOfStoreT() }).last;
      }
    }
    expect(statics(Store, 'int', { $zeroOfStoreT: () => 0 }).last).toBe(0);
    expect(statics(Store, 'bool', { $zeroOfStoreT: () => false }).last).toBe(false);
  });

  it('is one object per closed type, made once', () => {
    expect(statics(Cache, 'int')).toBe(statics(Cache, 'int'));
    expect(statics(Cache, 'int')).not.toBe(statics(Cache, 'string'));
  });

  it('keeps each closed type its own type initializer and slots', () => {
    const before = Cache.inits;
    statics(Cache, 'a').items.push(1, 2);
    statics(Cache, 'b').items.push(3);
    statics(Cache, 'a').items.push(4);
    expect(statics(Cache, 'a').items).toEqual([1, 2, 4]);
    expect(statics(Cache, 'b').items).toEqual([3]);
    expect(Cache.inits - before).toBe(2);
  });

  it('reads a constant through to the class, and keeps what a closed type writes its own', () => {
    expect(statics(Cache, 'c').size).toBe(4);
    statics(Cache, 'c').bump();
    statics(Cache, 'c').bump();
    statics(Cache, 'd').bump();
    expect(statics(Cache, 'c').n).toBe(2);
    expect(statics(Cache, 'd').n).toBe(1);
    expect(Cache.n).toBe(0);
  });
});
