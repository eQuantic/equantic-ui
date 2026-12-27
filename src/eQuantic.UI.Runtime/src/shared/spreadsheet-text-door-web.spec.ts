/**
 * The spreadsheet's text door on the web (#983, D5), with the events a browser sends to it: the
 * composition of a dead key and of an input method, an emoji's input, a character typed with AltGr, the
 * clipboard while a cell is edited, the browser's own reload key, the Go To chord, Escape releasing Tab
 * inside a dialog's trap (#732), and the formula bar and the name box mounted beside the grid. The C#
 * twins are SheetEntryTests, SpreadsheetTextDoorTests and SpreadsheetBarsTests, on Photon.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { lowerVisualNode, type LoweringContext } from './lowering';
import { photonTheme } from './design-system.generated';
import { SheetController } from './components/SheetController';
import { CellRef } from './components/CellRef';
import { SheetRange } from './components/SheetRange';
import { Spreadsheet } from './components/Spreadsheet';
import { FormulaBar } from './components/FormulaBar';
import { NameBox } from './components/NameBox';
import { SizeValue } from './value-types';
import { timeSpan as $eq$time$timeSpan } from '../utils/datetime';
import { Reconciler } from '../dom/reconciler';
import { commitFocus } from '../dom/focus-commit';
import { installFocusManager, resetFocusManager } from '../dom/focus-manager';
import { commitShortcuts, resetShortcuts } from '../dom/shortcuts';
import type { HtmlNode } from '../core/types';
import { TestFormulaCalculator } from './test-formula-assist';
import { SheetTheme } from './sheet-theme';
import { effectiveStyle } from './style-atomizer';
import { tokenValue } from './css-values';
import { TestKeyboard } from './test-keyboard';

type Handler = (event: Event) => void;

const B2 = new CellRef(1, 1);

function surfaceFor(sheet: SheetController): HtmlNode {
  return lowerVisualNode(
    { nodeKind: 'sheetSurface', child: { nodeKind: 'column', children: [] }, model: sheet, onChanged: () => {}, notes: [] } as never,
    { textPrimary: photonTheme.textPrimary } as LoweringContext,
  );
}

/** The surface's door: the textarea its keys, text, compositions and clipboard come through. */
const door = (node: HtmlNode) => node.children.find((child) => child.tag === 'textarea') as HtmlNode;
const on = (node: HtmlNode) => (door(node) as { events: Record<string, Handler> }).events;

function fire<T extends Event>(node: HtmlNode, type: string, event: T): T {
  on(node)[type](event);
  return event;
}

const key = (node: HtmlNode, name: string, init: KeyboardEventInit = {}) =>
  fire(node, 'keydown', new KeyboardEvent('keydown', { key: name, cancelable: true, ...init }));

const input = (node: HtmlNode, data: string, inputType = 'insertText') =>
  fire(node, 'beforeinput', new InputEvent('beforeinput', { inputType, data, cancelable: true }));

/** A composition's step, and its end, as Chromium sends them: the textarea keeps nothing of either. Plain
 * objects, as the code editor's spec passes them: happy-dom's CompositionEvent drops the `data` it is
 * given, which a browser's never does. */
function composing(node: HtmlNode, data: string): void {
  (on(node)['compositionupdate'] as unknown as (event: unknown) => void)({ data });
}

function composed(node: HtmlNode, data: string): void {
  (on(node)['compositionend'] as unknown as (event: unknown) => void)({ data, target: { value: data } });
}

function sheetAtB2(): { sheet: SheetController; node: HtmlNode } {
  const sheet = new SheetController(50, 8);
  sheet.selection = new SheetRange(B2);
  return { sheet, node: surfaceFor(sheet) };
}

describe("the spreadsheet's text door", () => {
  it('takes dead keys, AltGr and an emoji as the text they type', () => {
    const { sheet, node } = sheetAtB2();

    // ´ then a: the accent is marked, the letter commits, and Chromium may echo the commit as input.
    composing(node, '´');
    composed(node, 'á');
    input(node, 'á');
    composing(node, '˜');
    composed(node, 'ã');
    // AltGr+C on a Portuguese layout: a keydown with Ctrl and Alt the sheet does not claim, then the text.
    const altGr = key(node, 'ç', { ctrlKey: true, altKey: true });
    expect(altGr.defaultPrevented, 'AltGr is no command').toBe(false);
    input(node, 'ç');
    input(node, '\u{1F44D}\u{1F3FD}');

    expect(sheet.editing).toBe(true);
    expect(sheet.entry.document.text).toBe('áãç\u{1F44D}\u{1F3FD}');
    key(node, 'Backspace');
    expect(sheet.entry.document.text, 'one Backspace takes the whole thumbs-up').toBe('áãç');
  });

  it('shows a Japanese composition in the entry and commits it as one edit', () => {
    const { sheet, node } = sheetAtB2();

    composing(node, 'に');
    composing(node, 'にほんご');
    expect(sheet.entry.document.text).toBe('にほんご');
    expect(sheet.entry.composition).not.toBeNull();
    composed(node, '日本語');

    expect(sheet.entry.document.text).toBe('日本語');
    expect(sheet.entry.composition).toBeNull();
    key(node, 'z', { metaKey: true });
    expect(sheet.entry.document.text).toBe('');
  });

  it("offers the column's own text after what is typed, and Enter writes it whole (#987)", () => {
    const sheet = new SheetController(50, 8);
    ['Lisbon', 'Porto', 'Braga'].forEach((text, i) => sheet.document.setCell(new CellRef(1 + i, 1), text));
    sheet.selection = new SheetRange(new CellRef(4, 1));
    const node = surfaceFor(sheet);

    input(node, 'P');
    input(node, 'o');
    expect(sheet.entry.document.text).toBe('Porto');
    expect(sheet.entry.document.textIn(sheet.entry.selection), 'the rest is selected after the caret').toBe('rto');
    key(node, 'Backspace');
    expect(sheet.entry.document.text, 'Backspace takes the offer away').toBe('Po');
    input(node, 'r');
    key(node, 'Enter');
    expect(sheet.document.getCell(new CellRef(4, 1))).toBe('Porto');
  });

  it('offers a text after an input method commits its start (#987)', () => {
    const sheet = new SheetController(50, 8);
    sheet.document.setCell(new CellRef(1, 1), '日本語の本');
    sheet.selection = new SheetRange(new CellRef(2, 1));
    const node = surfaceFor(sheet);

    composing(node, 'に');
    composing(node, 'にほんご');
    expect(sheet.entry.document.text, 'nothing is offered while a composition runs').toBe('にほんご');
    composed(node, '日本語');
    expect(sheet.entry.document.text).toBe('日本語の本');
    expect(sheet.entry.document.textIn(sheet.entry.selection)).toBe('の本');
  });

  it('copies and pastes the entry while a cell is edited', () => {
    const { sheet, node } = sheetAtB2();
    input(node, 'hello world');
    key(node, 'F2');
    key(node, 'ArrowLeft', { shiftKey: true, ctrlKey: true });

    const written: Record<string, string> = {};
    const copy = new Event('copy', { cancelable: true }) as ClipboardEvent;
    Object.defineProperty(copy, 'clipboardData', { value: { setData: (type: string, value: string) => (written[type] = value) } });
    on(node)['copy'](copy);
    expect(written['text/plain']).toBe('world');
    expect(sheet.editing).toBe(true);

    key(node, 'End');
    const paste = new Event('paste', { cancelable: true }) as ClipboardEvent;
    Object.defineProperty(paste, 'clipboardData', { value: { getData: () => '!\t?' } });
    on(node)['paste'](paste);
    expect(sheet.entry.document.text).toBe('hello world!\t?');
    expect(sheet.document.getCell(new CellRef(1, 2)), 'no other cell changed').toBe('');
  });

  it('copies an empty cell as an empty line, and pasting it clears the cell it lands on (#2269)', () => {
    const { sheet, node } = sheetAtB2();
    const written: Record<string, string> = { 'text/plain': 'the copy before' };
    const clipboardData = {
      setData: (type: string, value: string) => (written[type] = value),
      getData: (type: string) => written[type],
    };
    const send = (type: string) => {
      const event = new Event(type, { cancelable: true }) as ClipboardEvent;
      Object.defineProperty(event, 'clipboardData', { value: clipboardData });
      on(node)[type](event);
    };

    send('copy');
    expect(written['text/plain']).toBe('\n');

    sheet.document.setCell(new CellRef(3, 3), 'goes');
    sheet.selection = new SheetRange(new CellRef(3, 3));
    send('paste');
    expect(sheet.document.getCell(new CellRef(3, 3))).toBe('');

    // The whole sheet, whose last row and column hold nothing: the text ends at the last cell that does.
    sheet.document.setCell(B2, 'x');
    sheet.selection = new SheetRange(new CellRef(0, 0), new CellRef(49, 7));
    send('cut');
    expect(written['text/plain']).toBe('\t\n\tx\n');
    expect(sheet.document.getCell(B2)).toBe('');
  });

  it('leaves the browser its reload key, and takes the Go To chord for a name box', () => {
    const { sheet, node } = sheetAtB2();
    sheet.nameBox.placed();
    const keyboard = new TestKeyboard(sheet.nameBox.focusNode);

    const reload = key(node, 'F5');
    expect(reload.defaultPrevented, 'F5 stays the browser’s').toBe(false);
    expect(keyboard.askedFor()).toBeNull();

    key(node, 'g', { ctrlKey: true });
    expect(keyboard.askedFor(), 'Ctrl+G, or ⌃G on a Mac, takes the keyboard to the name box').toBe(sheet.nameBox.focusNode);
  });

  it('leaves the Tab after Escape to the browser, and keeps the active cell', () => {
    const { sheet, node } = sheetAtB2();

    expect(key(node, 'Escape').defaultPrevented).toBe(false);
    expect(key(node, 'Tab').defaultPrevented, 'the browser moves the keyboard on').toBe(false);
    expect(sheet.activeCell).toEqual(B2);

    key(node, 'ArrowRight');
    expect(key(node, 'Tab').defaultPrevented, 'another key took Tab back').toBe(true);
  });
});

/**
 * A sheet at either end of a dialog (#732): the trap cycles a Tab the sheet left to it after Escape, as
 * it does a code editor's (`code-editor.spec.ts`), and never one the sheet took.
 */
/**
 * A formula written with help through the web's door (#989, 7d, task 3.8): the keys, the text, the composition and the
 * presses a browser sends reach the controller, which points, cycles, completes and hints. The help is the spec's own,
 * `test-formula-assist.ts`, over a fixed grammar: these cases prove what carries it. The real help is the formula
 * package's `FormulaEntryAssist`, proved twin against .NET by FormulaEntryAssistConformanceTests, and the same scenarios
 * run on Photon with it in SpreadsheetFormulaDoorTests.
 */
describe('a formula written with help, through the door', () => {
  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  function formulaSheet(a1: string): { sheet: SheetController; node: HtmlNode } {
    const sheet = new SheetController(50, 8, new TestFormulaCalculator());
    sheet.selection = new SheetRange(CellRef.parseA1(a1)!);
    return { sheet, node: surfaceFor(sheet) };
  }

  it('points a reference with an arrow, Shift stretching it, and Enter commits it into the edited cell', () => {
    const { sheet, node } = formulaSheet('D5');
    input(node, '=');

    expect(key(node, 'ArrowDown').defaultPrevented, 'the sheet took the arrow').toBe(true);
    expect(sheet.entry.document.text).toBe('=D6');
    expect(sheet.editMode).toBe('point');
    key(node, 'ArrowDown', { shiftKey: true });
    expect(sheet.entry.document.text).toBe('=D6:D7');
    expect(sheet.entryReferences.map((mark) => mark.tint)).toEqual([0]);

    key(node, 'Enter');
    expect(sheet.document.getCell(CellRef.parseA1('D5')!)).toBe('=D6:D7');
  });

  it('cycles the anchors with F4, and with ⌘T on a Mac', () => {
    const { sheet, node } = formulaSheet('D5');
    for (const typed of '=A1') input(node, typed);

    key(node, 'F4');
    expect(sheet.entry.document.text).toBe('=$A$1');

    // The door reads the platform's keyboard as it is lowered.
    vi.spyOn(navigator, 'platform', 'get').mockReturnValue('MacIntel');
    const mac = formulaSheet('D5');
    for (const typed of '=A1') input(mac.node, typed);
    expect(key(mac.node, 't', { metaKey: true }).defaultPrevented, 'the sheet took the chord').toBe(true);
    expect(mac.sheet.entry.document.text).toBe('=$A$1');
  });

  it('writes the name Tab accepts, and opens its hint at once', async () => {
    vi.useFakeTimers();
    const { sheet, node } = formulaSheet('D5');
    for (const typed of '=su') input(node, typed);
    await vi.advanceTimersByTimeAsync(0);
    expect(sheet.entry.completion.isOpen).toBe(true);

    expect(key(node, 'Tab').defaultPrevented, 'Tab is the list\'s, not the browser\'s').toBe(true);
    await vi.advanceTimersByTimeAsync(0);

    expect(sheet.entry.document.text).toBe('=SUM(');
    expect(sheet.editing).toBe(true);
    expect(sheet.entry.signatureHelp.isOpen, 'Tab writing the name opens its hint, as Excel does').toBe(true);
    expect(sheet.entry.signatureHelp.signature!.label).toBe('SUM(number1, [number2], ...)');
    input(node, '1');
    input(node, ',');
    await vi.advanceTimersByTimeAsync(200);
    expect(sheet.entry.signatureHelp.activeParameter, 'the comma moved the hint to the second argument').toBe(1);
  });

  it('leaves Point mode when a paste brings text, and the next arrow moves from where it left the caret', () => {
    const { sheet, node } = formulaSheet('B1');
    input(node, '=');
    key(node, 'ArrowDown');
    expect(sheet.entry.document.text).toBe('=B2');
    expect(sheet.editMode).toBe('point');

    const paste = new Event('paste', { cancelable: true }) as ClipboardEvent;
    Object.defineProperty(paste, 'clipboardData', { value: { getData: () => '*2' } });
    on(node)['paste'](paste);

    expect(sheet.entry.document.text).toBe('=B2*2');
    expect(sheet.editMode).toBe('enter');
    expect(sheet.pointed).toBeNull();
    key(node, 'ArrowDown');
    expect(sheet.document.getCell(new CellRef(0, 1)), 'the arrow committed what was typed, and rewrote no reference').toBe('=B2*2');
  });

  it("helps with the calculator the document holds when it is asked: one set after the controller, and none after it is taken away", async () => {
    vi.useFakeTimers();
    const sheet = new SheetController(50, 8);
    sheet.selection = new SheetRange(CellRef.parseA1('D5')!);
    const node = surfaceFor(sheet);
    sheet.document.calculator = new TestFormulaCalculator();

    for (const typed of '=su') input(node, typed);
    await vi.advanceTimersByTimeAsync(0);
    expect(sheet.entry.completion.isOpen, 'the calculator set late completes').toBe(true);

    key(node, 'Escape');
    key(node, 'Escape');
    sheet.document.calculator = null;
    for (const typed of '=su') input(node, typed);
    await vi.advanceTimersByTimeAsync(0);
    expect(sheet.entry.completion.isOpen, 'with none, nothing completes').toBe(false);
  });

  it("claims the list's arrows while a list of one name shows, so the textarea's caret stays with the model's", async () => {
    vi.useFakeTimers();
    const { sheet, node } = formulaSheet('D5');
    for (const typed of '=su') input(node, typed);
    await vi.advanceTimersByTimeAsync(0);
    expect(sheet.entry.completion.items.length, 'the spec\'s catalogue holds one name that starts so').toBe(1);

    for (const name of ['ArrowDown', 'ArrowUp', 'PageDown', 'PageUp'])
      expect(key(node, name).defaultPrevented, `${name} is the list's, though it has nowhere to move`).toBe(true);
    expect(sheet.entry.document.text).toBe('=su');
    expect(sheet.editing).toBe(true);
  });

  it("keeps a reference's tone through a composition inside the formula's text", () => {
    const { sheet, node } = formulaSheet('A2');
    input(node, '=');
    key(node, 'ArrowRight');
    expect(sheet.entry.document.text).toBe('=B2');
    input(node, '&');
    input(node, '"');

    composing(node, 'あ');
    composed(node, 'あ');
    input(node, '"');

    expect(sheet.entry.document.text).toBe('=B2&"あ"');
    expect(sheet.editMode).toBe('enter');
    expect(sheet.entryReferences.map((mark) => [sheet.entry.document.textIn(mark.span), mark.tint])).toEqual([['B2', 0]]);
  });
});

describe('a sheet at either end of a dialog', () => {
  afterEach(() => {
    document.body.innerHTML = '';
    resetFocusManager();
  });

  function inDialog(sheetFirst: boolean) {
    document.body.innerHTML = '';
    // The layer's Tab walk is the focus manager's closed-loop scope (#1897): its driver takes the Tab the trap took.
    resetFocusManager();
    installFocusManager();
    const sheet = new SheetController(50, 8);
    sheet.selection = new SheetRange(B2);
    const layer = document.createElement('div');
    layer.setAttribute('role', 'dialog');
    layer.setAttribute('aria-modal', 'true');
    layer.setAttribute('tabindex', '-1');
    layer.setAttribute('data-eq-trap', '');
    const host = document.createElement('div');
    const button = document.createElement('button');
    button.textContent = 'Close';
    if (sheetFirst) layer.append(host, button);
    else layer.append(button, host);
    document.body.appendChild(layer);
    new Reconciler().reconcile(host, null, surfaceFor(sheet));
    commitFocus();
    const textarea = host.querySelector('textarea')!;
    textarea.focus();
    return { sheet, textarea, button };
  }

  const press = (target: HTMLElement, name: string, shift = false) =>
    target.dispatchEvent(new KeyboardEvent('keydown', { key: name, shiftKey: shift, bubbles: true, cancelable: true }));

  it('keeps Tab in the grid until Escape releases it, then the trap cycles it', () => {
    const last = inDialog(false);
    press(last.textarea, 'Tab');
    expect(document.activeElement, 'the sheet keeps the keyboard').toBe(last.textarea);
    expect(last.sheet.activeCell).toEqual(new CellRef(1, 2));

    press(last.textarea, 'Escape');
    press(last.textarea, 'Tab');
    expect(document.activeElement, 'Tab from the last control wraps to the first').toBe(last.button);

    const first = inDialog(true);
    press(first.textarea, 'Escape');
    press(first.textarea, 'Tab', true);
    expect(document.activeElement, 'Shift+Tab from the first control wraps to the last').toBe(first.button);
    expect(first.sheet.activeCell).toEqual(B2);
  });
});

/**
 * A dialog's Escape waits for the sheet the keyboard is in (#1181; C# twin: LayerEscapeTests, on Photon):
 * Escape cancels the cell's edit, as Excel's does, and the dialog stays open. The page's bindings heard
 * Escape first, so the dialog closed over the edit.
 */
describe('a sheet in a dialog, with a cell being edited', () => {
  afterEach(() => {
    document.body.innerHTML = '';
    resetShortcuts();
  });

  it('cancels the edit on Escape and keeps the dialog, which the next Escape closes', () => {
    resetShortcuts();
    const sheet = new SheetController(50, 8);
    sheet.selection = new SheetRange(B2);
    let dialogClosed = 0;
    const render = () => {
      const dialog = {
        nodeKind: 'shortcut',
        child: { nodeKind: 'sheetSurface', child: { nodeKind: 'column', children: [] }, model: sheet, onChanged: () => {}, notes: [] },
        chord: { key: 'Escape' },
        onPressed: () => dialogClosed++,
      };
      const lowered = lowerVisualNode(dialog as never, { textPrimary: photonTheme.textPrimary } as LoweringContext);
      commitShortcuts();
      return lowered;
    };
    const parent = document.createElement('div');
    document.body.appendChild(parent);
    const reconciler = new Reconciler();
    const first = render();
    reconciler.reconcile(parent, null, first);
    const textarea = parent.querySelector('textarea')!;
    textarea.focus();
    textarea.dispatchEvent(new InputEvent('beforeinput', { inputType: 'insertText', data: '4', bubbles: true, cancelable: true }));
    expect(sheet.editing, 'a character typed at rest begins an entry').toBe(true);
    reconciler.reconcile(parent, first, render());
    const escape = () => {
      const event = new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, cancelable: true });
      textarea.dispatchEvent(event);
      return event;
    };

    expect(escape().defaultPrevented, 'the sheet claimed it').toBe(true);

    expect(dialogClosed, 'the edit is nearer the keyboard than the dialog').toBe(0);
    expect(sheet.editing, 'Escape cancels the edit').toBe(false);
    expect(sheet.document.getCell(B2), 'a cancelled edit writes nothing').toBe('');

    escape();
    expect(dialogClosed, "with nothing being edited, Escape is the dialog's").toBe(1);
  });
});

/** The frames the runtime asks for, and a few of those they ask for in turn, run when the spec says: an open panel asks for
 * every frame there is. */
const frames: FrameRequestCallback[] = [];
const runFrames = () => {
  for (let turn = 0; turn < 5; turn++) frames.splice(0).forEach((frame) => frame(performance.now()));
};

async function settle(): Promise<void> {
  for (let i = 0; i < 3; i++) {
    await Promise.resolve();
    runFrames();
  }
}

describe('the formula bar and the name box beside a sheet', () => {
  const requestFrame = window.requestAnimationFrame;

  beforeEach(() => {
    document.body.innerHTML = '';
    frames.length = 0;
    window.requestAnimationFrame = ((callback: FrameRequestCallback) => frames.push(callback)) as never;
  });

  afterEach(() => {
    window.requestAnimationFrame = requestFrame;
  });

  async function mount(calculator: TestFormulaCalculator | null = null) {
    const sheet = new SheetController(50, 8, calculator);
    sheet.selection = new SheetRange(B2);
    const box = document.createElement('div');
    const bar = document.createElement('div');
    const grid = document.createElement('div');
    document.body.append(box, bar, grid);
    new NameBox(sheet).mount(box);
    new FormulaBar(sheet).mount(bar);
    new Spreadsheet(sheet, { width: SizeValue.fill, height: SizeValue.fill }).mount(grid);
    await settle();
    const textarea = grid.querySelector('.eq-sheet-surface textarea.eq-code-input') as HTMLTextAreaElement;
    return { sheet, box, bar, grid, textarea };
  }

  it('shows the entry in the bar keystroke by keystroke, and the address in the box', async () => {
    const { sheet, box, bar, textarea } = await mount();
    expect(box.textContent).toContain('B2');

    for (const typed of ['a', 'ab', 'abc']) {
      textarea.dispatchEvent(
        new InputEvent('beforeinput', { inputType: 'insertText', data: typed[typed.length - 1], bubbles: true, cancelable: true }),
      );
      await settle();
      expect(sheet.entry.document.text).toBe(typed);
      expect(bar.textContent, `the bar shows ${typed}`).toContain(typed);
    }
  });

  it('says under the box that a Go To names nothing, in a status that was there before its words (#1078)', async () => {
    const { sheet, box } = await mount();
    const status = box.querySelector('[role="status"]') as HTMLElement;
    expect(status, 'the region is there before it has anything to say').not.toBeNull();
    expect(status.textContent).toBe('');

    const model = sheet.nameBox as unknown as {
      handleText(text: string): boolean;
      handleKey(key: string, modifiers: number, convention: string, clipboard: unknown): boolean;
    };
    (box.querySelector('textarea.eq-code-input') as HTMLTextAreaElement).focus();
    await settle();
    model.handleText('B0');
    model.handleKey('Enter', 0, 'standard', null);
    sheet.refresh();
    await settle();

    const door = box.querySelector('textarea.eq-code-input') as HTMLTextAreaElement;
    expect(door.getAttribute('aria-invalid')).toBe('true');
    expect(box.querySelector(`[id="${door.getAttribute('aria-describedby')}"]`)!.textContent).toBe("Reference isn't valid");
    expect(box.querySelector('[role="status"]'), 'the same region').toBe(status);
    expect(status.textContent).toBe("Reference isn't valid");

    model.handleText('7');
    sheet.refresh();
    await settle();
    expect(door.hasAttribute('aria-invalid')).toBe(false);
    expect(door.hasAttribute('aria-describedby')).toBe(false);
    expect(status.textContent).toBe('');
  });
  // ---- a formula written with help, drawn (#989, 7d, task 6.5) ------------------------------------------------------
  // The help is the spec's own (test-formula-assist.ts): these cases prove the family draws the references, the
  // pointed range, the list and the hint from what the controller holds. The real help is the formula package's,
  // proved twin against .NET by FormulaEntryAssistConformanceTests; Photon draws the same from it in
  // SpreadsheetFormulaEditingRenderTests.

  const tones = SheetTheme.referencesOf(photonTheme);
  const styleOf = (element: Element) =>
    effectiveStyle({ attributes: { class: element.getAttribute('class') ?? '', style: element.getAttribute('style') ?? undefined } });
  /** The grid's door as the page holds it now: the element a browser's keys reach. */
  const doorOf = (grid: HTMLElement) => grid.querySelector('.eq-sheet-surface textarea.eq-code-input') as HTMLTextAreaElement;
  const typeInto = async (grid: HTMLElement, text: string) => {
    for (const typed of text) {
      doorOf(grid).dispatchEvent(new InputEvent('beforeinput', { inputType: 'insertText', data: typed, bubbles: true, cancelable: true }));
      await settle();
    }
  };
  const press = async (grid: HTMLElement, name: string, init: KeyboardEventInit = {}) => {
    doorOf(grid).dispatchEvent(new KeyboardEvent('keydown', { key: name, bubbles: true, cancelable: true, ...init }));
    await settle();
  };
  /** The runs drawn with `text`, in `root`. */
  const runs = (root: Element, text: string) => [...root.querySelectorAll('span')].filter((span) => span.textContent === text);

  it('draws each reference in its tone, in the cell and in the bar, and outlines it on the grid', async () => {
    const { grid, bar } = await mount(new TestFormulaCalculator());
    await typeInto(grid, '=A1+B2:C3+A1');

    for (const view of [grid, bar]) {
      const first = runs(view, 'A1');
      expect(first, 'both A1 are drawn').toHaveLength(2);
      for (const run of first) expect(styleOf(run)).toContain(`color: ${tokenValue(tones[0])}`);
      expect(styleOf(runs(view, 'B2:C3')[0])).toContain(`color: ${tokenValue(tones[1])}`);
    }
    const outlined = (tone: number) =>
      [...grid.querySelectorAll('*')].filter((element) => styleOf(element).includes(`solid ${tokenValue(tones[tone])}`));
    expect(outlined(0), 'A1 is outlined once, in the first tone').toHaveLength(1);
    expect(outlined(1), 'B2:C3 in the second').toHaveLength(1);

    // The same frame without the state: an entry that is no formula draws no tone and no outline (PROVING.md §8).
    const plain = await mount(new TestFormulaCalculator());
    await typeInto(plain.grid, 'A1+B2:C3+A1');
    const toned = [...plain.grid.querySelectorAll('*')].filter((element) =>
      tones.some((tone) => styleOf(element).includes(tokenValue(tone))));
    expect(toned, 'no reference is marked in a plain entry').toHaveLength(0);
  });

  it("stands the bar's hint under its list, both under the bar, where the window above the bar has no room (#989)", async () => {
    const { sheet, bar } = await mount(new TestFormulaCalculator());
    // The hint of a typed `(` waits its delay, as the Photon test's does not.
    sheet.entry.signatureHelp.delay = $eq$time$timeSpan.zero;
    for (const typed of '=SUM(su') sheet.formulaBar.handleText(typed);
    sheet.refresh();
    await settle();

    const panels = [...bar.querySelectorAll<HTMLElement>('.eq-anchor-panel')];
    const list = panels.find((panel) => panel.querySelector('[role="option"]'));
    const hint = panels.find((panel) => panel.textContent?.includes('SUM(number1'));
    expect(list, 'the list shows').toBeDefined();
    expect(hint, 'and so does the hint of SUM').toBeDefined();
    const top = (panel: HTMLElement) => parseFloat(/(?:^|[ ;])top: (-?[\d.]+)px/.exec(styleOf(panel))![1]);
    expect(top(list!), 'the list stands under the bar').toBeGreaterThan(0);
    expect(top(hint!), 'the hint stands under the bar too, never above it').toBeGreaterThan(0);
    expect(top(hint!), 'and under the list, neither over the other').toBeGreaterThan(top(list!));
  });

  it("keeps the bar's caret and its hint when the hint's text, or its list's padding, is pressed (#989)", async () => {
    const { sheet, bar } = await mount(new TestFormulaCalculator());
    sheet.entry.signatureHelp.delay = $eq$time$timeSpan.zero;
    const field = bar.querySelector('textarea.eq-code-input') as HTMLTextAreaElement;
    field.focus();
    for (const typed of '=SUM(su') sheet.formulaBar.handleText(typed);
    sheet.refresh();
    await settle();
    const panels = [...bar.querySelectorAll<HTMLElement>('.eq-anchor-panel')];
    const list = panels.find((panel) => panel.querySelector('[role="option"]'))!;
    const hint = panels.find((panel) => panel.textContent?.includes('SUM(number1'))!;
    expect(document.activeElement, 'the bar holds the keyboard').toBe(field);
    expect(sheet.entry.signatureHelp.isOpen, 'with its hint').toBe(true);

    // What a browser does with a press: the keyboard moves on its `mousedown` unless the page cancels it.
    const press = async (on: Element) => {
      const down = new MouseEvent('mousedown', { bubbles: true, cancelable: true });
      on.dispatchEvent(down);
      if (!down.defaultPrevented) (document.activeElement as HTMLElement | null)?.blur();
      await settle();
    };
    const text = [...hint.querySelectorAll('span')].find((span) => span.textContent?.includes('SUM(number1')) ?? hint;
    await press(text);
    expect(document.activeElement, "a press on the hint's text leaves the caret in the bar").toBe(field);
    expect(sheet.entry.signatureHelp.isOpen, 'and the hint where it is').toBe(true);

    await press(list);
    expect(document.activeElement, "so does a press on the list's padding").toBe(field);
    expect(sheet.entry.signatureHelp.isOpen).toBe(true);

    // The same press on a control that is none of the panel's takes the keyboard from the bar, and the hint goes with it.
    const elsewhere = document.body.appendChild(document.createElement('div'));
    await press(elsewhere);
    expect(document.activeElement, 'a press outside the panels moves the keyboard').not.toBe(field);
    expect(sheet.entry.signatureHelp.isOpen, 'and closes the hint').toBe(false);
  });

  it('dashes the range an arrow points, in its tone', async () => {
    const { sheet, grid } = await mount(new TestFormulaCalculator());
    await typeInto(grid, '=');
    await press(grid, 'ArrowDown');
    await press(grid, 'ArrowDown', { shiftKey: true });

    expect(sheet.entry.document.text).toBe('=B3:B4');
    const dashes = [...grid.querySelectorAll('*')].filter((element) =>
      styleOf(element).includes(`background-color: ${tokenValue(tones[0])}`));
    expect(dashes.length, 'the pointed range is drawn as dashes, not a solid outline').toBeGreaterThan(8);
  });

  it("dashes the range an arrow points at after the grid scrolled to reveal it, and again when the wheel scrolls (#989)", async () => {
    const { sheet, grid } = await mount(new TestFormulaCalculator());
    // The window the page gives the grid: happy-dom lays nothing out, so the table's element says how big it is.
    const view = [...grid.querySelectorAll<HTMLElement>('*')].find((element) => '__eqTableState' in element)!;
    Object.defineProperty(view, 'clientWidth', { value: 900, configurable: true });
    Object.defineProperty(view, 'clientHeight', { value: 600, configurable: true });
    sheet.selection = new SheetRange(CellRef.parseA1('D5')!);
    await settle();
    await typeInto(grid, '=');
    const dashes = () =>
      [...grid.querySelectorAll('*')].filter((element) => styleOf(element).includes(`background-color: ${tokenValue(tones[0])}`)).length;

    // From D5 down to D30, past the window's last row: the grid scrolls to reveal it, after the build that drew it.
    for (let step = 0; step < 25; step++) await press(grid, 'ArrowDown');

    expect(sheet.entry.document.text).toBe('=D30');
    expect(sheet.grid!.scroll.offset.down, 'the grid scrolled to reveal D30').toBeGreaterThan(0);
    expect(dashes(), 'the pointed D30 is dashed, where the grid scrolled to').toBeGreaterThan(8);

    // The wheel scrolls it away and back: the outline follows the window, not the window it was built for.
    view.dispatchEvent(new WheelEvent('wheel', { deltaY: -100000.5, bubbles: true, cancelable: true }));
    await settle();
    expect(dashes(), 'D30 is out of the window after a scroll to the top: nothing of it is drawn').toBe(0);
  });

  it("draws the dashes of a pointed range over the window the grid has after it is resized, not the one it had when it was built (#989)", async () => {
    // The page tells the table its window changed through a ResizeObserver, which the spec holds to call.
    const observers: Array<() => void> = [];
    const original = globalThis.ResizeObserver;
    const { innerWidth, innerHeight } = window;
    globalThis.ResizeObserver = class {
      constructor(callback: () => void) {
        observers.push(callback);
      }
      observe() {}
      unobserve() {}
      disconnect() {}
    } as never;
    try {
      const { sheet, grid } = await mount(new TestFormulaCalculator());
      // A table that fills its axis takes the window's, with no scroller around it: the page resized is the window.
      const resize = async (height: number) => {
        Object.defineProperty(window, 'innerWidth', { value: 900, configurable: true });
        Object.defineProperty(window, 'innerHeight', { value: height, configurable: true });
        for (const notify of observers) notify();
        await settle();
      };
      const dashes = () =>
        [...grid.querySelectorAll('*')].filter((element) => styleOf(element).includes(`background-color: ${tokenValue(tones[0])}`)).length;
      await resize(400);
      sheet.selection = new SheetRange(CellRef.parseA1('D2')!);
      await settle();
      await typeInto(grid, '=');
      for (let step = 0; step < 14; step++) await press(grid, 'ArrowDown');
      for (let step = 0; step < 14; step++) await press(grid, 'ArrowUp', { shiftKey: true });
      expect(sheet.entry.document.text).toBe('=D2:D16');
      expect(sheet.grid!.scroll.viewport.height, 'the window is the one the page gave').toBe(400);
      const cut = dashes();
      expect(cut, 'the range is dashed over the window of 400').toBeGreaterThan(8);

      // The window grows (a rotation, a phone keyboard going away) and shows the rest of the range, which the build
      // for the small window cut away.
      await resize(700);

      expect(dashes(), 'the dashes follow the window of 700, whose rows hold the range to its end').toBeGreaterThan(cut);
    } finally {
      globalThis.ResizeObserver = original;
      Object.defineProperty(window, 'innerWidth', { value: innerWidth, configurable: true });
      Object.defineProperty(window, 'innerHeight', { value: innerHeight, configurable: true });
    }
  });

  it('lists the names under the cell, and Tab writes one and draws its hint', async () => {
    const { sheet, grid } = await mount(new TestFormulaCalculator());
    await typeInto(grid, '=su');

    const options = [...grid.querySelectorAll('[role="option"]')];
    expect(options.map((option) => option.getAttribute('aria-label'))).toEqual(['SUM']);
    expect(doorOf(grid).getAttribute('aria-activedescendant'), 'the door points at the highlighted name').toBe(options[0].id);

    await press(grid, 'Tab');

    expect(sheet.entry.document.text).toBe('=SUM(');
    expect(grid.querySelectorAll('[role="option"]')).toHaveLength(0);
    expect(grid.textContent).toContain('SUM(number1, [number2], ...)');

    // The same frame without the state: a plain entry is offered no name and explained by no hint (PROVING.md §8).
    const plain = await mount(new TestFormulaCalculator());
    await typeInto(plain.grid, 'su');
    expect(plain.grid.querySelectorAll('[role="option"]')).toHaveLength(0);
    await typeInto(plain.grid, 'm(');
    expect(plain.grid.textContent).not.toContain('number1');
  });
});
