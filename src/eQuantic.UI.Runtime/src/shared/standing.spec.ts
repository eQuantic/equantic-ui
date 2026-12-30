/**
 * A component nothing built in since it was lowered STANDS (#2288): a render that lowers the page whole takes the markup
 * it has and lowers nothing of it, and the reconciler passes over it. Lowerings are COUNTED, since what the change moves
 * is how much of a page a gesture lowers, and every page is compared with the one a render that builds every position
 * leaves, since what must not move is what it draws.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent, StatelessComponent } from '../core/component';
import type { HtmlNode } from '../core/types';
import { activeShortcuts } from '../dom/shortcuts';
import './sheet-surface-node';
import { componentLowerings } from './lowered-records';
import { GlobalKey } from './components/GlobalKey';
import { SheetController } from './components/SheetController';
import { photonTheme } from './design-system.generated';
import { Hero } from './hero-node';
import type { VisualNodeValue } from './nodes';
import { effectiveStyle } from './style-atomizer';
import {
  Color,
  ColorToken,
  FontFamily,
  ImageSource,
  SizeValue,
  SpaceScale,
  TypeStyle,
  type AppTheme,
} from './value-types';
import { ContentStyle } from './content-style';
import {
  AdaptiveNode,
  Anchored,
  Box,
  BoxStyle,
  Brush,
  Column,
  Control,
  Flexible,
  Grid,
  GridTrack,
  Group,
  Image,
  LabelPart,
  Link,
  MergeSemantics,
  Navigable,
  Pinned,
  Pressable,
  Row,
  ScrollView,
  Shortcut,
  Simulated,
  Spacer,
  StyleDiff,
  Text,
  Theme,
} from './vocabulary';

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

const text = (words: string) => new Text(words, 'label');
const unnamed = (onPressed: () => void) =>
  new Pressable(new Box() as never, onPressed, null, null, false, null, 'checkbox');

function filled<T extends { add(child: never): void }>(node: T, children: readonly unknown[]): T {
  for (const child of children) node.add(child as never);
  return node;
}
const column = (...children: unknown[]) =>
  filled(new Column(0), children) as unknown as VisualNodeValue;
const row = (...children: unknown[]) => filled(new Row(0), children) as unknown as VisualNodeValue;

const item = (name: string) =>
  new Pressable(text(name) as never, () => {}, name, null, false, null, 'treeItem');

const enabled = (is: boolean, child: unknown) =>
  new Pressable(child as never, () => {}, 'press', null, !is);

/** A line of a page, which counts its builds and its presses. */
class Line extends StatelessComponent {
  builds = 0;
  presses = 0;

  constructor(
    readonly words: string,
    readonly draws: (line: Line) => unknown = (line) => text(line.words),
    key?: string,
  ) {
    super();
    if (key) (this as unknown as { key: string }).key = key;
  }

  build(): VisualNodeValue {
    this.builds++;
    return this.draws(this) as VisualNodeValue;
  }
}

/** A component that keeps what it built while what it was built from is the same. */
class Kept extends StatefulComponent {
  private built: VisualNodeValue | null = null;

  constructor(
    public words: string,
    private readonly draws: (words: string) => unknown = text,
  ) {
    super();
  }

  adoptConfig(next: Kept): void {
    if (next.words !== this.words) this.built = null;
    this.words = next.words;
  }

  build(): VisualNodeValue {
    return (this.built ??= this.draws(this.words) as VisualNodeValue);
  }
}

class Counter extends StatefulComponent {
  count = 0;

  constructor(readonly name: string) {
    super();
  }

  bump(): void {
    this.setState(() => this.count++);
  }

  build(): VisualNodeValue {
    return new Pressable(
      text(`${this.name}: ${this.count}`),
      () => this.bump(),
      this.name,
    ) as unknown as VisualNodeValue;
  }
}

/** A box that fills what holds it until it is told to keep a size. */
class Resizing extends StatefulComponent {
  private size: object = {};

  keepASize(): void {
    this.setState(() => (this.size = { width: 60 }));
  }

  build(): VisualNodeValue {
    return new Box(new BoxStyle(this.size as never)) as unknown as VisualNodeValue;
  }
}

/** A text, until it is told to draw something else. */
class Showing extends StatefulComponent {
  private shown = false;

  constructor(private readonly other: () => unknown) {
    super();
  }

  show(): void {
    this.setState(() => (this.shown = true));
  }

  build(): VisualNodeValue {
    return (this.shown ? column(this.other()) : column(text('nothing yet'))) as VisualNodeValue;
  }
}

class Page extends StatefulComponent {
  constructor(private readonly tree: () => unknown) {
    super();
  }

  build(): VisualNodeValue {
    return this.tree() as VisualNodeValue;
  }

  /** The page's own state changes: how many components were lowered for it. */
  async change(): Promise<number> {
    const before = componentLowerings();
    this.setState(() => {});
    await nextFrame();
    return componentLowerings() - before;
  }

  /** Something no build is told of changes, so every position builds and lowers. */
  async whole(): Promise<number> {
    const before = componentLowerings();
    this._scheduleRender();
    await nextFrame();
    return componentLowerings() - before;
  }
}

function mount(tree: () => unknown): { page: Page; container: HTMLElement } {
  const page = new Page(tree);
  const container = document.createElement('div');
  document.body.appendChild(container);
  page.mount(container);
  return { page, container };
}

/** The markup a page's last render made, which its element is written from and the next render is compared with. What an
 * ancestor wrote twice shows here and not in the element, which nobody writes while its node is the one it had. */
function markup(page: Page, tree = page.getCurrentTree()!): string {
  const of = (node: HtmlNode): unknown => [
    node.tag,
    node.key,
    node.textContent,
    node.attributes,
    node.children.map(of),
  ];
  return JSON.stringify(of(tree), null, 1);
}

/** The page's own change leaves what a render of every position leaves, and answers how many components it lowered. */
async function changed(page: Page, container: HTMLElement): Promise<number> {
  const lowered = await page.change();
  const drawn = [container.innerHTML, markup(page)];
  await page.whole();
  expect(drawn, 'what a render that builds every position draws').toEqual([
    container.innerHTML,
    markup(page),
  ]);
  return lowered;
}

beforeEach(() => {
  document.body.innerHTML = '';
});

describe('a component nothing built in since it was lowered', () => {
  it('is not lowered again by the state of its page, and one the page made anew is', async () => {
    const lines = ['one', 'two', 'three'].map((words) => new Line(words));
    const { page, container } = mount(() => column(...lines));
    const second = container.querySelectorAll('span, p')[1];
    lines[1] = new Line('two again');

    expect(await page.change()).toBe(1);
    expect(container.textContent).toBe('onetwo againthree');
    expect(container.querySelectorAll('span, p')[1], 'its element is written, not made again').toBe(
      second,
    );
    expect([lines[0].builds, lines[1].builds]).toEqual([1, 1]);
  });

  it('is lowered again by a render that builds every position', async () => {
    const lines = ['one', 'two'].map((words) => new Line(words));
    const { page } = mount(() => column(...lines));

    expect(await page.whole()).toBe(2);
  });

  it('stands with a control of several nodes in it, whose parts keep the rules of its states', async () => {
    const hover = new StyleDiff({ opacity: 0.5 });
    const line = new Line(
      'both',
      (self) =>
        new Control(
          row(new Box(new BoxStyle({ width: 40, hover } as never)), text(self.words)) as never,
        ),
    );
    const { page, container } = mount(() => column(line));
    const before = container.innerHTML;

    expect(await changed(page, container)).toBe(0);
    expect(container.innerHTML).toBe(before);
  });

  it('keeps answering a press', async () => {
    const line = new Line(
      'press me',
      (self) => new Pressable(text(self.words), () => self.presses++, 'press'),
    );
    const { page, container } = mount(() => column(text('above'), line));
    await page.change();
    await page.change();
    container.querySelector('button')!.click();

    expect(line.presses).toBe(1);
  });

  it('is lowered with what is inside it once something there built', async () => {
    const counter = new Counter('a');
    const holder = new Line('holder', () => row(text('holds'), counter));
    const other = new Line('other');
    const { page, container } = mount(() => column(holder, other));
    counter.bump();
    await nextFrame();
    expect(container.textContent).toBe('holdsa: 1other');

    expect(await page.change(), 'the holder alone: its counter was lowered when it built').toBe(1);
    expect(container.textContent).toBe('holdsa: 1other');
    expect(await page.change(), 'all of them stand from then on').toBe(0);
  });

  it('shows the state that changed in the frame its page changed in', async () => {
    const counter = new Counter('a');
    const holder = new Line('holder', () => row(text('holds'), counter));
    const { page, container } = mount(() => column(holder));
    counter.bump();

    expect(await page.change()).toBe(2);
    expect(container.textContent).toBe('holdsa: 1');
  });

  it('stands where its siblings moved it, with the component inside it', async () => {
    const plain = new Line('plain', undefined, 'plain');
    const holder = new Line('holder', () => row(new Line('inner')), 'holder');
    let lines: unknown[] = [plain, holder];
    const { page, container } = mount(() => column(...lines));
    const drawn = container.firstElementChild!.children[0];
    lines = [text('new'), plain, holder];

    expect(await page.change()).toBe(0);
    expect(container.firstElementChild!.children[1]).toBe(drawn);
  });

  describe('is lowered alone where it stands now, and not where it was lowered', () => {
    class Panel extends StatefulComponent {
      open = false;

      show(open: boolean): void {
        this.setState(() => (this.open = open));
      }

      build(): VisualNodeValue {
        if (!this.open) return text('closed') as unknown as VisualNodeValue;
        const trigger = new Pressable(text('open') as never, () => {}, 'open');
        return new Anchored(
          trigger as never,
          text('panel') as never,
          'bottomStart',
          null,
          4,
          true,
          null,
          false,
          false,
          'dialog',
        ) as unknown as VisualNodeValue;
      }
    }
    const inside = (depth: number, panel: Panel, first = text('beside')): Line =>
      new Line(
        `depth ${depth}`,
        () => row(first, depth === 0 ? panel : inside(depth - 1, panel)),
        `depth ${depth}`,
      );
    const panelId = (container: HTMLElement) =>
      /eq-panel-\w+/.exec(container.innerHTML)?.[0] ?? 'no panel';
    /** The id the panel has in a page that never moved it: it is told from the panel's path. */
    const idUnder = (above: number, depth: number) => {
      const panel = new Panel();
      panel.open = true;
      const lines = Array.from({ length: above }, () => text('above'));
      return panelId(mount(() => column(...lines, inside(depth, panel))).container);
    };

    it.each([0, 1, 3])('with %i components around the one that moved', async (depth) => {
      const panel = new Panel();
      let moved = inside(depth, panel);
      let above = 0;
      const { page, container } = mount(() =>
        column(...Array.from({ length: above }, () => text('above')), moved),
      );
      const shown = async () => {
        panel.show(true);
        await nextFrame();
        const id = panelId(container);
        panel.show(false);
        await nextFrame();
        return id;
      };
      const moves = async (to: number) => {
        above = to;
        return page.change();
      };

      await moves(2);
      expect(await shown()).toBe(idUnder(2, depth));
      await moves(1);
      expect(await shown(), 'lowered alone where it moved to, and moved again').toBe(
        idUnder(1, depth),
      );
      await moves(3);
      await moves(0);
      expect(await shown(), 'moved twice with nothing lowered between').toBe(idUnder(0, depth));

      moved = inside(depth, panel, text('built again'));
      await moves(2);
      await moves(1);
      expect(await shown(), 'moved by one that was lowered, and then by one that stood').toBe(
        idUnder(1, depth),
      );
    });
  });

  it('is patched alone afterwards, where the component whose build it is shares its root', async () => {
    const counter = new Counter('a');
    const alone = new Line('alone', () => counter);
    const { page, container } = mount(() => column(new Line('other'), alone));
    await page.change();
    await page.change();
    const before = componentLowerings();
    counter.bump();
    await nextFrame();

    expect(componentLowerings() - before).toBe(1);
    expect(container.textContent).toBe('othera: 1');
  });

  const words = () => new Line('words', () => new Text('words'));
  const styled = () =>
    new Line(
      'styled',
      () =>
        new Box(
          new BoxStyle({
            width: 40,
            hover: new StyleDiff({ opacity: 0.5 }),
            pressed: new StyleDiff({ opacity: 0.4 }),
          } as never),
          text('styled') as never,
        ),
    );
  it.each<[string, () => Line, (child: Line) => unknown, (child: Line) => unknown]>([
    [
      'the look of a box',
      words,
      (child) =>
        new Box(
          new BoxStyle({ content: new ContentStyle({ role: 'label' } as never) } as never),
          child as never,
        ),
      (child) =>
        new Box(
          new BoxStyle({
            content: new ContentStyle({ role: 'title', weight: 'bold' } as never),
          } as never),
          child as never,
        ),
    ],
    [
      'a control that is not enabled any more',
      styled,
      (child) => enabled(true, child),
      (child) => enabled(false, child),
    ],
    [
      'a control inside one that is not enabled',
      styled,
      (child) => enabled(false, enabled(true, child)),
      (child) => enabled(false, enabled(false, child)),
    ],
    [
      'a box whose state changes the type',
      words,
      (child) => new Box(new BoxStyle(), child as never),
      (child) =>
        new Box(
          new BoxStyle({
            hover: new StyleDiff({ type: new TypeStyle(15, 20, 'semiBold') } as never),
          } as never),
          child as never,
        ),
    ],
    [
      'a picture of a control being pressed',
      styled,
      (child) => new Simulated(0 as never, child as never),
      (child) => new Simulated(1 as never, child as never),
    ],
  ])('is lowered again where what is around it changed: %s', async (_, make, first, then) => {
    const line = make();
    let around = first;
    const { page, container } = mount(() => column(around(line)));
    const before = container.innerHTML;
    expect(await page.change()).toBe(0);
    around = then;

    expect(await changed(page, container)).toBe(1);
    expect(container.innerHTML).not.toBe(before);
  });

  const pressed = (child: unknown) => new Simulated(1 as never, child as never);
  const press = (child: unknown) => new Pressable(child as never, () => {}, 'press');
  it.each<
    [string, (line: Line) => unknown, (child: unknown) => unknown, (child: unknown) => unknown]
  >([
    [
      'from a row to a column',
      () => new Spacer(12 as never),
      (child) => row(child, text('beside')),
      (child) => column(child, text('beside')),
    ],
    [
      'into a control, in a picture of one being pressed',
      () =>
        new Pressable(
          new Box(
            new BoxStyle({ width: 40, pressed: new StyleDiff({ opacity: 0.4 }) } as never),
            text('styled') as never,
          ) as never,
          () => {},
        ),
      (child) => press(pressed(row(child))),
      (child) => press(pressed(press(child))),
    ],
  ])('is lowered again where its global key carried it %s', async (_, draws, first, then) => {
    const line = new Line('carried', draws);
    (line as unknown as { globalKey: GlobalKey }).globalKey = new GlobalKey('carried');
    let around = first;
    const { page, container } = mount(() => around(line));
    around = then;

    expect(await changed(page, container)).toBe(1);
  });

  it('comes back without what an ancestor wrote on it, once the ancestor writes it no more', async () => {
    const line = new Line('words');
    let enabled = true;
    const shortcut = () => {
      const made = new Shortcut(line as never, { key: 'k', modifiers: 4 } as never, () => {});
      (made as unknown as { enabled: boolean }).enabled = enabled;
      return made;
    };
    const { page, container } = mount(() => column(shortcut()));
    expect(container.querySelector('[data-eq-shortcut]')).not.toBeNull();
    enabled = false;

    expect(await changed(page, container)).toBe(0);
    expect(container.querySelector('[data-eq-shortcut]')).toBeNull();
  });

  it('stands in a Hero, which marks it once at every render', async () => {
    const line = new Line('words');
    const { page, container } = mount(() => column(new Hero('photo', line as never)));
    const mark = () => container.querySelector('[data-eq-hero]')?.getAttribute('data-eq-hero');
    const first = mark();
    expect(first).toMatch(/^\S+$/);

    expect(await changed(page, container)).toBe(0);
    expect(mark()).toBe(first);
  });

  it.each<[string, (line: Line) => unknown]>([
    [
      'a shortcut',
      (line) =>
        new Shortcut(text(line.words), { key: 'k', modifiers: 4 } as never, () => line.presses++),
    ],
    [
      'a panel',
      (line) =>
        new Anchored(
          new Pressable(text(line.words), () => {}, 'open') as never,
          text('panel') as never,
          'bottomStart',
          null,
          4,
          true,
        ),
    ],
    ['a part of a name', (line) => new LabelPart(text(line.words) as never)],
    ['a Hero', (line) => new Hero('photo', text(line.words))],
  ])(
    'does not stand with %s in it, however deep, which its lowering says beyond its element',
    async (_, draws) => {
      const line = new Line('outer', () => row(new Line('words', draws)));
      const { page, container } = mount(() => column(line));
      const shortcuts = activeShortcuts().length;

      expect(await changed(page, container)).toBe(2);
      expect(activeShortcuts()).toHaveLength(shortcuts);
    },
  );
});

const PLUM = new ColorToken(Color.fromRgb(90, 20, 80), Color.fromRgb(240, 200, 235));

describe('a component in a section whose theme changed, which it never read', () => {
  const IVORY = new ColorToken(Color.fromRgb(250, 240, 220), Color.fromRgb(30, 20, 10));
  const themed = (changes: object) => ({ ...photonTheme, ...changes }) as AppTheme;
  const filled = (words: string) =>
    new Box(Object.assign(new BoxStyle(), { background: Brush.solid(PLUM) }), text(words) as never);
  const classes = (element: Element) => [...element.classList];

  it.each<[string, object, object]>([
    ['colours', { background: PLUM }, { background: IVORY }],
    ['colours, back to the ones of the page', { background: PLUM }, {}],
  ])('is lowered again where the section has other %s', async (_, first, then) => {
    let theme = themed(first);
    const line = new Line('words', (self) => filled(self.words));
    const { page, container } = mount(() => column(new Theme(theme, column(line) as never)));
    const box = () => container.firstElementChild!.firstElementChild!.firstElementChild!;
    const before = classes(box());
    theme = themed(then);

    expect(await changed(page, container)).toBe(1);
    expect(line.builds, 'nothing it reads changed until every position was asked for').toBe(2);
    expect(classes(box()), 'its colour is another name in the page').not.toEqual(before);
  });

  it('stands where the section has the same colours, faces and spacing, in a theme made anew', async () => {
    const line = new Line('words', (self) => filled(self.words));
    const { page, container } = mount(() =>
      column(new Theme(themed({ background: PLUM }), column(line) as never)),
    );

    expect(await changed(page, container)).toBe(0);
  });

  it.each<[string, () => object, () => object]>([
    ['faces', () => ({ textFamily: new FontFamily('Fraunces', []) }), () => ({})],
    ['spacing', () => ({ spacing: SpaceScale.onGrid(8) }), () => ({})],
  ])('shows a section of its own, alone, by the %s around it now', async (_, first, then) => {
    let around = themed(first());
    const inner = new Showing(() => new Theme(themed(first()), column(text('inside')) as never));
    const { page, container } = mount(() => column(new Theme(around, column(inner) as never)));
    around = themed(then());
    await page.change();
    inner.show();
    await nextFrame();
    const drawn = [container.innerHTML, markup(page)];
    await page.whole();

    expect(drawn).toEqual([container.innerHTML, markup(page)]);
  });

  it('shows a section of its own, alone, by the foreground around it now', async () => {
    let foreground: ColorToken | null = null;
    const inner = new Showing(
      () => new Theme(themed({ textPrimary: PLUM }), column(text('inside')) as never),
    );
    const { page, container } = mount(() =>
      column(new Box(Object.assign(new BoxStyle(), { foreground }), column(inner) as never)),
    );
    foreground = IVORY;
    await page.change();
    inner.show();
    await nextFrame();
    const drawn = [container.innerHTML, markup(page)];
    await page.whole();

    expect(drawn).toEqual([container.innerHTML, markup(page)]);
  });
});

describe('what an ancestor writes inside a component that stood', () => {
  const sheet = new SheetController(5, 5);
  it.each([
    ['grid', 'gridCell', 'gridcell'],
    ['tree', 'treeItem', 'treeitem'],
  ] as const)(
    'gives the cells of a %s the ids of the rows they moved to',
    async (kind, role, written) => {
      const cell = (name: string) =>
        new Pressable(text(name) as never, () => {}, name, null, false, null, role);
      const line = (name: string) =>
        new Line(name, () => row(cell(`${name}1`), cell(`${name}2`)), name);
      let lines = [line('a'), line('b'), line('c')];
      const { page, container } = mount(
        () => new Navigable(() => {}, lines as never, 'Rows', kind, false, [0, 0]),
      );
      for (const order of [
        [2, 0, 1],
        [1, 2, 0],
      ]) {
        lines = order.map((at) => lines[at]);
        await changed(page, container);
        const active = container
          .querySelector('[aria-activedescendant]')!
          .getAttribute('aria-activedescendant')!;
        expect(document.getElementById(active)?.getAttribute('aria-label')).toBe(
          `${lines[0].words}1`,
        );
        const ids = [...container.querySelectorAll(`[role=${written}]`)].map((at) => at.id);
        expect(new Set(ids).size).toBe(6);
      }
    },
  );

  it('lowers no row of a grid whose cells are where they were, when each row is a cell', async () => {
    const lines = ['a', 'b'].map(
      (name) =>
        new Line(
          name,
          () => new Pressable(text(name) as never, () => {}, name, null, false, null, 'gridCell'),
          name,
        ),
    );
    const { page, container } = mount(() => new Navigable(() => {}, lines as never, 'Rows'));
    expect(await page.change()).toBe(0);
    lines.reverse();
    expect(await changed(page, container)).toBe(0);
  });

  // An item that fills by what it holds is stretched over its row where the grid asks for another place (#3172), which is
  // written on the arm of an adaptive node, inside the component that built it.
  it('stretches the arm that fills when the grid around it asks for another place, and lets it go', async () => {
    const held = () =>
      new Box(undefined, new Box(new BoxStyle({ height: SizeValue.fill } as never)) as never);
    const cell = new Line('cell', () => new AdaptiveNode(held(), held()));
    let cross = 'stretch';
    const { page, container } = mount(() =>
      filled(new Grid([GridTrack.flex()], 0, null, cross), [cell]),
    );
    const stretched = () =>
      [...container.querySelectorAll('div')].some((at) =>
        effectiveStyle({ attributes: { class: at.className } }).includes('align-self: stretch'),
      );
    const seen = [stretched()];
    for (cross of ['center', 'stretch', 'end']) {
      await changed(page, container);
      seen.push(stretched());
    }
    expect(seen).toEqual([false, true, false, true]);
  });

  it('names a control in the render that writes on what it stands in too', async () => {
    const line = new Line('check', () =>
      row(
        text('on'),
        unnamed(() => {}),
      ),
    );
    let now = false;
    const { page, container } = mount(() =>
      row(
        now ? new LabelPart(text('Agree') as never) : text('Agree'),
        new Anchored(
          line as never,
          text('tip') as never,
          'bottomStart',
          null,
          4,
          false,
          null,
          false,
          true,
          'none',
          -1,
          now,
        ),
      ),
    );
    await page.change();
    now = true;
    await changed(page, container);
    const label = container.querySelector('[role=checkbox]')!.getAttribute('aria-labelledby');
    expect(document.getElementById(label!)?.textContent).toBe('Agree');
  });

  it('names a control beside an item that was given its id in the render before', async () => {
    const check = new Line('check', () =>
      row(
        text('on'),
        unnamed(() => {}),
      ),
    );
    const line = new Line('row', () => row(item('a'), check));
    let kind: 'grid' | 'tree' = 'grid';
    let label: unknown = text('Agree');
    const { page, container } = mount(
      () => new Navigable(() => {}, [row(label, line)] as never, 'Rows', kind),
    );
    await page.change();
    kind = 'tree';
    await page.change();
    label = new LabelPart(text('Agree') as never);
    await changed(page, container);
    const named = container.querySelector('[role=checkbox]')!.getAttribute('aria-labelledby');
    expect(document.getElementById(named!)?.textContent).toBe('Agree');
  });

  it('names the control inside by a part that came to stand beside it', async () => {
    const line = new Line('check', () => row(new Box(undefined, unnamed(() => {}) as never)));
    let label: unknown = text('Agree');
    const { page, container } = mount(() => row(label, line));
    expect(await page.change()).toBe(0);
    label = new LabelPart(text('Agree') as never);
    await changed(page, container);
    const named = container.querySelector('[role=checkbox]')!.getAttribute('aria-labelledby');
    expect(document.getElementById(named!)?.textContent).toBe('Agree');
    label = text('Agree');
    await changed(page, container);

    expect(container.querySelector('[aria-labelledby]')).toBeNull();
  });

  const hugged = () =>
    new Line(
      'hugged',
      () => new Pressable(new Pressable(text('go') as never, () => {}) as never, () => {}),
    );
  const boxed = () =>
    new Line(
      'boxed',
      () => new Box(undefined, new Pressable(text('go') as never, () => {}) as never),
    );
  const picture = () =>
    new Line('picture', () => new Image('/light.png', 40, 40, 'cover', 'logo', '/dark.png'));
  const option = () =>
    new Line('option', () =>
      row(new Pressable(text('Cut') as never, () => {}, null, null, false, null, 'menuItem')),
    );
  /** A surface and a scroller take a number at each lowering, and a list's names begin with its surface's. */
  const unnumbered = (html: string) =>
    html.replace(/(eq-sheet"?[=:] ?"|eq-scroll"?[=:] ?"|eq-options-)\d+/g, '$1n');
  const entry = (label: string) =>
    new Pressable(text(label) as never, () => {}, label, null, false, null, 'option');
  /** A sheet whose surface offers `options`, as a formula being written in one of its cells offers functions. */
  const offering = (...options: unknown[]) => ({
    nodeKind: 'sheetSurface',
    child: column(),
    model: sheet,
    label: 'Sheet',
    onChanged: () => {},
    options: column(...options),
    optionsOrigin: { x: 0, y: 0 },
    highlightedOption: 0,
    notes: [],
  });
  it.each<[string, () => Line, (child: Line, now: boolean) => unknown, string]>([
    [
      'a merge that stays',
      () => new Line('merged', () => row(text('one'), text('two'))),
      (child) => new MergeSemantics(child as never),
      '[aria-hidden]',
    ],
    [
      'a press around it that comes to lend itself',
      boxed,
      (child, now) =>
        new Pressable(
          child as never,
          () => {},
          'around',
          null,
          false,
          null,
          now ? 'button' : 'checkbox',
        ),
      'button[aria-label=around]',
    ],
    [
      'a press around it that comes to have an area of its own',
      picture,
      (child, now) => enabled(now, child),
      'img.eq-lift',
    ],
    [
      'a trigger that comes to open a dialog',
      hugged,
      (child, now) =>
        new Anchored(
          child as never,
          text('panel') as never,
          'bottomStart',
          null,
          4,
          true,
          null,
          false,
          false,
          now ? 'dialog' : 'none',
        ),
      'button[aria-haspopup=dialog]',
    ],
    [
      'a panel that comes to be a menu',
      option,
      (child, now) =>
        new Anchored(
          new Pressable(text('open') as never, () => {}) as never,
          column(child) as never,
          'bottomStart',
          null,
          4,
          true,
          null,
          false,
          false,
          now ? 'menu' : 'none',
        ),
      '[role=menuitem][id]',
    ],
    [
      'a scroll view its picture comes to fill',
      picture,
      (child, now) => Object.assign(new ScrollView(child as never), { fillViewport: now }),
      'img',
    ],
    [
      'a box that comes to cap the arms it holds, one of which fills it',
      () =>
        new Line(
          'picture',
          () =>
            new Image(
              new ImageSource('/light.png', 40, 30),
              SizeValue.fill,
              SizeValue.hug,
              'cover',
              'logo',
              '/dark.png',
            ),
        ),
      (child, now) =>
        new Box(
          new BoxStyle((now ? { maxHeight: SizeValue.fixed(80) } : { width: 40 }) as never),
          new AdaptiveNode(
            child as never,
            null,
            new Box(new BoxStyle({ height: SizeValue.fill } as never)) as never,
          ) as never,
        ),
      'img',
    ],
    [
      'a grid whose first row comes to be its header',
      () => new Line('row', () => row(text('one'), text('two'))),
      (child, now) => new Navigable(() => {}, [child] as never, 'Rows', 'grid', now),
      '[role=columnheader]',
    ],
    [
      'a grid that comes to be a tree',
      () => new Line('row', () => row(text('one'), item('two'))),
      (child, now) => new Navigable(() => {}, [child] as never, 'Rows', now ? 'tree' : 'grid'),
      '[role=treeitem][id]',
    ],
    [
      'an option another comes to stand before',
      () => new Line('option', () => row(entry('SUMIF'))),
      (child, now) => offering(now ? entry('SUM') : text('Functions'), child),
      '[role=option][id$="-1"]',
    ],
  ])(
    'is written there and not on what the render before it drew: %s',
    async (_, make, around, written) => {
      const line = make();
      let now = false;
      const { page, container } = mount(() => column(around(line, now)));
      // The same page, which builds every position in every render.
      const other = make();
      const builds = mount(() => column(around(other, now)));
      for (const turn of [false, true, false, true]) {
        now = turn;
        // Twice, so the change that writes meets a component that stood.
        const last = page.getCurrentTree()!;
        const drew = markup(page, last);
        await page.change();
        expect(markup(page, last), 'what the render before it drew').toBe(drew);
        await page.change();
        await builds.page.whole();
        expect(unnumbered(container.innerHTML), `written: ${turn}`).toBe(
          unnumbered(builds.container.innerHTML),
        );
        expect(unnumbered(markup(page)), `written: ${turn}`).toBe(unnumbered(markup(builds.page)));
        if (turn) expect(container.querySelector(written)).not.toBeNull();
      }
    },
  );

  it('reads the parts inside as one, and lets them go', async () => {
    const line = new Line('merged', () => row(text('one'), text('two')));
    let around = (child: unknown): unknown => child;
    const { page, container } = mount(() => column(around(line)));
    around = (child) => new MergeSemantics(child as never);
    await changed(page, container);
    expect(container.querySelectorAll('[aria-hidden]').length).toBeGreaterThan(0);
    around = (child) => child;
    await changed(page, container);

    expect(container.querySelectorAll('[aria-hidden]')).toHaveLength(0);
  });

  it('stands when its build answers the node it answered before', async () => {
    let words = 'one';
    const { page, container } = mount(() => column(new Kept(words), new Kept('other')));
    expect(await page.change()).toBe(0);
    expect(container.textContent).toBe('oneother');
    words = 'two';
    expect(await page.change()).toBe(1);
    expect(container.textContent).toBe('twoother');
  });

  it('is lowered again under the name of a new configuration, the node it built being the same', async () => {
    let name = 'first';
    const { page, container } = mount(() =>
      column(Object.assign(new Kept('one'), { bookmark: name })),
    );
    name = 'second';
    await page.change();
    expect(container.querySelector('#second')?.textContent).toBe('one');
    expect(container.querySelector('#first')).toBeNull();
  });

  it('is lowered again when what it holds builds, the node it built being the same', async () => {
    const counter = new Counter('inside');
    const { page, container } = mount(() => column(new Kept('one', () => column(counter))));
    await page.change();
    container.querySelector<HTMLElement>('[aria-label="inside"]')!.click();
    await nextFrame();
    expect(container.textContent).toBe('inside: 1');
    await page.change();
    expect(container.textContent).toBe('inside: 1');
  });

  it('is lowered again by a render that builds every position', async () => {
    const { page } = mount(() => column(new Kept('one'), new Kept('other')));
    expect(await page.whole()).toBe(2);
  });
});

// A `Flexible`'s slot reaches its child through what wraps it, and a wrapper is sized by what the child says there (#2590),
// so a component that stands says it again.
describe('a component that stands in the share of a line', () => {
  const sized = (size: object) =>
    new Line('one', (line) => new Box(new BoxStyle(size as never), text(line.words) as never));
  const styleOf = (element: Element | null) =>
    effectiveStyle({ attributes: { class: element!.className } } as never) ?? '';
  const share = (child: unknown) => row(new Flexible(child as never));

  it.each<[string, object, boolean]>([
    ['at the size it keeps', { width: 60, height: 24 }, true],
    ['over the whole share', {}, false],
  ])('leaves the group around it %s', async (_, size, keeps) => {
    const line = sized(size);
    const { page, container } = mount(() => share(new Group(line as never, { label: 'group' })));

    expect(await changed(page, container)).toBe(0);
    const style = styleOf(container.querySelector('[role="group"]'));
    expect(style).toContain('display: grid');
    expect(style.includes('justify-self: start')).toBe(keeps);
    expect(style.includes('align-self: start')).toBe(keeps);
  });

  it('is the element of a wrapper that draws none, which makes no cell of it', async () => {
    const line = sized({ width: 60, height: 24 });
    const { page, container } = mount(() =>
      share(new Shortcut(line as never, { key: 'k', modifiers: 4 } as never, () => {})),
    );

    expect(await changed(page, container)).toBe(0);
    expect(styleOf(container.querySelector('span')!.parentElement)).not.toContain('grid');
  });

  it('is read again by the group around the component it stands in', async () => {
    const inside = sized({ width: 60 });
    const line = new Line('outer', () => new Pressable(inside as never, () => {}, 'press'));
    const { page, container } = mount(() => share(new Group(line as never, { label: 'group' })));

    expect(await changed(page, container)).toBe(0);
    expect(await changed(page, container)).toBe(0);
    expect(styleOf(container.querySelector('[role="group"]'))).toContain('justify-self: start');
  });

  it('is lowered with the group once it builds, whatever renders it stood in before', async () => {
    const resizing = new Resizing();
    const { page, container } = mount(() =>
      share(new Group(resizing as never, { label: 'group' })),
    );
    const group = container.querySelector('[role="group"]');
    // No render of every position between the two, which would lower it and mark it read.
    expect(await page.change()).toBe(0);
    expect(styleOf(group)).not.toContain('justify-self');

    resizing.keepASize();
    await nextFrame();
    const drawn = [container.innerHTML, markup(page)];
    expect(styleOf(group)).toContain('justify-self: start');
    await page.whole();
    expect(drawn).toEqual([container.innerHTML, markup(page)]);
  });

  it('is lowered again where what is around it stops carrying the slot', async () => {
    let float = false;
    const line = new Line('one', () => new Pressable(new Box() as never, () => {}, 'press'));
    const { page, container } = mount(() => {
      const pinned = new Pinned(line as never);
      (pinned as unknown as { float: boolean }).float = float;
      return share(pinned);
    });
    expect(styleOf(container.querySelector('button'))).toContain('display: grid');

    float = true;
    expect(await changed(page, container)).toBe(1);
    expect(styleOf(container.querySelector('button'))).not.toContain('display: grid');
  });
});

describe("a component that stands around a link, whose width is what holds it's to give (#3252)", () => {
  /** A link around a row of its own, which another word makes anew. */
  class Linked extends StatefulComponent {
    private words = 'one';

    say(words: string): void {
      this.setState(() => (this.words = words));
    }

    build(): VisualNodeValue {
      return new Link('/one', row(text(this.words)) as never) as unknown as VisualNodeValue;
    }
  }
  const widthOf = (container: HTMLElement) =>
    /(?:^|; )width: ([^;]+)/.exec(
      effectiveStyle({ attributes: { class: container.querySelector('a')!.className } }),
    )?.[1] ?? 'what it is given';

  it('is lowered again where what is around it stops giving one', async () => {
    let float = false;
    const line = new Line('one', (at) => new Link('/one', row(text(at.words)) as never));
    const { page, container } = mount(() => {
      const pinned = new Pinned(line as never);
      (pinned as unknown as { float: boolean }).float = float;
      return column(pinned);
    });
    expect(widthOf(container)).toBe('what it is given');
    expect(await changed(page, container)).toBe(0);

    float = true;
    expect(await changed(page, container)).toBe(1);
    expect(widthOf(container)).toBe('fit-content');
  });

  it.each<[string, (child: unknown) => unknown, string]>([
    ['a column', (child) => column(child), 'what it is given'],
    ['a box', (child) => new Box(undefined, child as never), 'fit-content'],
  ])('is lowered alone as %s holds it', async (_, held, width) => {
    const linked = new Linked();
    const { page, container } = mount(() => held(linked));
    expect(widthOf(container)).toBe(width);

    linked.say('two');
    await nextFrame();
    const drawn = [container.innerHTML, markup(page)];
    expect(container.textContent).toContain('two');
    expect(widthOf(container)).toBe(width);
    await page.whole();
    expect(drawn).toEqual([container.innerHTML, markup(page)]);
  });
});

describe('a page whose rows change by chance', () => {
  /** A generator of its own, so a page that differs is the same page in the next run. */
  const chance = (seed: number) => () => {
    seed = (seed * 1103515245 + 12345) & 0x7fffffff;
    return seed / 0x7fffffff;
  };

  afterEach(() => vi.restoreAllMocks());

  it.each([1, 2, 3, 4, 5, 6])(
    'draws what a render of every position draws, after every change (seed %i)',
    async (seed) => {
      const contained = vi.spyOn(console, 'error');
      const next = chance(seed);
      const pick = <T>(from: readonly T[]): T => from[Math.floor(next() * from.length)];
      const counters: Counter[] = [];
      const hover = new StyleDiff({ opacity: 0.5 });
      const kinds: ((line: Line) => unknown)[] = [
        (line) => text(line.words),
        (line) =>
          row(
            text(line.words),
            unnamed(() => line.presses++),
          ),
        (line) => row(text(line.words), new Line(`${line.words} inner`)),
        () => {
          const counter = new Counter(`c${counters.length}`);
          counters.push(counter);
          return row(counter, text('beside'));
        },
        (line) => new Pressable(row(text(line.words)) as never, () => line.presses++, line.words),
        (line) =>
          new Shortcut(
            text(line.words) as never,
            { key: 'k', modifiers: 4 } as never,
            () => line.presses++,
          ),
        (line) => new Line(`${line.words} alone`),
        (line) =>
          new Box(
            Object.assign(new BoxStyle(), { background: Brush.solid(PLUM) }),
            text(line.words) as never,
          ),
        (line) =>
          new Box(new BoxStyle({ width: 60, height: 24 } as never), text(line.words) as never),
        (line) =>
          new Control(
            row(
              new Box(new BoxStyle({ width: 40, hover } as never), text(line.words) as never),
              unnamed(() => line.presses++),
            ) as never,
          ),
      ];
      const arounds: ((child: unknown) => unknown)[] = [
        (child) => child,
        (child) => new Box(new BoxStyle({ width: 40 } as never), child as never),
        (child) => new MergeSemantics(child as never),
        // A field of its own: a name with no control beside it names the group, and never another row's control.
        (child) => new Group(row(new LabelPart(text('Label') as never), child) as never),
        (child) => new Pressable(child as never, () => {}, 'around'),
        (child) => new Control(child as never),
        (child) => new Control(child as never, true),
        (child) => row(new Flexible(new Group(child as never) as never)),
        (child) => row(new Flexible(new Pressable(child as never, () => {}, 'share') as never)),
        (child) =>
          new Theme(
            { ...photonTheme, textFamily: new FontFamily('Fraunces', []) } as AppTheme,
            child as never,
          ),
        (child) => new Theme({ ...photonTheme, textPrimary: PLUM } as AppTheme, child as never),
        (child) => new Theme({ ...photonTheme, background: PLUM } as AppTheme, child as never),
        (child) => new Box(Object.assign(new BoxStyle(), { foreground: PLUM }), child as never),
        (child) =>
          new Anchored(
            child as never,
            text('panel') as never,
            'bottomStart',
            null,
            4,
            true,
            null,
            false,
            false,
            'dialog',
          ),
      ];
      let made = 0;
      const fresh = () => {
        const key = `k${made++}`;
        return {
          line: new Line(key, pick(kinds), next() < 0.5 ? key : undefined),
          around: arounds[0],
        };
      };
      const rows = [fresh(), fresh(), fresh(), fresh()];
      const { page, container } = mount(() =>
        column(...rows.map(({ line, around }) => around(line))),
      );

      for (let step = 0; step < 60; step++) {
        const at = Math.floor(next() * rows.length);
        const what = next();
        if (what < 0.2) rows[at] = fresh();
        else if (what < 0.35) rows.splice(at, 0, fresh());
        else if (what < 0.45 && rows.length > 2) rows.splice(at, 1);
        else if (what < 0.6) rows.push(...rows.splice(at, 1));
        else if (what < 0.85) rows[at] = { ...rows[at], around: pick(arounds) };
        else if (counters.length > 0) {
          pick(counters).bump();
          if (next() < 0.5) await nextFrame();
        }
        await page.change();
        const drawn = [container.innerHTML, markup(page)];
        // Compared one time in three, so what stands goes on standing through several changes between.
        if (step % 3 !== 2) continue;
        await page.whole();
        expect(drawn, `step ${step}`).toEqual([container.innerHTML, markup(page)]);
      }
      // A page the runtime refuses draws the refusal both ways, and compares nothing.
      expect(contained).not.toHaveBeenCalled();
    },
  );
});
