/** Wave-2 transpiled components: real eqc output executing against the runtime. */

import { effectiveStyle } from './style-atomizer';
import { describe, expect, it } from 'vitest';
import { Checkbox } from './components/Checkbox';
import { Icon, IconGlyph, VisualNode } from './vocabulary';
import { IconButton } from './components/IconButton';
import { List } from './components/List';
import { ListItem } from './components/ListItem';
import { Switch } from './components/Switch';
import { Tabs } from './components/Tabs';

describe('wave-2 transpiled components (real eqc output)', () => {
  it('Checkbox toggles through the row-level pressable', () => {
    let changed = false;
    const node = new Checkbox(
      false,
      () => {
        changed = true;
      },
      VisualNode.fromString('Agree'),
    ).render();
    expect(node.tag).toBe('button');
    (node.events.click as () => void)();
    expect(changed).toBe(true);
  });

  it('Switch anchors the thumb by state (on=end, off=start)', () => {
    const on = new Switch(true, () => {}).render();
    expect(effectiveStyle(on.children[0].children[1])).toContain('inset-inline-end: 3px');
    const off = new Switch(false, () => {}).render();
    expect(effectiveStyle(off.children[0].children[1])).toContain('inset-inline-start: 3px');
  });

  it('IconButton fires and renders the 40dp default', () => {
    let fired = false;
    const node = new IconButton(new Icon(IconGlyph.fromIcons('search')), 'Search', 'standard', 'medium', () => {
      fired = true;
    }).render();
    expect(effectiveStyle(node.children[0])).toContain('width: 40px');
    (node.events.click as () => void)();
    expect(fired).toBe(true);
  });

  it('List owns its dividers between items', () => {
    const node = new List([new ListItem(VisualNode.fromString('A')), new ListItem(VisualNode.fromString('B'))]).render();
    expect(node.children).toHaveLength(3);
  });

  it('Tabs selects through the cell pressable', () => {
    let picked = -1;
    const node = new Tabs(['One', 'Two'], 0, (i: number) => {
      picked = i;
    }).render();
    // The strip wraps in an Adjustable host (role=tablist); the row of cells sits inside it.
    expect(node.attributes['role']).toBe('tablist');
    const secondCell = node.children[0].children[1].children[0];
    (secondCell.events.click as () => void)();
    expect(picked).toBe(1);
  });

  it('Tabs arrows move the selection and wrap at the ends', () => {
    let picked = -1;
    const node = new Tabs(['One', 'Two', 'Three'], 2, (i: number) => {
      picked = i;
    }).render();
    const press = (key: string) =>
      (node.events.keydown as (e: unknown) => void)({ key, preventDefault: () => {} });
    press('ArrowRight');
    expect(picked).toBe(0); // wraps off the last tab, like the native radio group twin
    press('ArrowLeft');
    expect(picked).toBe(1);
  });
});
