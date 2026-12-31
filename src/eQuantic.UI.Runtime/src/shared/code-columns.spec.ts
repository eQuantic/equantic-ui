/**
 * What a line longer than any view costs a page of code (#3144): the columns in view, with a margin on either side, as the
 * rows do. A minified file is one line, and a key in it built, lowered and compared every run the line has.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CodeBlock } from './components/CodeBlock';
import { CodeDiff } from './components/CodeDiff';
import { CodeEditor } from './components/CodeEditor';
import { CodePosition } from './components/CodePosition';
import { CodeRange } from './components/CodeRange';
import { CodeSearch } from './components/CodeSearch';
import { componentLowerings } from './lowered-records';
import { setPhotonTheme } from './photon-context';
import { materializeTheme } from './theme-bridge';
import photonData from './theme-bridge.photon.json';
import { SizeValue } from './value-types';

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

/** `count` words of ten characters that say which of the line's they are. */
const words = (count: number) =>
  Array.from({ length: count }, (_, i) => `w${String(i).padStart(6, '0')} = `).join('');

describe('a line longer than the view', () => {
  let container: HTMLElement;

  beforeEach(() => {
    setPhotonTheme(materializeTheme(photonData as never));
    vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockReturnValue(600);
    vi.spyOn(HTMLElement.prototype, 'clientWidth', 'get').mockReturnValue(800);
    // A face of 8 a character: a page with no font has columns of none, and nothing stands anywhere across it.
    vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue({
      font: '',
      measureText: (text: string) => ({ width: text.length * 8 }),
    } as unknown as CanvasRenderingContext2D);
    container = document.createElement('div');
    document.body.appendChild(container);
  });

  afterEach(() => {
    container.remove();
    vi.restoreAllMocks();
  });

  const open = async (code: string, props: object = {}) => {
    const editor = new CodeEditor(code, 'csharp', {
      height: SizeValue.fill,
      showLineNumbers: false,
      ...props,
    });
    editor.mount(container);
    await nextFrame();
    return editor;
  };

  const runs = (inside: HTMLElement = container) =>
    [...inside.querySelectorAll('span')].filter((run) => !run.children.length && run.textContent);

  const written = (inside: HTMLElement = container) =>
    runs(inside)
      .map((run) => run.textContent)
      .join('');

  /** Which of the line's words the page draws whole, the first and the last. */
  const drawn = (inside: HTMLElement = container) => {
    const said = [...written(inside).matchAll(/w(\d{6})/g)].map((word) => Number(word[1]));
    return [said[0], said[said.length - 1]];
  };

  /** The view that slides the code sideways, slid to `cell`. */
  const slideTo = async (editor: CodeEditor, cell: number) => {
    const width = editor.editor.grid.cell.width;
    expect(width).toBeGreaterThan(0);
    const view = [...container.querySelectorAll<HTMLElement>('div')].find(
      (at) => getComputedStyle(at).overflowX === 'auto',
    )!;
    expect(view, 'the code slides sideways').toBeDefined();
    view.scrollLeft = cell * width;
    view.dispatchEvent(new Event('scroll'));
    await nextFrame();
  };

  it('is drawn whole where its characters are many and its cells are few', async () => {
    // A thousand characters on five hundred cells: a slide builds again only what is wider than a long line.
    const accented = 'e\u0301'.repeat(500);

    const editor = await open(accented);
    await slideTo(editor, 400);

    expect(written()).toBe(accented);
  });

  it('is drawn where the view stands, whatever its length', async () => {
    await open(words(200));
    const few = runs().length;
    container.replaceChildren();

    await open(words(2_000));

    expect(runs().length).toBe(few);
    expect(drawn()[0]).toBe(0);
  });

  it('draws the columns it slides to', async () => {
    const editor = await open(words(2_000));
    const across = 800 / editor.editor.grid.cell.width;

    for (const cell of [700, 9_000, 20_000 - across, 40]) {
      await slideTo(editor, cell);

      const [first, last] = drawn();
      expect(first * 10, `the first word drawn at ${cell}`).toBeLessThanOrEqual(cell);
      expect(first * 10, `and few before the view at ${cell}`).toBeGreaterThan(cell - 200);
      expect(last * 10 + 10, `the last at ${cell}`).toBeGreaterThanOrEqual(
        Math.floor(cell + across),
      );
    }
  });

  it('builds nothing for a slide its margin covers', async () => {
    const editor = await open(words(2_000));
    await slideTo(editor, 1_290);
    const lowered = componentLowerings();

    await slideTo(editor, 1_330);

    expect(componentLowerings()).toBe(lowered);
  });

  it('stands where it would with the columns before it', async () => {
    const editor = await open(words(2_000));

    await slideTo(editor, 9_000);

    const room = runs()[0].closest('div')!.firstElementChild!;
    expect(room.textContent, 'the room of the columns that are not drawn').toBe('');
    // A view cuts a word in two where it starts, so what follows it says where that is.
    const column = words(2_000).indexOf(written().slice(0, 60));
    expect(column).toBeGreaterThan(8_000);
    expect(getComputedStyle(room).width).toBe(`${column * 8}px`);
  });

  it('marks what is in view', async () => {
    const boxes = async (count: number) => {
      container.replaceChildren();
      await open(words(count), { search: new CodeSearch('w0') });
      return container.querySelectorAll('div').length;
    };

    const few = await boxes(200);

    expect(few, 'a match is a box').toBeGreaterThan(40);
    expect(await boxes(2_000)).toBe(few);
  });

  it('is edited where it is drawn', async () => {
    const editor = await open(words(2_000));
    await slideTo(editor, 9_000);
    editor.editor.selection = new CodeRange(new CodePosition(0, 9_007));
    await nextFrame();

    editor.editor.insert('x');
    await nextFrame();

    expect(written()).toContain('w000900x = ');
  });

  it('is drawn in part on both sides of a comparison, each where it slid to', async () => {
    const line = words(2_000);
    const diff = new CodeDiff(line, `${line}// added`, 'csharp', { height: SizeValue.fill });
    diff.mount(container);
    await nextFrame();
    const [original, modified] = [...container.querySelectorAll<HTMLElement>('div')].filter(
      (at) => getComputedStyle(at).overflowX === 'auto',
    );
    expect([drawn(original)[0], drawn(modified)[0]]).toEqual([0, 0]);

    modified.scrollLeft = 9_000 * 8;
    modified.dispatchEvent(new Event('scroll'));
    await nextFrame();

    expect(drawn(original)[0]).toBe(0);
    expect(drawn(modified)[0]).toBeGreaterThan(800);
    expect(drawn(modified)[1]).toBeLessThan(1_100);

    original.scrollLeft = 19_900 * 8;
    original.dispatchEvent(new Event('scroll'));
    await nextFrame();

    expect(drawn(original)[1], 'its last word').toBe(1_999);
    expect(drawn(modified)[1]).toBeLessThan(1_100);
  });

  it('is drawn whole in a block a page shows by itself', async () => {
    new CodeBlock(words(200), 'csharp').mount(container);
    await nextFrame();

    expect(drawn()).toEqual([0, 199]);
  });
});
