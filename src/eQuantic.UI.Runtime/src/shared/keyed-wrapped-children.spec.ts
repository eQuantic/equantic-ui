import { describe, expect, it } from 'vitest';
import { StatefulComponent, StatelessComponent } from '../core/component';
import { CustomMultiChildLayout } from './custom-layout-nodes';
import { MultiChildLayoutDelegate } from './layout-delegates';
import { BoxConstraints, type Size } from './value-types';
import { Box, Column, Flexible, LayoutId, Navigable, Positioned, Pressable, Row, Stack } from './vocabulary';

const nextFrame = () =>
  new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

type Item = (id: string, key: string | null) => unknown;

/** What a rotation is asked to keep: a pressable named after its item, under `key`. */
const press = (id: string, key: string | null, role?: string) =>
  new Pressable(new Box() as never, () => undefined, `item ${id}`, null, false, null, role ?? 'button', true, false, null, (key ? { key } : {}) as never);

/** A component that builds the item, keyed itself, as a page writes a list of its own components. */
class KeyedItem extends StatelessComponent {
  constructor(private readonly id: string, key: string | null) {
    super();
    if (key) this.key = key;
  }

  build(): never {
    return press(this.id, null) as never;
  }
}

/** A component of no key whose build keys its own root, every instance under the one key. */
class KeyingItsRoot extends StatelessComponent {
  constructor(
    private readonly id: string,
    private readonly root: (id: string, key: string) => unknown,
  ) {
    super();
  }

  build(): never {
    return this.root(this.id, 'one for all') as never;
  }
}

/** A grid's row that keys what it builds by a state of its own, and changes it. */
class RekeyedRow extends StatefulComponent {
  private rowKey = 'first';

  constructor(private readonly id: string) {
    super();
  }

  adoptConfig(): void {}

  rekey(): void {
    this.setState(() => {
      this.rowKey = 'second';
    });
  }

  build(): never {
    return row(this.id, this.rowKey) as never;
  }
}

/** A row of two cells that redraws by a state of its own, with nothing above it drawing again. */
class CountingRow extends StatefulComponent {
  private count = 0;

  constructor(private readonly role: string | null) {
    super();
  }

  adoptConfig(): void {}

  step(): void {
    this.setState(() => {
      this.count++;
    });
  }

  build(): never {
    return filled(new Row(0), [press(`counted ${this.count}`, null, this.role ?? undefined), press('beside', null, this.role ?? undefined)]) as never;
  }
}

/** A page that draws one composite and never again. */
class Still extends StatelessComponent {
  constructor(private readonly drawn: unknown) {
    super();
  }

  build(): never {
    return this.drawn as never;
  }
}

/** A page that draws three items in its container's order, and rotates them. */
class Page extends StatefulComponent {
  order = ['a', 'b', 'c'];

  constructor(
    private readonly drawn: (children: readonly unknown[]) => unknown,
    private readonly item: Item,
    private readonly keyed: boolean,
  ) {
    super();
  }

  rotate(): void {
    this.setState(() => {
      this.order = [...this.order.slice(1), this.order[0]];
    });
  }

  redraw(): void {
    this.setState(() => undefined);
  }

  build(): Column {
    const column = new Column(0);
    column.add(this.drawn(this.order.map((id) => this.item(id, this.keyed ? id : null))) as never);
    return column as never;
  }
}

const filled = <T extends { add(child: never): void }>(node: T, children: readonly unknown[]): T => {
  for (const child of children) node.add(child as never);
  return node;
};
const grid = (rows: readonly unknown[]) => new Navigable(() => undefined, rows as never, 'Rows');
const stack = (layers: readonly unknown[]) => filled(new Stack('center'), layers);
const line = (shares: readonly unknown[]) => filled(new Row(0), shares);
const laidOut = (children: readonly unknown[]) => filled(new CustomMultiChildLayout(new Placed()), children);

/** Lays each item out where it stands: a delegate that leaves a child out is refused. */
class Placed extends MultiChildLayoutDelegate {
  override performLayout(size: Size): void {
    for (const id of ['a', 'b', 'c']) this.layoutChild(id, BoxConstraints.loose(size));
  }
}

const row: Item = (id, key) =>
  filled(new Row(0, undefined, undefined, undefined, undefined, undefined, undefined, undefined, undefined, undefined, { key }), [press(id, null, 'gridCell')]);
const positioned: Item = (id, key) => Object.assign(new Positioned(press(id, null) as never, 0), key ? { key } : {});
const share: Item = (id, key) => new Flexible(press(id, null) as never, 1, 0, 1, false, { key });
const layoutId: Item = (id, key) => new LayoutId(id, press(id, null) as never, (key ? { key } : {}) as never);

/** The items that kept their element through a rotation. */
async function keptThroughARotation(drawn: (children: readonly unknown[]) => unknown, item: Item, keyed: boolean): Promise<string[]> {
  document.body.innerHTML = '';
  const container = document.createElement('div');
  document.body.appendChild(container);
  const page = new Page(drawn, item, keyed);
  page.mount(container);
  await nextFrame();
  const items = () => new Map(Array.from(container.querySelectorAll<HTMLElement>('[aria-label^="item "]'))
    .map((element) => [element.getAttribute('aria-label')!, element]));
  const before = items();
  expect([...before.keys()]).toEqual(['item a', 'item b', 'item c']);

  page.rotate();
  await nextFrame();
  const after = items();
  expect([...after.keys()], 'the items are drawn in their new order').toEqual(['item b', 'item c', 'item a']);
  return [...before].filter(([label, element]) => after.get(label) === element).map(([label]) => label);
}

/**
 * Children a container lowers inside an element of its own, under a reorder (#2566): a navigable grid's row in its
 * `role="row"`, a stack's layer in its cell, a custom layout's child in the wrapper the delegate moves. That element is
 * the sibling the reconciler matches: with the child's key one level down, every reorder rebuilt every child, and the
 * focus and the state inside went with it.
 */
describe('keyed children a container wraps', () => {
  const cases: [string, (children: readonly unknown[]) => unknown, Item][] = [
    ["a navigable grid's rows", grid, row],
    ["a stack's layers", stack, (id, key) => press(id, key)],
    ["a stack's layers that are components", stack, (id, key) => new KeyedItem(id, key)],
    ["a stack's positioned layers", stack, positioned],
    ["a custom layout's children", laidOut, layoutId],
    // A share's element is the Flexible's own, a grid of one cell (#2590), and it is what the line reorders.
    ["a line's shares", line, share],
  ];

  it.each(cases)('%s keep their elements when they reorder', async (_, drawn, item) => {
    expect(await keptThroughARotation(drawn, item, true)).toEqual(['item a', 'item b', 'item c']);
  });

  it.each(cases)('%s are drawn in their new order when none carries a key', async (_, drawn, item) => {
    await keptThroughARotation(drawn, item, false);
  });

  // The key a component's build gives its own root is no key of the component's: it names no sibling, and every
  // instance repeats it.
  const keyingTheirRoots: [string, (children: readonly unknown[]) => unknown, Item][] = [
    ["a navigable grid's rows", grid, row],
    ["a stack's layers", stack, (id, key) => press(id, key)],
  ];

  it.each(keyingTheirRoots)('%s that key their own roots alike are drawn once each when they reorder', async (_, drawn, root) => {
    await keptThroughARotation(drawn, (id) => new KeyingItsRoot(id, root), false);
  });

  it('a row that keyed its own root anew keeps its elements when the page draws again', async () => {
    document.body.innerHTML = '';
    const container = document.createElement('div');
    document.body.appendChild(container);
    const rows: RekeyedRow[] = [];
    const page = new Page(grid, (id) => rows[rows.push(new RekeyedRow(id)) - 1], false);
    page.mount(container);
    await nextFrame();
    const cell = () => container.querySelector('[aria-label="item b"]')!;
    const mounted = cell();

    rows[1].rekey();
    await nextFrame();
    const rekeyed = cell();
    expect(rekeyed, 'the row is another one to its own component').not.toBe(mounted);
    page.redraw();
    await nextFrame();

    expect(cell(), 'nothing of the row changed since').toBe(rekeyed);
  });
});

/**
 * A composite writes into the rows it is given, below their roots: the id `aria-activedescendant` names, and the role a
 * header's cells take. A row that is a component draws again by itself, and what was written has to be there after it.
 */
describe('a row that is a component, drawn again by itself', () => {
  const heading = () => filled(new Row(0), [press('heading', null)]);
  const composites: [string, string, (counting: unknown) => unknown, string | null, string][] = [
    ["a grid's row", 'id', (counting) => grid([counting]), 'gridCell', '-0-0'],
    ["a grid's row under a header", 'id', (counting) => new Navigable(() => undefined, [heading(), counting] as never, 'Rows', 'grid', true), 'gridCell', '-1-0'],
    ["a grid's header row", 'role', (counting) => new Navigable(() => undefined, [counting] as never, 'Rows', 'grid', true), null, 'columnheader'],
    ["a tree's item", 'id', (counting) => new Navigable(() => undefined, [counting] as never, 'Items', 'tree'), 'treeItem', '-0-0'],
  ];

  it.each(composites)('%s keeps the %s its composite gave its cells', async (_, attribute, drawn, role, ending) => {
    document.body.innerHTML = '';
    const container = document.createElement('div');
    document.body.appendChild(container);
    const counting = new CountingRow(role);
    new Still(drawn(counting)).mount(container);
    await nextFrame();
    const cells = () => ['item counted', 'item beside'].map((label) => container.querySelector(`[aria-label^="${label}"]`)!);
    const given = cells().map((cell) => cell.getAttribute(attribute));
    expect(given[0], 'what the composite wrote as the page mounted').toMatch(new RegExp(`${ending}$`));

    counting.step();
    await nextFrame();

    expect(cells()[0].getAttribute('aria-label'), 'the row drew again').toBe('item counted 1');
    expect(cells().map((cell) => cell.getAttribute(attribute))).toEqual(given);
  });
});
