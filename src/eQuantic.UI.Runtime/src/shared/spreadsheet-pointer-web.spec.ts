/**
 * The spreadsheet's pointer on the web, with real events through the DOM: a sheet surface around the
 * table viewport the spreadsheet composes, the surface taking a mouse's press with its capture and a
 * finger's as a candidate the table may take as a pan, the table's scrollbar keeping its own press,
 * and the pointer resting on the fill handle drawn as the engine answers. The C# twin of every move is
 * SpreadsheetViewportTests on Photon.
 */

import { beforeEach, describe, expect, it } from 'vitest';
import { lowerVisualNode, type LoweringContext } from './lowering';
import { photonTheme } from './design-system.generated';
import { commitTableViewports } from './table-viewports';
import { TableScroll } from './components/TableScroll';
import { LeadingSpans } from './components/LeadingSpans';
import { SheetController } from './components/SheetController';
import { SheetGrid } from './components/SheetGrid';
import { CellRef } from './components/CellRef';
import { CodePosition } from './components/CodePosition';
import { CodeRange } from './components/CodeRange';
import { SheetRange } from './components/SheetRange';
import { Text } from './vocabulary';
import { SheetSurface } from './sheet-surface-node';
import { TableViewCell, TableViewport } from './table-nodes';
import { Spreadsheet } from './components/Spreadsheet';
import { FormulaBar } from './components/FormulaBar';
import { $eq } from './runtime-exports';
import { SizeValue } from './value-types';
import { UNMEASURED_MARK } from '../dom/reconciler';
import fixture from './component-parity.fixture.json';
import type { HtmlNode } from '../core/types';
import type { ISheetCalculator } from './components/ISheetCalculator';
import { TestFormulaCalculator } from './test-formula-assist';
import { settledUnder } from '../utils/test-reduced-motion';

const context = { textPrimary: photonTheme.textPrimary } as LoweringContext;
const HEADER_WIDTH = 44;
const HEADER_HEIGHT = 26;

/** The lowered tree as DOM, as the reconciler writes it: attributes, children and the events. */
function toDom(node: HtmlNode | string): Node {
  if (typeof node === 'string') return document.createTextNode(node);
  const element = document.createElement(node.tag);
  for (const [name, value] of Object.entries(node.attributes ?? {})) element.setAttribute(name, String(value));
  for (const [name, handler] of Object.entries((node as { events?: Record<string, EventListener> }).events ?? {}))
    element.addEventListener(name, handler);
  for (const child of (node.children ?? []) as (HtmlNode | string)[]) {
    if (child === null || child === undefined) continue;
    if (typeof child === 'string' || 'tag' in child) element.appendChild(toDom(child));
  }
  return element;
}

interface Built {
  sheet: SheetController;
  scroll: TableScroll;
  surface: HTMLElement;
  view: HTMLElement;
}

/** What the spreadsheet composes: its engine handed the scroll the table keeps, the headers pinned, and the calculator
 * its cells are read by, when one is handed. */
function build(calculator: ISheetCalculator | null = null): Built {
  const sheet = new SheetController(400, 8, calculator);
  const scroll = new TableScroll();
  sheet.grid = new SheetGrid(scroll, HEADER_WIDTH, HEADER_HEIGHT);
  const table = new TableViewport(
    new LeadingSpans(sheet.document.rowSpans, HEADER_HEIGHT),
    new LeadingSpans(sheet.document.columnSpans, HEADER_WIDTH),
    scroll,
    1,
    1,
    undefined,
    undefined,
    null,
    null,
    null,
    null,
    false,
  );
  for (let row = 0; row < 24; row++)
    for (let column = 0; column < 9; column++) table.add(new TableViewCell(row, column, new Text(`${row}:${column}`)));
  const lowered = lowerVisualNode(new SheetSurface(table, sheet) as never, context);
  const surface = toDom(lowered) as HTMLElement;
  surface.focus = () => {};
  const view = surface.querySelector('[data-eq-table]') as HTMLElement;
  Object.defineProperty(view, 'clientWidth', { value: 900, configurable: true });
  Object.defineProperty(view, 'clientHeight', { value: 600, configurable: true });
  document.body.appendChild(surface);
  commitTableViewports();
  return { sheet, scroll, surface, view };
}

/** A cell's middle, in the surface's own coordinates (happy-dom's boxes stand at the page's corner). */
const middle = (row: number, col: number) => ({ x: HEADER_WIDTH + col * 96 + 48, y: HEADER_HEIGHT + row * 28 + 14 });

function pointer(on: Element, type: string, at: { x: number; y: number }, init: PointerEventInit = {}): PointerEvent {
  const event = new PointerEvent(type, {
    bubbles: true, cancelable: true, clientX: at.x, clientY: at.y, pointerId: 3, pointerType: 'mouse', ...init,
  });
  on.dispatchEvent(event);
  return event;
}

/** A mouse's press as a browser sends it: the pointerdown, then the mousedown with the click count. */
function mousePress(on: Element, at: { x: number; y: number }, detail = 1): void {
  pointer(on, 'pointerdown', at, { buttons: 1 });
  on.dispatchEvent(new MouseEvent('mousedown', { bubbles: true, cancelable: true, clientX: at.x, clientY: at.y, detail }));
}

/** The element a point lands on: the body's cell at the table's indices, which is what a browser hits. */
const cellElement = (view: HTMLElement) => view.children[0].firstElementChild!.firstElementChild as HTMLElement;

describe('the spreadsheet pointer on the web', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
    settledUnder(true);
  });

  it('selects the cell a press lands on, in a sheet drawn at another size', () => {
    const { sheet, surface, view } = build();
    surface.getBoundingClientRect = () => new DOMRect(100, 40, 450, 300);
    Object.defineProperty(surface, 'offsetWidth', { value: 900 });
    const at = middle(2, 3);
    mousePress(cellElement(view), { x: 100 + at.x / 2, y: 40 + at.y / 2 });
    expect(sheet.activeCell).toEqual(new CellRef(2, 3));
  });

  it("selects a range with a mouse's drag, captured until it lifts", () => {
    const { sheet, view } = build();
    const on = cellElement(view);

    mousePress(on, middle(1, 1));
    pointer(on, 'pointermove', middle(3, 3), { buttons: 1 });
    pointer(on, 'pointerup', middle(3, 3));

    expect(sheet.selection).toEqual(new SheetRange(new CellRef(1, 1), new CellRef(3, 3)));
  });

  /** The help is the spec's own (test-formula-assist.ts): this proves the press reaches the controller, whose Point
   * mode the formula package's real help drives the same way (FormulaEntryAssistConformanceTests, #989). */
  it('writes the cell a press points at while a formula is typed, and the drag the range it covers', () => {
    const { sheet, view } = build(new TestFormulaCalculator());
    sheet.selection = new SheetRange(new CellRef(4, 3));
    for (const typed of '=1+') sheet.handleText(typed);
    const on = cellElement(view);

    mousePress(on, middle(2, 1));
    pointer(on, 'pointerup', middle(2, 1));

    expect(sheet.entry.document.text).toBe('=1+B3');
    expect(sheet.editing, 'a press while pointing commits nothing').toBe(true);
    expect(sheet.editMode).toBe('point');
    expect(sheet.activeCell, 'the edited cell stays the active one').toEqual(new CellRef(4, 3));

    sheet.handleText('+');
    mousePress(on, middle(1, 1));
    pointer(on, 'pointermove', middle(3, 1), { buttons: 1 });
    pointer(on, 'pointerup', middle(3, 1));

    expect(sheet.entry.document.text).toBe('=1+B3+B2:B4');
    expect(sheet.pointed).toEqual(new SheetRange(new CellRef(1, 1), new CellRef(3, 1)));
  });

  /** The press moves the keyboard from the bar's textarea to the grid's before the controller hears it, and the bar's
   * blur used to close the entry's hint: the press that points into the call being written keeps it (#989). The entry
   * is the bar's, so the controller asks for the keyboard back and the bar's node is given it (#1900). */
  it("keeps the hint of a call when a press from the formula bar points a reference into it", async () => {
    const { sheet, view } = build(new TestFormulaCalculator());
    const bar = document.createElement('div');
    document.body.appendChild(bar);
    new FormulaBar(sheet).mount(bar);
    sheet.entry.signatureHelp.delay = $eq.time.timeSpan.zero;
    sheet.selection = new SheetRange(new CellRef(4, 3));
    const field = bar.querySelector('textarea.eq-code-input') as HTMLTextAreaElement;
    field.focus();
    for (const typed of '=SUM(') sheet.formulaBar.handleText(typed);
    for (let tick = 0; tick < 5; tick++) await Promise.resolve();
    expect(sheet.entry.signatureHelp.isOpen, 'the call is explained').toBe(true);
    const on = cellElement(view);
    let left = false;
    field.addEventListener('blur', () => (left = true));

    mousePress(on, middle(2, 1));
    pointer(on, 'pointerup', middle(2, 1));
    for (let tick = 0; tick < 5; tick++) await Promise.resolve();

    expect(sheet.entry.document.text).toBe('=SUM(B3');
    expect(left, 'the keyboard did leave the bar for the grid').toBe(true);
    expect(document.activeElement, 'and the entry keeps it where it is written').toBe(field);
    expect(sheet.entry.signatureHelp.isOpen, 'and the hint stays').toBe(true);
  });

  /** The keyboard leaves the bar for many things that point nothing, and the hint of the call goes with it, as the cell's does,
   * though a press on the grid would have pointed into the call (#989). */
  it("closes the hint of a call when the keyboard leaves the formula bar for something that points nothing", async () => {
    const { sheet, view } = build(new TestFormulaCalculator());
    const bar = document.createElement('div');
    document.body.appendChild(bar);
    new FormulaBar(sheet).mount(bar);
    const elsewhere = document.createElement('button');
    document.body.appendChild(elsewhere);
    sheet.entry.signatureHelp.delay = $eq.time.timeSpan.zero;
    sheet.selection = new SheetRange(new CellRef(4, 3));
    const field = bar.querySelector('textarea.eq-code-input') as HTMLTextAreaElement;
    field.focus();
    for (const typed of '=SUM(') sheet.formulaBar.handleText(typed);
    for (let tick = 0; tick < 5; tick++) await Promise.resolve();
    expect(sheet.entry.signatureHelp.isOpen, 'the call is explained').toBe(true);

    elsewhere.focus();
    for (let tick = 0; tick < 5; tick++) await Promise.resolve();

    expect(document.activeElement, 'the keyboard did leave the bar').toBe(elsewhere);
    expect(sheet.entry.signatureHelp.isOpen, 'and the hint goes with it').toBe(false);

    // A press on the grid then points into the call, and brings nothing back: it did not take the keyboard from the bar.
    const on = cellElement(view);
    mousePress(on, middle(2, 1));
    pointer(on, 'pointerup', middle(2, 1));
    for (let tick = 0; tick < 5; tick++) await Promise.resolve();

    expect(sheet.entry.document.text, 'the press still points').toBe('=SUM(B3');
    expect(sheet.entry.signatureHelp.isOpen, 'and the hint of the call stays closed, as the cell\'s does').toBe(false);
  });

  it('replaces a reference the entry has selected with the cell a press points at, whichever way it was selected', () => {
    for (const [anchor, focus] of [[6, 4], [4, 6]]) {
      const { sheet, view } = build(new TestFormulaCalculator());
      sheet.selection = new SheetRange(new CellRef(0, 1));
      for (const typed of '=A1+B2') sheet.handleText(typed);
      sheet.toggleEditMode();
      sheet.entry.selection = new CodeRange(new CodePosition(0, anchor), new CodePosition(0, focus));
      const on = cellElement(view);

      mousePress(on, middle(3, 3));
      pointer(on, 'pointerup', middle(3, 3));

      expect(sheet.entry.document.text, `selected from ${anchor} to ${focus}`).toBe('=A1+D4');
      expect(sheet.editing).toBe(true);
    }
  });

  it('leaves Point mode when a cut takes the pointed reference F4 left selected, and the next arrow points anew (#989)', () => {
    const { sheet, view } = build(new TestFormulaCalculator());
    sheet.selection = new SheetRange(new CellRef(0, 1));
    for (const typed of '=SUM()') sheet.handleText(typed);
    sheet.toggleEditMode();
    sheet.handleKey('ArrowLeft', 0, 'standard', null);
    const on = cellElement(view);
    mousePress(on, middle(2, 2));
    pointer(on, 'pointerup', middle(2, 2));
    expect(sheet.entry.document.text).toBe('=SUM(C3)');
    expect(sheet.editMode).toBe('point');
    sheet.handleKey('F4', 0, 'standard', null);
    expect(sheet.entry.document.text).toBe('=SUM($C$3)');

    expect(sheet.cut()).toBe('$C$3');

    expect(sheet.entry.document.text).toBe('=SUM()');
    expect(sheet.editMode, 'the span the pointed reference stood in is gone').not.toBe('point');
    sheet.handleKey('ArrowDown', 0, 'standard', null);
    expect(sheet.entry.document.text, "the parenthesis the stale span covered is kept").toBe('=SUM(B2)');
  });

  it('writes the cell a finger tapped while a formula is typed, which commits nothing', () => {
    const { sheet, view } = build(new TestFormulaCalculator());
    sheet.selection = new SheetRange(new CellRef(4, 3));
    for (const typed of '=SUM(') sheet.handleText(typed);
    const on = cellElement(view);

    pointer(on, 'pointerdown', middle(2, 1), { pointerType: 'touch' });
    pointer(on, 'pointerup', middle(2, 1), { pointerType: 'touch' });

    expect(sheet.entry.document.text).toBe('=SUM(B3');
    expect(sheet.editing, 'a tap where an operand may start points, as a mouse press does').toBe(true);
    expect(sheet.editMode).toBe('point');
  });

  it("selects the cell a finger tapped, when it lifts", () => {
    const { sheet, view } = build();
    const on = cellElement(view);

    pointer(on, 'pointerdown', middle(4, 3), { pointerType: 'touch' });
    expect(sheet.activeCell).toEqual(new CellRef(0, 0));
    pointer(on, 'pointerup', middle(4, 3), { pointerType: 'touch' });

    expect(sheet.selection).toEqual(new SheetRange(new CellRef(4, 3)));
  });

  it("scrolls the grid with a finger's pan, and selects nothing", () => {
    const { sheet, scroll, view } = build();
    sheet.selection = new SheetRange(new CellRef(1, 1));
    const on = cellElement(view);
    const start = middle(8, 3);

    pointer(on, 'pointerdown', start, { pointerType: 'touch' });
    for (let step = 1; step <= 10; step++)
      pointer(on, 'pointermove', { x: start.x, y: start.y - 20 * step }, { pointerType: 'touch' });
    const lifted = pointer(on, 'pointerup', { x: start.x, y: start.y - 200 }, { pointerType: 'touch' });

    expect(scroll.offset.down).toBeGreaterThan(0);
    expect(lifted.defaultPrevented).toBe(true);
    expect(sheet.selection).toEqual(new SheetRange(new CellRef(1, 1)));
  });

  it("leaves a press on the table's scrollbar to the table", () => {
    const { sheet, scroll, view } = build();
    sheet.selection = new SheetRange(new CellRef(1, 1));
    const track = scroll.trackOf('vertical')!;

    mousePress(view, { x: track.x + track.width / 2, y: track.y + track.height - 10 });
    pointer(view, 'pointerup', { x: track.x + track.width / 2, y: track.y + track.height - 10 });

    expect(sheet.selection).toEqual(new SheetRange(new CellRef(1, 1)));
    expect(scroll.offset.down).toBeGreaterThan(0);
  });

  it('keeps the keyboard on the sheet through a press on a resize grip drawn inside it', () => {
    // #1092: the grip is a Draggable the sheet steps aside for, and the browser moved the focus to the page's
    // body on the press's mousedown, so ⌘Z could no longer take the resize back. Photon keeps the keyboard on
    // the sheet (BeginSheetEditing), and so does the web now.
    const { sheet, surface, view } = build();
    sheet.selection = new SheetRange(new CellRef(1, 1));
    const grip = document.createElement('div');
    grip.setAttribute('data-eq-drag', 'x');
    cellElement(view).appendChild(grip);
    const input = surface.querySelector<HTMLTextAreaElement>('textarea.eq-code-input')!;
    input.blur();

    pointer(grip, 'pointerdown', middle(0, 1), { buttons: 1 });
    const down = new MouseEvent('mousedown', { bubbles: true, cancelable: true, clientX: 0, clientY: 0, detail: 1 });
    grip.dispatchEvent(down);

    expect(document.activeElement).toBe(input);
    expect(down.defaultPrevented).toBe(true);
    expect(sheet.selection).toEqual(new SheetRange(new CellRef(1, 1)));
  });

  it('draws the pointer resting on the fill handle as the engine answers', () => {
    const { sheet, surface, view } = build();
    sheet.selection = new SheetRange(new CellRef(1, 1));
    const on = cellElement(view);

    pointer(on, 'pointermove', { x: HEADER_WIDTH + 2 * 96 - 2, y: HEADER_HEIGHT + 2 * 28 - 2 }, { buttons: 0 });
    expect(surface.style.cursor).toBe('crosshair');
    pointer(on, 'pointermove', middle(1, 1), { buttons: 0 });
    expect(surface.style.cursor).toBe('');
  });

  it("draws the server's sheet again at hydration, as one it could not measure, and the client's takes the press", async () => {
    // The markup the C# server writes for the parity case `spreadsheet`, with the note it adds to a
    // subtree laid out on text it could not measure (the row numbers' width).
    interface Written {
      tag: string;
      text?: string;
      attrs: Record<string, string>;
      children: Written[];
    }
    const write = (node: Written): Node => {
      if (node.tag === '#text') return document.createTextNode(node.text ?? '');
      const element = document.createElement(node.tag);
      for (const [name, value] of Object.entries(node.attrs)) element.setAttribute(name, value);
      for (const child of node.children) element.appendChild(write(child));
      return element;
    };
    const container = document.createElement('div');
    const served = write((fixture as unknown as Record<string, Written[]>)['spreadsheet'][0]) as HTMLElement;
    served.setAttribute(UNMEASURED_MARK, '');
    container.appendChild(served);
    document.body.appendChild(container);

    const sheet = new SheetController(30, 6);
    new Spreadsheet(sheet, { width: SizeValue.fill, height: SizeValue.fixed(240) }).hydrate(container);
    await Promise.resolve();

    const drawn = container.firstElementChild as HTMLElement;
    expect(drawn).not.toBe(served);
    expect(drawn.hasAttribute(UNMEASURED_MARK)).toBe(false);
    expect(container.querySelectorAll('[role="grid"]')).toHaveLength(1);
    const view = container.querySelector('[data-eq-table]') as HTMLElement;
    expect(view).not.toBeNull();

    mousePress(cellElement(view), middle(2, 1));
    pointer(cellElement(view), 'pointerup', middle(2, 1));
    expect(sheet.activeCell).toEqual(new CellRef(2, 1));
  });
});
