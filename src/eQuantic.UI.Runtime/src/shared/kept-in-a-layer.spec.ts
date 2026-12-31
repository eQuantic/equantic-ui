/**
 * A component a page keeps in a field stays, and shows what it says now, when it moves in what a layer or a builder holds
 * (#3391). The position it leaves is the last frame's until the layer is shown again, and the frame being drawn asks for
 * the one it moved to.
 */
import { beforeEach, describe, expect, it } from 'vitest';
import { StatefulComponent } from '../core/component';
import type { VisualNodeValue } from './nodes';
import { Overlay } from './overlay-nodes';
import { AnimatedBuilder } from './animated-builder-node';
import { LayoutBuilder } from './layout-builder-node';
import { Anchored, Column, Text } from './vocabulary';

const node = (value: unknown): VisualNodeValue => value as VisualNodeValue;
const text = (says: string) => node(new Text(says, 'body'));
const column = (...children: unknown[]) => {
  const line = new Column(0);
  for (const child of children) line.add(child as never);
  return node(line);
};
const panel = (holds: unknown, role = 'none', says = 'anchor') =>
  node(new Anchored(text(says) as never, holds as never, 'bottomStart', null, null, true, null, false, false, role));
const nextFrame = () => new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

/** What the page keeps: the same instance in every build. */
class Kept extends StatefulComponent {
  says = 'kept';
  build() {
    return text(this.says);
  }
}

class Page extends StatefulComponent {
  moved = false;
  readonly kept = new Kept();
  constructor(private readonly draw: (kept: unknown, moved: boolean) => VisualNodeValue) {
    super();
  }
  move(says?: string) {
    this.setState(() => {
      this.moved = true;
      if (says) this.kept.says = says;
    });
  }
  again() {
    this.setState(() => {});
  }
  build() {
    return this.draw(this.kept, this.moved);
  }
}

const drawn = () => document.body.textContent;
function mounted(draw: (kept: unknown, moved: boolean) => VisualNodeValue): Page {
  const host = document.createElement('div');
  document.body.appendChild(host);
  const page = new Page(draw);
  page.mount(host);
  return page;
}

beforeEach(() => void (document.body.innerHTML = ''));

/** What it holds changes shape around the component. */
const within = (kept: unknown, moved: boolean) => (moved ? column(text('new '), kept) : column(kept));

const HOLDERS: Record<string, (holds: VisualNodeValue) => VisualNodeValue> = {
  'a panel': (holds) => panel(holds),
  'a dialog panel': (holds) => panel(holds, 'dialog'),
  'a menu panel': (holds) => panel(holds, 'menu'),
  'a listbox panel': (holds) => panel(holds, 'listbox'),
  'an overlay': (holds) => column(text('anchor'), new Overlay(holds as never)),
  'a layout builder': (holds) => column(text('anchor'), new LayoutBuilder((() => holds) as never)),
  'an animated builder': (holds) => column(text('anchor'), new AnimatedBuilder(1, (() => holds) as never)),
};

describe('a component that moves in what a layer or a builder holds', () => {
  for (const [name, hold] of Object.entries(HOLDERS)) {
    it(`stays in ${name}`, async () => {
      const page = mounted((kept, moved) => hold(within(kept, moved)));
      // A layout builder draws once it is measured, a frame after the page.
      await nextFrame();
      expect(drawn()).toBe('anchorkept');
      page.move();
      await nextFrame();
      expect(drawn()).toBe('anchornew kept');
      page.again();
      await nextFrame();
      expect(drawn()).toBe('anchornew kept');
    });

    it(`shows what it says now in ${name}`, async () => {
      const page = mounted((kept, moved) => hold(within(kept, moved)));
      await nextFrame();
      page.move('changed');
      await nextFrame();
      expect(drawn()).toBe('anchornew changed');
    });
  }
});

// From the page into a panel after it, and from a panel to the page after it, were right before the index left the layers
// out, and stay so.
describe('a component that moves between a page and its layers', () => {
  const PLACES: Record<string, (kept: unknown, moved: boolean) => VisualNodeValue> = {
    'from the page into a panel after it': (kept, moved) =>
      column(moved ? text('gone ') : kept, panel(moved ? column(kept) : column(text('empty')), 'menu')),
    'from a panel to the page before it': (kept, moved) =>
      column(moved ? kept : text('gone '), panel(moved ? column(text('empty')) : column(kept), 'menu')),
    'from a panel to the page after it': (kept, moved) =>
      column(panel(moved ? column(text('empty')) : column(kept), 'menu'), moved ? kept : text('gone ')),
    'from a panel to the next one': (kept, moved) =>
      column(panel(column(moved ? text('one') : kept), 'menu'), panel(column(moved ? kept : text('two')), 'menu')),
    'from a panel to the one before': (kept, moved) =>
      column(panel(column(moved ? kept : text('one')), 'menu'), panel(column(moved ? text('two') : kept), 'menu')),
  };
  for (const [name, draw] of Object.entries(PLACES))
    it(name, async () => {
      const page = mounted(draw);
      expect(drawn()!.split('kept').length).toBe(2);
      page.move('changed');
      await nextFrame();
      expect(drawn()).not.toContain('kept');
      expect(drawn()!.split('changed').length).toBe(2);
    });
});
