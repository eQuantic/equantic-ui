/**
 * What a language service says inside a line, in the browser's DOM (#1124): the hint among the runs of its line, as wide
 * as the cells the engine counts for it, and the caret and the clipboard past it. The C# twin is CodeInlayHintsViewTests,
 * which draws the same component on Photon, and the rules of the cells are CodeInlayHintsTests.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { HtmlNode } from '../core/types';
import { Reconciler } from '../dom/reconciler';
import { resetShortcuts } from '../dom/shortcuts';
import { CodeEditor } from './components/CodeEditor';
import { CodeInlayHint } from './components/CodeInlayHint';
import { CodePosition } from './components/CodePosition';
import { CodeRange } from './components/CodeRange';
import { photonTheme } from './design-system.generated';
import { lowerVisualNode } from './lowering';
import { setPhotonTheme } from './photon-context';
import { rendersOfOnePage } from './test-positions';
import { TypeScale } from './value-types';

const ADVANCE = 7;
const context = {
  theme: photonTheme,
  textPrimary: photonTheme.textPrimary,
  typeScale: TypeScale.none,
  density: 'comfortable',
  measureText: (text: string) => text.length * ADVANCE,
  monoAdvance: () => ADVANCE,
};

const SOURCE = 'var total = Add(1);';
const TOTAL = new CodeInlayHint(new CodePosition(0, 9), ': int', 'type');
const AMOUNT = new CodeInlayHint(new CodePosition(0, 16), 'amount:', 'parameter');

const saying = (...hints: CodeInlayHint[]) => {
  const service = {
    asked: 0,
    async hintsAsync(): Promise<CodeInlayHint[]> {
      service.asked++;
      return hints;
    },
  };
  return service;
};

class Page {
  readonly editor: CodeEditor;
  readonly parent = document.createElement('div');
  private readonly reconciler = new Reconciler();
  private readonly render = rendersOfOnePage();
  private mounted: HtmlNode | null = null;

  constructor(text: string, provider: ReturnType<typeof saying>) {
    this.editor = new CodeEditor(text, 'csharp');
    this.editor.inlayHintProviders = [provider as never];
    document.body.appendChild(this.parent);
    this.draw();
    // As the tree does with what stays in it.
    this.editor.notifyMounted();
  }

  draw(): void {
    const next = this.render(() =>
      lowerVisualNode(this.editor.build(context as never) as never, context as never),
    );
    this.reconciler.reconcile(this.parent, this.mounted, next);
    this.mounted = next;
  }

  async settle(): Promise<void> {
    await vi.advanceTimersByTimeAsync(300);
    this.draw();
  }

  /** The runs of code and the hints of the first line, in the order they are drawn: a line is one text, whose uncoloured
   * runs are its own words. */
  line(): string[] {
    const walk = document.createTreeWalker(this.parent, NodeFilter.SHOW_TEXT);
    const runs: string[] = [];
    while (walk.nextNode()) {
      const at = walk.currentNode;
      if (!at.parentElement!.closest('textarea') && at.textContent) runs.push(at.textContent);
    }
    return runs.slice(runs.findIndex((run) => run.startsWith('var')));
  }
}

describe('what a language service says inside a line', () => {
  beforeEach(() => {
    vi.useFakeTimers();
    setPhotonTheme(photonTheme as never);
  });
  afterEach(() => {
    vi.useRealTimers();
    resetShortcuts();
    document.body.replaceChildren();
  });

  it('is drawn between the characters it stands between', async () => {
    const page = new Page(SOURCE, saying(TOTAL, AMOUNT));
    expect(page.line().join('')).toBe(SOURCE);

    await page.settle();
    expect(page.line().join('')).toBe('var total: int = Add(amount:1);');
    expect(page.line()).toContain('amount:');
  });

  it('moves the caret and the bands along by the cells it takes', async () => {
    const page = new Page(SOURCE, saying(AMOUNT));
    const { editor } = page.editor;
    const at = new CodePosition(0, 16);
    const before = editor.caretRect(at).x;
    await page.settle();

    const { cells } = editor.inlayHints.items[0];
    expect(editor.caretRect(at).x).toBeCloseTo(before + cells * ADVANCE);
    editor.selection = new CodeRange(new CodePosition(0, 15), at);
    expect(editor.selectionBandsIn(0, 0)[0].width).toBeCloseTo(ADVANCE);
  });

  it('is in no copy, no search and nothing a screen reader hears', async () => {
    const page = new Page(SOURCE, saying(TOTAL, AMOUNT));
    await page.settle();
    const { editor } = page.editor;

    editor.selectAll();
    expect(editor.copyText()).toBe(SOURCE);
    expect(editor.reading.text).toBe(SOURCE);
    const label = [...page.parent.querySelectorAll('span')].find(
      (span) => span.textContent === 'amount:',
    )!;
    expect(label.closest('[aria-hidden="true"]')).not.toBeNull();
    expect(page.parent.querySelector('textarea')!.value).not.toContain('amount:');
  });

  it('goes when it is turned off, and nothing is asked meanwhile', async () => {
    const service = saying(AMOUNT);
    const page = new Page(SOURCE, service);
    await page.settle();
    const { asked } = service;

    page.editor.showInlayHints = false;
    page.draw();
    await page.settle();
    expect(page.line().join('')).toBe(SOURCE);
    expect(service.asked).toBe(asked);
  });
});
