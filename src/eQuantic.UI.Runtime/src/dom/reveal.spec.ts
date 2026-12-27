/**
 * What the walk scrolls (#676), over boxes a test lays out: happy-dom has no layout, so each element is told the box a browser
 * would measure, and a scroll writes where the view went. Where a node lands in a real page is `node-in-view.spec.ts`'s.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { GlobalKey } from '../shared/components/GlobalKey';
import { RevealRequest } from '../shared/components/RevealRequest';
import type { ScrollAlignmentValue } from '../shared/enums.generated';
import { KEY_MARKER, wordOf } from '../shared/key-marks';
import { bringIntoView } from './reveal';

interface Laid {
  style?: string;
  box?: [left: number, top: number, width: number, height: number];
  /** How far the content reaches, for a view. */
  content?: [width: number, height: number];
  pinned?: boolean;
  key?: GlobalKey;
}

function lay(parent: Element, { style = '', box, content, pinned, key }: Laid = {}): HTMLElement {
  const element = document.createElement('div');
  element.setAttribute('style', style);
  if (pinned) element.setAttribute('data-eq-pinned', '1');
  if (key) element.setAttribute(KEY_MARKER, wordOf(key));
  parent.append(element);
  measure(element, box, content);
  return element;
}

function measure(element: Element, box?: Laid['box'], content?: Laid['content']): void {
  const rect = box ? new DOMRect(...box) : new DOMRect();
  element.getBoundingClientRect = () => rect;
  element.getClientRects = () => (box ? [rect] : []) as unknown as DOMRectList;
  for (const [name, value] of Object.entries({
    clientWidth: box?.[2] ?? 0,
    clientHeight: box?.[3] ?? 0,
    scrollWidth: content?.[0] ?? box?.[2] ?? 0,
    scrollHeight: content?.[1] ?? box?.[3] ?? 0,
  }))
    Object.defineProperty(element, name, { configurable: true, value });
}

/** Where each view was sent, and the ones sent to where they stood, which ends a glide and moves nothing. */
let went: { view: Element; to: ScrollToOptions }[] = [];
let stayed: { view: Element; to: ScrollToOptions }[] = [];

beforeEach(() => {
  went = [];
  stayed = [];
  document.body.innerHTML = '';
  // A window of 1000 by 600 over a page of 5000.
  measure(document.documentElement, [0, 0, 1000, 600], [1000, 5000]);
  Object.defineProperty(document, 'scrollingElement', {
    configurable: true,
    value: document.documentElement,
  });
  Element.prototype.scrollTo = function (this: Element, to: ScrollToOptions) {
    const moves = to.top !== this.scrollTop || to.left !== this.scrollLeft;
    (moves ? went : stayed).push({ view: this, to });
  } as typeof Element.prototype.scrollTo;
  document.documentElement.scrollTop = 0;
});

afterEach(() => {
  vi.restoreAllMocks();
  document.body.innerHTML = '';
});

function ask(
  key: GlobalKey,
  vertical: ScrollAlignmentValue = 'nearest',
  horizontal: ScrollAlignmentValue = 'nearest',
  animated = true,
): void {
  bringIntoView(new RevealRequest(key, vertical, horizontal, animated));
}

const SCROLLS_DOWN = 'overflow-y: auto';
const SCROLLS_ALONG = 'overflow-x: auto';

describe('a node brought into view', () => {
  it('moves the page to it, and not one that shows it', () => {
    const [below, seen] = [new GlobalKey(), new GlobalKey()];
    lay(document.body, { box: [0, 900, 1000, 100], key: below });
    lay(document.body, { box: [0, 200, 1000, 100], key: seen });

    ask(seen);
    expect(went).toEqual([]);
    // Sent to where it stands, so a glide an earlier ask began does not carry the node away.
    expect(stayed).toEqual([
      { view: document.documentElement, to: { left: 0, top: 0, behavior: 'instant' } },
    ]);
    ask(below, 'start');
    expect(went).toEqual([
      { view: document.documentElement, to: { left: 0, top: 900, behavior: 'smooth' } },
    ]);
  });

  it('goes as far as the page reaches, and at once when asked', () => {
    const key = new GlobalKey();
    lay(document.body, { box: [0, 4900, 1000, 50], key });
    ask(key, 'start', 'nearest', false);
    expect(went[0].to).toEqual({ left: 0, top: 4400, behavior: 'instant' });
  });

  it('moves every view around it, each for what the one inside will show', () => {
    const key = new GlobalKey();
    // A panel at 800, 300 tall, whose row is 2000 down its content.
    const panel = lay(document.body, {
      style: SCROLLS_DOWN,
      box: [0, 800, 1000, 300],
      content: [1000, 4000],
    });
    lay(panel, { box: [0, 2800, 1000, 50], key });
    ask(key);
    // The row to the panel's bottom edge, at 1050, and the page until that is in the window.
    expect(went.map(({ to }) => to.top)).toEqual([1750, 500]);
    expect(went[0].view).toBe(panel);
  });

  it('leaves the page where it is when the strip it moved is in the window', () => {
    const key = new GlobalKey();
    const strip = lay(document.body, {
      style: SCROLLS_ALONG,
      box: [0, 100, 500, 40],
      content: [2000, 40],
    });
    lay(strip, { box: [1200, 100, 100, 40], key });
    ask(key, 'nearest', 'center');
    expect(went).toEqual([{ view: strip, to: { left: 1000, top: 0, behavior: 'smooth' } }]);
  });

  it('reads a strip from right to left from its right edge, where the offsets are negative', () => {
    const key = new GlobalKey();
    const strip = lay(document.body, {
      style: `${SCROLLS_ALONG}; direction: rtl`,
      box: [0, 100, 500, 40],
      content: [2000, 40],
    });
    lay(strip, { box: [-800, 100, 100, 40], key });
    ask(key, 'nearest', 'start');
    expect(went.map(({ to }) => to.left)).toEqual([-1200]);
  });

  it('lands below the headers pinned over it, each over the view it is pinned in', () => {
    const key = new GlobalKey();
    lay(document.body, { style: 'position: fixed; top: 0px', box: [0, 0, 1000, 64], pinned: true });
    const panel = lay(document.body, {
      style: SCROLLS_DOWN,
      box: [0, 100, 1000, 300],
      content: [1000, 4000],
    });
    // A header that keeps 40 of its 100 once it has collapsed, and one of a section the row is not in.
    lay(panel, { style: 'position: sticky; top: -60px', box: [0, 100, 1000, 100], pinned: true });
    const other = lay(panel, { box: [0, 300, 1000, 500] });
    lay(other, { style: 'position: sticky; top: 0px', box: [0, 300, 1000, 80], pinned: true });
    lay(panel, { box: [0, 2100, 1000, 50], key });
    // And one after the row, which is behind it by the time the row is at the start.
    lay(panel, { style: 'position: sticky; top: 0px', box: [0, 2400, 1000, 90], pinned: true });

    ask(key, 'start');
    expect(went.map(({ to }) => to.top)).toEqual([2000 - 40, 140 - 64]);
  });

  it('lands below the bar over the window where a view fills it, as where the page scrolls', () => {
    const key = new GlobalKey();
    measure(document.documentElement, [0, 0, 1000, 600]);
    const pages = lay(document.body, {
      style: 'overflow-x: auto; overflow-y: hidden',
      box: [0, 0, 1000, 600],
      content: [3000, 600],
    });
    const filling = lay(pages, {
      style: `${SCROLLS_DOWN}; overflow-x: hidden`,
      box: [0, 0, 1000, 600],
      content: [1000, 4000],
    });
    lay(filling, { style: 'position: fixed; top: 0px', box: [0, 0, 1000, 64], pinned: true });
    // One of a dialog, which is over the page and covers nothing of it.
    const dialog = lay(filling, { style: 'position: fixed', box: [0, 0, 1000, 600] });
    lay(dialog, { style: 'position: fixed; top: 0px', box: [0, 0, 1000, 90], pinned: true });
    lay(filling, { box: [0, 2000, 1000, 50], key });
    ask(key, 'start');
    expect(went).toEqual([{ view: filling, to: { left: 0, top: 1936, behavior: 'smooth' } }]);
  });

  it('moves a view only along the axis a person can scroll', () => {
    const key = new GlobalKey();
    // The row is cut on the right by a view that scrolls down, and the strip under it by one that scrolls along.
    const list = lay(document.body, {
      style: `${SCROLLS_DOWN}; overflow-x: hidden`,
      box: [0, 0, 1000, 600],
      content: [3000, 4000],
    });
    const strip = lay(list, {
      style: `${SCROLLS_ALONG}; overflow-y: hidden`,
      box: [0, 1000, 2000, 40],
      content: [4000, 400],
    });
    lay(strip, { box: [2500, 1200, 100, 40], key });
    ask(key, 'start', 'start');
    expect(went).toEqual([
      { view: strip, to: { left: 2000, top: 0, behavior: 'smooth' } },
      { view: list, to: { left: 0, top: 1040, behavior: 'smooth' } },
    ]);
  });

  it('leaves a page cut on one axis where it is on that one', () => {
    const key = new GlobalKey();
    document.body.style.overflowX = 'hidden';
    measure(document.documentElement, [0, 0, 1000, 600], [3000, 5000]);
    lay(document.body, { box: [1500, 900, 100, 100], key });
    ask(key, 'start', 'start');
    document.body.style.overflowX = '';
    expect(went.map(({ to }) => [to.left, to.top])).toEqual([[0, 900]]);
  });

  it('stops at a layer fixed to the window, which no view above it moves', () => {
    const key = new GlobalKey();
    const layer = lay(document.body, { style: 'position: fixed', box: [0, 0, 1000, 600] });
    const list = lay(layer, {
      style: SCROLLS_DOWN,
      box: [0, 100, 1000, 300],
      content: [1000, 4000],
    });
    lay(list, { box: [0, 2000, 1000, 50], key });
    ask(key);
    expect(went.map(({ view }) => view)).toEqual([list]);
  });

  it('is the arm on screen, and the boxes inside an element that makes none', () => {
    const key = new GlobalKey();
    lay(document.body, { style: 'display: none', key });
    const host = lay(document.body, { style: 'display: contents', key });
    lay(host, { box: [0, 900, 1000, 100] });
    lay(host, { box: [0, 1000, 1000, 100] });
    ask(key);
    expect(went.map(({ to }) => to.top)).toEqual([500]);
  });

  it('is found on an element that carries another key too', () => {
    const key = new GlobalKey();
    const element = lay(document.body, { box: [0, 900, 1000, 100] });
    element.setAttribute(KEY_MARKER, `${wordOf(new GlobalKey())} ${wordOf(key)}`);
    ask(key);
    expect(went).toHaveLength(1);
  });
});
