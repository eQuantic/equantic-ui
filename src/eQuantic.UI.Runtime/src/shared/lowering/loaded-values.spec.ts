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
import { Column, Text } from '../vocabulary';
import type { VisualNodeValue } from '../nodes';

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
function over(spec: HydrationSpec | 'declared', base: typeof StatelessComponent | typeof StatefulComponent = StatelessComponent) {
  class Watch extends (base as typeof StatelessComponent) {
    static $typeId = 'App.Watch';
    static $hydration = { value: spec, title: 'declared' } as const;
    static $handed = ['value'];
    title = 'untitled';

    constructor(public value: unknown) {
      super();
    }

    build(): VisualNodeValue {
      return text(`${this.title}: ${Array.isArray(this.value) ? JSON.stringify(this.value) : ''};`);
    }
  }
  return Watch;
}

class Item {
  static $hydration = { price: 'decimal' } as const;
  constructor(
    public name: string,
    public price: unknown,
  ) {}
}

/** A record that derives from another: .NET writes its own members first, and its twin holds the base's first. */
class Stock extends Item {
  static $hydration = { price: 'decimal' } as const;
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

/** A class whose members the server writes and one it computes from a field no wire carries. */
class Part {
  constructor(
    public sku: string,
    private readonly boxes: number[],
  ) {}

  get count(): number {
    return this.boxes.length;
  }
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
    ['a list of floats', ['single'], () => [Math.fround(0.1)], [0.1]],
    ['a float in an object with no twin', 'declared', () => [{ weight: Math.fround(0.1) }], [{ weight: 0.1 }]],
    ['numbers JSON has no word for', 'declared', () => [NaN, -Infinity, 0.1], ['NaN', '-Infinity', 0.1]],
    ['an enum’s value no member names', ['enum'], () => ['data', 7], ['data', '7']],
    [
      'the scalars of .NET',
      { tuple: ['long', 'dateTime', 'dateOnly', 'timeSpan'] },
      () => [long('9007199254740993'), dateTime.fromJson('2026-12-25T10:00:00.1234567'), dateOnly.parse('2026-12-25'), timeSpan.parse('1.02:03:04')],
      ['9007199254740993', '2026-12-25T10:00:00.1234567', '2026-12-25', '1.02:03:04'],
    ],
    ['a class with a member no wire carries', [Part], () => [new Part('bolt', [1, 2])], [{ sku: 'bolt', count: 2 }]],
    ['a list of a base that holds another class', [Shape], () => [new Circle('sun', 4)], [{ name: 'sun' }]],
    ['a dictionary', { dict: null }, () => new Dictionary([['acme', 1]]), [['acme', 1]]],
    ['a set', { collection: 'set', of: null }, () => hashSet(false, ['acme']), ['acme']],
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
    ['a member of an item', [Part], () => [new Part('bolt', [1, 2])], [{ sku: 'nut', count: 2 }]],
    ['a member that is null now', 'declared', () => [{ name: 'acme' }], [{ name: null }]],
    ['a number a float would round to the one it was', 'declared', () => [16777216], [16777217]],
    ['another enum’s value no member names', ['enum'], () => [7], ['8']],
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

  it('is what it says first, so a list that became what another one was loaded with takes that one’s', async () => {
    const Watch = over('declared');
    const [symbols, others] = [['acme'], ['other']];
    let rows: readonly string[][] = [symbols, others];
    win.__INITIAL_STATE__ = {
      'r0/App.Watch@0': { value: ['acme'], title: 'Loaded acme' },
      'r0/App.Watch@1': { value: ['other'], title: 'Loaded other' },
    };
    const { shows, draw } = page(() => rows.map((value) => new Watch(value)));
    symbols[0] = 'other';
    rows = [];
    await draw();
    rows = [symbols];
    await draw();

    expect(shows()).toBe('Loaded other: ["other"];');
  });

  it('shows on the page what the component adds to it', async () => {
    const Watch = over('declared', StatefulComponent);
    const symbols = ['acme'];
    let watch: InstanceType<typeof Watch> | undefined;
    win.__INITIAL_STATE__ = loaded(['acme']);
    const { shows, draw } = page(() => [(watch ??= new Watch(symbols)), text(symbols.join('+'))]);
    (watch!.value as string[]).push('beta');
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

  it('is null where the server wrote null over what the page handed none for', () => {
    const Watch = over('declared');
    let watch: InstanceType<typeof Watch> | undefined;
    win.__INITIAL_STATE__ = loaded(null);
    page(() => [(watch = new Watch(undefined))]);

    expect(watch!.value).toBeNull();
  });

  it('stays the row’s own object where its key moves it, and through a navigation', async () => {
    const Watch = over('declared');
    let rows = [['acme'], ['beta']];
    let made: InstanceType<typeof Watch>[] = [];
    let refresh = () => {};
    const keyed = (value: string[]) => {
      const watch = new Watch(value);
      watch.key = value[0];
      made.push(watch);
      return watch;
    };
    class Shell extends StatefulComponent {
      static $typeId = 'App.Shell';

      constructor(private readonly body: VisualNodeValue) {
        super();
        refresh = () => this.setState(() => {});
      }

      build(): VisualNodeValue {
        made = [];
        return column([column(rows.map(keyed)), this.body]);
      }
    }
    class Home extends StatelessComponent {
      static $typeId = 'App.Home';

      build(): VisualNodeValue {
        return text('');
      }
    }
    const answer = (title: string) => ({
      'r0/App.Watch@0.0.0': { value: ['acme'], title: `${title} acme` },
      'r0/App.Watch@0.0.1': { value: ['beta'], title: `${title} beta` },
    });
    const holds = () => made.map((watch, at) => [watch.title, watch.value === rows[at]]);
    const container = document.createElement('div');
    document.body.appendChild(container);
    win.__INITIAL_STATE__ = answer('first');
    const host = new LayoutHost(Shell as never, new Home());
    host.mount(container);
    expect(holds()).toEqual([['first acme', true], ['first beta', true]]);

    rows = [...rows].reverse();
    refresh();
    await nextFrame();
    expect(holds()).toEqual([['first beta', true], ['first acme', true]]);

    applyPageState({ state: answer('second') } as never);
    host.show(new Home());
    await nextFrame();
    expect(holds()).toEqual([['second beta', true], ['second acme', true]]);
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
    ['a set', { collection: 'set', of: null }, ['tea'], (held: Set<string>) => held.add('milk')],
    ['a queue of lists', { collection: 'queue', of: null }, [['tea']], (held: Iterable<string[]>) => [...held][0].push('milk')],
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
