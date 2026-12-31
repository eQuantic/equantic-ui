import { describe, expect, it } from 'vitest';
import { SpreadsheetsUI$spreadsheet } from './components/SpreadsheetsUI$spreadsheet';
import { UI$cameraPreview } from './components/UI$cameraPreview';
import { UI$canvas } from './components/UI$canvas';
import { UI$contextMenu } from './components/UI$contextMenu';
import { UI$contextTarget } from './components/UI$contextTarget';
import { UI$dragItem } from './components/UI$dragItem';
import { UI$dropTarget } from './components/UI$dropTarget';
import { UI$dropZone } from './components/UI$dropZone';
import { UI$excludeSemantics } from './components/UI$excludeSemantics';
import { UI$group } from './components/UI$group';
import { UI$listener } from './components/UI$listener';
import { UI$liveRegion } from './components/UI$liveRegion';
import { UI$menu } from './components/UI$menu';
import { UI$progress } from './components/UI$progress';
import { UI$progressBar } from './components/UI$progressBar';
import { UI$radioGroup } from './components/UI$radioGroup';
import { UI$rawGestureDetector } from './components/UI$rawGestureDetector';
import { UI$semantics } from './components/UI$semantics';
import { UI$slider } from './components/UI$slider';
import { UI$sortable } from './components/UI$sortable';
import { UI$sortableItem } from './components/UI$sortableItem';
import { UI$switch } from './components/UI$switch';
import { UI$tableView } from './components/UI$tableView';
import { UI$tableViewport } from './components/UI$tableViewport';
import { UI$textInput } from './components/UI$textInput';
import { MaskFormatter } from './components/MaskFormatter';
import { SheetController } from './components/SheetController';
import { TableScroll } from './components/TableScroll';
import { UniformTableSpans } from './components/UniformTableSpans';
import { CornerRadii, Size, SizeValue, Space, TableRange } from './value-types';
import { RangeValue, Text } from './vocabulary';

// Every knob the factories of these types set after `new` is a constructor parameter they mirror now, in the C# order
// (#2350). The transpiled factory hands them on by position to the twin, so a twin whose parameters stood in another
// order would set one knob from another's value: each knob here gets a value no other one has, and each is read back,
// with the defaults the C# constructor gives when none is passed. The node's key comes after them all (#2500).
describe('the knobs that were factory tails', () => {
  const child = new Text('x');

  /** A callback no other knob holds. */
  const hears = () => () => {};

  it('a canvas takes its handlers and its label in the C# order', () => {
    const [down, move, up, leave, cancel] = [hears(), hears(), hears(), hears(), hears()];
    const canvas = UI$canvas(
      () => {},
      SizeValue.fixed(96),
      SizeValue.fixed(48),
      down,
      move,
      up,
      leave,
      cancel,
      'Chart',
      'plot',
    );

    expect([canvas.width, canvas.height]).toEqual([SizeValue.fixed(96), SizeValue.fixed(48)]);
    expect([canvas.onPointerDown, canvas.onPointerMove, canvas.onPointerUp]).toEqual([
      down,
      move,
      up,
    ]);
    expect(canvas.onPointerDown).toBe(down);
    expect(canvas.onPointerMove).toBe(move);
    expect(canvas.onPointerUp).toBe(up);
    expect(canvas.onPointerLeave).toBe(leave);
    expect(canvas.onPointerCancel).toBe(cancel);
    expect([canvas.label, canvas.key]).toEqual(['Chart', 'plot']);

    const plain = UI$canvas(() => {});
    expect([plain.width, plain.height]).toEqual([SizeValue.fill, SizeValue.fill]);
    expect([plain.onPointerDown, plain.onPointerMove, plain.onPointerUp]).toEqual([
      null,
      null,
      null,
    ]);
    expect([plain.onPointerLeave, plain.onPointerCancel, plain.label]).toEqual([null, null, null]);
  });

  it('a camera preview takes its corners and its name', () => {
    const radius = new CornerRadii(8);
    const preview = UI$cameraPreview(null, 320, 240, radius, 'Front camera', 'camera');
    expect(preview.cornerRadius).toBe(radius);
    expect([preview.label, preview.key]).toEqual(['Front camera', 'camera']);

    const plain = UI$cameraPreview(null, 320, 240);
    expect(plain.cornerRadius.isZero).toBe(true);
    expect(plain.label).toBe('');
  });

  it('the announced nodes take what they say', () => {
    const value = new RangeValue(3, 0, 7);
    const progress = UI$progress(child, 'Uploading', value, '3 of 7 files', 'upload');
    expect(progress.value).toBe(value);
    expect([progress.label, progress.valueText, progress.key]).toEqual([
      'Uploading',
      '3 of 7 files',
      'upload',
    ]);
    expect([
      UI$progress(child).label,
      UI$progress(child).value,
      UI$progress(child).valueText,
    ]).toEqual(['', null, null]);

    const region = UI$liveRegion(child, 'assertive', 'Upload status', 'status');
    expect([region.urgency, region.label, region.key]).toEqual([
      'assertive',
      'Upload status',
      'status',
    ]);
    expect([UI$liveRegion(child).urgency, UI$liveRegion(child).label]).toEqual(['polite', '']);

    expect([UI$group(child, 'Totals', 'g').label, UI$group(child, 'Totals', 'g').key]).toEqual([
      'Totals',
      'g',
    ]);
    expect(UI$group(child).label).toBe('');
    expect([UI$semantics(child, 'Save', 's').label, UI$semantics(child, 'Save', 's').key]).toEqual([
      'Save',
      's',
    ]);
    expect(UI$semantics(child).label).toBe('');
    expect([
      UI$excludeSemantics(child, false, 'e').excluding,
      UI$excludeSemantics(child, false, 'e').key,
    ]).toEqual([false, 'e']);
    expect(UI$excludeSemantics(child).excluding).toBe(true);
  });

  it('a table viewport takes its knobs in the C# order', () => {
    const [scrolled, resized] = [hears(), hears()];
    const viewport = UI$tableViewport(
      new UniformTableSpans(10, 20),
      new UniformTableSpans(4, 80),
      new TableScroll(),
      2,
      1,
      SizeValue.fixed(320),
      SizeValue.fixed(240),
      null,
      scrolled,
      resized,
      'Ledger',
      false,
      'grid',
      'ledger',
    );

    expect([viewport.pinnedRows, viewport.pinnedColumns]).toEqual([2, 1]);
    expect([viewport.width, viewport.height]).toEqual([SizeValue.fixed(320), SizeValue.fixed(240)]);
    expect(viewport.onScrolled).toBe(scrolled);
    expect(viewport.onViewportChanged).toBe(resized);
    expect([viewport.label, viewport.canRequestFocus, viewport.role, viewport.key]).toEqual([
      'Ledger',
      false,
      'grid',
      'ledger',
    ]);

    const plain = UI$tableViewport(
      new UniformTableSpans(10, 20),
      new UniformTableSpans(4, 80),
      new TableScroll(),
    );
    expect([plain.pinnedRows, plain.pinnedColumns]).toEqual([0, 0]);
    expect([plain.width, plain.height]).toEqual([SizeValue.hug, SizeValue.hug]);
    expect([plain.request, plain.onScrolled, plain.onViewportChanged, plain.label]).toEqual([
      null,
      null,
      null,
      null,
    ]);
    expect([plain.canRequestFocus, plain.role]).toEqual([true, 'group']);
  });

  it('a table view takes its knobs in the C# order', () => {
    const [scrolled, resized] = [hears(), hears()];
    const scroll = new TableScroll();
    const role = () => 'cell' as const;
    const selected = () => true;
    const table = UI$tableView(
      new UniformTableSpans(10, 20),
      new UniformTableSpans(4, 80),
      () => child,
      2,
      1,
      5,
      SizeValue.fixed(320),
      SizeValue.fixed(240),
      null,
      null,
      scrolled,
      resized,
      'Ledger',
      false,
      scroll,
      'grid',
      role,
      selected,
      new TableRange(3, 2),
      'ledger',
    );

    expect([table.pinnedRows, table.pinnedColumns, table.overscan]).toEqual([2, 1, 5]);
    expect([table.width, table.height]).toEqual([SizeValue.fixed(320), SizeValue.fixed(240)]);
    expect(table.onScrolled).toBe(scrolled);
    expect(table.onViewportChanged).toBe(resized);
    expect([table.label, table.canRequestFocus, table.role, table.key]).toEqual([
      'Ledger',
      false,
      'grid',
      'ledger',
    ]);
    expect(table.scroll).toBe(scroll);
    expect(table.cellRole).toBe(role);
    expect(table.selected).toBe(selected);
    expect(table.current).toEqual(new TableRange(3, 2));

    const plain = UI$tableView(
      new UniformTableSpans(10, 20),
      new UniformTableSpans(4, 80),
      () => child,
    );
    expect([plain.pinnedRows, plain.pinnedColumns, plain.overscan]).toEqual([0, 0, 3]);
    expect([plain.canRequestFocus, plain.role]).toEqual([true, 'group']);
    expect([plain.scroll, plain.current, plain.label]).toEqual([null, null, null]);
  });

  it('a sorted list and its items take their knobs in the C# order', () => {
    const [dropped, hovered] = [hears(), hears()];
    const accepts = () => true;
    const list = UI$sortable(
      child,
      'todo',
      dropped,
      null,
      null,
      'board',
      'horizontal',
      true,
      hovered,
      accepts,
      false,
      'To do',
      Space.from(16),
      'list',
    );
    expect([list.group, list.axis, list.nests, list.enabled]).toEqual([
      'board',
      'horizontal',
      true,
      false,
    ]);
    expect(list.onHovered).toBe(hovered);
    expect(list.accepts).toBe(accepts);
    expect([list.label, list.indent, list.key]).toEqual(['To do', Space.from(16), 'list']);

    const plain = UI$sortable(child, 'todo', dropped);
    expect([plain.group, plain.axis, plain.nests, plain.enabled]).toEqual([
      '',
      'vertical',
      false,
      true,
    ]);
    expect([plain.onHovered, plain.accepts, plain.label, plain.indent]).toEqual([
      null,
      null,
      '',
      Space.from(0),
    ]);

    const item = UI$sortableItem(child, 'a', false, 'Milk', 2, 'row');
    expect([item.enabled, item.name, item.depth, item.key]).toEqual([false, 'Milk', 2, 'row']);
    expect([
      UI$sortableItem(child, 'a').enabled,
      UI$sortableItem(child, 'a').name,
      UI$sortableItem(child, 'a').depth,
    ]).toEqual([true, '', 0]);
  });

  it('a drop zone, its items and a drop target take their knobs in the C# order', () => {
    const [dropped, hovered, over] = [hears(), hears(), hears()];
    const accepts = () => true;
    const describes = () => '10:00';
    const step = new Size(0, 24);
    const zone = UI$dropZone(
      child,
      'mon',
      dropped,
      null,
      'week',
      step,
      hovered,
      accepts,
      describes,
      false,
      'Monday',
      'zone',
    );
    expect(zone.step).toBe(step);
    expect(zone.onHovered).toBe(hovered);
    expect(zone.accepts).toBe(accepts);
    expect(zone.describes).toBe(describes);
    expect([zone.group, zone.enabled, zone.label, zone.key]).toEqual([
      'week',
      false,
      'Monday',
      'zone',
    ]);

    const plain = UI$dropZone(child, 'mon', dropped);
    expect([plain.group, plain.enabled, plain.label]).toEqual(['', true, '']);
    expect([plain.step.width, plain.step.height]).toEqual([0, 0]);
    expect([plain.onHovered, plain.accepts, plain.describes]).toEqual([null, null, null]);

    const item = UI$dragItem(child, 'a', false, 'Lunch', 'card');
    expect([item.enabled, item.name, item.key]).toEqual([false, 'Lunch', 'card']);
    expect([UI$dragItem(child, 'a').enabled, UI$dragItem(child, 'a').name]).toEqual([true, '']);

    const target = UI$dropTarget(child, dropped, over, false, 'files');
    expect(target.onDropped).toBe(dropped);
    expect(target.onDragOverChanged).toBe(over);
    expect([target.enabled, target.key]).toEqual([false, 'files']);
    expect([
      UI$dropTarget(child, dropped).onDragOverChanged,
      UI$dropTarget(child, dropped).enabled,
    ]).toEqual([null, true]);

    expect([
      UI$contextTarget(child, dropped, false, 'c').enabled,
      UI$contextTarget(child, dropped, false, 'c').key,
    ]).toEqual([false, 'c']);
    expect(UI$contextTarget(child, dropped).enabled).toBe(true);
  });

  it('a listener and a gesture detector take their knobs in the C# order', () => {
    const [down, move, up, cancel, hover, scroll, began, went, ended] = [
      hears(),
      hears(),
      hears(),
      hears(),
      hears(),
      hears(),
      hears(),
      hears(),
      hears(),
    ];
    const listener = UI$listener(
      child,
      down,
      move,
      up,
      cancel,
      hover,
      scroll,
      began,
      went,
      ended,
      'opaque',
      true,
      'heard',
    );
    expect(listener.onPointerDown).toBe(down);
    expect(listener.onPointerMove).toBe(move);
    expect(listener.onPointerUp).toBe(up);
    expect(listener.onPointerCancel).toBe(cancel);
    expect(listener.onPointerHover).toBe(hover);
    expect(listener.onPointerScroll).toBe(scroll);
    expect(listener.onPointerPanZoomStart).toBe(began);
    expect(listener.onPointerPanZoomUpdate).toBe(went);
    expect(listener.onPointerPanZoomEnd).toBe(ended);
    expect([listener.behavior, listener.holdsPointer, listener.key]).toEqual([
      'opaque',
      true,
      'heard',
    ]);
    expect([UI$listener(child).behavior, UI$listener(child).holdsPointer]).toEqual([
      'deferToChild',
      false,
    ]);

    expect([
      UI$rawGestureDetector(child, [], 'translucent', 'r').behavior,
      UI$rawGestureDetector(child, [], 'translucent', 'r').key,
    ]).toEqual(['translucent', 'r']);
    expect(UI$rawGestureDetector(child, []).behavior).toBe('deferToChild');
  });

  it('the menus take where they open and whether they do', () => {
    const menu = UI$menu(child, [], null, null, null, 'topEnd', 'menu');
    expect([menu.placement, menu.key]).toEqual(['topEnd', 'menu']);
    expect(UI$menu(child, []).placement).toBe('bottomStart');

    const context = UI$contextMenu(child, [], null, null, null, false, 'context');
    expect([context.enabled, context.key]).toEqual([false, 'context']);
    expect(UI$contextMenu(child, []).enabled).toBe(true);
  });

  it('the controls take their knobs in the C# order', () => {
    const group = UI$radioGroup([], 0, null, null, null, null, true, 'radio');
    expect([group.disabled, group.key]).toEqual([true, 'radio']);
    expect(UI$radioGroup([], 0).disabled).toBe(false);

    const toggle = UI$switch(true, null, null, 'Wi-Fi', true, 'wifi');
    expect([toggle.label, toggle.disabled, toggle.key]).toEqual(['Wi-Fi', true, 'wifi']);
    expect([UI$switch(true).label, UI$switch(true).disabled]).toEqual([null, false]);

    const slider = UI$slider(40, null, null, 10, 90, 5, 'Limit', 'R$ 40', true, 'success', 'limit');
    expect([slider.min, slider.max, slider.step]).toEqual([10, 90, 5]);
    expect([slider.label, slider.valueText, slider.disabled, slider.variant, slider.key]).toEqual([
      'Limit',
      'R$ 40',
      true,
      'success',
      'limit',
    ]);
    const plain = UI$slider(0.5);
    expect([
      plain.min,
      plain.max,
      plain.step,
      plain.label,
      plain.valueText,
      plain.disabled,
      plain.variant,
    ]).toEqual([0, 1, 0, '', null, false, 'primary']);

    const bar = UI$progressBar(0.4, 'success', null, 'Storage used', '3 of 7 files', true, 'bar');
    expect([bar.label, bar.valueText, bar.prominent, bar.key]).toEqual([
      'Storage used',
      '3 of 7 files',
      true,
      'bar',
    ]);
    expect([
      UI$progressBar().label,
      UI$progressBar().valueText,
      UI$progressBar().prominent,
    ]).toEqual(['', null, false]);
  });

  it('a text input takes whether its title is left out, after its formatter', () => {
    const formatter = new MaskFormatter('000');
    const field = UI$textInput(
      '7',
      null,
      child,
      null,
      null,
      null,
      null,
      'large',
      null,
      'text',
      null,
      null,
      null,
      'Code',
      false,
      false,
      false,
      null,
      formatter,
      1,
      true,
      'code',
    );
    expect(field.formatter).toBe(formatter);
    expect([field.semanticLabel, field.titleHidden, field.key]).toEqual(['Code', true, 'code']);
    expect(UI$textInput('7').titleHidden).toBe(false);
  });

  it('a spreadsheet takes its size and its overscan after its controller', () => {
    const sheet = new SheetController(8, 4);
    const grid = SpreadsheetsUI$spreadsheet(sheet, SizeValue.fixed(480), SizeValue.fixed(240), 7, 'ledger');
    expect(grid.controller).toBe(sheet);
    expect([grid.width, grid.height]).toEqual([SizeValue.fixed(480), SizeValue.fixed(240)]);
    expect([grid.overscan, grid.key]).toEqual([7, 'ledger']);
    expect(SpreadsheetsUI$spreadsheet(sheet).overscan).toBe(3);
  });
});
