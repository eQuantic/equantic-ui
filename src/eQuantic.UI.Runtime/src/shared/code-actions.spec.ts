/**
 * The code editor's light bulb, its list of actions and its formatting, in the browser's DOM (#1122): the bulb a press
 * opens, ⌘. in the code, the row the code's input points a screen reader at, and what the app hears. The C# twin is
 * CodeActionViewTests, which drives the same component on Photon, and the sessions' own rules are CodeActionsTests and
 * CodeFormattingTests.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { HtmlNode } from '../core/types';
import { Reconciler } from '../dom/reconciler';
import { resetShortcuts } from '../dom/shortcuts';
import { CodeAction } from './components/CodeAction';
import { CodeActionRequest } from './components/CodeActionRequest';
import { CodeCompletionItem } from './components/CodeCompletionItem';
import { CodeCompletionList } from './components/CodeCompletionList';
import { CodeDocumentEdit } from './components/CodeDocumentEdit';
import { CodeEditor } from './components/CodeEditor';
import { CodeFormattingRequest } from './components/CodeFormattingRequest';
import { CodePosition } from './components/CodePosition';
import { CodeRange } from './components/CodeRange';
import { CodeTextEdit } from './components/CodeTextEdit';
import { ICodeActionProvider } from './interface-defaults';
import { lowerVisualNode } from './lowering';
import { setPhotonTheme } from './photon-context';
import { rendersOfOnePage } from './test-positions';
import { materializeTheme } from './theme-bridge';
import photonData from './theme-bridge.photon.json';
import { TypeScale } from './value-types';

const theme = materializeTheme(photonData as never);
const context = {
  theme,
  textPrimary: theme.textPrimary,
  typeScale: TypeScale.none,
  density: 'comfortable',
  measureText: (text: string) => text.length * 7,
  monoAdvance: () => 7,
};

const on = (line: number, from: number, to: number): CodeRange =>
  new CodeRange(new CodePosition(line, from), new CodePosition(line, to));

/** An editor mounted as a page mounts it, drawn again after everything done to it. */
class Page {
  readonly editor: CodeEditor;
  readonly parent = document.createElement('div');
  private readonly reconciler = new Reconciler();
  private readonly render = rendersOfOnePage();
  private mounted: HtmlNode | null = null;

  constructor(first: string, configure: (editor: CodeEditor) => void) {
    // Lines under it, so a list has the room of a few rows.
    this.editor = new CodeEditor(first + '\n'.repeat(12), 'csharp');
    configure(this.editor);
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

  get code(): HTMLTextAreaElement {
    return this.parent.querySelector('textarea')!;
  }

  get bulb(): HTMLElement | null {
    return this.parent.querySelector<HTMLElement>('[aria-label="Show code actions"]');
  }

  get rows(): HTMLElement[] {
    return [...this.parent.querySelectorAll<HTMLElement>('[role="option"]')];
  }

  /** The row the code's input points a screen reader at. */
  get current(): string | null {
    const id = this.code.getAttribute('aria-activedescendant');
    return id ? document.getElementById(id)!.getAttribute('aria-label') : null;
  }

  /** Lets the pause pass and the answers arrive, and draws what they changed. */
  async settle(): Promise<void> {
    await vi.advanceTimersByTimeAsync(300);
    this.draw();
  }

  async focus(line: number, column: number): Promise<void> {
    this.code.focus();
    this.editor.editor.selection = new CodeRange(new CodePosition(line, column));
    await this.settle();
  }

  async key(key: string, held: KeyboardEventInit = {}): Promise<boolean> {
    const event = new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true, ...held });
    this.code.dispatchEvent(event);
    await this.settle();
    return event.defaultPrevented;
  }

  /** A press as a mouse makes it. Answers whether the browser would have moved the keyboard. */
  async press(at: HTMLElement): Promise<boolean> {
    at.dispatchEvent(new MouseEvent('pointerdown', { bubbles: true, cancelable: true }));
    const down = new MouseEvent('mousedown', { bubbles: true, cancelable: true });
    at.dispatchEvent(down);
    at.dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true }));
    await this.settle();
    return !down.defaultPrevented;
  }

  /** The text without the lines the page put under it. */
  get text(): string {
    return this.editor.editor.document.text.slice(0, -12);
  }
}

const writes = (title: string, text: string, document: string | null = null): CodeAction => {
  const action = new CodeAction(title);
  action.kind = 'quickFix';
  const edit = new CodeDocumentEdit([new CodeTextEdit(on(0, 0, 5), text)]);
  if (document) edit.document = document;
  action.edits = [edit];
  return action;
};

const cannot = (title: string, why: string): CodeAction => {
  const action = new CodeAction(title);
  action.kind = 'extract';
  action.disabledReason = why;
  return action;
};

/** Offers what it is given, and completes nothing, as a provider written over the SDK's packages does. */
const offers = (...actions: CodeAction[]) => ({
  asked: [] as string[],
  async actionsAsync(request: CodeActionRequest): Promise<CodeAction[]> {
    this.asked.push(request.trigger);
    return actions;
  },
  resolveActionAsync(action: CodeAction, cancellation: unknown): Promise<CodeAction> {
    return ICodeActionProvider.resolveActionAsync(this, action, cancellation);
  },
});

const control = { ctrlKey: true };

beforeEach(() => {
  vi.useFakeTimers();
  setPhotonTheme(theme as never);
});

afterEach(() => {
  document.body.innerHTML = '';
  resetShortcuts();
  vi.useRealTimers();
});

describe('the light bulb', () => {
  it('is lit once the caret rests in the code, and a press on it lists what can be done', async () => {
    const provider = offers(writes('Fix it', 'sum'), writes('Other', 'all'));
    const heard: string[] = [];
    const page = new Page('total = 1;', (editor) => {
      editor.actionProviders = [provider];
      editor.onChanged = (text: string) => heard.push(text);
    });
    await page.settle();
    expect(page.bulb).toBeNull();
    await page.focus(0, 2);
    expect(provider.asked).toEqual(['automatic']);
    expect(page.bulb).not.toBeNull();

    expect(await page.press(page.bulb!)).toBe(false);
    expect(document.activeElement).toBe(page.code);
    expect(page.rows.map((row) => row.getAttribute('aria-label'))).toEqual(['Fix it', 'Other']);
    expect(page.current).toBe('Fix it');

    await page.press(page.rows[1]);
    expect(page.text).toBe('all = 1;');
    expect(heard).toHaveLength(1);
    expect(page.rows).toEqual([]);
  });
});

describe('the list', () => {
  it('opens on Ctrl+., walks past what cannot run, and Enter writes and hands the rest to the app', async () => {
    const elsewhere: string[] = [];
    const ran: string[] = [];
    const both = writes('Everywhere', 'sum');
    both.edits = [...both.edits, writes('', 'sum', 'Other.cs').edits[0]];
    both.run = () => ran.push(page.text);
    const page: Page = new Page('total = 1;', (editor) => {
      editor.actionProviders = [
        offers(writes('Fix it', 'all'), cannot('Extract method', 'Select an expression'), both),
      ];
      editor.onEditRequested = (edits: CodeDocumentEdit[]) =>
        elsewhere.push(...edits.map((edit) => `${edit.document} ${edit.edits[0].text}`));
    });
    await page.focus(0, 2);
    expect(await page.key('.', control)).toBe(true);

    // The fixes first, whoever answered them where, and what cannot run where its kind stands.
    const names = page.rows.map((row) => row.getAttribute('aria-label'));
    expect(names).toEqual(['Fix it', 'Everywhere', 'Extract method, Select an expression']);
    // It says so and is no disabled button, whose press a browser gives nobody to cancel: the code keeps the keyboard.
    expect(page.rows[2].getAttribute('aria-disabled')).toBe('true');
    expect((page.rows[2] as HTMLButtonElement).disabled).toBe(false);
    expect(await page.press(page.rows[2])).toBe(false);
    expect(page.rows).toHaveLength(3);
    expect(document.activeElement).toBe(page.code);
    await page.key('ArrowDown');
    expect(page.current).toBe('Everywhere');
    await page.key('ArrowDown');
    expect(page.current).toBe('Everywhere');

    expect(await page.key('Enter')).toBe(true);
    expect(page.text).toBe('sum = 1;');
    expect(elsewhere).toEqual(['Other.cs sum']);
    expect(ran).toEqual(['sum = 1;']);
    page.editor.editor.undo();
    expect(page.text).toBe('total = 1;');
  });

  it('closes on Escape and leaves the text as it was', async () => {
    const page = new Page(
      'total = 1;',
      (editor) => (editor.actionProviders = [offers(writes('Fix', 'sum'))]),
    );
    await page.focus(0, 2);
    await page.key('.', control);
    expect(page.rows).toHaveLength(1);
    expect(await page.key('Escape')).toBe(true);
    expect(page.rows).toEqual([]);
    expect(page.text).toBe('total = 1;');
  });

  it('says that nothing can be done, in a live region, and leaves the chord to the page with no provider', async () => {
    const page = new Page('total = 1;', (editor) => (editor.actionProviders = [offers()]));
    await page.focus(0, 2);
    expect(await page.key('.', control)).toBe(true);
    const said = [...page.parent.querySelectorAll('[aria-live="polite"]')].map(
      (region) => region.textContent,
    );
    expect(said).toContain('No code actions available');

    const none = new Page('total = 1;', () => {});
    await none.focus(0, 2);
    expect(await none.key('.', control)).toBe(false);
  });
});

describe('an action that writes nothing here', () => {
  it('leaves the bulb there again, the caret where it was', async () => {
    let ran = 0;
    const action = new CodeAction('Run the tests');
    action.run = () => ran++;
    const provider = offers(action);
    const page = new Page('total = 1;', (editor) => (editor.actionProviders = [provider]));
    await page.focus(0, 2);
    await page.press(page.bulb!);
    await page.press(page.rows[0]);
    expect(ran).toBe(1);
    expect(provider.asked).toEqual(['automatic', 'automatic']);
    expect(page.bulb).not.toBeNull();
    expect(page.rows).toEqual([]);
  });
});

describe('a completion the app opens', () => {
  it('takes the place of the list, and has the keys', async () => {
    let ran = 0;
    const action = new CodeAction('Run the tests');
    action.run = () => ran++;
    const page = new Page('total = to;', (editor) => {
      editor.actionProviders = [offers(action)];
      editor.completions = [
        {
          triggerCharacters: [],
          completeAsync: async () => new CodeCompletionList([new CodeCompletionItem('total')]),
        },
      ];
    });
    await page.focus(0, 10);
    await page.key('.', control);
    expect(page.rows).toHaveLength(1);

    expect(page.editor.editor.completion.invoke()).toBe(true);
    await page.settle();
    expect(page.editor.editor.actions.isOpen).toBe(false);
    expect(page.rows).toHaveLength(1);
    expect(await page.key('Enter')).toBe(true);
    expect(page.text).toBe('total = total;');
    expect(ran).toBe(0);
  });
});

describe('the formatting', () => {
  it('writes a line once for two selections in it, asking again about the two as one', async () => {
    const asked: string[] = [];
    const failed: string[] = [];
    const page = new Page('a = b\nc', (editor) => {
      editor.formattingProviders = [
        {
          async formatAsync({ document, range }: CodeFormattingRequest): Promise<CodeTextEdit[]> {
            const { start, end } = range!;
            asked.push(`${start.line}:${start.column}-${end.line}:${end.column}`);
            const edits: CodeTextEdit[] = [];
            for (let line = start.line; line <= end.line; line++)
              edits.push(
                new CodeTextEdit(
                  on(line, 0, document.line(line).length),
                  `  ${document.line(line)}`,
                ),
              );
            return edits;
          },
        },
      ];
    });
    const code = page.editor.editor;
    code.formatting.failed = (error: Error) => failed.push(error.message);
    await page.focus(0, 0);
    code.selections = [on(0, 0, 1), on(0, 4, 5)];
    expect(await page.key('k', control)).toBe(true);
    expect(await page.key('f', control)).toBe(true);
    expect(code.find.isOpen, 'the find bar takes its key only on its own').toBe(false);
    expect(failed).toEqual([]);
    expect(code.document.line(0)).toBe('  a = b');
    expect(code.document.line(1)).toBe('c');
    expect(asked).toEqual(['0:0-0:1', '0:4-0:5', '0:0-0:5']);
    code.undo();
    expect(page.text).toBe('a = b\nc');
  });

  it('writes only what differs, and the app hears it once', async () => {
    const heard: string[] = [];
    const asked: string[] = [];
    const page = new Page('if (x) {\nreturn  1;\n}', (editor) => {
      editor.formattingProviders = [
        {
          async formatAsync(request: CodeFormattingRequest): Promise<CodeTextEdit[]> {
            asked.push(request.range ? 'selection' : 'document');
            return [
              new CodeTextEdit(
                new CodeRange(CodePosition.start, request.document.end),
                'if (x) {\n    return 1;\n}' + '\n'.repeat(12),
              ),
            ];
          },
        },
      ];
      editor.onChanged = (text: string) => heard.push(text);
    });
    await page.focus(1, 6);
    expect(await page.key('F', { shiftKey: true, altKey: true })).toBe(true);
    expect(page.text).toBe('if (x) {\n    return 1;\n}');
    expect(heard).toEqual([page.editor.editor.document.text]);
    const caret = page.editor.editor.caret;
    expect([caret.line, caret.column]).toEqual([1, 10]);
    page.editor.editor.undo();
    expect(page.text).toBe('if (x) {\nreturn  1;\n}');
    expect(asked).toEqual(['document']);
  });
});
