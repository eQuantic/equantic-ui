/**
 * `Memo` keeps what it drew while what it is drawn from says the same (#2288): the builder is not asked, and nothing of it
 * is lowered. The theme, the density and the type scale are part of what it is drawn from without being named.
 */

import { beforeEach, describe, expect, it } from 'vitest';
import { StatefulComponent } from '../core/component';
import { Memo } from './components/Memo';
import { photonTheme } from './design-system.generated';
import { componentLowerings } from './lowered-records';
import type { VisualNodeValue } from './nodes';
import { setPhotonDensity } from './photon-context';
import { Column, Pressable, Text, Theme } from './vocabulary';

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

interface Item {
  readonly id: string;
  readonly quantity: number;
}

class Page extends StatefulComponent {
  readonly drawn: string[] = [];
  readonly pressed: string[] = [];
  selected = 'none';
  theme = photonTheme;

  constructor(public items: readonly Item[]) {
    super();
  }

  private row(item: Item): Memo {
    const selected = this.selected === item.id;
    const draw = () => {
      this.drawn.push(item.id);
      const press = () => this.pressed.push(`${item.id}:${item.quantity}`);
      return new Pressable(
        new Text(`${item.id} ${item.quantity}${selected ? '*' : ''}`, 'label'),
        press,
      );
    };
    return new Memo([item, selected], draw, { key: item.id });
  }

  build(): VisualNodeValue {
    const rows = new Column(0);
    for (const item of this.items) rows.add(this.row(item) as never);
    return new Theme(this.theme, rows as never) as unknown as VisualNodeValue;
  }

  /** What the page drew for a change of its state, and how many components were lowered for it. */
  async change(what: () => void): Promise<{ drawn: string[]; lowered: number }> {
    this.drawn.length = 0;
    const before = componentLowerings();
    this.setState(what);
    await nextFrame();
    return { drawn: [...this.drawn], lowered: componentLowerings() - before };
  }
}

const one: Item = { id: 'one', quantity: 1 };
const two: Item = { id: 'two', quantity: 2 };
const three: Item = { id: 'three', quantity: 3 };

let page: Page;
let container: HTMLElement;
const words = () => [...container.querySelectorAll('button')].map((button) => button.textContent);

beforeEach(() => {
  document.body.innerHTML = '';
  setPhotonDensity('comfortable');
  page = new Page([one, two, three]);
  container = document.createElement('div');
  document.body.appendChild(container);
  page.mount(container);
});

describe('a memo', () => {
  it('draws again the part whose value changed, and no other', async () => {
    const changed = await page.change(() => (page.items = [one, { ...two, quantity: 7 }, three]));
    expect(changed).toEqual({ drawn: ['two'], lowered: 1 });
    expect(words()).toEqual(['one 1', 'two 7', 'three 3']);
    container.querySelectorAll<HTMLElement>('button')[1].click();
    expect(page.pressed).toEqual(['two:7']);
  });

  it('sees what its value names beside the item', async () => {
    const changed = await page.change(() => (page.selected = 'three'));
    expect(changed).toEqual({ drawn: ['three'], lowered: 1 });
    expect(words()).toEqual(['one 1', 'two 2', 'three 3*']);
  });

  it('moves with its key, drawing nothing, on the elements it had', async () => {
    const buttons = [...container.querySelectorAll('button')];
    const changed = await page.change(() => (page.items = [three, one, two]));
    expect(changed).toEqual({ drawn: [], lowered: 0 });
    const moved = [...container.querySelectorAll('button')];
    expect(words()).toEqual(['three 3', 'one 1', 'two 2']);
    expect(moved.map((button) => buttons.indexOf(button))).toEqual([2, 0, 1]);
  });

  it('draws again in another theme and another density, which its value does not name', async () => {
    const themed = await page.change(() => (page.theme = { ...photonTheme } as typeof photonTheme));
    expect(themed.drawn).toEqual(['one', 'two', 'three']);
    const settled = await page.change(() => {});
    expect(settled.drawn).toEqual([]);
    page.drawn.length = 0;
    setPhotonDensity('compact');
    page._scheduleRender();
    await nextFrame();
    expect(page.drawn).toEqual(['one', 'two', 'three']);
  });
});
