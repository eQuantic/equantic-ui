/**
 * When a browser's view follows the caret (#3146): once the pass that moved it is written, so the frame after the key shows
 * the lines it went to. It waited for two frames, and a jump left the old lines on the screen, with no caret, until then.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CodeEditor } from './components/CodeEditor';
import { CodePosition } from './components/CodePosition';
import { CodeRange } from './components/CodeRange';
import { setPhotonTheme } from './photon-context';
import { materializeTheme } from './theme-bridge';
import photonData from './theme-bridge.photon.json';
import { SizeValue } from './value-types';

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

/** What the task of a key does by itself, its render and what waits for the write: no frame and no timer runs. */
const written = async () => {
  for (let turn = 0; turn < 20; turn++) await Promise.resolve();
};

const LINES = 2_000;
const file = Array.from({ length: LINES }, (_, i) => `line${i};`).join('\n');

describe('the caret a key takes out of view', () => {
  let container: HTMLElement;
  let editor: CodeEditor;
  /** Where the code stood down its scroller at each reveal, and the caret's own top. */
  let revealed: { stood: number; caret: string }[];

  const scroller = () => container.querySelector<HTMLElement>('[data-eq-scroll]')!;
  const caretTop = () => container.querySelector<HTMLElement>('.eq-code-caret')!.style.top;

  /** Ctrl and `key`, in the field a person types into. */
  const press = (key: string) =>
    container
      .querySelector('textarea')!
      .dispatchEvent(new KeyboardEvent('keydown', { key, ctrlKey: true, bubbles: true }));

  beforeEach(async () => {
    setPhotonTheme(materializeTheme(photonData as never));
    vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockReturnValue(600);
    vi.spyOn(HTMLElement.prototype, 'clientWidth', 'get').mockReturnValue(800);
    revealed = [];
    vi.spyOn(HTMLElement.prototype, 'scrollIntoView').mockImplementation(function (
      this: HTMLElement,
    ) {
      revealed.push({ stood: scroller().scrollTop, caret: this.style.top });
    });
    container = document.createElement('div');
    document.body.appendChild(container);
    editor = new CodeEditor(file, 'plaintext', { height: SizeValue.fill });
    editor.mount(container);
    await nextFrame();
    vi.useFakeTimers();
  });

  afterEach(() => {
    vi.useRealTimers();
    container.remove();
    vi.restoreAllMocks();
  });

  it('is brought into view with no frame in between, at the place it moved to', async () => {
    expect(revealed).toEqual([]);
    const before = caretTop();

    press('End');
    await written();

    expect(revealed).toEqual([{ stood: 0, caret: caretTop() }]);
    expect(caretTop()).not.toBe(before);
  });

  it('is brought there once, so a reader who scrolls right after is not pulled back', async () => {
    press('End');
    await written();

    vi.advanceTimersByTime(200);
    await written();

    expect(revealed).toHaveLength(1);
  });

  it('is looked for after the scroll a page asked for with it', async () => {
    const at = new CodePosition(1_000, 0);
    editor.editor.select(new CodeRange(at), false);
    editor.editor.revealInCenter(at);
    await written();

    expect(scroller().scrollTop).toBeGreaterThan(0);
    expect(revealed).toEqual([{ stood: scroller().scrollTop, caret: caretTop() }]);
  });
});
