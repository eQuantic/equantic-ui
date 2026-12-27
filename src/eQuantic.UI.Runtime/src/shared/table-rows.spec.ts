/**
 * A `Table` told what its rows are known by and drawn from draws the row that changed, and moves the ones that only
 * moved (#2288). The benchmark's grid is this shape: a thousand rows, an edit of one cell, a sort.
 */

import { beforeEach, describe, expect, it } from 'vitest';
import { StatefulComponent, StatelessComponent } from '../core/component';
import { Table } from './components/Table';
import { componentLowerings } from './lowered-records';
import type { VisualNodeValue } from './nodes';
import { Pressable, Text } from './vocabulary';

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

interface Order {
  readonly id: number;
  readonly quantity: number;
}

/** A cell that is a component, as most of an app's are. */
class Name extends StatelessComponent {
  constructor(private readonly id: number) {
    super();
  }

  build(): VisualNodeValue {
    return new Text(`order ${this.id}`) as unknown as VisualNodeValue;
  }
}

class Grid extends StatefulComponent {
  drawn = new Set<number>();
  orders: readonly Order[] = Array.from({ length: 40 }, (_, id) => ({ id, quantity: id * 2 }));

  constructor(private readonly known: boolean) {
    super();
  }

  build(): VisualNodeValue {
    const orders = this.orders;
    const cell = (row: number, column: number) => {
      const order = orders[row];
      this.drawn.add(order.id);
      return column === 0
        ? (new Name(order.id) as unknown as VisualNodeValue)
        : new Pressable(new Text(`${order.quantity}`), () => this.add(order), `add ${order.id}`);
    };
    return new Table(
      ['Order', 'Quantity'],
      orders.map(() => []),
      null,
      cell,
      null,
      this.known ? (row: number) => `${orders[row].id}` : null,
      this.known ? (row: number) => orders[row] : null,
    ) as unknown as VisualNodeValue;
  }

  add(order: Order): void {
    this.setState(() => {
      this.orders = this.orders.map((each) =>
        each === order ? { ...order, quantity: order.quantity + 1 } : each,
      );
    });
  }

  reverse(): void {
    this.setState(() => (this.orders = [...this.orders].reverse()));
  }
}

let container: HTMLElement;

/** The rows drawn, and the components lowered, for what `act` does to the page. */
async function drawnFor(page: Grid, act: () => void): Promise<{ rows: number[]; lowered: number }> {
  page.drawn = new Set();
  const before = componentLowerings();
  act();
  await nextFrame();
  return { rows: [...page.drawn], lowered: componentLowerings() - before };
}

function mounted(known: boolean): Grid {
  const page = new Grid(known);
  page.mount(container);
  return page;
}

const button = (id: number) => container.querySelector<HTMLElement>(`[aria-label="add ${id}"]`)!;
const order = () =>
  [...container.querySelectorAll('button')].map((each) =>
    Number(each.getAttribute('aria-label')!.slice(4)),
  );

beforeEach(() => {
  document.body.innerHTML = '';
  container = document.createElement('div');
  document.body.appendChild(container);
});

describe('a table whose rows are known', () => {
  it('draws the row a cell changed in, and lowers it with the table around it', async () => {
    const page = mounted(true);
    const { rows, lowered } = await drawnFor(page, () => button(7).click());
    expect(rows).toEqual([7]);
    expect(lowered, 'the table, the row and the component in it').toBe(3);
    expect(button(7).textContent).toBe('15');
    button(7).click();
    await nextFrame();
    expect(button(7).textContent, 'the row adds to what it shows').toBe('16');
  });

  it('draws no row for another order, and moves the elements', async () => {
    const page = mounted(true);
    const first = button(0);
    first.focus();
    const { rows, lowered } = await drawnFor(page, () => page.reverse());
    expect(rows).toEqual([]);
    expect(lowered, 'the table alone').toBe(1);
    expect(order()).toEqual(Array.from({ length: 40 }, (_, at) => 39 - at));
    expect(button(0) === first, 'the row is the one it was').toBe(true);
    expect(document.activeElement === first, 'the keyboard moved with it').toBe(true);
  });

  it('draws every row when it is told nothing of them', async () => {
    const page = mounted(false);
    const { rows } = await drawnFor(page, () => button(7).click());
    expect(rows).toHaveLength(40);
  });
});
