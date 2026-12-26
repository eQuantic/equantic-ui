/**
 * The code editor's rename and the wash under the places of a name, in the browser's DOM (#1121): F2, the field a
 * person types in, Enter and Escape, and what is asked while the caret rests. The C# twin is CodeRenameFieldTests,
 * which drives the same component on Photon, and the sessions' own rules are CodeRenameTests and CodeOccurrencesTests.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { HtmlNode } from '../core/types';
import { installFocusManager, resetFocusManager } from '../dom/focus-manager';
import { Reconciler } from '../dom/reconciler';
import { resetShortcuts } from '../dom/shortcuts';
import { CodeDocument } from './components/CodeDocument';
import { CodeDocumentEdit } from './components/CodeDocumentEdit';
import { CodeEditor } from './components/CodeEditor';
import { CodeOccurrence } from './components/CodeOccurrence';
import { CodePosition } from './components/CodePosition';
import { CodeRange } from './components/CodeRange';
import { CodeRenameEdits } from './components/CodeRenameEdits';
import { CodeRenameTarget } from './components/CodeRenameTarget';
import { CodeSearch } from './components/CodeSearch';
import { CodeTextEdit } from './components/CodeTextEdit';
import { ElementRoots, enterPass, exitPass } from './element-roots';
import { lowerVisualNode } from './lowering';
import { setPhotonTheme } from './photon-context';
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
  // One for the page's life, as a page keeps it: made anew at each draw, the code's input was replaced and lost the keyboard.
  private readonly roots = new ElementRoots(null);
  private mounted: HtmlNode | null = null;

  constructor(text: string, configure: (editor: CodeEditor) => void = () => {}) {
    this.editor = new CodeEditor(text, 'csharp');
    this.editor.matchBrackets = false;
    configure(this.editor);
    document.body.appendChild(this.parent);
    this.draw();
  }

  draw(): void {
    enterPass(this.roots, null, true);
    let next: HtmlNode;
    try {
      next = lowerVisualNode(this.editor.build(context as never) as never, context as never);
    } finally {
      exitPass();
    }
    this.reconciler.reconcile(this.parent, this.mounted, next);
    this.mounted = next;
  }

  get code(): HTMLTextAreaElement {
    return this.parent.querySelector('textarea')!;
  }

  get field(): HTMLInputElement | null {
    return this.parent.querySelector<HTMLInputElement>('input[aria-label="New name"]');
  }

  /** Lets the answers out arrive, and draws what they changed. */
  async settle(): Promise<void> {
    await vi.advanceTimersByTimeAsync(60);
    this.draw();
  }

  async press(at: HTMLElement, key: string): Promise<boolean> {
    at.focus();
    const event = new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true });
    at.dispatchEvent(event);
    await this.settle();
    return event.defaultPrevented;
  }

  async type(text: string): Promise<void> {
    this.field!.value = text;
    this.field!.dispatchEvent(new Event('input', { bubbles: true }));
    await this.settle();
  }

  async caret(line: number, column: number): Promise<void> {
    this.editor.editor.selection = new CodeRange(new CodePosition(line, column));
    await this.settle();
  }

  get text(): string {
    return this.editor.editor.document.text;
  }
}

/** Answers as a language service does: a name at 0:0-0:5, and its two places in this document and one in another. */
class Service {
  readonly asked: string[] = [];

  async prepareAsync(_: CodeDocument, at: CodePosition): Promise<CodeRenameTarget | null> {
    this.asked.push(`prepare ${at.line}:${at.column}`);
    return at.column > 14 ? CodeRenameTarget.refused('A number has no name.') : null;
  }

  async renameAsync(_: CodeDocument, at: CodePosition, name: string): Promise<CodeRenameEdits> {
    this.asked.push(`rename ${at.line}:${at.column} ${name}`);
    const elsewhere = new CodeDocumentEdit([new CodeTextEdit(on(3, 0, 5), name)]);
    elsewhere.document = 'Other.cs';
    return new CodeRenameEdits([
      new CodeDocumentEdit([
        new CodeTextEdit(on(0, 8, 13), name),
        new CodeTextEdit(on(0, 0, 5), name),
      ]),
      elsewhere,
    ]);
  }
}

beforeEach(() => {
  vi.useFakeTimers();
  setPhotonTheme(theme as never);
  resetFocusManager();
  installFocusManager();
});

afterEach(() => {
  document.body.innerHTML = '';
  resetFocusManager();
  resetShortcuts();
  vi.useRealTimers();
});

describe('the rename', () => {
  it('opens a field at the name on F2, and Enter writes every place and hands the others to the app', async () => {
    const service = new Service();
    const elsewhere: string[] = [];
    const changes: string[] = [];
    const page = new Page('total = total + 1;', (editor) => {
      editor.renameProviders = [service];
      editor.onChanged = (text: string) => changes.push(text);
      editor.onEditRequested = (edits: CodeDocumentEdit[]) =>
        elsewhere.push(...edits.map((edit) => `${edit.document} ${edit.edits[0].text}`));
    });
    await page.caret(0, 2);
    expect(await page.press(page.code, 'F2')).toBe(true);
    expect(page.field!.value).toBe('total');

    await page.type('sum');
    await page.press(page.field!, 'Enter');

    expect(page.text).toBe('sum = sum + 1;');
    expect(changes).toEqual(['sum = sum + 1;']);
    expect(elsewhere).toEqual(['Other.cs sum']);
    expect(service.asked).toEqual(['prepare 0:2', 'rename 0:2 sum']);
    expect(page.field).toBeNull();
    await page.settle();
    expect(document.activeElement).toBe(page.code);

    page.editor.editor.undo();
    expect(page.text).toBe('total = total + 1;');
  });

  it('leaves the text as it was on Escape', async () => {
    const page = new Page(
      'total = total + 1;',
      (editor) => (editor.renameProviders = [new Service()]),
    );
    await page.caret(0, 2);
    await page.press(page.code, 'F2');
    await page.type('sum');
    expect(await page.press(page.field!, 'Escape')).toBe(true);
    expect(page.field).toBeNull();
    expect(page.text).toBe('total = total + 1;');
    await page.settle();
    expect(document.activeElement).toBe(page.code);
  });

  it('says why a name cannot be renamed, in a live region', async () => {
    const page = new Page(
      'total = total + 1;',
      (editor) => (editor.renameProviders = [new Service()]),
    );
    await page.caret(0, 16);
    await page.press(page.code, 'F2');
    expect(page.field).toBeNull();
    const said = [...page.parent.querySelectorAll('[aria-live="polite"]')].map(
      (region) => region.textContent,
    );
    expect(said).toContain('A number has no name.');
  });

  it('keeps its field when a closing palette gives the code the keyboard back', async () => {
    const page = new Page(
      'total = total + 1;',
      (editor) => (editor.renameProviders = [new Service()]),
    );
    await page.caret(0, 2);
    expect(page.editor.editor.execute('rename')).toBe(true);
    // The answer is in before the pass that takes the palette away, whose trap then focuses what had the focus.
    await vi.advanceTimersByTimeAsync(0);
    page.draw();
    page.code.focus();
    await page.settle();
    expect(page.field).not.toBeNull();
    expect(document.activeElement).toBe(page.field);

    page.code.focus();
    await page.settle();
    expect(page.field).toBeNull();
  });

  it('leaves the keyboard in the find’s field when a step takes the caret off the name', async () => {
    const page = new Page(
      'total = total + 1;\nif (total > 0) return;\nif (total > 1) return;',
      (editor) => (editor.renameProviders = [new Service()]),
    );
    const { find } = page.editor.editor;
    find.search = new CodeSearch('if');
    find.open();
    await page.caret(0, 2);
    await page.press(page.code, 'F2');
    expect(document.activeElement).toBe(page.field);

    await page.settle();
    const bar = page.parent.querySelector<HTMLInputElement>('input[aria-label="Find"]')!;
    bar.focus();
    await page.settle();
    expect(page.field).not.toBeNull();
    find.next();
    await page.settle();
    expect(page.field).toBeNull();
    await page.settle();
    expect(document.activeElement).toBe(bar);
  });

  it('closes a field a button opened when the keyboard goes from it to the code', async () => {
    const page = new Page(
      'total = total + 1;',
      (editor) => (editor.renameProviders = [new Service()]),
    );
    const button = document.createElement('button');
    document.body.appendChild(button);
    button.focus();
    expect(page.editor.editor.execute('rename')).toBe(true);
    await page.settle();
    await page.settle();
    expect(document.activeElement).toBe(page.field);

    page.code.focus();
    await page.settle();
    expect(page.field).toBeNull();
  });

  it('leaves F2 to the page with no provider', async () => {
    const page = new Page('total = 1;');
    await page.caret(0, 2);
    expect(await page.press(page.code, 'F2')).toBe(false);
  });
});

describe('the places of a name', () => {
  const places = (page: Page): string[] =>
    page.editor.editor.occurrences.items.map(
      (item: CodeOccurrence) => `${item.range.start.column}/${item.kind}`,
    );

  it('are the text’s own with no provider, once the caret rests', async () => {
    const page = new Page('total = total + totals;');
    page.editor.editor.selection = new CodeRange(new CodePosition(0, 2));
    expect(places(page)).toEqual([]);
    await page.settle();
    expect(places(page)).toEqual(['0/text', '8/text']);
  });

  it('are a provider’s, the written one washed apart', async () => {
    const page = new Page('total = total + 1;', (editor) => {
      editor.occurrenceProviders = [
        {
          occurrencesAsync: async () => [
            new CodeOccurrence(on(0, 8, 13), 'read'),
            new CodeOccurrence(on(0, 0, 5), 'write'),
          ],
        },
      ];
    });
    // The boxes drawn in the code: two of one place each, alike but for the class of their colour.
    const boxes = (): string[] =>
      [...page.parent.querySelectorAll('.eq-code-surface .eq-box')].map((box) => box.className);
    const before = boxes();
    await page.caret(0, 2);
    expect(places(page)).toEqual(['0/write', '8/read']);
    const washes = boxes().filter((box) => !before.includes(box));
    expect(washes).toHaveLength(2);
    expect(washes[0]).not.toBe(washes[1]);

    page.editor.editor.insert('x');
    page.draw();
    expect(boxes().filter((box) => washes.includes(box))).toEqual([]);
  });
});
