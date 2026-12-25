/**
 * What the server loaded stays with the component it was loaded for (#2677, specs/hydration-contract):
 * the tree is hydrated by position once, and from then on the element holds the data, as Flutter's
 * holds its `State`. Every case is a page mounted as the boot mounts one, changed by a press.
 */

import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { LayoutHost } from '../../core/layout-host';
import { StatefulComponent, StatelessComponent, resetComponentKeys, type UiComponent } from '../../core/component';
import { applyPageState } from '../../router/page-state';
import { Column, Pressable, Text } from '../vocabulary';
import type { VisualNodeValue } from '../nodes';

const nextFrame = () =>
  new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

const win = window as unknown as { __INITIAL_STATE__?: Record<string, Record<string, unknown>> };

const node = (value: unknown) => value as VisualNodeValue;

function column(children: readonly unknown[]): VisualNodeValue {
  const made = new Column(0);
  for (const child of children) made.add(child as never);
  return node(made);
}

function keyed<T extends UiComponent>(component: T, key: string | null): T {
  component.key = key;
  return component;
}

/** A row that loads its price on the server, from the symbol its page hands it. */
class Quote extends StatelessComponent {
  static $typeId = 'App.Quote';
  static $hydration = { symbol: 'declared', price: 'declared', chosen: 'declared' } as const;
  static $handed = ['symbol', 'chosen'];
  price = 0;

  constructor(
    public symbol: string,
    public chosen = false,
  ) {
    super();
  }

  build(): VisualNodeValue {
    return node(new Text(`${this.symbol}=${this.price}${this.chosen ? '*' : ''};`));
  }
}

/** The same row, keeping its instance, as a `StatefulComponent` does. */
class HeldQuote extends StatefulComponent {
  static $typeId = 'App.HeldQuote';
  static $hydration = { symbol: 'declared', price: 'declared' } as const;
  static $handed = ['symbol'];
  price = 0;

  constructor(public symbol: string) {
    super();
  }

  build(): VisualNodeValue {
    return node(new Text(`${this.symbol}=${this.price};`));
  }
}

/** A row over a list its page hands it, which loads a title. */
class Watch extends StatelessComponent {
  static $typeId = 'App.Watch';
  static $hydration = { symbols: 'declared', title: 'declared' } as const;
  static $handed = ['symbols'];
  title = 'untitled';

  constructor(public symbols: string[]) {
    super();
  }

  build(): VisualNodeValue {
    return node(new Text(`${this.title}: ${this.symbols.join(',')}`));
  }
}

/** A row told from another by arguments the document never carries. */
class Priced extends StatelessComponent {
  static $typeId = 'App.Priced';
  static $hydration = { price: 'declared', circular: 'declared' } as const;
  static $handed = ['product', 'circular'];
  price = 0;

  constructor(
    public product: { name: string } | null,
    public circular: object | null = null,
  ) {
    super();
  }

  build(): VisualNodeValue {
    return node(new Text(`${this.price};`));
  }
}

/** A row whose price its page could set and the server loads, over a symbol the server may spell its own way. */
class Listed extends StatelessComponent {
  static $typeId = 'App.Listed';
  static $hydration = { symbol: 'declared', price: 'declared' } as const;
  static $handed = ['symbol', 'price'];
  static $loads = ['price'];
  price = 0;

  constructor(public symbol: string) {
    super();
  }

  build(): VisualNodeValue {
    return node(new Text(`${this.symbol}=${this.price};`));
  }
}

/** The same row, where the build saw the server's code write the symbol too. */
class Spelled extends Listed {
  static $loads = ['symbol', 'price'];
}

/** A page of one button and what `body` builds from what the page holds now. */
class Page<T> extends StatefulComponent {
  static $typeId = 'App.Page';

  constructor(
    private held: T,
    private readonly body: (held: T) => readonly unknown[],
    private readonly changes: ((held: T) => T)[],
  ) {
    super();
  }

  build(): VisualNodeValue {
    const press = () => this.setState(() => (this.held = this.changes.shift()!(this.held)));
    return column([new Pressable(new Text('', 'label'), press), column(this.body(this.held))]);
  }
}

/** What the page shows as it is hydrated, and after each change. */
async function shown<T>(held: T, body: (held: T) => readonly unknown[], ...changes: ((held: T) => T)[]): Promise<string[]> {
  const container = document.createElement('div');
  document.body.appendChild(container);
  const steps = changes.length;
  new Page(held, body, changes).mount(container);
  const seen = [container.textContent ?? ''];
  for (let step = 0; step < steps; step++) {
    (container.querySelector('button') as HTMLElement).click();
    await nextFrame();
    seen.push(container.textContent ?? '');
  }
  return seen;
}

const rows = (type: string) => ({
  [`r0/${type}@1.0`]: { symbol: 'acme', price: 10 },
  [`r0/${type}@1.1`]: { symbol: 'beta', price: 20 },
});

const byKey = (symbols: string[]) => symbols.map((symbol) => keyed(new Quote(symbol), symbol));

describe('what the server loaded stays with its component', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
    resetComponentKeys();
    drawn = () => node(new Text(''));
    served = answer(10, 20);
    win.__INITIAL_STATE__ = { ...rows('App.Quote'), ...rows('App.HeldQuote') };
  });

  afterEach(() => {
    delete win.__INITIAL_STATE__;
    resetComponentKeys();
  });

  it('moves with its key when the list reorders', async () => {
    expect(await shown(['acme', 'beta'], byKey, (list) => [...list].reverse())).toEqual([
      'acme=10;beta=20;',
      'beta=20;acme=10;',
    ]);
  });

  it('leaves with its row, and the row after it keeps its own', async () => {
    expect(await shown(['acme', 'beta'], byKey, (list) => list.slice(1))).toEqual(['acme=10;beta=20;', 'beta=20;']);
  });

  it('is never handed to a row the server did not draw', async () => {
    expect(await shown(['acme', 'beta'], byKey, (list) => ['new', ...list], () => ['gamma'])).toEqual([
      'acme=10;beta=20;',
      'new=0;acme=10;beta=20;',
      'gamma=0;',
    ]);
  });

  it('comes back with the row it was loaded for, wherever the row returns', async () => {
    expect(await shown(['acme', 'beta'], byKey, () => ['beta'], () => ['beta', 'acme'])).toEqual([
      'acme=10;beta=20;',
      'beta=20;',
      'beta=20;acme=10;',
    ]);
  });

  it('comes back at a place past every one the server drew', async () => {
    expect(await shown(['acme', 'beta'], byKey, () => ['beta', 'new'], () => ['beta', 'new', 'acme'])).toEqual([
      'acme=10;beta=20;',
      'beta=20;new=0;',
      'beta=20;new=0;acme=10;',
    ]);
  });

  it('is known by its arguments where the page gives no key', async () => {
    const plain = (symbols: string[]) => symbols.map((symbol) => new Quote(symbol));

    expect(
      await shown(['acme', 'beta'], plain, () => ['beta', 'acme'], () => ['acme'], () => ['beta'], () => ['beta', 'acme', 'beta']),
    ).toEqual(['acme=10;beta=20;', 'beta=20;acme=10;', 'acme=10;', 'beta=20;', 'beta=20;acme=10;beta=20;']);
  });

  it('stays at its place, without a key, beside arguments the server loaded nothing for', async () => {
    const plain = (symbols: string[]) => symbols.map((symbol) => new Quote(symbol));

    expect(await shown(['acme', 'beta'], plain, () => ['acme', 'gamma'])).toEqual(['acme=10;beta=20;', 'acme=10;gamma=20;']);
  });

  it('KNOWN LIMIT: is shown by a new row with no key, inserted where a place holds data', async () => {
    // Nothing tells this row from one whose argument changed, which keeps what it loaded: `new` shows the 10
    // loaded for `acme`, where a Key gives it its defaults. The wiki tells an app to give the rows a Key. A
    // change that answers 0 here improves the rule, and moves this line, the spec's scenario and the wiki.
    const plain = (symbols: string[]) => symbols.map((symbol) => new Quote(symbol));

    expect(await shown(['acme', 'beta'], plain, (list) => ['new', ...list])).toEqual([
      'acme=10;beta=20;',
      'new=10;acme=10;beta=20;',
    ]);
    // Past every place the server drew there is no data to show.
    expect(await shown(['acme', 'beta'], plain, (list) => [...list, 'new'])).toEqual([
      'acme=10;beta=20;',
      'acme=10;beta=20;new=0;',
    ]);
  });

  it('is not taken by a component of the same arguments under another key', async () => {
    const both = (keys: string[]) => keys.map((key) => keyed(new Quote('acme'), key));
    win.__INITIAL_STATE__ = { 'r0/App.Quote@1.0': { symbol: 'acme', price: 10 } };

    expect(await shown(['a'], both, () => ['b', 'a'])).toEqual(['acme=10;', 'acme=0;acme=10;']);
  });

  it('keeps to the same rules in a component that keeps its instance', async () => {
    const held = (symbols: string[]) => symbols.map((symbol) => keyed(new HeldQuote(symbol), symbol));

    expect(await shown(['acme', 'beta'], held, (list) => ['new', ...list], () => ['beta'], () => ['acme', 'beta'])).toEqual([
      'acme=10;beta=20;',
      'new=0;acme=10;beta=20;',
      'beta=20;',
      'acme=10;beta=20;',
    ]);
  });

  it('is never written over the state of a component the page kept without any', async () => {
    let draft: { note: string } | undefined;
    class Note extends StatefulComponent {
      static $typeId = 'App.Note';
      static $hydration = { symbol: 'declared', note: 'declared' } as const;
      static $handed = ['symbol'];
      note = '';

      constructor(public symbol: string) {
        super();
      }

      adoptConfig(next: UiComponent): void {
        this.symbol = (next as Note).symbol;
      }

      build(): VisualNodeValue {
        if (this.symbol === 'new') draft = this;
        return node(new Text(`${this.symbol}:${this.note};`));
      }
    }
    win.__INITIAL_STATE__ = { 'r0/App.Note@1.0': { symbol: 'acme', note: 'loaded' } };
    const notes = (symbols: string[]) => symbols.map((symbol) => new Note(symbol));
    const typed = () => {
      draft!.note = 'typed';
      return ['acme', 'acme'];
    };

    expect(await shown(['acme'], notes, () => ['acme', 'new'], typed)).toEqual([
      'acme:loaded;',
      'acme:loaded;new:;',
      'acme:loaded;acme:typed;',
    ]);
  });

  it('comes back with a section that closes and opens again in its place', async () => {
    expect(await shown(true, (open) => (open ? [new Quote('acme')] : []), () => false, () => true)).toEqual([
      'acme=10;',
      '',
      'acme=10;',
    ]);
  });

  it('gives way to an argument the parent hands another value, and stays beside it', async () => {
    const chosen = (at: string) => ['acme', 'beta'].map((symbol) => keyed(new Quote(symbol, symbol === at), symbol));
    win.__INITIAL_STATE__!['r0/App.Quote@1.0'].chosen = true;
    win.__INITIAL_STATE__!['r0/App.Quote@1.1'].chosen = false;

    expect(await shown('acme', chosen, () => 'beta', () => 'acme')).toEqual([
      'acme=10*;beta=20;',
      'acme=10;beta=20*;',
      'acme=10*;beta=20;',
    ]);
  });

  it('gives way to a list the page changed in place, and not to a new one of the same items', async () => {
    win.__INITIAL_STATE__ = { 'r0/App.Watch@1.0': { symbols: ['ACME'], title: 'Loaded' } };
    const symbols = ['acme'];

    // The prefetch rewrote the argument, and the page hands an equal list first: the server's stands.
    expect(await shown(symbols, (list) => [new Watch(list)], (list) => [...list], (list) => (list.push('beta'), list))).toEqual([
      'Loaded: ACME',
      'Loaded: ACME',
      'Loaded: acme,beta',
    ]);
  });

  it('stays where a member of the component starts from another value on every build', async () => {
    let builds = 0;
    class Stamp extends StatelessComponent {
      static $typeId = 'App.Stamp';
      static $hydration = { at: 'declared' } as const;
      at = `build ${++builds}`;

      build(): VisualNodeValue {
        return node(new Text(this.at));
      }
    }
    win.__INITIAL_STATE__ = { 'r0/App.Stamp@1.0': { at: 'served' } };

    const page = (open: boolean) => (open ? [new Stamp()] : []);
    expect(await shown(true, page, () => true, () => false, () => true)).toEqual(['served', 'served', '', 'served']);
  });

  it('tells two rows apart by an argument that never crosses, and by one no text can say', async () => {
    const loop = () => {
      const made: Record<string, unknown> = {};
      made.self = made;
      return made;
    };
    const [first, second, one, two] = [{ name: 'a' }, { name: 'b' }, loop(), loop()];
    win.__INITIAL_STATE__ = { 'r0/App.Priced@1.0': { price: 10 } };

    expect(await shown([first], (list) => list.map((p) => new Priced(p)), () => [first, second])).toEqual(['10;', '10;0;']);
    win.__INITIAL_STATE__ = { 'r0/App.Priced@1.0': { price: 10 } };
    expect(await shown([one], (list) => list.map((c) => new Priced(null, c)), () => [one, two])).toEqual(['10;', '10;0;']);
  });

  /** What the page under the layout draws. */
  let drawn: () => VisualNodeValue;

  /** What the document of the first load carries. */
  let served: Record<string, Record<string, unknown>>;

  /** A layout over a list it keeps, which each step changes or navigates under. */
  async function framed(make: (symbols: string[]) => UiComponent[], ...steps: (string[] | Record<string, Record<string, unknown>>)[]) {
    let symbols = ['acme', 'beta'];
    let refresh = () => {};
    class Shell extends StatefulComponent {
      static $typeId = 'App.Shell';

      constructor(private readonly body: VisualNodeValue) {
        super();
        refresh = () => this.setState(() => {});
      }

      build(): VisualNodeValue {
        return column([column(make(symbols)), this.body]);
      }
    }
    class Home extends StatelessComponent {
      static $typeId = 'App.Home';

      build(): VisualNodeValue {
        return drawn();
      }
    }
    const container = document.createElement('div');
    document.body.appendChild(container);
    win.__INITIAL_STATE__ = served;
    const host = new LayoutHost(Shell as never, new Home());
    host.mount(container);
    const seen = [container.textContent];
    for (const step of steps) {
      if (Array.isArray(step)) {
        symbols = step;
        refresh();
      } else {
        applyPageState({ state: step } as never);
        host.show(new Home());
      }
      await nextFrame();
      seen.push(container.textContent);
    }
    return seen;
  }

  const answer = (acme: number, beta: number) => ({
    'r0/App.Quote@0.0.0': { symbol: 'acme', price: acme },
    'r0/App.Quote@0.0.1': { symbol: 'beta', price: beta },
  });

  it.each([
    ['with a key', byKey],
    ['without one', (symbols: string[]) => symbols.map((symbol) => new Quote(symbol))],
  ])('is replaced by what a navigation loads for the same row of a layout that reordered it, %s', async (_, make) => {
    expect(await framed(make, ['beta', 'acme'], answer(11, 21), ['acme', 'beta'], answer(12, 22))).toEqual([
      'acme=10;beta=20;',
      'beta=20;acme=10;',
      'beta=21;acme=11;',
      'acme=11;beta=21;',
      'acme=12;beta=22;',
    ]);
  });

  /** A row as a step names it: `key:symbol`, or the symbol alone, which is its key then, and a star where it is chosen. */
  const named = (symbols: string[]) =>
    symbols.map((row) => {
      const chosen = row.endsWith('*');
      const [key, symbol = key] = (chosen ? row.slice(0, -1) : row).split(':');
      return keyed(new Quote(symbol, chosen), key);
    });

  it.each([
    ['with a key', named],
    ['without one', (rows: string[]) => named(rows).map((row) => keyed(row, null))],
  ])('stays with its row where a navigation draws another one at its place, %s', async (_, make) => {
    const others = { 'r0/App.Quote@0.0.0': { symbol: 'zeta', price: 5 } };

    expect(await framed(make, ['acme'], others)).toEqual(['acme=10;beta=20;', 'acme=10;', 'acme=10;']);
  });

  it.each([
    ['with a key', named],
    ['without one', (rows: string[]) => named(rows).map((row) => keyed(row, null))],
  ])('is replaced by a navigation beside an argument the layout had changed, %s', async (_, make) => {
    const unmarked = {
      'r0/App.Quote@0.0.0': { symbol: 'acme', price: 11, chosen: false },
      'r0/App.Quote@0.0.1': { symbol: 'beta', price: 21, chosen: false },
    };

    expect(await framed(make, ['acme*', 'beta'], unmarked, ['acme', 'beta*'])).toEqual([
      'acme=10;beta=20;',
      'acme=10*;beta=20;',
      'acme=11*;beta=21;',
      'acme=11;beta=21*;',
    ]);
  });

  it.each([
    ['one that keeps its instance', 'App.HeldQuote', HeldQuote],
    ['a stateless one', 'App.Quote', Quote],
  ])('is not taken by a component the layout creates while a navigation is on its way, %s (#2770)', async (_, type, Row) => {
    const entry = (symbol: string, price: number) => ({ [`r0/${type}@0.0.0`]: { symbol, price } });
    served = entry('acme', 10);
    const own = (symbols: string[]) => symbols.slice(0, 1).map((symbol) => keyed(new Row(symbol), symbol));

    // The address moves first, and the layout builds twice before the next page's data arrives.
    expect(await framed(own, ['beta'], ['beta'], entry('beta', 20))).toEqual(['acme=10;', 'beta=0;', 'beta=0;', 'beta=20;']);
  });

  it('KNOWN LIMIT: is shown beside the next item, with no key, until a navigation has brought its own (#2770)', async () => {
    const entry = (symbol: string, price: number) => ({ 'r0/App.Quote@0.0.0': { symbol, price } });
    served = entry('acme', 10);
    const own = (symbols: string[]) => symbols.slice(0, 1).map((symbol) => new Quote(symbol));

    // Nothing tells it from a row whose argument changed, which keeps what it loaded.
    expect(await framed(own, ['beta'], entry('beta', 20))).toEqual(['acme=10;', 'beta=10;', 'beta=20;']);
  });

  it('is not handed by a navigation to a row of the same arguments under another key', async () => {
    expect(await framed(named, ['twin:acme', 'acme', 'beta'], answer(11, 21))).toEqual([
      'acme=10;beta=20;',
      'acme=0;acme=10;beta=20;',
      'acme=0;acme=11;beta=21;',
    ]);
  });

  it.each([
    ['with a key', true, ['10;20;', '0;10;20;', '0;11;21;']],
    // The known limit of a new row with no key, which a navigation leaves as it was.
    ['without one', false, ['10;20;', '10;10;20;', '11;11;21;']],
  ])('is told by a navigation from a row whose argument never crosses, %s', async (_, byName, seen) => {
    const products = new Map(['acme', 'beta', 'new'].map((name) => [name, { name }]));
    const make = (names: string[]) => names.map((name) => keyed(new Priced(products.get(name)!), byName ? name : null));
    const priced = (acme: number, beta: number) => ({
      'r0/App.Priced@0.0.0': { price: acme },
      'r0/App.Priced@0.0.1': { price: beta },
    });

    expect(await framed(make, priced(10, 20), ['new', 'acme', 'beta'], priced(11, 21))).toEqual(['0;0;', ...seen]);
  });

  it('is not taken from a row the server adds, where an argument is made anew on every build', async () => {
    const make = (names: string[]) => names.map((name) => keyed(new Priced({ name }), name));
    const priced = (...prices: number[]) =>
      Object.fromEntries(prices.map((price, at) => [`r0/App.Priced@0.0.${at}`, { price }]));

    expect(await framed(make, priced(10, 20), priced(11, 21, 31), ['acme', 'beta'])).toEqual(['0;0;', '10;20;', '11;21;', '11;21;']);
  });

  it('is what the page under the layout is handed at its place, though a row of the layout looks like its own', async () => {
    drawn = () => node(keyed(new Quote('acme'), 'the page'));
    const under = { 'r0/App.Quote@0.1.0.0': { symbol: 'acme', price: 99 } };

    expect(await framed(named, under)).toEqual(['acme=10;beta=20;acme=0;', 'acme=99;beta=20;acme=99;']);
  });

  it('comes back with a row that was away while a navigation loaded it again', async () => {
    expect(await framed(named, ['beta'], answer(11, 21), ['beta', 'acme'])).toEqual([
      'acme=10;beta=20;',
      'beta=20;',
      'beta=21;',
      'beta=21;acme=11;',
    ]);
  });

  it('is not handed by a navigation to a row the layout added, before it or after', async () => {
    expect(await framed(byKey, ['new', 'acme', 'beta'], answer(11, 21), ['beta'], answer(12, 22), ['late', 'beta'])).toEqual([
      'acme=10;beta=20;',
      'new=0;acme=10;beta=20;',
      'new=0;acme=11;beta=21;',
      'beta=21;',
      'beta=22;',
      'late=0;beta=22;',
    ]);
  });

  it('follows its row to the place a navigation draws it at', async () => {
    const shifted = {
      'r0/App.Quote@0.0.0': { symbol: 'zeta', price: 5 },
      'r0/App.Quote@0.0.1': { symbol: 'acme', price: 11 },
      'r0/App.Quote@0.0.2': { symbol: 'beta', price: 21 },
    };

    expect(await framed(byKey, shifted, ['zeta', 'acme', 'beta'])).toEqual([
      'acme=10;beta=20;',
      'acme=11;beta=21;',
      'zeta=5;acme=11;beta=21;',
    ]);
  });

  const listed = (...entries: [string, number][]) =>
    Object.fromEntries(entries.map(([symbol, price], at) => [`r0/App.Listed@0.0.${at}`, { symbol, price }]));

  /** The rows as `named` reads them, of a type whose server code writes what its page could. */
  const listing = (Row: typeof Listed) => (rows: string[]) =>
    rows.map((row) => {
      const [key, symbol = key] = row.split(':');
      return keyed(new Row(symbol), key);
    });

  it('is replaced by a navigation where the page could set what the server loads, from nothing too', async () => {
    served = listed(['acme', 0], ['beta', 20]);

    expect(await framed(listing(Listed), listed(['acme', 11], ['beta', 0]), listed(['acme', 12], ['beta', 22]))).toEqual([
      'acme=0;beta=20;',
      'acme=11;beta=0;',
      'acme=12;beta=22;',
    ]);
  });

  it('is told from the row beside it and from a new one, where the page could set what the server loads', async () => {
    served = listed(['acme', 10], ['beta', 20]);
    const more = listed(['acme', 11], ['beta', 21], ['zeta', 31]);

    expect(await framed(listing(Listed), ['twin:acme', 'acme', 'beta'], more, ['acme', 'beta', 'zeta'])).toEqual([
      'acme=10;beta=20;',
      'acme=0;acme=10;beta=20;',
      'acme=0;acme=11;beta=21;',
      'acme=11;beta=21;zeta=31;',
    ]);
    served = listed(['acme', 10], ['beta', 20]);
    expect(await framed(listing(Listed), listed(['zeta', 5], ['beta', 21]))).toEqual(['acme=10;beta=20;', 'acme=10;beta=21;']);
  });

  it.each([
    ['the build saw it', Spelled],
    ['it did not', Listed],
  ])('follows its row where the server spells the argument its own way, and %s', async (_, Row) => {
    served = listed(['ACME', 10], ['BETA', 20]);
    const shifted = listed(['ZETA', 5], ['ACME', 12], ['BETA', 22]);

    expect(await framed(listing(Row), ['beta', 'acme'], listed(['ACME', 11], ['BETA', 21]), shifted)).toEqual([
      'ACME=10;BETA=20;',
      'BETA=20;ACME=10;',
      'BETA=21;ACME=11;',
      'BETA=22;ACME=12;',
    ]);
  });

  it('is told by an argument that holds a number no JSON number can say, inside a list too', async () => {
    class Levels extends StatelessComponent {
      static $typeId = 'App.Levels';
      static $hydration = { levels: 'declared', title: 'declared' } as const;
      static $handed = ['levels'];
      title = 'untitled';

      constructor(public levels: number[]) {
        super();
      }

      build(): VisualNodeValue {
        return node(new Text(`${this.title};`));
      }
    }
    const byName: Record<string, number[]> = { acme: [1], beta: [2], none: [NaN], all: [Infinity] };
    const entry = (levels: unknown[], title: string, at: number) => [`r0/App.Levels@0.0.${at}`, { levels, title }];
    served = Object.fromEntries([entry([1], 'one', 0), entry([2], 'two', 1)]);
    const more = Object.fromEntries([entry([1], 'one', 0), entry([2], 'two', 1), entry(['NaN'], 'none', 2), entry(['Infinity'], 'all', 3)]);

    expect(await framed((names) => names.map((name) => keyed(new Levels(byName[name]), name)), more, ['acme', 'beta', 'none', 'all'])).toEqual([
      'one;two;',
      'one;two;',
      'one;two;none;all;',
    ]);
  });

  it('gives way to an argument the layout changed, where the server spells it its own way', async () => {
    served = listed(['ACME', 10], ['BETA', 20]);

    expect(await framed(listing(Spelled), ['acme:gamma', 'beta'], listed(['ACME', 11], ['BETA', 21]))).toEqual([
      'ACME=10;BETA=20;',
      'gamma=10;BETA=20;',
      'gamma=11;BETA=21;',
    ]);
    // One the navigation drew at a place of its own says neither argument, and is not the row's.
    served = listed(['ACME', 10], ['BETA', 20]);
    const shifted = listed(['ZETA', 5], ['ACME', 11], ['BETA', 21]);
    expect((await framed(listing(Spelled), ['acme:gamma', 'beta'], shifted))[2]).toBe('gamma=11;BETA=21;');
  });

  it('is replaced by what a navigation loads for the same place, and kept where it loads nothing', async () => {
    class Clock extends StatelessComponent {
      static $typeId = 'App.Clock';
      static $hydration = { zone: 'declared' } as const;
      zone = 'none';

      build(): VisualNodeValue {
        return node(new Text(`[${this.zone}]`));
      }
    }
    class Shell extends StatelessComponent {
      static $typeId = 'App.Shell';

      constructor(private readonly body: VisualNodeValue) {
        super();
      }

      build(): VisualNodeValue {
        return column([new Clock(), this.body]);
      }
    }
    class Home extends StatelessComponent {
      static $typeId = 'App.Home';

      build(): VisualNodeValue {
        return node(new Text('page'));
      }
    }
    win.__INITIAL_STATE__ = { 'r0/App.Clock@0.0': { zone: 'first' } };
    const container = document.createElement('div');
    document.body.appendChild(container);
    const host = new LayoutHost(Shell as never, keyed(new Home(), '1'));
    host.mount(container);
    const seen = [container.textContent];

    for (const [key, state] of [
      ['2', { 'r0/App.Clock@0.0': { zone: 'second' } }],
      ['3', { 'r0/App.Other@0.1': {} }],
      ['4', null],
    ] as const) {
      applyPageState({ state } as never);
      host.show(keyed(new Home(), key));
      await nextFrame();
      seen.push(container.textContent);
    }

    expect(seen).toEqual(['[first]page', '[second]page', '[second]page', '[second]page']);
  });
});
