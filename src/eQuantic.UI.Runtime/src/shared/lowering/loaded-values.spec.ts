/**
 * Whose the objects of a component that loads on the server are (specs/hydration-contract): what its parent
 * handed it stays the parent's own object (#2942), and what the server loaded for it is the instance's (#2943),
 * as both are in .NET, where nothing crosses a wire.
 */

import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { StatefulComponent, StatelessComponent, resetComponentKeys } from '../../core/component';
import { LayoutHost } from '../../core/layout-host';
import { applyPageState } from '../../router/page-state';
import { dateOnly, dateTime, timeSpan } from '../../utils/datetime';
import { dec } from '../../utils/decimal';
import { Dictionary } from '../../utils/dictionary';
import { hashSet } from '../../utils/hash-set';
import type { HydrationSpec } from '../../utils/hydrate';
import { long } from '../../utils/long';
import { twinJson } from '../../utils/twin-json';
import { ColorToken } from '../value-types';
import { Column, Text } from '../vocabulary';
import type { VisualNodeValue } from '../nodes';
import { hydratedQueue } from '../../utils/collections';
import { dateOnlyRestorer, dateTimeRestorer, timeSpanRestorer } from '../../utils/datetime';
import { decimalRestorer } from '../../utils/decimal';
import { hydratedSet } from '../../utils/hash-set';
import { enumRestorer, longRestorer, singleRestorer } from '../../utils/hydrate-scalars';

const nextFrame = () =>
  new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

const win = window as unknown as { __INITIAL_STATE__?: Record<string, Record<string, unknown>> };

const text = (value: string) => new Text(value) as unknown as VisualNodeValue;

function column(children: readonly unknown[]): VisualNodeValue {
  const made = new Column(0);
  for (const child of children) made.add(child as never);
  return made as unknown as VisualNodeValue;
}

/** A page over what `body` builds, which `draw` builds again. */
function page(body: () => readonly unknown[]): { readonly shows: () => string | null; readonly draw: () => Promise<void> } {
  let refresh = () => {};
  class Page extends StatefulComponent {
    static $typeId = 'App.Page';

    build(): VisualNodeValue {
      refresh = () => this.setState(() => {});
      return column(body());
    }
  }
  const container = document.createElement('div');
  document.body.appendChild(container);
  new Page().mount(container);
  return {
    shows: () => container.textContent,
    draw: () => {
      refresh();
      return nextFrame();
    },
  };
}

/** What a component of `spec` does with the `value` its page hands it, beside a title the server loads. */
function over(
  spec: HydrationSpec | 'declared',
  base: typeof StatelessComponent | typeof StatefulComponent = StatelessComponent,
  shown?: (value: unknown) => string,
) {
  class Watch extends (base as typeof StatelessComponent) {
    static $typeId = 'App.Watch';
    static $hydration = { value: spec, title: 'declared' } as const;
    static $handed = ['value'];
    title = 'untitled';

    constructor(public value: unknown) {
      super();
    }

    build(): VisualNodeValue {
      if (shown) return text(`${this.title}: ${shown(this.value)};`);
      // Of a list of records it reads nothing: one of them may throw, and what a build throws is written to the console.
      const names = Array.isArray(this.value) && this.value.every((item) => typeof item === 'string');
      return text(`${this.title}: ${names ? JSON.stringify(this.value) : ''};`);
    }
  }
  return Watch;
}

class Item {
  static $hydration = { price: decimalRestorer } as const;
  constructor(
    public name: string,
    public price: unknown,
  ) {}
}

/** A record that derives from another: .NET writes its own members first, and its twin holds the base's first. */
class Stock extends Item {
  static $hydration = { price: decimalRestorer } as const;
  constructor(
    name: string,
    price: unknown,
    public symbol: string,
  ) {
    super(name, price);
  }

  get label(): string {
    return `${this.symbol} ${this.name}`;
  }
}

/** A record with a member the server computes from a field no wire carries, which says what of it is written, as eqc has it. */
class Part {
  constructor(
    public sku: string,
    private readonly boxes: number[],
  ) {}

  get count(): number {
    return this.boxes.length;
  }

  get sizes(): number[] {
    return this.boxes.map((size) => size * 2);
  }

  toJSON(): Record<string, unknown> {
    return twinJson(this, ['sku', 'count', 'sizes']);
  }
}

/** The same, with one the record itself says null of. */
class Counted {
  constructor(private readonly boxes: number[] | null) {}

  get count(): number | null {
    if (this.boxes === undefined) throw new Error('no wire carries the boxes');
    return this.boxes?.length ?? null;
  }

  toJSON(): Record<string, unknown> {
    return twinJson(this, ['count']);
  }
}

/** A record with a member of another name in JSON. */
class Listed {
  constructor(public sku: string | null) {}

  toJSON(): Record<string, unknown> {
    return twinJson(this, [['sku_code', 'sku']]);
  }
}

/** A record with a member it computes from the time. */
class Due {
  static now = 0;

  constructor(public at: number) {}

  get left(): string {
    return `${this.at - Due.now} left`;
  }
}

class Order {
  constructor(
    public name: string,
    public note: string | null,
  ) {}
}

/** An order a list of orders keeps, with a member its base does not have. */
class Priority extends Order {
  constructor(
    name: string,
    note: string | null,
    public level: number,
  ) {
    super(name, note);
  }
}

const grey = (level: number) => ({ r: level, g: level, b: level, a: 255 });

/** A class of the app's, which is no record. */
class Basket {
  constructor(public lines: string[]) {}
}

class Shape {
  constructor(public name: string) {}
}

class Circle extends Shape {
  constructor(
    name: string,
    public radius: number,
  ) {
    super(name);
  }
}

beforeEach(() => {
  document.body.innerHTML = '';
  resetComponentKeys();
});

afterEach(() => {
  delete win.__INITIAL_STATE__;
  resetComponentKeys();
});

describe('what a page hands a component that loads', () => {
  const loaded = (value: unknown) => ({ 'r0/App.Watch@0': { value, title: 'Loaded' } });

  it.each<[string, HydrationSpec | 'declared', () => unknown, unknown]>([
    ['a list', 'declared', () => ['acme'], ['acme']],
    ['a list of records', [Item], () => [new Item('acme', dec('1.50'))], [{ name: 'acme', price: '1.50' }]],
    ['a record', Item, () => new Item('acme', dec('1.50')), { name: 'acme', price: '1.50' }],
    [
      'a record that derives from another',
      Stock,
      () => new Stock('Acme', dec('1.50'), 'acme'),
      { symbol: 'acme', label: 'acme Acme', name: 'Acme', price: '1.50' },
    ],
    ['a list of floats', [singleRestorer], () => [Math.fround(0.1)], [0.1]],
    ['a float past the digits a single is written in', [singleRestorer], () => [134217728], [134217730]],
    ['a float in an object with no twin', [{ members: { weight: singleRestorer } }], () => [{ weight: Math.fround(0.1) }], [{ weight: 0.1 }]],
    ['numbers JSON has no word for', 'declared', () => [NaN, -Infinity, 0.1], ['NaN', '-Infinity', 0.1]],
    ['an enum’s value no member names', [enumRestorer], () => ['data', 7], ['data', '7']],
    [
      'the scalars of .NET',
      { tuple: [longRestorer, dateTimeRestorer, dateOnlyRestorer, timeSpanRestorer] },
      () => [long('9007199254740993'), dateTime.fromJson('2026-12-25T10:00:00.1234567'), dateOnly.parse('2026-12-25'), timeSpan.parse('1.02:03:04')],
      ['9007199254740993', '2026-12-25T10:00:00.1234567', '2026-12-25', '1.02:03:04'],
    ],
    ['a record with a member no wire carries', [Part], () => [new Part('bolt', [1, 2])], [{ sku: 'bolt', count: 2, sizes: [2, 4] }]],
    ['a record with a member of another name in JSON', [Listed], () => [new Listed('bolt')], [{ sku_code: 'bolt' }]],
    ['a record with a member that is null, which the server leaves out', [Order], () => [new Order('acme', null)], [{ name: 'acme' }]],
    ['a record that computes a member from the time', [Due], () => ((Due.now = 6), [new Due(10)]), [{ at: 10, left: '5 left' }]],
    ['a class the page carries by its members alone', 'declared', () => [new Order('acme', 'call')], [{ name: 'acme', note: 'call' }]],
    ['a list of a base record that holds one derived from it', [Shape], () => [new Circle('sun', 4)], [{ name: 'sun' }]],
    ['the same, with the name of its type', [Shape], () => [new Circle('sun', 4)], [{ $type: 'circle', radius: 4, name: 'sun' }]],
    // A known limit: nothing tells a member of the base that is null now from one the base does not have.
    ['the same, with a member of the base cleared', [Order], () => [new Priority('acme', 'call', 1)], [{ name: 'acme' }]],
    ['a dictionary', { dict: null }, () => new Dictionary([['acme', 1]]), [['acme', 1]]],
    ['a set', { collection: hydratedSet, of: null }, () => hashSet(false, ['acme']), ['acme']],
    [
      'a dictionary of floats',
      { dict: singleRestorer },
      () => new Dictionary([['acme', Math.fround(0.1)]]),
      [['acme', 0.1]],
    ],
    [
      'a set of floats',
      { collection: hydratedSet, of: singleRestorer },
      () => hashSet(false, [Math.fround(0.1)]),
      [0.1],
    ],
    ['an empty list', 'declared', () => [], []],
  ])('is still the page’s own object: %s', async (_, spec, make, carried) => {
    const Watch = over(spec);
    const value = make();
    const made: InstanceType<typeof Watch>[] = [];
    win.__INITIAL_STATE__ = loaded(carried);
    const { draw } = page(() => [(made.push(new Watch(value)), made[made.length - 1])]);
    await draw();

    expect(made.map((watch) => watch.title)).toEqual(['Loaded', 'Loaded']);
    expect(made.map((watch) => watch.value === value)).toEqual([true, true]);
  });

  it.each<[string, HydrationSpec | 'declared', () => unknown, unknown]>([
    ['an item more', 'declared', () => ['acme'], ['acme', 'found']],
    ['an item less', 'declared', () => ['acme', 'beta'], ['acme']],
    ['an entry less', { dict: null }, () => new Dictionary([['acme', 1], ['beta', 2]]), [['acme', 1]]],
    ['another value of a key', { dict: null }, () => new Dictionary([['acme', 1]]), [['acme', 2]]],
    ['a member of an item', [Part], () => [new Part('bolt', [1, 2])], [{ sku: 'nut', count: 2, sizes: [2, 4] }]],
    ['a member that is null now', 'declared', () => [{ name: 'acme' }], [{ name: null }]],
    ['a member the server leaves out now that it is null', [Order], () => [new Order('acme', 'call')], [{ name: 'acme' }]],
    ['the same of a class', 'declared', () => [new Order('acme', 'call')], [{ name: 'acme' }]],
    ['a member of another name in JSON', [Listed], () => [new Listed('bolt')], [{ sku_code: null }]],
    ['the pair of a color', { members: {}, of: ColorToken as never }, () => new ColorToken(grey(1), grey(2), grey(3), grey(4)), { light: grey(1), dark: grey(2) }],
    ['a number a float would round to the one it was', 'declared', () => [16777216], [16777217]],
    ['a number to the one a float would round it to', 'declared', () => [16777217], [16777216]],
    ['a number to the digits a float of it is written in', 'declared', () => [134217728], [134217730]],
    ['a double, rounded', 'declared', () => [0.1 + 0.2], [0.3]],
    ['a double made from a float, rounded', 'declared', () => [Math.fround(0.1)], [0.1]],
    ['a double in an object beside a float', [{ members: { weight: singleRestorer } }], () => [{ weight: 1, price: 1.1 * 3 }], [{ weight: 1, price: 3.3 }]],
    ['another enum’s value no member names', [enumRestorer], () => [7], ['8']],
    ['a member that was null, of a record that cannot compute it again', [Counted], () => [new Counted(null)], [{ count: 2 }]],
    ['a member that was null, of a name the record does not say', [Order], () => [new Order('acme', null)], [{ name: 'acme', note_text: 'call' }]],
  ])('is what the server loaded where its code changed %s, on every instance', async (_, spec, make, carried) => {
    const Watch = over(spec);
    const value = make();
    const made: InstanceType<typeof Watch>[] = [];
    win.__INITIAL_STATE__ = loaded(carried);
    const { draw } = page(() => [(made.push(new Watch(value)), made[made.length - 1])]);
    await draw();

    expect(made.map((watch) => watch.value === value)).toEqual([false, false]);
    expect(made[1].value).toEqual(made[0].value);
  });

  it('is what the server loaded where a member of it throws, and the page goes on', () => {
    class Sealed {
      constructor(
        public sku: string,
        private readonly rows: number[] | undefined,
      ) {}

      get first(): number {
        return this.rows![0];
      }
    }
    const Watch = over(Sealed);
    let watch: InstanceType<typeof Watch> | undefined;
    win.__INITIAL_STATE__ = loaded({ sku: 'bolt', first: 1 });
    const sealed = new Sealed('bolt', undefined);
    const { shows } = page(() => [(watch = new Watch(sealed)), text('rest')]);

    expect(shows()).toBe('Loaded: ;rest');
    expect(watch!.value).not.toBe(sealed);
    expect((watch!.value as Sealed).sku).toBe('bolt');
  });

  it('is the same argument for a component that comes back, when both have changed it since', async () => {
    const Watch = over('declared');
    const [symbols, others] = [['acme'], ['other']];
    let rows: readonly string[][] = [symbols, others];
    win.__INITIAL_STATE__ = {
      'r0/App.Watch@0': { value: ['acme'], title: 'Loaded acme' },
      'r0/App.Watch@1': { value: ['other'], title: 'Loaded other' },
    };
    const { shows, draw } = page(() => rows.map((value) => new Watch(value)));
    symbols.push('beta');
    others.push('beta');
    rows = [];
    await draw();
    expect(shows()).toBe('');
    rows = [others, symbols];
    await draw();

    expect(shows()).toBe('Loaded other: ["other","beta"];Loaded acme: ["acme","beta"];');
  });

  it.each(['stays', 'leaves and comes back'])('is the argument it was, though it says what another one was loaded with: one that %s', async (what) => {
    const Watch = over('declared');
    const [symbols, others] = [['acme'], ['acme', 'beta']];
    let rows: readonly string[][] = [others, symbols];
    win.__INITIAL_STATE__ = {
      'r0/App.Watch@0': { value: ['acme', 'beta'], title: 'Loaded both' },
      'r0/App.Watch@1': { value: ['acme'], title: 'Loaded acme' },
    };
    const { shows, draw } = page(() => rows.map((value) => new Watch(value)));
    symbols.push('beta');
    if (what !== 'stays') rows = [];
    await draw();
    rows = [others, symbols];
    await draw();

    expect(shows()).toBe('Loaded both: ["acme","beta"];Loaded acme: ["acme","beta"];');
  });

  it.each<[string, (lisbon: string[], porto: string[]) => string[][], string]>([
    ['the row before it leaves', (_, porto) => [porto], 'Porto;'],
    ['the two change places', (lisbon, porto) => [porto, lisbon], 'Porto;Lisbon;'],
  ])(
    'is the argument it was for an element that held another one, which it says the same as now: %s',
    async (_, after, expected) => {
      const Watch = over('declared');
      const [lisbon, porto] = [['Bolts', 'Nuts'], ['Bolts']];
      let rows: readonly string[][] = [lisbon, porto];
      win.__INITIAL_STATE__ = {
        'r0/App.Watch@0': { value: ['Bolts', 'Nuts'], title: 'Lisbon' },
        'r0/App.Watch@1': { value: ['Bolts'], title: 'Porto' },
      };
      const { shows, draw } = page(() => rows.map((value) => new Watch(value)));
      porto.push('Nuts');
      rows = after(lisbon, porto);
      await draw();

      expect(shows()!.replaceAll(': ["Bolts","Nuts"]', '')).toBe(expected);
    },
  );

  it('is one argument of several: a list two rows share is told by what else each is handed', async () => {
    class Row extends StatelessComponent {
      static $typeId = 'App.Row';
      static $hydration = { shared: 'declared', id: 'declared', title: 'declared' } as const;
      static $handed = ['shared', 'id'];
      title = 'untitled';

      constructor(
        public shared: string[],
        public id: number,
      ) {
        super();
      }

      build(): VisualNodeValue {
        return text(`${this.title};`);
      }
    }
    const shared = ['acme'];
    let ids = [1, 2];
    win.__INITIAL_STATE__ = {
      'r0/App.Row@0': { shared: ['acme'], id: 1, title: 'first' },
      'r0/App.Row@1': { shared: ['acme'], id: 2, title: 'second' },
    };
    const { shows, draw } = page(() => ids.map((id) => new Row(shared, id)));
    shared.push('beta');
    ids = [];
    await draw();
    ids = [2, 1, 3];
    await draw();

    expect(shows()).toBe('second;first;untitled;');
  });

  it('is left alone or changed by itself, whatever the server did to another one beside it', async () => {
    class Pair extends StatelessComponent {
      static $typeId = 'App.Pair';
      static $hydration = { kept: 'declared', filled: 'declared' } as const;
      static $handed = ['kept', 'filled'];

      constructor(
        public kept: string[],
        public filled: string[],
      ) {
        super();
      }

      build(): VisualNodeValue {
        return text(`${this.kept.join('+')}|${this.filled.join('+')}`);
      }
    }
    const [kept, filled] = [['acme'], ['beta']];
    const made: Pair[] = [];
    win.__INITIAL_STATE__ = { 'r0/App.Pair@0': { kept: ['acme'], filled: ['beta', 'found'] } };
    const { shows, draw } = page(() => [(made.push(new Pair(kept, filled)), made[made.length - 1])]);
    await draw();

    expect(shows()).toBe('acme|beta+found');
    expect(made.map((pair) => [pair.kept === kept, pair.filled === filled])).toEqual([[true, false], [true, false]]);
  });

  it('shows on the page what the component adds to it', async () => {
    const Watch = over('declared', StatefulComponent);
    const symbols = ['acme'];
    // Kept by the page, so a build of the page hands back the same one, which builds again when its own state changes.
    let watch: InstanceType<typeof Watch> | undefined;
    win.__INITIAL_STATE__ = loaded(['acme']);
    const { shows, draw } = page(() => [(watch ??= new Watch(symbols)), text(symbols.join('+'))]);
    (watch as unknown as { setState(change: () => void): void }).setState(() => (watch!.value as string[]).push('beta'));
    await draw();

    expect(shows()).toBe('Loaded: ["acme","beta"];acme+beta');
  });

  it('is what the server loaded where its code changed the object in place, and the page keeps its own', async () => {
    const Watch = over('declared');
    const symbols = ['acme'];
    win.__INITIAL_STATE__ = loaded(['acme', 'found']);
    const { shows, draw } = page(() => [new Watch(symbols), text(symbols.join('+'))]);
    await draw();

    expect(shows()).toBe('Loaded: ["acme","found"];acme');
  });

  // An object of a class of the app's, which no code of the server's gave another in place of (#2922).
  it.each<[string, HydrationSpec]>([
    ['with no code of its own on the page', { same: { members: {} } }],
    ['whose code the page runs', { same: { members: {}, of: Basket as never, own: true, with: ['lines'] } }],
  ])('is the page’s own object, given what the server’s code made of it: one %s', async (_, spec) => {
    const Watch = over(spec, StatelessComponent, (value) => (value as Basket).lines.join('+'));
    win.__INITIAL_STATE__ = loaded({ lines: ['tea', 'found'] });
    const kept = new Basket(['tea']);
    const { shows, draw } = page(() => [new Watch(kept), text(kept.lines.join('+'))]);
    expect(shows(), 'the page wrote its own line before the component loaded, as on the server').toBe('Loaded: tea+found;tea');
    kept.lines.push('salt');
    await draw();

    expect(shows(), 'what the page does to it since').toBe('Loaded: tea+found+salt;tea+found+salt');
  });

  it.each<[string, HydrationSpec]>([
    ['with no code of its own on the page', { same: { members: {} } }],
    ['whose code the page runs', { same: { members: {}, of: Basket as never, own: true, with: ['lines'] } }],
  ])('is what the server made of it on every build, where the page makes a new one each time: one %s', async (_, spec) => {
    const Watch = over(spec, StatelessComponent, (value) => (value as Basket).lines.join('+'));
    win.__INITIAL_STATE__ = loaded({ lines: ['tea', 'found'] });
    const { shows, draw } = page(() => [new Watch(new Basket(['tea']))]);
    await draw();
    await draw();

    expect(shows()).toBe('Loaded: tea+found;');
  });

  it('is null where the server wrote null over what the page handed none for', () => {
    const Watch = over('declared');
    let watch: InstanceType<typeof Watch> | undefined;
    win.__INITIAL_STATE__ = loaded(null);
    page(() => [(watch = new Watch(undefined))]);

    expect(watch!.value).toBeNull();
  });

  /** A layout over the lists `rows` answers, which `draw` builds again, and `go` navigates under, to `home` or away from it. */
  function framed(
    served: Record<string, Record<string, unknown>>,
    rows: () => readonly unknown[],
    home: () => unknown = () => text(''),
  ) {
    let refresh = () => {};
    class Shell extends StatefulComponent {
      static $typeId = 'App.Shell';

      constructor(private readonly body: VisualNodeValue) {
        super();
        refresh = () => this.setState(() => {});
      }

      build(): VisualNodeValue {
        return column([column(rows()), this.body]);
      }
    }
    class Home extends StatelessComponent {
      static $typeId = 'App.Home';

      build(): VisualNodeValue {
        return home() as VisualNodeValue;
      }
    }
    class Away extends StatelessComponent {
      static $typeId = 'App.Away';

      build(): VisualNodeValue {
        return text('away');
      }
    }
    const container = document.createElement('div');
    document.body.appendChild(container);
    win.__INITIAL_STATE__ = served;
    const host = new LayoutHost(Shell as never, new Home());
    host.mount(container);
    return {
      shows: () => container.textContent,
      draw: () => {
        refresh();
        return nextFrame();
      },
      go: (answer: Record<string, Record<string, unknown>>, to: 'home' | 'away' = 'home') => {
        applyPageState({ state: answer } as never);
        host.show(to === 'home' ? new Home() : new Away());
        return nextFrame();
      },
    };
  }

  /** What the server answers for a layout over a list that says `acme` and one that says `acme` and `beta`. */
  const answered = (title: string) => ({
    'r0/App.Watch@0.0.0': { value: ['acme'], title: `${title} acme` },
    'r0/App.Watch@0.0.1': { value: ['acme', 'beta'], title: `${title} both` },
  });

  it('stays the row’s own object where its key moves it, and through a navigation', async () => {
    const Watch = over('declared');
    let rows = [['acme'], ['acme', 'beta']];
    let made: InstanceType<typeof Watch>[] = [];
    const { draw, go } = framed(answered('first'), () => {
      made = rows.map((value) => new Watch(value));
      for (const watch of made) watch.key = (watch.value as string[]).join();
      return made;
    });
    const holds = () => made.map((watch, at) => [watch.title, watch.value === rows[at]]);
    expect(holds()).toEqual([['first acme', true], ['first both', true]]);

    rows = [...rows].reverse();
    await draw();
    expect(holds()).toEqual([['first both', true], ['first acme', true]]);

    await go(answered('second'));
    expect(holds()).toEqual([['second both', true], ['second acme', true]]);
  });

  it('is the argument it was for a navigation too, though it says what another one was loaded with', async () => {
    const Watch = over('declared');
    const rows = [['acme'], ['acme', 'beta']];
    const { shows, go } = framed(answered('first'), () => rows.map((value) => new Watch(value)));
    rows[0].push('beta');
    await go(answered('second'));

    expect(shows()).toBe('second acme: ["acme","beta"];second both: ["acme","beta"];');
  });

  it.each(['before the row comes back', 'in the frame the row comes back in'])(
    'is the argument it was for a row that was away, changed since, where a navigation loads it again %s',
    async (when) => {
      const Watch = over('declared');
      const list = ['acme'];
      let rows = [list];
      const answer = (title: string) => ({ 'r0/App.Watch@0.0.0': { value: ['acme'], title } });
      const { shows, draw, go } = framed(answer('first'), () => rows.map((value) => new Watch(value)));
      list.push('beta');
      rows = [];
      await draw();
      if (when !== 'before the row comes back') rows = [list];
      await go(answer('second'));
      rows = [list];
      await draw();

      expect(shows()).toBe('second: ["acme","beta"];');
    },
  );

  it.each<[string, number, readonly string[]]>([
    ['the first', 0, []],
    ['the second', 1, []],
    ['the first, which the server writes too', 0, ['value']],
    ['the second, which the server writes too', 1, ['value']],
  ])(
    'is told first by the name its own data came by, where two lists said the same and a navigation says what one says now: %s',
    async (_, changed, loads) => {
      class Watch extends over('declared') {
        static $loads = loads;
      }
      const lists: string[][] = [[], []];
      const answer = (time: number) => ({
        'r0/App.Watch@0.0.0': { value: [...lists[0]], title: `first ${time}` },
        'r0/App.Watch@0.0.1': { value: [...lists[1]], title: `second ${time}` },
      });
      const { shows, go } = framed(answer(1), () => lists.map((value) => new Watch(value)));
      lists[changed].push('tea');
      await go(answer(2));

      expect(shows()).toBe(
        changed === 0 ? 'first 2: ["tea"];second 2: [];' : 'first 2: [];second 2: ["tea"];',
      );
    },
  );

  it('is the argument it was where a navigation brings a row that says what it says now', async () => {
    const Watch = over('declared');
    const symbols = ['acme'];
    let rows: readonly (readonly [string, string[]])[] = [['kept', symbols]];
    const { shows, go } = framed({ 'r0/App.Watch@0.0.0': { value: ['acme'], title: 'kept 1' } }, () =>
      rows.map(([key, value]) => Object.assign(new Watch(value), { key })),
    );
    symbols.push('beta');
    rows = [['above', ['other']], ['kept', symbols], ['below', ['acme', 'beta']]];
    await go({
      'r0/App.Watch@0.0.0': { value: ['other'], title: 'above 2' },
      'r0/App.Watch@0.0.1': { value: ['acme'], title: 'kept 2' },
      'r0/App.Watch@0.0.2': { value: ['acme', 'beta'], title: 'below 2' },
    });

    expect(shows()).toBe('above 2: ["other"];kept 2: ["acme","beta"];below 2: ["acme","beta"];');
  });

  it('is the argument it was where two rows change places as a navigation answers', async () => {
    const Watch = over('declared');
    const [lisbon, porto] = [['Bolts', 'Nuts'], ['Bolts']];
    let rows = [lisbon, porto];
    const answer = (time: number) => ({
      'r0/App.Watch@0.0.0': { value: ['Bolts', 'Nuts'], title: `Lisbon ${time}` },
      'r0/App.Watch@0.0.1': { value: ['Bolts'], title: `Porto ${time}` },
    });
    const { shows, go } = framed(answer(1), () => rows.map((value) => new Watch(value)));
    porto.push('Nuts');
    rows = [porto, lisbon];
    await go(answer(2));

    expect(shows()).toBe('Porto 2: ["Bolts","Nuts"];Lisbon 2: ["Bolts","Nuts"];');
  });

  it.each<[string, string[], string]>([
    ['adds to it, as it is now', ['tea', 'promo'], 'second: ["tea","promo"];'],
    ['adds to it, as it first was', ['promo'], 'second: ["promo"];'],
    ['leaves it, as it is now', ['tea'], 'second: ["tea"];'],
    ['leaves it, as it first was', [], 'second: ["tea"];'],
  ])(
    'is what the server has just made of it, for a page the reader comes back to with a list that outlives it: it %s',
    async (_, said, expected) => {
      const Watch = over('declared');
      const cart: string[] = [];
      const answer = (value: string[], title: string) => ({
        'r0/App.Watch@0.1.0.0': { value, title },
      });
      const { shows, go } = framed(
        answer(['promo'], 'first'),
        () => [],
        () => new Watch(cart),
      );
      expect(shows()).toBe('first: ["promo"];');

      cart.push('tea');
      await go({}, 'away');
      await go(answer(said, 'second'));

      expect(shows()).toBe(expected);
      expect(cart).toEqual(['tea']);
    },
  );

  it('is what the server has just made of it for a row that comes back after the navigation too', async () => {
    class Watch extends over('declared') {
      static $loads = ['value'];
    }
    const list = ['acme'];
    let rows = [list];
    const answer = (value: string[], title: string) => ({ 'r0/App.Watch@0.0.0': { value, title } });
    const { shows, draw, go } = framed(answer(['acme'], 'first'), () => rows.map((value) => new Watch(value)));
    list.push('beta');
    rows = [];
    await draw();
    await go(answer(['acme', 'beta', 'promo'], 'second'));
    rows = [list];
    await draw();

    expect(shows()).toBe('second: ["acme","beta","promo"];');
  });

  it('is what it says now, where the server answers a navigation for that and not for what it was', async () => {
    const Watch = over('declared');
    const crumbs = ['home'];
    const answer = (...at: string[]) => ({ 'r0/App.Watch@0.0.0': { value: at, title: `at ${at.join('/')}` } });
    const { shows, go } = framed(answer('home'), () => [new Watch(crumbs)]);
    crumbs.push('shop');
    await go(answer('home', 'shop'));

    expect(shows()).toBe('at home/shop: ["home","shop"];');
  });
});

describe('what the server loaded for a component', () => {
  class Tagged {
    constructor(
      public name: string,
      public tags: string[],
    ) {}
  }

  it.each<[string, HydrationSpec | 'declared', unknown, (held: never) => void]>([
    ['a list', 'declared', ['tea'], (held: string[]) => held.push('milk')],
    ['a list of lists', 'declared', [['tea']], (held: string[][]) => held[0].push('milk')],
    ['a list of records', [Item], [{ name: 'tea', price: '1' }], (held: Item[]) => (held[0].name = 'milk')],
    ['a dictionary', { dict: null }, [['tea', 1]], (held: Dictionary<string, number>) => held.set('milk', 2)],
    ['a dictionary of lists', { dict: null }, [['hot', ['tea']]], (held: Dictionary<string, string[]>) => held.get('hot')!.push('milk')],
    ['a set', { collection: hydratedSet, of: null }, ['tea'], (held: Set<string>) => held.add('milk')],
    ['a queue of lists', { collection: hydratedQueue, of: null }, [['tea']], (held: Iterable<string[]>) => [...held][0].push('milk')],
    ['a record with a list', Tagged, { name: 'tea', tags: ['hot'] }, (held: Tagged) => held.tags.push('black')],
    ['a tuple with a list', { tuple: [null, null] }, ['tea', ['hot']], (held: [string, string[]]) => held[1].push('black')],
    ['an object with no twin', 'declared', { name: 'tea', tags: ['hot'] }, (held: Tagged) => held.tags.push('black')],
  ])('is each instance’s own, and the document’s stays as it came: %s', async (_, spec, carried, change) => {
    class Basket extends StatelessComponent {
      static $typeId = 'App.Basket';
      static $hydration = { lines: spec } as const;
      lines: unknown = null;

      build(): VisualNodeValue {
        return text(JSON.stringify(this.lines));
      }
    }
    const came = JSON.stringify(carried);
    const made: Basket[] = [];
    win.__INITIAL_STATE__ = { 'r0/App.Basket@0': { lines: carried } };
    const { shows, draw } = page(() => [(made.push(new Basket()), made[made.length - 1])]);
    const first = shows();
    change(made[0].lines as never);
    expect(JSON.stringify(made[0].lines)).not.toBe(first);
    await draw();

    expect(shows()).toBe(first);
    expect(JSON.stringify(win.__INITIAL_STATE__!['r0/App.Basket@0'].lines)).toBe(came);
  });

  it('is a page’s own too, and a name a payload chose is a member like another', () => {
    class Home extends StatefulComponent {
      static $typeId = 'App.Home';
      static $hydration = { entries: 'declared' } as const;
      entries: Record<string, unknown> = {};

      build(): VisualNodeValue {
        return text(Object.keys(this.entries).join('+'));
      }
    }
    const container = document.createElement('div');
    document.body.appendChild(container);
    win.__INITIAL_STATE__ = JSON.parse('{ "App.Home#0": { "entries": { "__proto__": ["a"], "tea": 1 } } }');
    const home = new Home();
    home.mount(container);

    expect(container.textContent).toBe('__proto__+tea');
    expect(home.entries).not.toBe(win.__INITIAL_STATE__!['App.Home#0'].entries);
  });
});
