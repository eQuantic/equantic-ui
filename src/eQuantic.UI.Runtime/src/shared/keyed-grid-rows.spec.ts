import { describe, expect, it } from 'vitest';
import { StatefulComponent } from '../core/component';
import { Box, Column, Navigable, Pressable, Row } from './vocabulary';

const nextFrame = () =>
  new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

/** A navigable grid of three rows of one cell each, whose rows rotate. */
class Grid extends StatefulComponent {
  order = ['a', 'b', 'c'];

  constructor(private readonly keyed: boolean) {
    super();
  }

  rotate(): void {
    this.setState(() => {
      this.order = [...this.order.slice(1), this.order[0]];
    });
  }

  build(): Column {
    const rows = this.order.map((id) => {
      const row = new Row(0, undefined, undefined, undefined, undefined, undefined, (this.keyed ? { key: id } : {}) as never);
      row.add(new Pressable(new Box() as never, () => undefined, { role: 'gridCell', label: `cell ${id}` }) as never);
      return row;
    });
    const column = new Column(0);
    column.add(new Navigable(() => undefined, rows as never, { label: 'Rows' }) as never);
    return column as never;
  }
}

/** The cells that kept their element through a rotation of the rows. */
async function keptThroughARotation(keyed: boolean): Promise<string[]> {
  document.body.innerHTML = '';
  const container = document.createElement('div');
  document.body.appendChild(container);
  const grid = new Grid(keyed);
  grid.mount(container);
  await nextFrame();
  const cells = () => new Map(Array.from(container.querySelectorAll<HTMLElement>('[aria-label^="cell "]'))
    .map((element) => [element.getAttribute('aria-label')!, element]));
  const before = cells();
  expect([...before.keys()]).toEqual(['cell a', 'cell b', 'cell c']);

  grid.rotate();
  await nextFrame();
  const after = cells();
  expect([...after.keys()], 'the rows are drawn in their new order').toEqual(['cell b', 'cell c', 'cell a']);
  return [...before].filter(([label, element]) => after.get(label) === element).map(([label]) => label);
}

/**
 * The rows of a navigable grid under a reorder (#2566). Each row is lowered inside a `role="row"` element of no box,
 * which is the sibling the reconciler matches: with the row's key one level down, every reorder rebuilt every row, and
 * the focus and the state of its cells went with it.
 */
describe('the keyed rows of a navigable grid', () => {
  it('keep their cells when the rows reorder', async () => {
    expect(await keptThroughARotation(true)).toEqual(['cell a', 'cell b', 'cell c']);
  });

  it('are drawn in their new order when no row carries a key', async () => {
    await keptThroughARotation(false);
  });
});
