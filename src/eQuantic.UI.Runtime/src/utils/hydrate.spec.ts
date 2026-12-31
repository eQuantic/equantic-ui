import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import { closing, sameClosure } from './closures';
import { hydrate, type HydrationSpec, nestedSpec } from './hydrate';
import { hydrateValue } from './hydrate-value';
import { Decimal, dec, decimalRestorer } from './decimal';
import {
  DateOnly,
  dateOnly,
  dateOnlyRestorer,
  DateTime,
  dateTime,
  dateTimeRestorer,
  TimeSpan,
  timeSpanRestorer,
} from './datetime';
import { Dictionary, dictionary } from './dictionary';
import { HashSet, hashSet, hydratedSet } from './hash-set';
import { type RectangularArray, rectangularOf } from './rectangular-array';
import {
  hydratedSortedDictionary,
  hydratedSortedList,
  hydratedSortedSet,
  sortedDictionary,
  SortedMap,
  type SortedSet,
} from './sorted';
import { EdgeInsets, Rect, Space } from '../shared/value-types';
import { VectorDrawing, VectorPaint, VectorShape } from '../shared/vocabulary';
import {
  hydratedLinkedList,
  hydratedQueue,
  hydratedStack,
  type Queue,
  type Stack,
} from './collections';
import { longRestorer, singleRestorer } from './hydrate-scalars';

describe('typed hydration', () => {
  it('restores the compat scalars from their wire strings', () => {
    expect(hydrate('9007199254740993', longRestorer)).toBe(9007199254740993n);
    expect(hydrate(42, longRestorer)).toBe(42n);
    const m = hydrate('0.1', decimalRestorer);
    expect(m).toBeInstanceOf(Decimal);
    expect((m as Decimal).toString()).toBe('0.1');
    expect(hydrate('2026-08-22T10:30:00', dateTimeRestorer)).toBeInstanceOf(DateTime);
    // A UTC value the server wrote comes back UTC, its clock time kept, where the zone was dropped (#606).
    const utc = hydrate('2026-08-22T10:30:00Z', dateTimeRestorer) as DateTime;
    expect(utc.kind).toBe('utc');
    expect(utc.hour).toBe(10);
    expect(hydrate('01:02:03', timeSpanRestorer)).toBeInstanceOf(TimeSpan);
  });

  it('is idempotent — a value that already has its runtime type passes through', () => {
    expect(hydrate(5n, longRestorer)).toBe(5n);
    const m = dec('1.5');
    expect(hydrate(m, decimalRestorer)).toBe(m);
    const parsed = hydrate('2026-08-22T10:30:00', dateTimeRestorer);
    expect(hydrate(parsed, dateTimeRestorer)).toBe(parsed);
  });

  it("rounds a float back to its single: the wire's shortest text names the single, JS reads a double", () => {
    // "0.38" is what .NET writes for 0.38f; JavaScript parses it as the nearest DOUBLE.
    expect(hydrate(0.38, singleRestorer)).toBe(Math.fround(0.38));
    expect(hydrate(0.38, singleRestorer)).not.toBe(0.38);
    // Idempotent, like every tag: a single hydrates to itself.
    const single = Math.fround(0.1);
    expect(hydrate(single, singleRestorer)).toBe(single);
    // A record member tagged `single` rounds with the rest of the map.
    class Point {
      x = 0;
      static $hydration: Record<string, HydrationSpec> = { x: singleRestorer };
    }
    const point = hydrate({ x: 0.1 }, Point as never) as Point;
    expect(point.x).toBe(Math.fround(0.1));
  });

  it('lets null and undefined pass', () => {
    expect(hydrate(null, longRestorer)).toBeNull();
    expect(hydrate(undefined, decimalRestorer)).toBeUndefined();
  });

  it('hydrates every element of a list', () => {
    expect(hydrate(['1', '2'], [longRestorer])).toEqual([1n, 2n]);
    const nested = hydrate(
      [
        ['0.1', '0.2'],
        ['0.3', '0.4'],
      ],
      [[decimalRestorer]],
    ) as Decimal[][];
    expect(nested[1][0]).toBeInstanceOf(Decimal);
    expect(nested[1][0].toString()).toBe('0.3');
  });

  it("hydrates a dictionary's values into the dictionary class, its keys the property names", () => {
    const result = hydrate({ a: '1', b: '2' }, { dict: longRestorer }) as Dictionary<
      string,
      bigint
    >;
    expect(result).toBeInstanceOf(Dictionary);
    expect(result.get('a')).toBe(1n);
    expect(result.get('b')).toBe(2n);
  });

  it('builds a sorted dictionary as its own class, and passes a dictionary through', () => {
    const sorted = hydrate(
      { b: 2, a: 1 },
      { dict: null, sorted: hydratedSortedDictionary },
    ) as SortedMap<string, number>;
    expect(sorted).toBeInstanceOf(SortedMap);
    expect(sorted.keys()).toEqual(['a', 'b']);
    const d = dictionary<string, number>([['a', 1]]);
    expect(hydrate(d, { dict: null })).toBe(d);
    expect(hydrate('nope', { dict: null })).toBe('nope');
  });

  it('keeps which sorted collection it is, so a SortedList refuses a repeated key in its own words', () => {
    const list = hydrate(
      { 2: 'b' },
      { dict: null, key: 'number', sorted: hydratedSortedList },
    ) as SortedMap<number, string>;
    expect(list.kind).toBe('list');
    expect(() => list.add(2, 'c')).toThrow(
      "An item with the same key has already been added. Key: 2 (Parameter 'key')",
    );
    const index = hydrate(
      { 2: 'b' },
      { dict: null, key: 'number', sorted: hydratedSortedDictionary },
    ) as SortedMap<number, string>;
    expect(() => index.add(2, 'c')).toThrow(
      'An item with the same key has already been added. Key: [2, c]',
    );
  });

  it("keeps how a key and a sorted one's value are written, so what crossed refuses as what was built here", () => {
    const upper = (value: unknown): string => String(value).toUpperCase();
    const plain = hydrate([['red', 1]], { dict: null, parts: [upper] }) as Dictionary<
      string,
      number
    >;
    expect(() => plain.add('red', 2)).toThrow('Key: RED');
    const sorted = hydrate([['red', 'low']], {
      dict: null,
      sorted: hydratedSortedDictionary,
      parts: [null, upper],
    }) as SortedMap<string, string>;
    expect(() => sorted.add('red', 'high')).toThrow('Key: [red, HIGH]');
    const rebuilt = hydrateValue(plain, { red: 1 }) as Dictionary<string, number>;
    expect(() => rebuilt.add('red', 2)).toThrow('Key: RED');
  });

  it('rebuilds a dictionary the witness path meets as its class, never on its prototype', () => {
    const rebuilt = hydrateValue(dictionary<string, number>(), { b: 2, a: 1 }) as Dictionary<
      string,
      number
    >;
    expect(rebuilt).toBeInstanceOf(Dictionary);
    expect(rebuilt.keys()).toEqual(['b', 'a']);
    expect(rebuilt.get('a')).toBe(1);
    expect(hydrateValue(sortedDictionary<string, number>(), { b: 2, a: 1 })).toBeInstanceOf(
      SortedMap,
    );
    const paired = hydrateValue(dictionary<number, string>(), [
      [3, 'c'],
      [1, 'a'],
    ]) as Dictionary<number, string>;
    expect(paired).toBeInstanceOf(Dictionary);
    expect(paired.keys()).toEqual([3, 1]);
  });

  // The pairs keep the order an object loses: JSON.parse lists integer-like names first (#437). A key
  // arrives as a value of its type, so a number and a bool are already themselves, and a long, a
  // decimal or a date is revived from its text by the tag the spec carries.
  it('builds a dictionary from its pairs, in their order, each key revived by its tag', () => {
    const scores = hydrate(
      [
        [3, 'c'],
        [1, 'a'],
      ],
      { dict: null, key: 'number' },
    ) as Dictionary<number, string>;
    expect(scores).toBeInstanceOf(Dictionary);
    expect(scores.keys()).toEqual([3, 1]);
    const codes = hydrate(
      [
        ['b', 1],
        ['10', 2],
        ['9', 3],
      ],
      { dict: null },
    ) as Dictionary<string, number>;
    expect(codes.keys()).toEqual(['b', '10', '9']);
    const big = hydrate([['9007199254740993', 'x']], {
      dict: null,
      key: longRestorer,
    }) as Dictionary<bigint, string>;
    expect(big.get(9007199254740993n)).toBe('x');
    // A NaN or an infinite key arrives as its text, which no JSON number holds.
    const odd = hydrate(
      [
        ['NaN', 'n'],
        ['-Infinity', 'm'],
        [1.5, 'x'],
      ],
      { dict: null, key: 'number' },
    ) as Dictionary<number, string>;
    expect(odd.keys()).toEqual([NaN, -Infinity, 1.5]);
    expect(odd.get(NaN)).toBe('n');
    const flags = hydrate(
      [
        [true, 1],
        [false, 0],
      ],
      { dict: null, key: 'bool' },
    ) as Dictionary<boolean, number>;
    expect(flags.keys()).toEqual([true, false]);
    const values = hydrate([['a', '1']], { dict: longRestorer }) as Dictionary<string, bigint>;
    expect(values.get('a')).toBe(1n);
    const sorted = hydrate(
      [
        ['b', 2],
        ['a', 1],
      ],
      { dict: null, sorted: hydratedSortedDictionary },
    ) as SortedMap<string, number>;
    expect(sorted).toBeInstanceOf(SortedMap);
    expect(sorted.keys()).toEqual(['a', 'b']);
  });

  it('rebuilds a record twin on its prototype and hydrates its spec-named members', () => {
    class Money {
      static $hydration: Record<string, HydrationSpec> = { amount: decimalRestorer };
      amount: Decimal = dec('0');
      currency = '';
      doubled(): Decimal {
        return this.amount.add(this.amount);
      }
    }
    const money = hydrate({ amount: '10.50', currency: 'EUR' }, Money) as Money;
    expect(money).toBeInstanceOf(Money);
    expect(money.amount).toBeInstanceOf(Decimal);
    expect(money.currency).toBe('EUR');
    expect(money.doubled().toString()).toBe('21.00'); // C# scale-preserving: 10.50m + 10.50m

    // Already an instance — passes through untouched.
    expect(hydrate(money, Money)).toBe(money);
  });

  it('hydrates a LIST of record twins — the shape the witness path could never type', () => {
    class Todo {
      static $hydration: Record<string, HydrationSpec> = { id: longRestorer };
      id = 0n;
      title = '';
    }
    const todos = hydrate(
      [
        { id: '9007199254740993', title: 'a' },
        { id: '2', title: 'b' },
      ],
      [Todo],
    ) as Todo[];
    expect(todos[0]).toBeInstanceOf(Todo);
    expect(todos[0].id).toBe(9007199254740993n);
    expect(todos[1].id).toBe(2n);
  });

  it('hydrates a record nested in a record through the inner class spec', () => {
    class Price {
      static $hydration: Record<string, HydrationSpec> = { value: decimalRestorer };
      value: Decimal = dec('0');
    }
    class Item {
      static $hydration: Record<string, HydrationSpec> = { price: Price };
      price: Price = new Price();
      name = '';
    }
    const item = hydrate({ price: { value: '3.99' }, name: 'x' }, Item) as Item;
    expect(item.price).toBeInstanceOf(Price);
    expect(item.price.value.toString()).toBe('3.99');
  });

  // A vocabulary value type the RUNTIME ships (Rect) is described structurally by the compiler and
  // rebuilt on its twin: a plain copy lost `right`, `isEmpty` and every other member of the prototype.
  it('rebuilds a runtime value type on its twin, with its members coerced', () => {
    const spec: HydrationSpec = {
      of: Rect,
      members: {
        x: singleRestorer,
        y: singleRestorer,
        width: singleRestorer,
        height: singleRestorer,
      },
    };
    const box = hydrate({ x: 0.1, y: 0.2, width: 10.1, height: 5 }, spec) as Rect;

    expect(box).toBeInstanceOf(Rect);
    expect(box.x).toBe(Math.fround(0.1));
    expect(box.width).toBe(Math.fround(10.1));
    expect(box.right).toBe(Math.fround(Math.fround(0.1) + Math.fround(10.1)));
  });

  // A literal distance crosses as the bare number its member was before it could be a step (#2468), so the spec of a
  // member that is a Space is handed a number, and a step is handed the object the server wrote.
  it('rebuilds a distance from the number a literal crosses as, and a step from its rung', () => {
    const space: HydrationSpec = { of: Space, members: { value: singleRestorer } };
    const insets: HydrationSpec = {
      of: EdgeInsets,
      members: { start: space, top: space, end: space, bottom: space },
    };

    expect(hydrate(12.1, space)).toEqual(Space.fromFloat(12.1));
    expect(hydrate({ step: 's4', value: 2 }, space)).toEqual(new Space('s4', 2));
    const revived = hydrate(
      { start: 16, top: { step: 's2', value: 1 }, end: 0, bottom: 4 },
      insets,
    ) as EdgeInsets;
    expect(revived).toBeInstanceOf(EdgeInsets);
    expect(revived).toEqual(new EdgeInsets(16, new Space('s2', 1), 0, 4));
  });

  it('passes a value that is already the twin straight through', () => {
    const rect = new Rect(1, 2, 3, 4);
    expect(hydrate(rect, { of: Rect, members: { x: singleRestorer } })).toBe(rect);
  });

  // A twin that revives what it receives of a type argument (ServerTopic<T>) keeps each argument's
  // spec in the member its `$typeArguments` names: the wire never carries one, and a twin rebuilt
  // without it revived nothing it received.
  it('keeps the specs of the type arguments a twin revives, in the members it names', () => {
    class Holder {
      declare readonly name: string;
      declare readonly first: HydrationSpec | null;
      declare readonly second: HydrationSpec | null;
      static readonly $typeArguments = ['first', 'second'] as const;
    }
    const spec: HydrationSpec = { of: Holder, members: {}, typeArguments: [decimalRestorer, null] };

    const holder = hydrate({ name: 'x' }, spec) as Holder;

    expect(holder).toBeInstanceOf(Holder);
    expect(holder.name).toBe('x');
    expect(holder.first).toBe(decimalRestorer);
    expect(holder.second).toBeNull();
  });
});

describe('a record that holds what the wire does not carry', () => {
  class Base {
    static $primary = ['id'];
    private tag: string;
    constructor(readonly id: number) {
      this.tag = `#${id}`;
    }
    label(): string {
      return this.tag;
    }
  }
  class Derived extends Base {
    static $hydration = {};
    extra!: number;
  }
  class Own extends Base {
    static $primary = ['id', 'extra'];
    constructor(
      id: number,
      readonly extra: number,
    ) {
      super(id + extra);
    }
  }

  it('is built through its primary constructor', () => {
    const read = hydrate({ id: 1 }, Base as unknown as HydrationSpec) as Base;
    expect(read.label()).toBe('#1');
    expect(read).toBeInstanceOf(Base);
  });

  it('hands its constructor the member it holds, which a field built from the parameter shares', () => {
    class Item {
      static $hydration = {};
      constructor(readonly n = 0) {}
    }
    class Holder {
      static $primary = ['item'];
      static $hydration = { item: Item as unknown as HydrationSpec };
      private readonly kept: Item;
      constructor(readonly item: Item = new Item()) {
        this.kept = item;
      }
      sharesIt(): boolean {
        return this.kept === this.item;
      }
    }

    const read = hydrate({ item: { n: 3 } }, Holder as unknown as HydrationSpec) as Holder;
    expect(read.item).toBeInstanceOf(Item);
    expect(read.item.n).toBe(3);
    expect(read.sharesIt(), 'one object, as in .NET').toBe(true);
  });

  it('reads the list of its own class, never one a base holds', () => {
    expect((hydrate({ id: 1, extra: 2 }, Own as unknown as HydrationSpec) as Own).label()).toBe(
      '#3',
    );
    const derived = hydrate({ id: 1, extra: 2 }, Derived as unknown as HydrationSpec) as Derived;
    expect(derived.extra).toBe(2);
    expect(derived.label()).toBeUndefined();
  });
});

describe("a plain class of the app's", () => {
  class Basket {
    private _lines: string[] = [];
    private seen = 'made';
    kind: string | undefined;
    constructor(readonly owner = '') {}
    get lines(): string[] {
      return this._lines;
    }
    add(line: string): string {
      this._lines.push(line);
      return this.seen;
    }
  }
  const spec = {
    of: Basket,
    own: true,
    with: ['owner'],
    members: {},
    stores: { lines: '_lines' },
  } as unknown as HydrationSpec;

  it('is made by its constructor, and a member that answers with a field gives it to the field', () => {
    const read = hydrate({ owner: 'ada', lines: ['tea'], kind: 'weekly' }, spec) as Basket;

    expect(read).toBeInstanceOf(Basket);
    expect(read.add('milk'), 'what no member shows starts as the constructor leaves it').toBe(
      'made',
    );
    expect([read.owner, read.kind, read.lines]).toEqual(['ada', 'weekly', ['tea', 'milk']]);
    expect(hydrate(read, spec), 'one built here passes').toBe(read);
  });

  it('gives the members it was built from again, which its constructor may have worked on', () => {
    class Discount {
      percent: number;
      constructor(percent: number) {
        this.percent = percent / 100;
      }
    }
    const built = {
      of: Discount,
      own: true,
      with: ['percent'],
      members: {},
    } as unknown as HydrationSpec;

    expect((hydrate({ percent: 0.2 }, built) as Discount).percent).toBe(0.2);
  });

  it('is the object the browser made, with what it keeps, where the browser made one', () => {
    class Gift extends Basket {
      private wrapped = 0;
      wrap(): number {
        return ++this.wrapped;
      }
    }
    const made = new Gift('nobody');
    made.wrap();
    const read = hydrate({ owner: 'ada', lines: ['tea'] }, spec, made) as Gift;

    expect(
      read,
      'its class is the one the browser made, whatever the holder is declared as',
    ).toBeInstanceOf(Gift);
    expect([read.owner, read.lines, read.wrap()]).toEqual(['ada', ['tea'], 2]);
    expect([made.owner, made.lines], 'a copy: a static may hold the same object').toEqual([
      'nobody',
      [],
    ]);
  });

  it('is not asked of a class of the app that has a Get of its own, where a dictionary is read', () => {
    class Registry {
      get(name: string): Basket {
        throw new Error(`no basket called ${name}`);
      }
    }
    const read = hydrate({ b: { owner: 'ada' } }, { dict: spec }, new Registry()) as Dictionary<string, Basket>;
    expect(read.get('b')!.owner).toBe('ada');
  });

  it('is the object held at its place in a list, or under its key in a dictionary, and a new one past them', () => {
    const held = [new Basket('bob')];
    held[0].kind = 'kept';
    const list = hydrate([{ owner: 'ada' }, { owner: 'eva' }], [spec], held) as Basket[];
    const named = hydrate(
      [['b', { owner: 'ada' }]],
      { dict: spec, key: undefined },
      dictionary([['b', held[0]]]),
    ) as Dictionary<string, Basket>;

    expect(list.map((one) => [one instanceof Basket, one.owner, one.kind])).toEqual([
      [true, 'ada', 'kept'],
      [true, 'eva', undefined],
    ]);
    expect(named.get('b')?.kind).toBe('kept');
  });

  it('keeps its class where the browser runs none of its code, and its members where they hold their own', () => {
    class Page {
      total = 0n;
      basket = new Basket('bob');
      get twice(): bigint {
        return this.total * 2n;
      }
    }
    const read = hydrate(
      { total: '4', twice: '8', basket: { owner: 'ada' } },
      { own: true, members: { total: longRestorer } },
      new Page(),
    ) as Page;

    expect([read.twice, read.basket instanceof Basket, read.basket.owner]).toEqual([
      8n,
      true,
      'ada',
    ]);
    expect(
      hydrate({ total: '4' }, { own: true, members: { total: longRestorer } }),
      'data where the browser holds none',
    ).toEqual({ total: 4n });
  });

  it('is the very object where nothing of the server replaced it, and answers with what arrived where the browser runs none of its code', () => {
    class Order {
      _lines: string[] = [];
      get lines(): string[] {
        return this._lines;
      }
      get count(): number {
        return this._lines.length;
      }
      get wild(): number {
        throw new Error('read before it was given anything');
      }
    }
    const order = new Order();
    const lines = order._lines;

    const read = hydrate(
      { lines: ['tea'], count: 5, wild: 1 },
      { same: { members: {}, stores: { lines: '_lines' } } },
      order,
    ) as Order;

    expect(read === order, 'what it was handed to still points at it').toBe(true);
    expect([read.count, read.wild, read.lines, lines]).toEqual([5, 1, ['tea'], ['tea']]);
  });

  it('puts what arrived in the collection it holds, which another field may be made over, but in a copy', () => {
    class Totals {
      constructor(private readonly items: number[]) {}
      sum(): number {
        return this.items.reduce((sum, item) => sum + item, 0);
      }
    }
    class Order {
      _items: number[] = [1];
      tags = hashSet(false, ['old']);
      prices = new Dictionary<string, number>([['old', 1]]);
      totals = new Totals(this._items);
      get items(): number[] {
        return this._items;
      }
    }
    const members = { tags: { collection: hydratedSet, of: null }, prices: { dict: null } };
    const spec = {
      of: Order,
      own: true,
      with: [],
      members,
      stores: { items: '_items' },
    } as unknown as HydrationSpec;
    const [order, other] = [new Order(), new Order()];
    const { tags, prices } = order;

    const kept = hydrate(
      { items: [12], tags: ['new'], prices: { tea: 2 } },
      { same: spec } as HydrationSpec,
      order,
    ) as Order;
    const copied = hydrate({ items: [12] }, spec, other) as Order;

    expect([kept.totals.sum(), [...tags], prices.get('tea'), [...prices].length]).toEqual([
      12,
      ['new'],
      2,
      1,
    ]);
    expect([copied.items, other.items], 'the object it is a copy of is as it was').toEqual([
      [12],
      [1],
    ]);
  });

  it('gives each object of a list what arrived for it, in the list the browser holds', () => {
    const [ada, bob] = [new Basket('ada'), new Basket('bob')];
    const held = [ada, bob];

    const read = hydrate([{ owner: 'eve' }, { owner: 'joe' }], { same: [{ members: {} }] }, held);

    expect([read === held, ada.owner, bob.owner]).toEqual([true, 'eve', 'joe']);
  });

  it('names each class once where two hold each other, or a list does', () => {
    class Team {
      people: Person[] = [];
    }
    class Person {
      name = '';
      team: Team | null = null;
      in(): number {
        return this.team?.people.length ?? 0;
      }
    }
    const spec = nestedSpec(
      ($self, $self2) =>
        [
          [$self],
          { of: Person, own: true, with: [], members: { team: $self2 } },
          { of: Team, own: true, with: [], members: { people: [$self] } },
        ] as unknown as HydrationSpec[],
    );

    const read = hydrate(
      [{ name: 'ada', team: { people: [{ name: 'bob', team: { people: [] } }] } }],
      spec,
    ) as Person[];

    expect([
      read[0].in(),
      read[0].team!.people[0] instanceof Person,
      read[0].team!.people[0].in(),
    ]).toEqual([1, true, 0]);
  });

  it('is on its own twin however deep it holds its own kind', () => {
    class Comment {
      text = '';
      replies: Comment[] = [];
      count(): number {
        return 1 + this.replies.reduce((sum, reply) => sum + reply.count(), 0);
      }
    }
    const spec = nestedSpec(
      ($self) =>
        ({
          of: Comment,
          own: true,
          with: [],
          members: { replies: [$self] },
        }) as unknown as HydrationSpec,
    );
    const leaf = { text: 'c', replies: [] };

    expect(
      (
        hydrate({ text: 'a', replies: [{ text: 'b', replies: [leaf, leaf] }] }, spec) as Comment
      ).count(),
    ).toBe(4);
  });

  it('goes through a setter that does more than keep what it is given, and keeps what arrived', () => {
    class Draft {
      private _owner = '';
      dirty = false;
      get owner(): string {
        return this._owner;
      }
      set owner(value: string) {
        this._owner = value + '!';
        this.dirty = true;
      }
    }
    const kept = {
      of: Draft,
      own: true,
      with: [],
      members: {},
      stores: { owner: '_owner' },
    } as unknown as HydrationSpec;
    const given = hydrate({ owner: 'ada!' }, kept) as Draft;
    const same = hydrate({ owner: '' }, kept) as Draft;

    expect([given.owner, given.dirty]).toEqual(['ada!', true]);
    expect([same.owner, same.dirty], 'one that holds it already is not given it again').toEqual([
      '',
      false,
    ]);
  });

  it("leaves a member another one's setter changes with what arrived", () => {
    class Profile {
      private _name = '';
      dirty = false;
      get name(): string {
        return this._name;
      }
      set name(value: string) {
        this._name = value;
        this.dirty = true;
      }
    }
    const spec = {
      of: Profile,
      own: true,
      with: [],
      members: {},
      stores: { name: '_name' },
    } as unknown as HydrationSpec;
    const read = hydrate({ dirty: false, name: 'ana' }, spec) as Profile;

    expect([read.name, read.dirty], 'the server wrote its flag down beside the name').toEqual([
      'ana',
      false,
    ]);
  });

  it("is the browser's own inside a record, a struct and a rectangular array", () => {
    class Cart {
      count = 0;
      constructor(private readonly key: string = 'none') {}
      said(): string {
        return this.key + this.count;
      }
    }
    class Box {
      static $hydration = {};
      constructor(readonly cart: Cart) {}
    }
    const cart = { of: Cart, own: true, members: {} } as unknown as HydrationSpec;
    Box.$hydration = { cart };
    const box = new Box(new Cart('ana'));
    const wire = { cart: { count: 3 } };

    expect(
      (hydrate(wire, Box as unknown as HydrationSpec, box) as Box).cart.said(),
      "by the record's own map",
    ).toBe('ana3');
    expect(
      (
        hydrate(wire, { of: Box, members: { cart } } as unknown as HydrationSpec, box) as Box
      ).cart.said(),
      'by one written out',
    ).toBe('ana3');
    const grid = rectangularOf([1, 2], [new Cart('a'), new Cart('b')]);
    const read = hydrate(
      { lengths: [1, 2], items: [{ count: 1 }, { count: 2 }] },
      { rectangular: cart },
      grid,
    ) as RectangularArray<Cart>;
    expect([...read].map((one) => one.said())).toEqual(['a1', 'b2']);
  });

  it('is the very object the browser made where the server never put another in its place', () => {
    const made = new Basket('nobody');
    const shelf = { basket: made };
    const read = hydrate({ owner: 'ada', lines: ['tea'] }, { same: spec }, made) as Basket;

    expect(read).toBe(made);
    expect(
      [shelf.basket.owner, shelf.basket.lines],
      'what the constructor handed it to sees what arrived',
    ).toEqual(['ada', ['tea']]);
    expect(
      hydrate({ owner: 'eva' }, { same: spec }),
      'one is made where the browser holds none',
    ).toBeInstanceOf(Basket);
  });

  it('gives nothing to a member its type answers alone, over a store its base keeps (#2902)', () => {
    class Shape {
      private _kind = 'shape';
      get kind(): string {
        return this._kind;
      }
      set kind(value: string) {
        this._kind = value;
      }
    }
    class Round extends Shape {
      static $hydration = {};
      static $primary: string[] = [];
      static $stores = { kind: null };
      get kind(): string {
        return `round ${super.kind}`;
      }
      set kind(value: string) {
        super.kind = value;
      }
    }
    class Loud extends Shape {
      static $hydration = {};
      static $primary: string[] = [];
    }

    expect(
      (hydrate({ kind: 'round shape' }, Round as unknown as HydrationSpec) as Round).kind,
    ).toBe('round shape');
    expect((hydrate({ kind: 'loud' }, Loud as unknown as HydrationSpec) as Loud).kind).toBe('loud');
  });
});

describe('a drawing', () => {
  const color = { r: 1, g: 2, b: 3, a: 51 };
  const gradient = {
    x1: 0,
    y1: 0,
    x2: 1,
    y2: 1,
    radius: 0.5,
    userSpace: false,
    stops: [{ offset: 0, color }],
  };
  const paint = { of: VectorPaint, members: {} };
  const spec = {
    of: VectorDrawing,
    members: { shapes: [{ of: VectorShape, members: { fill: paint, stroke: paint } }] },
  } as unknown as HydrationSpec;

  it('comes back with each shape on its own twin, whose paint answers what it is', () => {
    const paints = [
      ['none', null, false, false, 0],
      ['inherit', null, true, false, Math.fround(0.2)],
      ['solid', null, true, false, Math.fround(0.2)],
      ['linearGradient', gradient, true, true, Math.fround(0.2)],
      ['radialGradient', gradient, true, true, Math.fround(0.2)],
    ] as const;
    const read = hydrate(
      {
        minX: 0,
        minY: 0,
        width: 8,
        height: 4,
        shapes: paints.map(([kind, run]) => ({
          path: kind,
          fill: { kind, color, gradient: run },
          stroke: { kind: 'none', color, gradient: null },
          strokeWidth: 1,
        })),
      },
      spec,
    ) as VectorDrawing;

    expect([read.viewBox, read.aspect, read.isEmpty]).toEqual(['0 0 8 4', 2, false]);
    for (const [at, [, , drawn, run, alpha]] of paints.entries()) {
      const shape = read.shapes[at];
      expect(shape).toBeInstanceOf(VectorShape);
      expect([shape.fill.paints, shape.fill.isGradient, shape.fill.alpha]).toEqual([
        drawn,
        run,
        alpha,
      ]);
    }
  });
});

describe('a constructed generic record', () => {
  class Box {
    static $hydration = {};
    value!: number;
  }

  it('is of the closed type its spec names, which the wire says nothing of', () => {
    const spec = { of: Box, members: {}, closed: 'int' } as unknown as HydrationSpec;
    const read = hydrate({ value: 1 }, spec) as object;
    expect(sameClosure(read, closing(new Box(), 'double'))).toBe(false);
    expect(sameClosure(read, closing(new Box(), 'int'))).toBe(true);
  });
});

describe('a tuple', () => {
  it('hydrates positionally, and passes a null position through', () => {
    const spec = { tuple: [decimalRestorer, longRestorer, null] } as const;
    const [amount, id, label] = hydrate(['1.5', '9007199254740993', 'x'], spec) as unknown[];
    expect(amount).toBeInstanceOf(Decimal);
    expect(String(amount)).toBe('1.5');
    expect(id).toBe(9007199254740993n);
    expect(label).toBe('x');
  });

  it('leaves a value that is not an array alone', () => {
    expect(hydrate('nope', { tuple: [decimalRestorer] })).toBe('nope');
  });
});

describe('a pair', () => {
  it('is the one a dictionary yields, each half hydrated by its own spec', () => {
    const read = hydrate(['a', '9007199254740993'], { pair: [null, longRestorer] }) as {
      key: string;
      value: bigint;
    } & unknown[];

    expect([read.key, read.value]).toEqual(['a', 9007199254740993n]);
    expect([...read]).toEqual(['a', 9007199254740993n]);
    expect(JSON.stringify(read)).toBe('["a","9007199254740993"]');
  });

  it('answers to both names with nothing to hydrate, and leaves what is no array alone', () => {
    expect((hydrate(['a', 'b'], { pair: [null, null] }) as { value: string }).value).toBe('b');
    expect(hydrate('nope', { pair: [null, null] })).toBe('nope');
  });
});

// The payloads as the SERVER writes them, not as a test author types them: ServerPayloadFixtureTests
// serializes them with EqJson and pins the file. Read and parsed here, the way a page parses its
// payload: an import goes through the bundler, and what becomes of a `__proto__` key on that path is
// the bundler's business, not the question these cases ask.
const wire = JSON.parse(readFileSync('src/utils/__fixtures__/server-payload.json', 'utf8')) as {
  rect: { x: number; y: number; width: number; height: number };
  answers: { right: number; bottom: number; centerX: number; centerY: number };
  balances: [string, string][];
  scores: [number, string][];
  flags: [boolean, number][];
  big: [string, string][];
  prices: [string, number][];
  days: [string, number][];
  names: [string, number][];
};

describe('a payload the server writes', () => {
  const rectSpec: HydrationSpec = {
    of: Rect,
    members: {
      x: singleRestorer,
      y: singleRestorer,
      width: singleRestorer,
      height: singleRestorer,
    },
  };

  // The wire carries what a vocabulary value was built with, and the twin derives the rest (#2891). `answers` is what .NET
  // derives from the same Rect, in floats.
  it('rebuilds a Rect from what it was built with, and answers what .NET derives', () => {
    expect(Object.keys(wire.rect)).toEqual(['x', 'y', 'width', 'height']);
    const box = hydrate(wire.rect, rectSpec) as Rect;

    expect(box).toBeInstanceOf(Rect);
    expect(box.right).toBe(Math.fround(wire.answers.right));
    expect(box.bottom).toBe(Math.fround(wire.answers.bottom));
    expect(box.center.x).toBe(Math.fround(wire.answers.centerX));
    expect(box.center.y).toBe(Math.fround(wire.answers.centerY));
    expect(box.isEmpty).toBe(false);
  });

  // A type of the app's own writes its computed members: one the twin only has a getter for is its own to answer, and
  // assigning it throws in a module.
  it('rebuilds a value that arrives with its computed members, which the twin answers itself', () => {
    const box = hydrate({ ...wire.rect, right: 1, bottom: 1, isEmpty: true }, rectSpec) as Rect;

    expect(box.right).toBe(Math.fround(wire.answers.right));
    expect(box.isEmpty).toBe(false);
  });

  it('rebuilds it through a twin with no spec of its own, and through the witness path', () => {
    expect(hydrate(wire.rect, Rect)).toBeInstanceOf(Rect);
    expect(hydrateValue(new Rect(), wire.rect)).toBeInstanceOf(Rect);
  });

  it('keeps a dictionary entry keyed __proto__ as an entry, never as a prototype', () => {
    const balances = hydrate(wire.balances, { dict: longRestorer }) as Dictionary<string, bigint>;

    expect(balances).toBeInstanceOf(Dictionary);
    expect(balances.keys()).toEqual(['__proto__', 'a']);
    expect(balances.get('__proto__')).toBe(9007199254740993n);
  });

  it('turns each key the server wrote into a key of its type, in the order it wrote them', () => {
    const scores = hydrate(wire.scores, { dict: null, key: 'number' }) as Dictionary<
      number,
      string
    >;
    // The server wrote 3 before 1, which a JSON object would have listed ascending (#437).
    expect(scores.keys()).toEqual([3, 1]);
    expect(scores.get(3)).toBe('c');
    const flags = hydrate(wire.flags, { dict: null, key: 'bool' }) as Dictionary<boolean, number>;
    expect(flags.keys()).toEqual([true, false]);
    const big = hydrate(wire.big, { dict: null, key: longRestorer }) as Dictionary<bigint, string>;
    expect(big.get(9007199254740993n)).toBe('x');
    const prices = hydrate(wire.prices, {
      dict: null,
      key: decimalRestorer,
      byValue: true,
    }) as Dictionary<Decimal, number>;
    expect(prices.get(dec('1.5'))).toBe(1);
    const days = hydrate(wire.days, {
      dict: null,
      key: dateOnlyRestorer,
      byValue: true,
    }) as Dictionary<DateOnly, number>;
    expect(days.get(dateOnly(2026, 1, 2))).toBe(1);
    const names = hydrate(wire.names, { dict: null }) as Dictionary<string, number>;
    expect(names.keys()).toEqual(['b', 'a']);
  });

  it('writes back the JSON the server wrote', () => {
    for (const [value, spec] of [
      [wire.names, { dict: null }],
      [wire.balances, { dict: longRestorer }],
      [wire.scores, { dict: null, key: 'number' }],
      [wire.flags, { dict: null, key: 'bool' }],
      [wire.big, { dict: null, key: longRestorer }],
      [wire.prices, { dict: null, key: decimalRestorer, byValue: true }],
      [wire.days, { dict: null, key: dateOnlyRestorer, byValue: true }],
    ] as const)
      expect(JSON.stringify(hydrate(value, spec))).toBe(JSON.stringify(value));
  });

  it('never lets a member replace the prototype of the value rebuilt from it', () => {
    const hostile = JSON.parse('{"x":1,"__proto__":{"planted":true}}') as Record<string, unknown>;
    const rebuilt = [
      hydrate(hostile, rectSpec),
      hydrate(hostile, Rect),
      hydrateValue(new Rect(), hostile),
    ];

    for (const value of rebuilt) {
      expect(Object.getPrototypeOf(value)).toBe(Rect.prototype);
      expect((value as { planted?: boolean }).planted).toBeUndefined();
    }
  });
});

describe('a collection the browser holds as its own class', () => {
  it('becomes the runtime set, its elements hydrated', () => {
    const roles = hydrate(['admin', 'editor'], {
      collection: hydratedSet,
      of: null,
    }) as HashSet<string>;
    expect(roles).toBeInstanceOf(HashSet);
    expect(roles.has('admin')).toBe(true);
    expect(roles.size).toBe(2);
    const ids = hydrate(['9007199254740993'], {
      collection: hydratedSet,
      of: longRestorer,
    }) as HashSet<bigint>;
    expect(ids.has(9007199254740993n)).toBe(true);
  });

  it('finds a date in a set as .NET does, by value, where the spec says so (#531)', () => {
    const days = hydrate(['2026-01-01T00:00:00'], {
      collection: hydratedSet,
      of: dateTimeRestorer,
      byValue: true,
    }) as HashSet<DateTime>;
    expect(days.has(dateTime.parse('2026-01-01T00:00:00'))).toBe(true);
    const byIdentity = hydrate(['2026-01-01T00:00:00'], {
      collection: hydratedSet,
      of: dateTimeRestorer,
    }) as HashSet<DateTime>;
    expect(byIdentity.has(dateTime.parse('2026-01-01T00:00:00'))).toBe(false);
  });

  it('becomes the runtime class, a stack with its top coming off first', async () => {
    const { Queue, Stack, LinkedList } = await import('./collections');
    const { SortedSet } = await import('./sorted');
    // System.Text.Json writes a stack of 1, 2, 3 as [3, 2, 1]: its top first.
    const stack = hydrate([3, 2, 1], { collection: hydratedStack, of: null }) as InstanceType<
      typeof Stack<number>
    >;
    expect(stack).toBeInstanceOf(Stack);
    expect(stack.pop()).toBe(3);
    expect(stack.pop()).toBe(2);
    const queue = hydrate(['1', '2'], {
      collection: hydratedQueue,
      of: longRestorer,
    }) as InstanceType<typeof Queue<bigint>>;
    expect(queue).toBeInstanceOf(Queue);
    expect(queue.dequeue()).toBe(1n);
    expect(hydrate(['a', 'b'], { collection: hydratedLinkedList, of: null })).toBeInstanceOf(
      LinkedList,
    );
    const sorted = hydrate([3, 1, 2], { collection: hydratedSortedSet, of: null }) as InstanceType<
      typeof SortedSet<number>
    >;
    expect(sorted).toBeInstanceOf(SortedSet);
    expect(sorted.min).toBe(1);
  });

  it('grows a queue and a stack one element at a time, to the capacity .NET reads them at', () => {
    // Measured on .NET 10: JsonSerializer.Deserialize<Queue<int>> and <Stack<int>> of [], [1], five
    // elements and nine hold them at a capacity of 0, 4, 8 and 16. The payload carries no capacity.
    for (const [json, capacity] of [
      [[], 0],
      [[1], 4],
      [[1, 2, 3, 4, 5], 8],
      [[1, 2, 3, 4, 5, 6, 7, 8, 9], 16],
    ] as const) {
      const queue = hydrate([...json], { collection: hydratedQueue, of: null }) as Queue<number>;
      const stack = hydrate([...json], { collection: hydratedStack, of: null }) as Stack<number>;
      expect([queue.capacity, stack.capacity]).toEqual([capacity, capacity]);
      expect([...queue]).toEqual([...json]);
      expect([...stack]).toEqual([...json]);
    }
  });

  it("keeps a sorted one in its element type's order, which `<` does not give", () => {
    // Decimals compared by their text put 10 before 9 and kept 1.0 beside 1.00, which .NET finds equal.
    const prices = hydrate(['10', '9', '1.0', '1.00'], {
      collection: hydratedSortedSet,
      of: decimalRestorer,
      order: 'comparable',
    });
    expect([...(prices as SortedSet<Decimal>)].map(String)).toEqual(['1.0', '9', '10']);
    // A string orders in the culture, as Comparer<string>.Default does: B after b, not before a.
    const names = hydrate(['a', 'b', 'B'], {
      collection: hydratedSortedSet,
      of: null,
      order: 'text',
    });
    expect([...(names as SortedSet<string>)]).toEqual(['a', 'b', 'B']);
    const index = hydrate(
      { a: 3, b: 1, B: 2 },
      { dict: null, sorted: hydratedSortedDictionary, order: 'text' },
    ) as SortedMap<string, number>;
    expect([...index.keys()]).toEqual(['a', 'b', 'B']);
  });

  it('passes a value that is already its class, so hydrating twice is harmless', () => {
    const once = hydrate(['a'], { collection: hydratedSet, of: null });
    expect(hydrate(once, { collection: hydratedSet, of: null })).toBe(once);
    expect(hydrate(null, { collection: hydratedSet, of: null })).toBeNull();
  });
});
