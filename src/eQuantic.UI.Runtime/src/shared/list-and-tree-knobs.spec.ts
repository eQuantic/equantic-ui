import { describe, expect, it } from 'vitest';
import { TreeNode } from './components/TreeNode';
import { UI$listDetail } from './components/UI$listDetail';
import { UI$listItem } from './components/UI$listItem';
import { UI$listView } from './components/UI$listView';
import { UI$navigable } from './components/UI$navigable';
import { UI$tableViewCell } from './components/UI$tableViewCell';
import { UI$treeView } from './components/UI$treeView';
import { MotionSpec } from './primitive-values';
import { SizeValue } from './value-types';
import { Text } from './vocabulary';

// Every knob of a list's row, a list built on demand, a list-detail, a table's cell, a tree and a navigable composite
// is a constructor parameter the factory mirrors, in the C# order (#2145). The transpiled factory hands them on by
// position to the twin, so a twin whose parameters stood in another order would set one knob from another's value: each
// knob here gets a value no other one has, and each is read back, with the defaults the C# constructor gives when none
// is passed. The node's key comes after them all (#2500).
describe('the lists and the trees take every knob through their factory', () => {
  const child = new Text('x');

  it('a list item takes its knobs in the C# order', () => {
    const subtitle = new Text('subtitle');
    const leading = new Text('leading');
    const trailing = new Text('trailing');
    const pressed = () => {};
    const item = UI$listItem(child, subtitle, pressed, null, leading, trailing, 56, 2, true, false, 'wifi');

    expect(item.title).toBe(child);
    expect(item.subtitle).toBe(subtitle);
    expect(item.onPressed).toBe(pressed);
    expect(item.leading).toBe(leading);
    expect(item.trailing).toBe(trailing);
    expect([item.leadingWidth, item.subtitleLines]).toEqual([56, 2]);
    expect([item.selected, item.disabled]).toEqual([true, false]);
    expect(item.key).toBe('wifi');

    const plain = UI$listItem(child);
    expect([plain.leading, plain.trailing]).toEqual([null, null]);
    expect([plain.leadingWidth, plain.subtitleLines]).toEqual([24, 1]);
    expect([plain.selected, plain.disabled]).toEqual([false, false]);
  });

  it('a list view takes its size and its overscan', () => {
    const list = UI$listView(100, 48, () => child, SizeValue.fixed(320), SizeValue.fixed(640), 5, 'rows');

    expect(list.width).toEqual(SizeValue.fixed(320));
    expect(list.height).toEqual(SizeValue.fixed(640));
    expect(list.overscan).toBe(5);
    expect(list.key).toBe('rows');
    expect(UI$listView(100, 48, () => child).overscan).toBe(3);
  });

  it('a list-detail takes its knobs in the C# order', () => {
    const list = () => new Text('list');
    const detail = () => new Text('detail');
    const back = () => {};
    const listTitle = () => new Text('Inbox');
    const title = () => new Text('Message');
    const panes = UI$listDetail(list, detail, back, listTitle, title, null, child, 280, 1024, 2, 'mail');

    expect(panes.list).toBe(list);
    expect(panes.detail).toBe(detail);
    expect(panes.onBack).toBe(back);
    expect(panes.listTitle).toBe(listTitle);
    expect(panes.title).toBe(title);
    expect(panes.placeholder).toBe(child);
    expect(panes.headingLevel).toBe(2);
    expect([panes.listWidth, panes.twoPaneFrom]).toEqual([280, 1024]);
    expect(panes.key).toBe('mail');

    const plain = UI$listDetail(list);
    expect(plain.placeholder).toBeNull();
    expect([plain.listWidth, plain.twoPaneFrom]).toEqual([360, 840]);
  });

  it('a table cell takes its knobs in the C# order, and keeps the key of its place', () => {
    const glide = new MotionSpec(200, { x1: 0.2, y1: 0, x2: 0, y2: 1 });
    const mark = UI$tableViewCell(4, 2, child, true, 3, 5, 'rowHeader', true, false, glide, 'cursor');

    expect([mark.row, mark.column, mark.mark]).toEqual([4, 2, true]);
    expect([mark.rows, mark.columns]).toEqual([3, 5]);
    expect(mark.role).toBe('rowHeader');
    expect([mark.selected, mark.current]).toEqual([true, false]);
    expect(mark.glide).toBe(glide);
    expect(mark.key).toBe('cursor');

    const plain = UI$tableViewCell(4, 2, child);
    expect([plain.rows, plain.columns, plain.role]).toEqual([1, 1, 'cell']);
    expect([plain.selected, plain.current, plain.glide]).toEqual([false, false, null]);
    expect(plain.key).toBe('4:2');
  });

  it('a navigable composite takes its knobs in the C# order', () => {
    const move = () => {};
    const search = (_text: string) => {};
    const composite = UI$navigable(move, [child], 'Files', 'tree', true, [1, 0], search, 'files');

    expect(composite.onMove).toBe(move);
    expect(composite.rows).toEqual([child]);
    expect([composite.label, composite.role, composite.hasHeaderRow]).toEqual(['Files', 'tree', true]);
    expect(composite.activeCell).toEqual([1, 0]);
    expect(composite.onTextSearch).toBe(search);
    expect(composite.key).toBe('files');

    const plain = UI$navigable(move, [child]);
    expect([plain.label, plain.role, plain.hasHeaderRow]).toEqual(['', 'grid', false]);
    expect([plain.activeCell, plain.onTextSearch]).toEqual([null, null]);
  });

  it('a tree takes its knobs in the C# order', () => {
    const roots = [new TreeNode('src', 'src')];
    const names = [
      'onPressed',
      'loadChildren',
      'onToggled',
      'rowBuilder',
      'onRenamed',
      'onCreated',
      'menuBuilder',
      'onMenuSelect',
      'onMoved',
      'canMove',
    ] as const;
    // A function of its own for each callback, so two handed on in each other's place are seen.
    const calls = Object.fromEntries(names.map((name) => [name, () => name])) as Record<
      (typeof names)[number],
      () => never
    >;
    const tree = UI$treeView(
      roots,
      'src/App.cs',
      calls.onPressed,
      null,
      calls.loadChildren,
      calls.onToggled,
      ['src'],
      ['src', 'src/App.cs'],
      'Files',
      SizeValue.fixed(400),
      calls.rowBuilder,
      calls.onRenamed,
      calls.onCreated,
      null,
      null,
      ['docs'],
      calls.menuBuilder,
      calls.onMenuSelect,
      calls.onMoved,
      calls.canMove,
      SizeValue.fixed(240),
      'files',
    );

    for (const name of names) expect(tree[name], name).toBe(calls[name]);
    expect(tree.roots).toBe(roots);
    expect(tree.selectedKey).toBe('src/App.cs');
    expect(tree.expandedKeys).toEqual(['src']);
    expect(tree.revealPath).toEqual(['src', 'src/App.cs']);
    expect(tree.busyKeys).toEqual(['docs']);
    expect(tree.label).toBe('Files');
    expect(tree.height).toEqual(SizeValue.fixed(400));
    expect(tree.width).toEqual(SizeValue.fixed(240));
    expect(tree.key).toBe('files');

    const plain = UI$treeView(roots);
    expect(plain.width).toEqual(SizeValue.fill);
    expect([plain.height, plain.expandedKeys, plain.edit, plain.reload]).toEqual([null, null, null, null]);
    expect(plain.label).toBe('');
  });
});
