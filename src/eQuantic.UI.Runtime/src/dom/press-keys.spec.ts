/**
 * Enter and Space on a control that is a button to a person and no `<button>` to the browser (#2844). The keys are
 * driven as a browser sends them, on the element that has the focus and bubbling to the window; that a browser scrolls
 * at a Space and presses a real `<button>` by itself is `tests/e2e/tests/press-around-a-field.spec.ts`'s to show.
 */
import { afterEach, describe, expect, it } from 'vitest';
import { StatefulComponent } from '../core/component';
import { withPatch } from '../eq';
import { photonTheme } from '../shared/design-system.generated';
import { setPhotonTheme } from '../shared/photon-context';
import { Column, Drawing, Link, Pressable, Row, Text, TextEntry, VectorDrawing, VectorPaint, VectorShape } from '../shared/vocabulary';
import { resetPressKeys } from './press-keys';

setPhotonTheme(photonTheme);

let host: HTMLElement;

function mount(tree: unknown): HTMLElement {
  class Page extends StatefulComponent {
    build() {
      return tree as never;
    }
  }
  host = document.createElement('div');
  document.body.appendChild(host);
  new Page().mount(host);
  return host;
}

/** One key's down or up on `target`, bubbling as the browser's does. Answers whether something took it. */
function key(target: Element, type: 'keydown' | 'keyup', name: string, chord: KeyboardEventInit = {}): boolean {
  return !target.dispatchEvent(new KeyboardEvent(type, { key: name, bubbles: true, cancelable: true, ...chord }));
}

afterEach(() => {
  host.remove();
  resetPressKeys();
});

describe('Enter and Space on a pressable that yielded its element', () => {
  const row = (pressed: string[], disabled = false, role = 'button') =>
    new Pressable(new Row(8).with(new Text('Report.pdf')).with(new Link('/help', new Text('Help'))), () => pressed.push('row'), null, null, disabled, null, role);
  const yielded = () => host.querySelector('span.eq-press') as HTMLElement;

  it('presses it at Enter going down, again while it is held, and takes the key', () => {
    const pressed: string[] = [];
    mount(row(pressed));
    expect(yielded().getAttribute('role')).toBe('button');

    expect(key(yielded(), 'keydown', 'Enter')).toBe(true);
    key(yielded(), 'keydown', 'Enter', { repeat: true });
    key(yielded(), 'keyup', 'Enter');

    expect(pressed).toEqual(['row', 'row']);
  });

  it('presses it at Space coming up, once however long it is held, and scrolls no page', () => {
    const pressed: string[] = [];
    mount(row(pressed));

    expect(key(yielded(), 'keydown', ' ')).toBe(true);
    key(yielded(), 'keydown', ' ', { repeat: true });
    expect(pressed).toEqual([]);
    key(yielded(), 'keyup', ' ');

    expect(pressed).toEqual(['row']);
  });

  it('presses nothing at a Space that went down somewhere else, or came up there', () => {
    const pressed: string[] = [];
    mount(new Column(8).with(row(pressed)).with(new Pressable(new Text('Other'), () => pressed.push('other'))));
    const other = host.querySelector('button') as HTMLElement;

    key(other, 'keydown', ' ');
    key(yielded(), 'keyup', ' ');
    key(yielded(), 'keydown', ' ');
    key(other, 'keyup', ' ');
    key(yielded(), 'keyup', ' ');
    expect(pressed).toEqual([]);
    host.remove();

    mount(new Column(8).with(row(pressed)).with(row(pressed)));
    const [first, second] = Array.from(host.querySelectorAll('span.eq-pressable[role]')) as HTMLElement[];
    key(first, 'keydown', ' ');
    key(second, 'keyup', ' ');

    expect(pressed).toEqual([]);
  });

  it('leaves the keys of a control or a field inside it to them', () => {
    const pressed: string[] = [];
    mount(row(pressed));
    const link = host.querySelector('a') as HTMLElement;

    for (const name of ['Enter', ' ']) {
      expect(key(link, 'keydown', name)).toBe(false);
      key(link, 'keyup', name);
    }
    expect(pressed).toEqual([]);
    host.remove();

    mount(new Pressable(new TextEntry('', () => {}, 'City'), () => pressed.push('row')));
    const field = host.querySelector('input') as HTMLElement;
    for (const name of ['Enter', ' ']) {
      expect(key(field, 'keydown', name)).toBe(false);
      key(field, 'keyup', name);
    }
    expect(pressed).toEqual([]);
  });

  it('follows the link that is all it holds, and runs its press, or follows it alone where it has none', () => {
    for (const runs of [true, false]) {
      const heard: string[] = [];
      mount(new Pressable(new Row(8).with(new Link('/help', new Text('Help'))), (runs ? () => heard.push('close') : null) as never));
      host.addEventListener('click', (event) => heard.push((event.target as Element).localName));

      key(yielded(), 'keydown', 'Enter');

      expect(heard).toEqual(runs ? ['close', 'a'] : ['a']);

      // Shift opens the link in a window of its own, as on the link itself.
      host.addEventListener('click', (event) => heard.push(event.shiftKey ? 'a window' : 'the page'));
      yielded().dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', shiftKey: true, bubbles: true, cancelable: true }));
      expect(heard.pop()).toBe('a window');
      host.remove();
    }
  });

  it('leaves a chord, a key something took first, and any other key', () => {
    const pressed: string[] = [];
    mount(row(pressed));
    for (const chord of [{ ctrlKey: true }, { altKey: true }, { metaKey: true }]) expect(key(yielded(), 'keydown', 'Enter', chord)).toBe(false);
    expect(key(yielded(), 'keydown', 'a')).toBe(false);

    const take = (event: Event): void => event.preventDefault();
    host.addEventListener('keydown', take);
    key(yielded(), 'keydown', 'Enter');
    key(yielded(), 'keydown', ' ');
    key(yielded(), 'keyup', ' ');

    expect(pressed).toEqual([]);
  });

  it('presses no disabled one, and no item of a tree', () => {
    const pressed: string[] = [];
    mount(row(pressed, true));
    expect(yielded().getAttribute('aria-disabled')).toBe('true');
    key(yielded(), 'keydown', 'Enter');
    host.remove();

    mount(row(pressed, false, 'treeItem'));
    const item = host.querySelector('[role="treeitem"]') as HTMLElement;
    expect(key(item, 'keydown', 'Enter')).toBe(false);

    expect(pressed).toEqual([]);
  });

  it('runs the press of a pressable that lent itself to it, as a click does', () => {
    const pressed: string[] = [];
    mount(new Pressable(row(pressed), () => pressed.push('around')));
    const control = host.querySelector('[role="button"]') as HTMLElement;

    key(control, 'keydown', 'Enter');

    expect(pressed).toEqual(['row', 'around']);
  });
});

describe('Enter and Space on a shape of a drawing (#674)', () => {
  const map = (pressed: string[]) => new Drawing(new VectorDrawing(0, 0, 100, 100, [
    withPatch(new VectorShape('M0 0 L100 0 L0 100 Z', VectorPaint.solid({ r: 0, g: 0, b: 0, a: 255 })),
      { label: 'Porto', onPressed: () => pressed.push('Porto') }),
  ]), 200);

  it('presses it, scrolls no page, and leaves any other key', () => {
    const pressed: string[] = [];
    mount(map(pressed));
    const shape = host.querySelector('.eq-shape') as Element;

    expect(key(shape, 'keydown', 'Enter')).toBe(true);
    expect(key(shape, 'keydown', ' '), 'Space scrolls no page').toBe(true);
    key(shape, 'keyup', ' ');
    expect(key(shape, 'keydown', 'a')).toBe(false);

    expect(pressed).toEqual(['Porto', 'Porto']);
  });

  it('presses nothing around it', () => {
    const pressed: string[] = [];
    mount(new Pressable(map(pressed), () => pressed.push('around')));

    key(host.querySelector('.eq-shape') as Element, 'keydown', 'Enter');

    expect(pressed).toEqual(['Porto']);
  });
});
