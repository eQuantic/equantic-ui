/**
 * The lines pinned over the code in the browser's DOM (#1126): inside the scroll view that moves the code, held at its top
 * by the page with no height of their own, and the room the caret keeps so it is never brought behind them. The C# twin is
 * CodePinnedScopesViewTests, which draws the same component on Photon, and which lines are pinned is CodePinnedScopesTests.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { HtmlNode } from '../core/types';
import { Reconciler } from '../dom/reconciler';
import { resetShortcuts } from '../dom/shortcuts';
import { CodeEditor } from './components/CodeEditor';
import { CodePosition } from './components/CodePosition';
import { CodeRange } from './components/CodeRange';
import { CodeSymbol } from './components/CodeSymbol';
import { photonTheme } from './design-system.generated';
import { lowerVisualNode } from './lowering';
import { mark } from './lowering/text-door';
import { setPhotonTheme } from './photon-context';
import { rendersOfOnePage } from './test-positions';
import { EdgeInsets, SizeValue, Space, TypeScale } from './value-types';

const ADVANCE = 7;
const context = {
  theme: photonTheme,
  textPrimary: photonTheme.textPrimary,
  typeScale: TypeScale.none,
  density: 'comfortable',
  measureText: (text: string) => text.length * ADVANCE,
  monoAdvance: () => ADVANCE,
};

/** A class over the whole file, and in it a method from line 2 to line 21. */
const SOURCE = [
  'class Ledger',
  '{',
  '    void Post()',
  '    {',
  ...Array.from({ length: 17 }, (_, at) => `        Add(${at});`),
  '    }',
  ...Array.from({ length: 60 }, (_, at) => `    int f${at};`),
  '}',
].join('\n');

const symbol = (line: number, column: number, last: number) =>
  new CodeSymbol(
    `s${line}`,
    'method',
    new CodeRange(new CodePosition(line, 0), new CodePosition(last, 5)),
    new CodeRange(new CodePosition(line, column)),
  );

const outline = { symbolsAsync: async () => [symbol(0, 6, 82), symbol(2, 9, 21)] };

const css = (element: Element, property: string): string =>
  getComputedStyle(element).getPropertyValue(property);

class Page {
  readonly editor: CodeEditor;
  readonly parent = document.createElement('div');
  private readonly reconciler = new Reconciler();
  private readonly render = rendersOfOnePage();
  private mounted: HtmlNode | null = null;

  constructor(set: (editor: CodeEditor) => void = () => {}) {
    this.editor = new CodeEditor(SOURCE, 'csharp');
    this.editor.height = SizeValue.fill;
    this.editor.symbolProviders = [outline as never];
    set(this.editor);
    document.body.appendChild(this.parent);
    this.draw();
  }

  draw(): void {
    const next = this.render(() =>
      lowerVisualNode(this.editor.build(context as never) as never, context as never),
    );
    this.reconciler.reconcile(this.parent, this.mounted, next);
    this.mounted = next;
  }

  /** What a scroll tells the editor, `lines` of its code over a view 400 tall. */
  async scrolledTo(lines: number): Promise<void> {
    await vi.advanceTimersByTimeAsync(0);
    const { grid } = this.editor.editor;
    const offset = grid.origin.y + lines * grid.cell.height;
    Object.assign(this.editor, { _offset: offset, _viewport: 400, _viewportWidth: 600 });
    this.draw();
  }

  get pinned(): HTMLElement {
    return this.parent.querySelector<HTMLElement>('[data-eq-pinned]')!;
  }

  /** The pinned lines in the order they are painted, as the text of each and how far down it stands. */
  get lines(): string[] {
    const { height } = this.editor.editor.grid.cell;
    return this.presses.map((press) => {
      const top = parseFloat(
        css(press.closest<HTMLElement>('[class]')!.parentElement!, 'top') || '0',
      );
      return `${press.textContent!.trim()}@${Math.round((top / height) * 100) / 100}`;
    });
  }

  get presses(): HTMLElement[] {
    return [...this.pinned.querySelectorAll<HTMLElement>('[role="button"], button')];
  }
}

describe('the lines pinned over the code', () => {
  beforeEach(() => {
    vi.useFakeTimers();
    setPhotonTheme(photonTheme as never);
  });
  afterEach(() => {
    vi.useRealTimers();
    resetShortcuts();
    document.body.replaceChildren();
  });

  it('are held at the top of the scroll view that moves the code, and take none of its room', async () => {
    const page = new Page();
    await page.scrolledTo(5);

    expect(css(page.pinned, 'position')).toBe('sticky');
    expect(css(page.pinned, 'top')).toBe('0px');
    const [layer] = page.pinned.firstElementChild!.children;
    expect(css(layer, 'height')).toBe('0px');
    expect(page.pinned.nextElementSibling!.querySelector('.eq-code-surface')).not.toBeNull();
    // Out of what a screen reader reads, which has the code whole.
    expect(layer.closest('[aria-hidden="true"]')).not.toBeNull();
  });

  it('are the ones the view is inside, each under the one around it and painted before it', async () => {
    const page = new Page();
    await page.scrolledTo(0);
    expect(page.lines).toEqual([]);

    await page.scrolledTo(5);
    expect(page.lines).toEqual(['3    void Post()@1', '1class Ledger@0']);

    await page.scrolledTo(20.5);
    expect(page.lines).toEqual(['3    void Post()@0.5', '1class Ledger@0']);

    await page.scrolledTo(30);
    expect(page.lines).toEqual(['1class Ledger@0']);
  });

  it('go to their line when pressed, and are no stop of the Tab key', async () => {
    const page = new Page();
    await page.scrolledTo(10);
    const [method] = page.presses;
    expect(method.getAttribute('tabindex')).not.toBe('0');

    method.click();
    const { editor } = page.editor;
    expect([editor.selection.focus.line, editor.selection.focus.column]).toEqual([2, 9]);
  });

  it('are never over a caret that is brought into view', async () => {
    const page = new Page((editor) => (editor.autofocus = true));
    await page.scrolledTo(10);
    const { editor } = page.editor;
    const room = () =>
      css(page.parent.querySelector('.eq-code-caret')!, 'scroll-margin') ||
      page.parent.querySelector('.eq-code-caret')!.getAttribute('style');

    editor.selection = new CodeRange(new CodePosition(12, 3));
    page.draw();
    expect(room()).toContain(`${2 * editor.grid.cell.height}px 0 0 0`);

    editor.selection = new CodeRange(new CodePosition(0, 3));
    page.draw();
    expect(room()).not.toContain('scroll-margin');
  });

  it('ask for their room as the server writes it, a step of the scale included', () => {
    const style = (room: EdgeInsets) => mark(0, 0, 2, 20, 'eq-code-caret', 'red', 0, room).attributes['style'];

    expect(style(new EdgeInsets(1, 36, 2, 4.5))).toContain('pointer-events:none;scroll-margin:36px 2px 4.5px 1px;');
    expect(style(new EdgeInsets(0, new Space('s4', 1), 0, 0))).toContain('scroll-margin:var(--eq-space-s4) 0 0 0;');
    expect(style(new EdgeInsets())).not.toContain('scroll-margin');
  });

  it('are none when they are turned off', async () => {
    const page = new Page((editor) => (editor.pinScopes = false));
    await page.scrolledTo(5);
    expect(page.lines).toEqual([]);
  });
});
