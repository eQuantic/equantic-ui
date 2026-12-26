/**
 * The code editor's find bar in the browser's DOM (#1120): what a person types and presses, what the bar says to a
 * screen reader through the elements it lowers to, and the chords of each keyboard tradition. The C# twin is
 * CodeFindBarTests, which drives the same component on Photon, and the searches and replacements themselves are held
 * to .NET's by the conformance suite's CodeFindTwinTests.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { HtmlNode } from '../core/types';
import { Reconciler } from '../dom/reconciler';
import { resetShortcuts } from '../dom/shortcuts';
import { CodeDiff } from './components/CodeDiff';
import { CodeEditor } from './components/CodeEditor';
import { CodeSearch } from './components/CodeSearch';
import { ElementRoots, enterPass, exitPass } from './element-roots';
import { lowerVisualNode } from './lowering';
import { setPhotonTheme } from './photon-context';
import { materializeTheme } from './theme-bridge';
import photonData from './theme-bridge.photon.json';
import { TypeScale } from './value-types';

const theme = materializeTheme(photonData as never);
const context = {
  theme,
  typeScale: TypeScale.none,
  textPrimary: theme.textPrimary,
  density: 'comfortable',
  measureText: (text: string) => text.length * 7,
  monoAdvance: () => 7,
};

/** An editor mounted as a page mounts it, drawn again after everything done to it. */
class Page {
  readonly editor: CodeEditor;
  readonly parent = document.createElement('div');
  private readonly reconciler = new Reconciler();
  private mounted: HtmlNode | null = null;

  /** `shown` stands in the page in the editor's place, when it is something else that holds code. */
  constructor(
    text: string,
    configure: (editor: CodeEditor) => void = () => {},
    private readonly shown?: CodeDiff,
  ) {
    this.editor = new CodeEditor(text, 'csharp');
    configure(this.editor);
    document.body.appendChild(this.parent);
    this.draw();
  }

  draw(): void {
    enterPass(new ElementRoots(null), null, true);
    let next: HtmlNode;
    try {
      const shown = this.shown ?? this.editor;
      next = lowerVisualNode(shown.build(context as never) as never, context as never);
    } finally {
      exitPass();
    }
    this.reconciler.reconcile(this.parent, this.mounted, next);
    this.mounted = next;
  }

  get code(): HTMLTextAreaElement {
    return this.parent.querySelector('textarea')!;
  }

  field(label: string): HTMLInputElement {
    return this.parent.querySelector<HTMLInputElement>(`input[aria-label="${label}"]`)!;
  }

  button(label: string): HTMLElement {
    return this.parent.querySelector<HTMLElement>(
      `button[aria-label="${label}"], [role="button"][aria-label="${label}"]`,
    )!;
  }

  press(at: HTMLElement, key: string, modifiers: KeyboardEventInit = {}): boolean {
    at.focus();
    const event = new KeyboardEvent('keydown', {
      key,
      bubbles: true,
      cancelable: true,
      ...modifiers,
    });
    at.dispatchEvent(event);
    this.draw();
    return event.defaultPrevented;
  }

  type(label: string, text: string): void {
    const field = this.field(label);
    field.focus();
    field.value = text;
    field.dispatchEvent(new Event('input', { bubbles: true }));
    this.draw();
  }

  click(label: string): void {
    this.button(label).click();
    this.draw();
  }

  /** What the bar's live regions hold. */
  get said(): string[] {
    return [...this.parent.querySelectorAll('[aria-live="polite"]')].map(
      (region) => region.textContent ?? '',
    );
  }

  get text(): string {
    return this.editor.editor.document.text;
  }

  get selected(): string {
    return this.editor.editor.document.textIn(this.editor.editor.selection);
  }
}

const pages: Page[] = [];
const open = (text: string, configure?: (editor: CodeEditor) => void): Page => {
  const page = new Page(text, configure);
  pages.push(page);
  return page;
};

const keyboardOf = (platform: 'MacIntel' | 'Win32') => {
  vi.stubGlobal('navigator', {
    platform,
    userAgent: platform === 'MacIntel' ? 'Macintosh; Mac OS X' : 'Windows NT 10.0',
  });
};

beforeEach(() => {
  setPhotonTheme(theme);
  resetShortcuts();
});

afterEach(() => {
  for (const page of pages.splice(0)) page.parent.remove();
  resetShortcuts();
  vi.unstubAllGlobals();
});

describe('the find bar in the browser', () => {
  it('finds what is typed, counts it out loud, and walks by Enter', () => {
    keyboardOf('Win32');
    const page = open('one two one');
    expect(page.press(page.code, 'f', { ctrlKey: true })).toBe(true);

    page.type('Find', 'one');
    expect(page.said).toContain('? of 2');
    page.press(page.field('Find'), 'Enter');
    page.press(page.field('Find'), 'Enter');
    expect(page.said).toContain('2 of 2');
    page.press(page.field('Find'), 'Enter', { shiftKey: true });
    expect(page.said).toContain('1 of 2');
    expect(page.selected).toBe('one');
    expect(page.text).toBe('one two one');
  });

  it('says of each choice whether it is on, off included', () => {
    const page = open('one One');
    page.editor.editor.find.open();
    page.draw();
    const pressed = () =>
      ['Match case', 'Whole word', 'Regular expression'].map((label) =>
        page.button(label).getAttribute('aria-pressed'),
      );

    expect(pressed()).toEqual(['false', 'false', 'false']);
    page.click('Whole word');
    page.click('Regular expression');
    expect(pressed()).toEqual(['false', 'true', 'true']);
    expect(page.button('Next match').hasAttribute('aria-pressed')).toBe(false);
  });

  it('says why a pattern does not parse, on its field and out loud', () => {
    const page = open('(a)');
    page.editor.editor.find.open();
    page.draw();
    page.click('Regular expression');
    page.type('Find', '(a');

    const field = page.field('Find');
    expect(field.getAttribute('aria-invalid')).toBe('true');
    expect(page.said.some((said) => said.includes("Not enough )'s"))).toBe(true);
    page.type('Find', '(a)');
    expect(page.field('Find').getAttribute('aria-invalid')).not.toBe('true');
    expect(page.said).toContain('? of 1');
  });

  it('answers the chords of the keyboard it runs on, in the code and in the field', () => {
    const matchesCase = (
      platform: 'MacIntel' | 'Win32',
      modifiers: KeyboardEventInit,
      inField: boolean,
    ) => {
      keyboardOf(platform);
      resetShortcuts();
      const page = open('one One');
      page.editor.editor.find.open();
      page.draw();
      page.type('Find', 'one');
      page.press(inField ? page.field('Find') : page.code, 'c', modifiers);
      return page.editor.editor.find.search.matchCase;
    };
    for (const inField of [true, false]) {
      expect(
        matchesCase('Win32', { altKey: true }, inField),
        `Alt+C, in the field: ${inField}`,
      ).toBe(true);
      expect(
        matchesCase('MacIntel', { altKey: true }, inField),
        `⌥C, in the field: ${inField}`,
      ).toBe(false);
      expect(
        matchesCase('MacIntel', { altKey: true, metaKey: true }, inField),
        `⌥⌘C, in the field: ${inField}`,
      ).toBe(true);
      expect(
        matchesCase('Win32', { altKey: true, ctrlKey: true }, inField),
        `Ctrl+Alt+C, in the field: ${inField}`,
      ).toBe(false);
    }
  });

  it('replaces one by Enter and every one by its button, each a step back', () => {
    keyboardOf('Win32');
    const page = open('a.Name b.Name c.Name');
    page.press(page.code, 'h', { ctrlKey: true });
    page.press(page.field('Find'), 'r', { altKey: true });
    page.type('Find', '(\\w)\\.Name');
    page.type('Replace', 'N($1)');

    page.press(page.field('Replace'), 'Enter');
    expect(page.text).toBe('a.Name b.Name c.Name');
    expect(page.selected).toBe('a.Name');
    page.press(page.field('Replace'), 'Enter');
    expect(page.text).toBe('N(a) b.Name c.Name');
    [...page.parent.querySelectorAll('button')]
      .find((button) => button.textContent === 'Replace all')!
      .click();
    expect(page.text).toBe('N(a) N(b) N(c)');
    page.editor.editor.undo();
    expect(page.text).toBe('N(a) b.Name c.Name');
  });

  it('leaves Ctrl+H to the browser in a read-only editor, which offers no replacement', () => {
    keyboardOf('Win32');
    const page = open('one', (editor) => (editor.readOnly = true));

    expect(page.press(page.code, 'h', { ctrlKey: true })).toBe(false);
    expect(page.press(page.code, 'f', { ctrlKey: true })).toBe(true);
    expect(page.field('Find')).not.toBeNull();
    expect(page.button('Show or hide the replacement')).toBeNull();
  });

  it("tells the app what its own menu's replacement wrote, with no key", () => {
    const told: string[] = [];
    const page = open('one two one', (editor) => (editor.onChanged = (text) => told.push(text)));
    const { find } = page.editor.editor;
    find.search = new CodeSearch('one');
    find.replacement = 'six';

    expect(find.next()).toBe(true);
    expect(told).toEqual([]);
    expect(find.replaceAll()).toBe(true);
    expect(told).toEqual(['six two six']);
  });

  it("leaves Ctrl+F and F3 to the browser in a diff, whose sides draw no bar", () => {
    keyboardOf('Win32');
    const diff = new CodeDiff('one two one', 'one two one', 'plaintext');
    const page = new Page('', undefined, diff);
    pages.push(page);
    diff.editor.selectAll();

    expect(page.press(page.code, 'f', { ctrlKey: true })).toBe(false);
    expect(page.press(page.code, 'h', { ctrlKey: true })).toBe(false);
    expect(page.press(page.code, 'F3')).toBe(false);
    expect(diff.editor.find.isOpen).toBe(false);
  });
});
