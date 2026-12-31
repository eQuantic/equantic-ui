/**
 * The indentation guides and the colours of the brackets in the browser's DOM (#1125): where each guide stands and how far
 * down it goes, and the ink each bracket is written with. The C# twin is CodeStructureViewTests, which draws the same
 * component on Photon.
 */
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { Reconciler } from '../dom/reconciler';
import { resetShortcuts } from '../dom/shortcuts';
import type { HtmlNode } from '../core/types';
import { CodeBlock } from './components/CodeBlock';
import { CodeEditor } from './components/CodeEditor';
import { CodePosition } from './components/CodePosition';
import { CodeRange } from './components/CodeRange';
import { photonTheme } from './design-system.generated';
import { lowerVisualNode } from './lowering';
import { setPhotonTheme } from './photon-context';
import { rendersOfOnePage } from './test-positions';
import { TypeScale } from './value-types';

const CELL = 7;
const context = {
  theme: photonTheme,
  textPrimary: photonTheme.textPrimary,
  typeScale: TypeScale.none,
  density: 'comfortable',
  measureText: (text: string) => text.length * CELL,
  monoAdvance: () => CELL,
};

const SOURCE = 'class A\n{\n    void F()\n    {\n        G(1);\n\n        H();\n    }\n}';

class Page {
  readonly editor: CodeEditor;
  readonly parent = document.createElement('div');
  private readonly reconciler = new Reconciler();
  private readonly render = rendersOfOnePage();
  private mounted: HtmlNode | null = null;

  constructor(text: string, set: (editor: CodeEditor) => void = () => {}) {
    this.editor = new CodeEditor(text, 'csharp');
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

  /** Every declaration of an element: its atomic classes are asked of the page's own sheet. */
  private static css(element: HTMLElement, property: string): string {
    return getComputedStyle(element).getPropertyValue(property);
  }

  /** The guides, as the column each stands on and the rows it goes down, and its ink. */
  guides(): { at: string; ink: string }[] {
    const grid = this.editor.editor.grid;
    return [...this.parent.querySelectorAll<HTMLElement>('div')]
      .filter((box) => Page.css(box, 'width') === '1px')
      .map((box) => {
        const placed = box.parentElement!;
        const x = parseFloat(Page.css(placed, 'inset-inline-start') || Page.css(placed, 'left'));
        const y = parseFloat(Page.css(placed, 'top'));
        const rows = parseFloat(Page.css(box, 'height')) / grid.cell.height;
        const from = (y - grid.origin.y) / grid.cell.height;
        return {
          at: `${(x - grid.origin.x) / CELL}:${from}-${from + rows - 1}`,
          ink: `${box.className}|${box.getAttribute('style') ?? ''}`,
        };
      });
  }

  inks(text: string): string[] {
    return [...this.parent.querySelectorAll<HTMLElement>('span')]
      .filter((span) => span.children.length === 0 && span.textContent === text)
      .map((span) => `${span.className}|${span.getAttribute('style') ?? ''}`);
  }
}

describe('the indentation guides and the colours of the brackets', () => {
  beforeEach(() => setPhotonTheme(photonTheme as never));
  afterEach(() => {
    resetShortcuts();
    document.body.replaceChildren();
  });

  it('draws a guide down each block', () => {
    const page = new Page(SOURCE);
    expect(page.guides().map((guide) => guide.at)).toEqual(['0:2-7', '4:4-6']);
  });

  it('draws the one of the block the caret is in stronger', () => {
    const page = new Page(SOURCE);
    const [outer] = page.guides();
    page.editor.editor.selection = new CodeRange(new CodePosition(5, 0));
    page.draw();
    const guides = page.guides();
    expect(guides.map((guide) => guide.at)).toEqual(['0:2-7', '4:4-6']);
    expect(guides[0].ink).toBe(outer.ink);
    expect(guides[1].ink).not.toBe(outer.ink);
  });

  it('writes each bracket in the ink of its depth, and one that closes nothing in another', () => {
    const page = new Page('f(a[(b)]))');
    const [first, third] = page.inks('(');
    const [second] = page.inks('[');
    const closing = page.inks(')');
    expect(closing.slice(0, 2)).toEqual([third, first]);
    expect(new Set([first, second, third, closing[2]]).size).toBe(4);
  });

  it('draws them in a block by itself, which has no caret and nothing marked', () => {
    const block = new CodeBlock(SOURCE, 'csharp', { showIndentGuides: true });
    const parent = document.createElement('div');
    document.body.appendChild(parent);
    const drawn = rendersOfOnePage()(() =>
      lowerVisualNode(block.build(context as never) as never, context as never),
    );
    new Reconciler().reconcile(parent, null, drawn);

    const guides = [...parent.querySelectorAll<HTMLElement>('div')].filter(
      (box) => getComputedStyle(box).getPropertyValue('width') === '1px',
    );
    expect(guides).toHaveLength(2);
  });

  it('hands a line the very list it had while its colours are the same, and another once a bracket moves them', () => {
    const { editor } = new Page('f(a);\ng(b);\nh(c);').editor;
    const lists = () =>
      [0, 1, 2].map((line) => editor.highlighter.tokensFor(editor.document, line, true));
    const kept = (before: ReturnType<typeof lists>) =>
      lists().map((list, line) => list === before[line]);

    const first = lists();
    editor.selection = new CodeRange(new CodePosition(0, 1));
    editor.insert('x');
    expect(kept(first)).toEqual([false, true, true]);

    const second = lists();
    editor.selection = new CodeRange(new CodePosition(1, 1));
    editor.insert('(');
    expect(kept(second)).toEqual([true, false, false]);
  });

  it('draws neither when told not to', () => {
    const page = new Page(SOURCE, (editor) => {
      editor.showIndentGuides = false;
      editor.colorBrackets = false;
    });
    expect(page.guides()).toEqual([]);
    expect(new Set([...page.inks('{'), ...page.inks('}')]).size).toBe(1);
  });
});
