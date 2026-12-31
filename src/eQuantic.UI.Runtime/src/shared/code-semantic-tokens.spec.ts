/**
 * The colours a language service gives the names, in the browser's DOM (#1123): the ink each word is written with, over
 * the grammar's and after more is typed. The C# twin is CodeSemanticTokensViewTests, which draws the same component on
 * Photon, and the session's own rules are CodeSemanticTokensTests.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { HtmlNode } from '../core/types';
import { Reconciler } from '../dom/reconciler';
import { resetShortcuts } from '../dom/shortcuts';
import type { CodeDocument } from './components/CodeDocument';
import { CodeEditor } from './components/CodeEditor';
import { CodePosition } from './components/CodePosition';
import { CodeRange } from './components/CodeRange';
import { CodeSemanticToken } from './components/CodeSemanticToken';
import { photonTheme } from './design-system.generated';
import { lowerVisualNode } from './lowering';
import { setPhotonTheme } from './photon-context';
import { rendersOfOnePage } from './test-positions';
import { TypeScale } from './value-types';

const context = {
  theme: photonTheme,
  textPrimary: photonTheme.textPrimary,
  typeScale: TypeScale.none,
  density: 'comfortable',
  measureText: (text: string) => text.length * 7,
  monoAdvance: () => 7,
};

const KINDS: Record<string, string> = { Total: 'property', Add: 'function', amount: 'parameter' };

/** Names every word of `KINDS`, and says how many times it was asked. */
const meanings = () => {
  const service = {
    asked: 0,
    async tokensAsync(document: CodeDocument): Promise<CodeSemanticToken[]> {
      service.asked++;
      const found: CodeSemanticToken[] = [];
      for (let line = 0; line < document.lineCount; line++)
        for (const word of document.line(line).matchAll(/\w+/g))
          if (KINDS[word[0]])
            found.push(
              new CodeSemanticToken(
                new CodeRange(
                  new CodePosition(line, word.index),
                  new CodePosition(line, word.index + word[0].length),
                ),
                KINDS[word[0]] as never,
              ),
            );
      return found;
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

  constructor(text: string, provider?: ReturnType<typeof meanings>) {
    this.editor = new CodeEditor(text, 'csharp');
    if (provider) this.editor.semanticTokenProviders = [provider as never];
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

  async settle(): Promise<void> {
    await vi.advanceTimersByTimeAsync(300);
    this.draw();
  }

  /** The style of the run that writes `word`, a space beside it included: a space shows no colour. */
  ink(word: string): string {
    const run = [...this.parent.querySelectorAll<HTMLElement>('span')].find(
      (span) => span.children.length === 0 && span.textContent?.trim() === word,
    );
    expect(run, `a run of its own writes ${word}`).toBeDefined();
    return `${run!.className}|${run!.getAttribute('style') ?? ''}`;
  }
}

describe('the colours a language service gives the names', () => {
  beforeEach(() => {
    vi.useFakeTimers();
    setPhotonTheme(photonTheme as never);
  });
  afterEach(() => {
    vi.useRealTimers();
    resetShortcuts();
    document.body.replaceChildren();
  });

  it('writes a property, a method and a parameter in inks of their own, once it answers', async () => {
    const page = new Page('Total = Add(amount);', meanings());
    // The grammar alone takes a capital for a type.
    const guessed = page.ink('Total');
    await page.settle();

    const inks = [page.ink('Total'), page.ink('Add'), page.ink('amount')];
    expect(new Set([...inks, guessed]).size).toBe(4);
  });

  it('keeps them on the names as lines are typed over them, before it answers again', async () => {
    const service = meanings();
    const page = new Page('Total = Add(amount);', service);
    await page.settle();
    const ink = page.ink('amount');
    const asked = service.asked;

    page.editor.editor.apply(new CodeRange(CodePosition.start), 'var x = 1;\n');
    page.draw();
    expect(service.asked).toBe(asked);
    expect(page.ink('amount')).toBe(ink);

    await page.settle();
    expect(service.asked).toBe(asked + 1);
    expect(page.ink('amount')).toBe(ink);
  });

  it('asks nothing with no provider', async () => {
    const page = new Page('Total = Add(amount);');
    const before = page.ink('Total');
    await page.settle();
    expect(page.ink('Total')).toBe(before);
  });
});
