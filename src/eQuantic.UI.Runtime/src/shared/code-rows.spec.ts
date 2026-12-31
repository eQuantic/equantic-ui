/**
 * What a key costs a page of code (#2288): the row it was typed in, whatever is in view. Every line in view was built and
 * lowered again for each key, and so was every number beside them.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CodeBlock } from './components/CodeBlock';
import { CodeDecoration } from './components/CodeDecoration';
import { CodeEditor } from './components/CodeEditor';
import { CodeInlayHint } from './components/CodeInlayHint';
import { CodePosition } from './components/CodePosition';
import { CodeRange } from './components/CodeRange';
import { componentLowerings } from './lowered-records';
import { setPhotonTheme } from './photon-context';
import { materializeTheme } from './theme-bridge';
import photonData from './theme-bridge.photon.json';
import { Color, ColorToken, SizeValue } from './value-types';

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

const FILE = Array.from({ length: 200 }, (_, i) => `var line${i} = ${i};`).join('\n');

/** The same with a pair of brackets on every line, which the editor colours. */
const CALLS = Array.from({ length: 200 }, (_, i) => `call${i}(${i});`).join('\n');

describe('a page of code', () => {
  let container: HTMLElement;
  let opened: CodeEditor[];

  beforeEach(() => {
    setPhotonTheme(materializeTheme(photonData as never));
    vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockReturnValue(600);
    vi.spyOn(HTMLElement.prototype, 'clientWidth', 'get').mockReturnValue(800);
    container = document.createElement('div');
    document.body.appendChild(container);
    opened = [];
  });

  // Unmounted too: an editor left mounted asks what it asks after a pause, and draws its lines again in the next case.
  afterEach(() => {
    for (const editor of opened) editor.unmount();
    container.remove();
    vi.restoreAllMocks();
  });

  const open = async (code: string, props: object = {}) => {
    const editor = new CodeEditor(code, 'csharp', { height: SizeValue.fill, ...props });
    editor.mount(container);
    opened.push(editor);
    await nextFrame();
    editor.editor.selection = new CodeRange(new CodePosition(5, 3));
    await nextFrame();
    return editor;
  };

  /** Builds the editor again, as an app that hands it another configuration does. */
  const rebuild = (editor: CodeEditor) =>
    (editor as unknown as { setState(change: () => void): void }).setState(() => {});

  /** The components lowered for what `act` does to the page, and not for what the editor asks once it has been left alone
   * for a moment (the uses of the word under the caret, the regions): a slow run reaches that inside a frame. */
  const loweredFor = async (act: () => void) => {
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });
    try {
      const before = componentLowerings();
      act();
      await nextFrame();
      return componentLowerings() - before;
    } finally {
      vi.useRealTimers();
    }
  };

  /** What the page's rows and their numbers say, the text a person types into left out. */
  const said = () =>
    [...container.querySelectorAll('span')]
      .filter((run) => !run.children.length)
      .map((run) => run.textContent)
      .join('');

  it('draws the row a key was typed in, and no other', async () => {
    const editor = await open(FILE);

    expect(await loweredFor(() => editor.editor.insert('x')), 'the block and one row').toBe(2);

    expect(said()).toContain('varx line5 = 5;');
  });

  it('draws the row a key was typed in, and no other, where every line has brackets', async () => {
    const editor = await open(CALLS);

    expect(await loweredFor(() => editor.editor.insert('x')), 'the block and one row').toBe(2);
    expect(said()).toContain('calxl5(5);');
  });

  it('draws the rows whose brackets are one deeper, as one is opened over them', async () => {
    const editor = await open(CALLS);

    expect(await loweredFor(() => editor.editor.insert('('))).toBeGreaterThan(10);
  });

  it("draws the two numbers the caret's line went from and to", async () => {
    const editor = await open(FILE);

    const lowered = await loweredFor(
      () => (editor.editor.selection = new CodeRange(new CodePosition(9, 0))),
    );

    expect(lowered, 'the block and two numbers').toBe(3);
  });

  it('draws a header and its number as its region folds, and opens it again from its marker', async () => {
    const editor = await open('class A\n{\n    int one;\n    int two;\n}\nint after;');
    editor.editor.folding.check();
    await nextFrame();
    expect(editor.editor.folding.regions.length).toBeGreaterThan(0);

    const chevron = () =>
      container.querySelector('button[aria-expanded]')!.getAttribute('aria-expanded');
    const wasOpen = chevron();

    editor.editor.folding.toggle(editor.editor.folding.regions[0].startLine);
    await nextFrame();
    expect([wasOpen, chevron()]).toEqual(['true', 'false']);
    expect(said()).not.toContain('int two;');
    const marker = [...container.querySelectorAll<HTMLElement>('button')].find((button) =>
      button.textContent!.includes('\u22ef'),
    )!;
    marker.click();
    await nextFrame();

    expect(said()).toContain('int two;');
    expect(container.textContent).not.toContain('\u22ef');
  });

  it('colours the lines below a comment that opens over them', async () => {
    const editor = await open(FILE);
    const ink = () => {
      const run = [...container.querySelectorAll('span')].find(
        (each) => !each.children.length && each.textContent!.includes('line9'),
      )!;
      return `${run.className} ${run.textContent}`;
    };
    const before = ink();

    editor.editor.selection = new CodeRange(new CodePosition(4, 0));
    editor.editor.insert('/*');
    await nextFrame();

    expect(ink()).not.toBe(before);
  });

  it('draws the line something is said in, as it comes and as it goes', async () => {
    let hints: CodeInlayHint[] = [];
    const editor = await open(FILE, {
      inlayHintProviders: [{ hintsAsync: () => Promise.resolve(hints) }],
    });
    const drawn = vi.spyOn(CodeBlock.prototype, 'lineRowAt');
    const saying = async (answer: CodeInlayHint[], text: string) => {
      hints = answer;
      drawn.mockClear();
      editor.editor.inlayHints.check();
      await vi.waitFor(() => expect(said()).toContain(text));
      return drawn.mock.calls.map(([line]) => line);
    };

    const came = await saying(
      [new CodeInlayHint(new CodePosition(9, 9), ': int', 'type')],
      'var line9: int = 9;',
    );
    const went = await saying([], 'var line9 = 9;');

    expect([came, went]).toEqual([['var line9 = 9;'], ['var line9 = 9;']]);
  });

  it('draws the words a mark gives an ink of its own, and takes it back', async () => {
    const editor = await open(FILE);
    const runs = () =>
      [...container.querySelectorAll('span')].filter((run) => run.textContent === 'line').length;
    const over = new CodeRange(new CodePosition(9, 4), new CodePosition(9, 8));

    editor.decorations = [
      new CodeDecoration(over, 'highlight').with({ ink: new ColorToken(Color.white, Color.white) }),
    ];
    rebuild(editor);
    await nextFrame();
    expect(runs()).toBe(1);

    editor.decorations = [];
    rebuild(editor);
    await nextFrame();
    expect(runs()).toBe(0);
  });

  it("answers a press on a number with the app's latest handler", async () => {
    const heard: string[] = [];
    const editor = await open(FILE, {
      onGutterPressed: (line: number) => heard.push(`one ${line}`),
    });
    const number = () =>
      [...container.querySelectorAll<HTMLElement>('button')].find(
        (button) => button.textContent!.trim() === '4',
      )!;
    number().click();

    editor.onGutterPressed = (line: number) => heard.push(`two ${line}`);
    rebuild(editor);
    await nextFrame();
    number().click();

    expect(heard).toEqual(['one 3', 'two 3']);
  });
});
