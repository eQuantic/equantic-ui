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
    return column([new Pressable(new Text('', 'label'), press, { label: 'change' }), column(this.body(this.held))]);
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
        return node(new Text(''));
      }
    }
    const container = document.createElement('div');
    document.body.appendChild(container);
    win.__INITIAL_STATE__ = answer(10, 20);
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
