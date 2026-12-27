/**
 * What a scroll writes on the page of a file (#3114). A line that stays in view through a step keeps its element and what is
 * in it, and only the lines that come into view are made: every line in view was written again at each step, and all of them
 * were made again as the caret's line left the view.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CodePosition } from './components/CodePosition';
import { CodeRange } from './components/CodeRange';
import { CodeDiff } from './components/CodeDiff';
import { CodeEditor } from './components/CodeEditor';
import { setPhotonTheme } from './photon-context';
import { materializeTheme } from './theme-bridge';
import photonData from './theme-bridge.photon.json';
import { SizeValue } from './value-types';

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

const LINES = 2_000;
const file = (first: string) =>
  [first, ...Array.from({ length: LINES }, (_, i) => `line${i + 1};`)].join('\n');

/** How far a step goes: about three lines, a notch of a wheel. */
const STEP = 60;

describe('a file scrolled by a step', () => {
  let container: HTMLElement;

  beforeEach(() => {
    setPhotonTheme(materializeTheme(photonData as never));
    vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockReturnValue(600);
    vi.spyOn(HTMLElement.prototype, 'clientWidth', 'get').mockReturnValue(800);
    container = document.createElement('div');
    document.body.appendChild(container);
  });

  afterEach(() => {
    container.remove();
    vi.restoreAllMocks();
  });

  /** The text nodes that say `text` and nothing else, the ones a person types into left out. */
  const saying = (text: string): Text[] => {
    const found: Text[] = [];
    const walk = document.createTreeWalker(container, NodeFilter.SHOW_TEXT);
    for (let node = walk.nextNode(); node; node = walk.nextNode())
      if (node.textContent === text && !node.parentElement!.closest('textarea'))
        found.push(node as Text);
    return found;
  };

  const scrollTo = async (offset: number) => {
    const scroller = container.querySelector<HTMLElement>('[data-eq-scroll]')!;
    scroller.scrollTop = offset;
    scroller.dispatchEvent(new Event('scroll'));
    await nextFrame();
  };

  /** That they are the SAME nodes, where `toEqual` would take one that says the same. */
  const expectSame = (now: Text[], before: Text[]) => {
    expect(now).toHaveLength(before.length);
    expect(before.filter((node, i) => node !== now[i]).map((node) => node.data)).toEqual([]);
  };

  /** What `step` writes on the page: the elements it makes, and the text nodes whose words it changes. */
  const written = async (step: () => Promise<void>) => {
    const records: MutationRecord[] = [];
    const observer = new MutationObserver((seen) => records.push(...seen));
    observer.observe(container, { subtree: true, childList: true, characterData: true });
    await step();
    records.push(...observer.takeRecords());
    observer.disconnect();
    const lines = new Set<Node>();
    for (const record of records)
      for (const node of record.type === 'characterData' ? [record.target] : record.addedNodes)
        if (!(node.parentElement ?? (node as Element)).closest?.('textarea')) lines.add(node);
    return lines;
  };

  it.each([
    ['an editor', () => new CodeEditor(file('one'), 'plaintext', { height: SizeValue.fill }), 1],
    [
      'a diff',
      () =>
        new CodeDiff(file('one'), file('two'), 'plaintext', {
          height: SizeValue.fill,
          context: LINES,
        }),
      2,
    ],
  ])('%s keeps the lines that stay in view, and their numbers', async (_, open, sides) => {
    open().mount(container);
    await nextFrame();
    // Past the top, where the caret's line is.
    await scrollTo(9_000);
    const kept = Array.from({ length: 10 }, (_, i) => 520 + i);
    const said = () =>
      kept.flatMap((line) => [...saying(`line${line};`), ...saying(String(line + 1))]);
    const before = said();
    expect(before).toHaveLength(kept.length * 2 * sides);

    const lines = await written(() => scrollTo(9_000 + STEP));

    expectSame(said(), before);
    // A step brings in about four lines, each with its number.
    expect(lines.size).toBeLessThan(12 * sides);
  });

  it("an editor keeps them as the caret's line leaves the view, and as it comes back", async () => {
    const editor = new CodeEditor(file('one'), 'plaintext', { height: SizeValue.fill });
    editor.mount(container);
    await nextFrame();
    editor.editor.selection = new CodeRange(new CodePosition(500, 0));
    await scrollTo(500 * 18);
    const kept = Array.from({ length: 10 }, (_, i) => 520 + i);
    const said = () => kept.flatMap((line) => saying(`line${line};`));
    const before = said();
    expect(before).toHaveLength(kept.length);

    await scrollTo(520 * 18);
    expect(saying('line500;')).toHaveLength(0);
    expectSame(said(), before);

    await scrollTo(500 * 18);
    expect(saying('line500;')).toHaveLength(1);
    expectSame(said(), before);
  });
});
