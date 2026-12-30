/**
 * What the walk scrolls (#676), over boxes a test lays out: happy-dom has no layout, so each element is told the box a browser
 * would measure, and a scroll writes where the view went. Where a node lands in a real page is `node-in-view.spec.ts`'s.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { GlobalKey } from '../shared/components/GlobalKey';
import { RevealRequest } from '../shared/components/RevealRequest';
import type { ScrollAlignmentValue } from '../shared/enums.generated';
import { KEY_MARKER, wordOf } from '../shared/key-marks';
import { forgetReducedMotion, settleReducedMotion } from '../utils/reduced-motion';
import { commitScrollViewports, declareScrollViewport } from '../shared/scroll-viewports';
import { registerSurface } from '../shared/surfaces';
import { TestMatrix } from '../shared/test-matrix';
import { positionsOf } from '../shared/test-positions';
import { Text } from '../shared/vocabulary';
import type { GlidingView } from './glide';
import { giveScrollsBack, keepScrolls, noteMoved } from './kept-scroll';
import type { ModelledView } from './modelled-view';
import { bringIntoView } from './reveal';
import { RAISED } from './top-layer';

interface Laid {
  style?: string;
  box?: [left: number, top: number, width: number, height: number];
  /** How far the content reaches, for a view. */
  content?: [width: number, height: number];
  /** What a point of its own measures on screen, for one a box around it draws at another scale. */
  scale?: number;
  /** How wide its border is, in its own points. */
  border?: number;
  pinned?: boolean;
  key?: GlobalKey;
}

function lay(
  parent: Element,
  { style = '', box, content, scale, border, pinned, key }: Laid = {},
): HTMLElement {
  const element = document.createElement('div');
  element.setAttribute('style', style);
  if (pinned) element.setAttribute('data-eq-pinned', '1');
  if (key) element.setAttribute(KEY_MARKER, wordOf(key));
  parent.append(element);
  measure(element, box, content, scale, border);
  return element;
}

function measure(
  element: Element,
  box?: Laid['box'],
  content?: Laid['content'],
  scale = 1,
  border = 0,
): void {
  const rect = box ? new DOMRect(...box) : new DOMRect();
  element.getBoundingClientRect = () => rect;
  element.getClientRects = () => (box ? [rect] : []) as unknown as DOMRectList;
  const [width, height] = [(box?.[2] ?? 0) / scale, (box?.[3] ?? 0) / scale];
  for (const [name, value] of Object.entries({
    offsetWidth: width,
    offsetHeight: height,
    clientLeft: border,
    clientTop: border,
    clientWidth: width - 2 * border,
    clientHeight: height - 2 * border,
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
  vi.stubGlobal('DOMMatrixReadOnly', TestMatrix);
});

afterEach(() => {
  forgetReducedMotion();
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
  document.body.innerHTML = '';
});

function request(
  key: GlobalKey,
  vertical: ScrollAlignmentValue = 'nearest',
  horizontal: ScrollAlignmentValue = 'nearest',
  animated = true,
): RevealRequest {
  return new RevealRequest(key, vertical, horizontal, animated, 0);
}

/** One ask, answered by itself. */
function ask(...of: Parameters<typeof request>): void {
  bringIntoView([request(...of)]);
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

  it('lands beside a bar pinned as tall as the window, which is over none of it', () => {
    const [chapter, tab] = [new GlobalKey(), new GlobalKey()];
    const row = lay(document.body, { box: [0, 0, 1000, 5000] });
    const bar = { style: 'position: sticky; top: 0px', pinned: true };
    lay(row, { ...bar, box: [0, 0, 200, 600] });
    // Two neighbours share an edge to within the fraction a layout leaves.
    lay(row, { box: [199.5, 2100, 800.5, 50], key: chapter });
    // A tab its strip has scrolled past, which stands under the bar until the strip brings it back.
    const tabs = lay(row, { style: SCROLLS_ALONG, box: [200, 3000, 800, 40], content: [4000, 40] });
    tabs.scrollLeft = 300;
    lay(tabs, { box: [100, 3000, 90, 40], key: tab });

    ask(chapter, 'start');
    ask(tab, 'start');
    expect(went.map(({ to }) => to.top)).toEqual([2100, 0, 3000]);

    // And a header over the column it stands in covers it, whatever stands beside.
    went = [];
    row.prepend(lay(row, { ...bar, box: [200, 0, 800, 40] }));
    ask(chapter, 'start');
    expect(went.map(({ to }) => to.top)).toEqual([2060]);
  });

  it('lands over a header in a box that cuts what overflows it, which scrolls away with its box', () => {
    const key = new GlobalKey();
    const panel = lay(document.body, {
      style: SCROLLS_DOWN,
      box: [0, 100, 1000, 300],
      content: [1000, 4000],
    });
    const card = lay(panel, {
      style: 'overflow-x: hidden; overflow-y: hidden',
      box: [0, 100, 1000, 3000],
    });
    lay(card, { style: 'position: sticky; top: 0px', box: [0, 100, 1000, 40], pinned: true });
    lay(card, { box: [0, 2100, 1000, 50], key });

    ask(key, 'start');
    expect(went.map(({ to }) => to.top)).toEqual([2000, 100]);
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

  it('moves a view a box around it draws smaller by its own points, below what is pinned in it', () => {
    const key = new GlobalKey();
    // A list of 300 drawn 150 tall inside a border of 8 drawn 4, with a header of 40 drawn 20 and a row 2000 down, which is
    // 1000 on screen.
    const half = lay(document.body, { style: 'transform: scale(0.5)', box: [0, 100, 500, 150] });
    const list = lay(half, {
      style: SCROLLS_DOWN,
      box: [0, 100, 500, 150],
      content: [1000, 8000],
      scale: 0.5,
      border: 8,
    });
    lay(list, {
      style: 'position: sticky; top: 10px',
      box: [0, 104, 500, 20],
      pinned: true,
      scale: 0.5,
    });
    lay(list, { box: [0, 1104, 500, 25], key, scale: 0.5 });
    ask(key, 'start');
    // The header ends 25 below the list's top on screen: 10 of its own points and 40 more, at half.
    // The page follows by what is on screen: the list's top at 104, and those 25.
    expect(went).toEqual([
      { view: list, to: { left: 0, top: 1950, behavior: 'smooth' } },
      { view: document.documentElement, to: { left: 0, top: 129, behavior: 'smooth' } },
    ]);
  });

  it('goes to the start of a panel half under the bar, and the page brings both out from there', () => {
    const key = new GlobalKey();
    lay(document.body, { style: 'position: fixed', box: [0, 0, 1000, 64], pinned: true });
    const panel = lay(document.body, {
      style: SCROLLS_DOWN,
      box: [0, 20, 1000, 300],
      content: [1000, 4000],
    });
    lay(panel, { box: [0, 1020, 1000, 50], key });
    document.documentElement.scrollTop = 500;
    ask(key, 'start');
    // The panel puts the row at its own start, 20 down the window, and the page moves 44 back to clear the bar.
    expect(went.map(({ to }) => to.top)).toEqual([1000, 456]);
  });

  it('goes there at once for a person who asked for less motion', () => {
    const key = new GlobalKey();
    lay(document.body, { box: [0, 900, 1000, 100], key });
    vi.stubGlobal('matchMedia', () => ({
      matches: true,
      addEventListener() {},
      removeEventListener() {},
    }));
    settleReducedMotion(() => {});
    ask(key, 'start');
    expect(went.map(({ to }) => to)).toEqual([{ left: 0, top: 900, behavior: 'instant' }]);
  });

  it('is above the keyboard on screen, which leaves the page as tall as it was', () => {
    const key = new GlobalKey();
    lay(document.body, { box: [0, 500, 1000, 100], key });
    vi.stubGlobal('visualViewport', { offsetTop: 0, height: 300, scale: 1 });
    ask(key);
    expect(went.map(({ to }) => to.top)).toEqual([300]);
  });

  it('is where it is in the page of a person who zoomed in', () => {
    const key = new GlobalKey();
    lay(document.body, { box: [0, 500, 1000, 100], key });
    vi.stubGlobal('visualViewport', { offsetTop: 0, height: 300, scale: 2 });
    ask(key);
    expect(went).toEqual([]);
  });

  it('is found on an element that carries another key too', () => {
    const key = new GlobalKey();
    const element = lay(document.body, { box: [0, 900, 1000, 100] });
    element.setAttribute(KEY_MARKER, `${wordOf(new GlobalKey())} ${wordOf(key)}`);
    ask(key);
    expect(went).toHaveLength(1);
  });
});

describe('a view a box around it draws turned or mirrored', () => {
  /** A box laid out at `at`, around the middle of a view of 400 by 300, where `transform` draws it: the upright box around it
   * on screen, for a view whose middle is at (500, `middle`). */
  function drawn(transform: string, at: NonNullable<Laid['box']>, middle: number): Laid['box'] {
    const shape = new TestMatrix(transform);
    const corners = [
      [at[0], at[1]],
      [at[0] + at[2], at[1]],
      [at[0], at[1] + at[3]],
      [at[0] + at[2], at[1] + at[3]],
    ].map(([x, y]) => shape.transformPoint({ x, y }));
    const [xs, ys] = [corners.map(({ x }) => 500 + x), corners.map(({ y }) => middle + y)];
    const [left, top] = [Math.min(...xs), Math.min(...ys)];
    return [left, top, Math.max(...xs) - left, Math.max(...ys) - top];
  }

  /** The view, drawn so, with a header of 50 pinned at 10 and a line of 40 at 900 down its content. */
  function turned(transform: string, middle: number) {
    const [line, tab] = [new GlobalKey(), new GlobalKey()];
    const put = (parent: Element, at: NonNullable<Laid['box']>, laid: Laid = {}) => {
      const element = lay(parent, { ...laid, box: drawn(transform, at, middle) });
      // What it was laid out at, which no transform changes.
      for (const [name, value] of Object.entries({ offsetWidth: at[2], offsetHeight: at[3] }))
        Object.defineProperty(element, name, { configurable: true, value });
      return element;
    };
    const around = put(document.body, [-200, -150, 400, 300], { style: `transform: ${transform}` });
    const view = put(around, [-200, -150, 400, 300], {
      style: SCROLLS_DOWN,
      content: [400, 1840],
    });
    for (const [name, value] of Object.entries({ clientWidth: 400, clientHeight: 300 }))
      Object.defineProperty(view, name, { configurable: true, value });
    const header = put(view, [-200, -150, 400, 50], {
      style: 'position: sticky; top: 10px',
      pinned: true,
    });
    put(header, [-190, -140, 100, 20], { key: tab });
    put(view, [-200, 750, 400, 40], { key: line });
    return { view, line, tab };
  }

  const sent = () => went.map(({ view, to }) => [view, Math.round(to.top!)]);

  it.each(['rotate(180deg)', 'scale(1, -1)', 'rotate(90deg)', 'rotate(30deg)', 'scale(-0.5, 2)'])(
    'moves by its own points and in its own direction: %s',
    (transform) => {
      // In the middle of a window of 600, which shows the whole of it.
      const { view, line } = turned(transform, 300);
      ask(line, 'start');
      ask(line, 'center');
      ask(line, 'end');
      ask(line);
      const moves = sent().filter(([of]) => of === view);
      // Below the header, which ends 60 down: 900 - 60, 900 - 180 + 20 and 940 - 300, which is the least too.
      expect(moves.map(([, top]) => top)).toEqual([840, 740, 640, 640]);
    },
  );

  it('hands the page what it shows where it is drawn', () => {
    const { view, line } = turned('rotate(180deg)', 900);
    ask(line, 'start');
    // The view is drawn from 750 to 1050. Its line is 60 below its own top, which is 60 above its foot on screen: from 950 to
    // 990. The page puts that at its own start.
    expect(sent()).toEqual([
      [view, 840],
      [document.documentElement, 950],
    ]);
  });

  it('leaves what stands in its pinned header where the header is pinned', () => {
    const { view, line, tab } = turned('rotate(180deg)', 900);
    bringIntoView([request(line, 'start'), request(tab, 'start')]);
    // The header is pinned 10 down, so its tab, 10 below its top, is drawn from 1010 to 1030.
    expect(sent()).toEqual([
      [view, 840],
      [document.documentElement, 1010],
    ]);
  });

  it('is the page, whose end the top of the window cuts where it is upside down', () => {
    // The page scrolls nowhere, and the view stands 50 over the window's top, below which a bar of 40 floats.
    measure(document.documentElement, [0, 0, 1000, 600], [1000, 600]);
    lay(document.body, { style: 'position: fixed', box: [0, 0, 1000, 40], pinned: true });
    const { view, line } = turned('rotate(180deg)', 100);
    ask(line, 'start');
    ask(line, 'end');
    // Its foot is 50 above the window, and 40 more are under the bar: 900 - 60, and 940 - 210.
    expect(sent()).toEqual([
      [view, 840],
      [view, 730],
    ]);
  });

  it("meets neither the top nor the foot of the window where its down is the window's across", () => {
    measure(document.documentElement, [0, 0, 1000, 600], [1000, 600]);
    const { view, line } = turned('rotate(90deg)', 100);
    ask(line, 'end');
    expect(sent()).toEqual([[view, 640]]);
  });

  it('is cut down its own column, which leans past the top of the window', () => {
    measure(document.documentElement, [0, 0, 1000, 600], [1000, 600]);
    // Whole in the window, near enough on its side that a height of the window is almost none of its own.
    const { view, line } = turned('rotate(75deg)', 300);
    ask(line, 'start');
    expect(sent()).toEqual([[view, 840]]);
  });

  it.each(['scale(0.5)', 'rotate(180deg)'])(
    'is not one that is raised over the page from inside such a box, which draws it no more: %s',
    (transform) => {
      const matches = Element.prototype.matches;
      vi.spyOn(Element.prototype, 'matches').mockImplementation(function (this: Element, selector) {
        return selector === ':popover-open'
          ? this.hasAttribute('popover')
          : matches.call(this, selector);
      });
      const key = new GlobalKey();
      const card = lay(document.body, { style: `transform: ${transform}`, box: [0, 0, 100, 20] });
      const panel = lay(card, { style: 'position: fixed', box: [100, 100, 400, 300] });
      panel.setAttribute(RAISED, '');
      panel.setAttribute('popover', 'manual');
      const list = lay(panel, {
        style: SCROLLS_DOWN,
        box: [100, 100, 400, 300],
        content: [400, 5000],
      });
      lay(list, { box: [100, 1000, 400, 40], key });
      ask(key, 'start');
      expect(sent()).toEqual([[list, 900]]);
    },
  );

  it('goes to where a node that makes no box of its own is, in one that grows from nothing', () => {
    const key = new GlobalKey();
    const card = lay(document.body, { style: 'transform: scale(0)', box: [200, 900, 0, 0] });
    const node = lay(card, { style: 'display: contents', key });
    lay(node, { box: [200, 900, 0, 0] });
    ask(key, 'start');
    expect(sent()).toEqual([[document.documentElement, 900]]);
  });

  it('stays while it is drawn at no size, and the page goes to where it is', () => {
    const { view, line } = turned('scale(0)', 900);
    ask(line, 'start');
    expect(sent()).toEqual([[document.documentElement, 900]]);
    expect(view.scrollTop).toBe(0);
  });

  it.each(['rotate(30deg) scale(1, 0) rotate(40deg)', 'rotate(20deg) scale(0, 1) rotate(40deg)'])(
    'stays while it is drawn as a line, which rounding leaves all but none of its size: %s',
    (transform) => {
      const { view, line } = turned(transform, 900);
      ask(line, 'start');
      expect(sent().map(([of]) => of)).not.toContain(view);
    },
  );
});

describe('two nodes asked for in one turn', () => {
  /** A strip of tabs, in a header a page pins at its top or a bar fixed over the window. */
  function strip(position: string, tab: GlobalKey): HTMLElement {
    const header = lay(document.body, {
      style: `position: ${position}; top: 0px`,
      box: [0, 0, 1000, 40],
      pinned: true,
    });
    const tabs = lay(header, {
      style: `${SCROLLS_ALONG}; overflow-y: hidden`,
      box: [0, 0, 1000, 40],
      content: [3000, 40],
    });
    lay(tabs, { box: [2000, 0, 100, 40], key: tab });
    return tabs;
  }

  beforeEach(() => measure(document.body, [0, 0, 1000, 5000]));

  it.each(['sticky', 'fixed'])('are both shown, the second in a %s header', (position) => {
    const [step, tab] = [new GlobalKey(), new GlobalKey()];
    const tabs = strip(position, tab);
    lay(document.body, { box: [0, 900, 1000, 100], key: step });
    bringIntoView([request(step, 'start'), request(tab, 'nearest', 'center')]);
    expect(went).toEqual([
      { view: document.documentElement, to: { left: 0, top: 860, behavior: 'smooth' } },
      { view: tabs, to: { left: 1550, top: 0, behavior: 'smooth' } },
    ]);
  });

  it('move a view once, for where the last leaves it from where the first did', () => {
    const [first, second] = [new GlobalKey(), new GlobalKey()];
    lay(document.body, { box: [0, 900, 1000, 100], key: first });
    lay(document.body, { box: [0, 200, 1000, 100], key: second });
    bringIntoView([request(first, 'start'), request(second, 'nearest', 'nearest', false)]);
    // The second is in view where the page stands, and 700 above it at 900.
    expect(went).toEqual([
      { view: document.documentElement, to: { left: 0, top: 200, behavior: 'instant' } },
    ]);
    expect(stayed).toEqual([]);
  });

  it('are both shown where the second is in the pinned row of the table the first scrolled', () => {
    const [cell, head] = [new GlobalKey(), new GlobalKey()];
    const table = lay(document.body, { box: [0, 900, 1000, 200] }) as ModelledView;
    const pinned = lay(table, { box: [0, 900, 100, 40], key: head });
    lay(table, { box: [0, 2000, 100, 40], key: cell });
    table.__eqSurfaceOf = (element) => ({
      scrollLeft: 0,
      scrollTop: 0,
      scrollWidth: 3000,
      scrollHeight: 4000,
      clientWidth: 1000,
      clientHeight: 200,
      down: element !== pinned,
      along: true,
      pinned: { left: 0, top: 40 },
      scrollTo: (to) => went.push({ view: table, to }),
    });

    bringIntoView([request(cell, 'start'), request(head, 'end')]);
    // The row stays from 900 to 940 however far the table goes, and 940 is at the foot of the window.
    expect(went).toEqual([
      { view: table, to: { left: 0, top: 1060, behavior: 'smooth' } },
      { view: document.documentElement, to: { left: 0, top: 340, behavior: 'smooth' } },
    ]);
  });

  it('glide a scroll view over what changes its size inside it, until one is there at once', () => {
    const [row, last] = [new GlobalKey(), new GlobalKey()];
    const panel = lay(document.body, {
      style: SCROLLS_DOWN,
      box: [0, 100, 1000, 300],
      content: [1000, 3000],
    });
    panel.setAttribute('data-eq-scroll', '1');
    lay(panel, { box: [0, 900, 1000, 50], key: row });
    lay(panel, { box: [0, 1500, 1000, 50], key: last });

    ask(row, 'start');
    (panel as GlidingView).__eqGlide!.goOn(80, false);
    expect(
      went.filter(({ view }) => view === panel).map(({ to }) => [to.top, to.behavior]),
    ).toEqual([
      [800, 'smooth'],
      [880, 'smooth'],
    ]);
    expect(
      (document.documentElement as GlidingView).__eqGlide,
      'no correction moves the page',
    ).toBeUndefined();
    ask(last, 'start', 'nearest', false);
    expect((panel as GlidingView).__eqGlide).toBeUndefined();
  });

  it('glide where the second moves nothing, though it asks to be there at once', () => {
    const [first, second] = [new GlobalKey(), new GlobalKey()];
    lay(document.body, { box: [0, 900, 1000, 100], key: first });
    lay(document.body, { box: [0, 1100, 1000, 100], key: second });
    bringIntoView([request(first, 'start'), request(second, 'nearest', 'nearest', false)]);
    expect(went.map(({ to }) => [to.top, to.behavior])).toEqual([[900, 'smooth']]);
  });
});

describe('a scroll view a node is shown in', () => {
  /** A panel scrolled to where a position of the page declares it, with a row at 900 that an ask shows at 800. */
  function panel(row: GlobalKey): HTMLElement {
    const view = lay(document.body, {
      style: SCROLLS_DOWN,
      box: [0, 100, 1000, 300],
      content: [1000, 3000],
    });
    lay(view, { box: [0, 900, 1000, 50], key: row });
    view.scrollTo = (to?: ScrollToOptions | number) =>
      void (view.scrollTop = (to as ScrollToOptions).top!);
    return view;
  }

  it('does not go on to where it was still to open, which would take the node away', async () => {
    let drawn = false;
    registerSurface('camera', { settle: () => undefined, owes: () => !drawn });
    const row = new GlobalKey();
    const view = panel(row);
    let [top, end] = [0, 1000];
    Object.defineProperty(view, 'scrollTop', {
      get: () => top,
      set: (to: number) => (top = Math.min(to, end)),
    });
    const [position] = positionsOf(new Text('a view', 'bodyM'));
    view.setAttribute(
      'data-eq-scroll',
      declareScrollViewport(position, { horizontal: false, offset: 2000 }),
    );
    commitScrollViewports();
    expect(top, 'as far as it goes for now').toBe(1000);

    top = 0;
    ask(row, 'start', 'nearest', false);
    drawn = true;
    end = 2700;
    commitScrollViewports();
    await Promise.resolve();
    expect(top).toBe(800);
  });

  it('is given its place back by a reorder in the same turn, before its scroll event came', () => {
    const row = new GlobalKey();
    const view = panel(row);
    ask(row, 'start', 'nearest', false);
    keepScrolls();
    // The browser forgets what it moves.
    view.scrollTop = 0;
    noteMoved();
    giveScrollsBack();
    expect(view.scrollTop).toBe(800);
  });
});

describe('a node in a pinned header', () => {
  const page = (box: Laid['box']) => {
    const [header, tab] = [new GlobalKey(), new GlobalKey()];
    const section = lay(document.body, { box: [0, 0, 1000, 3000] });
    const pinned = lay(section, {
      style: 'position: sticky; top: 0px',
      box,
      pinned: true,
      key: header,
    });
    lay(pinned, { box: [0, box![1] + 10, 100, 20], key: tab });
    return { header, tab };
  };

  it.each(['start', 'center', 'end'] as const)(
    'stays where it is pinned, asked to its %s',
    (at) => {
      ask(page([0, 0, 1000, 40]).tab, at);
      expect(went).toEqual([]);
    },
  );

  it('goes no further than the line the header pins at', () => {
    ask(page([0, 900, 1000, 40]).tab, 'start');
    expect(went.map(({ to }) => to.top)).toEqual([900]);
  });

  it('stays pinned to the end of what the view scrolls, where it stands in the view itself', () => {
    const [row, tab] = [new GlobalKey(), new GlobalKey()];
    const panel = lay(document.body, {
      style: SCROLLS_DOWN,
      box: [0, 700, 1000, 300],
      content: [1000, 3000],
    });
    const header = lay(panel, {
      style: 'position: sticky; top: 0px',
      box: [0, 700, 1000, 40],
      pinned: true,
    });
    lay(header, { box: [0, 710, 100, 20], key: tab });
    lay(panel, { box: [0, 1500, 1000, 50], key: row });

    bringIntoView([request(row, 'start'), request(tab, 'start')]);
    // The panel scrolled 760, and the tab is still at 710: the page brings it to the top from there.
    expect(went.map(({ view, to }) => [view, to.top])).toEqual([
      [panel, 760],
      [document.documentElement, 710],
    ]);
  });
});
