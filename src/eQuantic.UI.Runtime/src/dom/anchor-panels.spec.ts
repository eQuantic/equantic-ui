import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { PanelPlacement$across } from '../shared/components/PanelPlacement$across';
import { commitAnchoredPanels, hangCopied, placePanel, placePanelsIn } from './anchor-panels';
import { RING, installFocusRing, resetFocusRing } from './focus-ring';
import { keepOnTop } from './top-layer';
import { commitScrollViewports, declareScrollViewport } from '../shared/scroll-viewports';
import { registerSurface } from '../shared/surfaces';
import { positionsOf } from '../shared/test-positions';
import { Text } from '../shared/vocabulary';

/** What a case says of a panel: its anchor, where its placement hangs it, and its box. */
interface Hung {
  anchor?: { top: number; height: number };
  placement?: string;
  at?: { x: number; y: number };
  left?: number;
  /** How wide the anchor is, the panel's own width when it is not said. */
  wide?: number;
  width?: number;
  height?: number;
  gap?: number;
  hover?: boolean;
  /** What a box around the anchor draws it at. */
  scale?: number;
}

const rect = (left: number, top: number, width: number, height: number): DOMRect =>
  new DOMRect(left, top, width, height);

const pixels = (length: string): number => Number.parseFloat(length) || 0;

/** The browser's top layer: happy-dom has none, and what one does is told by this set, in the order it was raised. */
const topLayer = new Set<Element>();
const matches = Element.prototype.matches;

const isRaised = (element: Element): boolean =>
  topLayer.has(element) && element.isConnected && element.hasAttribute('popover');

beforeEach(() => {
  topLayer.clear();
  HTMLElement.prototype.showPopover = function (this: HTMLElement): void {
    topLayer.delete(this);
    topLayer.add(this);
  };
  Element.prototype.matches = function (this: Element, selector: string): boolean {
    return selector === ':popover-open' ? isRaised(this) : matches.call(this, selector);
  };
});

afterEach(() => {
  Element.prototype.matches = matches;
  delete (HTMLElement.prototype as Partial<HTMLElement>).showPopover;
});

/**
 * A panel with one box in it. happy-dom lays nothing out, so the boxes are the ones a browser measures: a cut is the
 * box's height, and the panel's follows it. In the page the panel stands where its placement hangs it, plus its move, and
 * in the top layer at its own top and left, plus its margin and the half a centred placement takes back.
 */
function hang(options: Hung = {}): {
  panel: HTMLElement;
  box: HTMLElement;
  host: HTMLElement;
  anchorAt: (top: number) => void;
} {
  const {
    placement = 'b-start',
    at,
    left = 10,
    width = 200,
    wide = width,
    height = 120,
    gap = 4,
    hover = false,
    scale = 1,
  } = options;
  const anchor = options.anchor ?? { top: 100, height: 40 };
  const host = document.createElement('div');
  host.className = hover ? 'eq-anchorhost eq-hoverreveal' : 'eq-anchorhost';
  const panel = document.createElement('div');
  panel.className = at === undefined ? `eq-anchor-panel eq-anchor-${placement}` : 'eq-anchor-panel';
  const over = placement.startsWith('t');
  panel.style.setProperty(`${hover ? 'padding' : 'margin'}-${over ? 'bottom' : 'top'}`, `${gap}px`);
  if (at !== undefined)
    Object.assign(panel.style, { left: `${at.x}px`, top: `${at.y}px`, marginLeft: `${gap}px` });
  const box = document.createElement('div');
  box.style.backgroundColor = 'rgb(255, 255, 255)';
  box.style.boxSizing = 'border-box';
  panel.appendChild(box);
  host.appendChild(panel);
  document.body.appendChild(host);

  const cutOf = (element: HTMLElement): number => {
    const most = Number.parseFloat(element.style.maxHeight);
    return Number.isNaN(most) ? Infinity : most;
  };
  const boxHeight = (): number => Math.min(height, cutOf(box));
  const panelHeight = (): number => Math.min(boxHeight() + (hover ? gap : 0), cutOf(panel));
  const panelWidth = (): number => Math.max(width, pixels(panel.style.minWidth));
  const own = (edge: 'top' | 'left'): number => pixels(panel.style[edge]);
  const page = (axis: 'scrollX' | 'scrollY'): number =>
    panel.style.position === 'fixed' ? 0 : window[axis];
  const margin = hover ? 0 : gap;
  const topOf = (): number => {
    if (isRaised(panel)) return own('top') + pixels(panel.style.marginTop) - page('scrollY');
    if (at) return anchor.top + at.y + gap;
    return over ? anchor.top - margin - panelHeight() : anchor.top + anchor.height + margin;
  };
  const leftOf = (): number => {
    if (isRaised(panel)) {
      const back = placement.endsWith('center') ? panelWidth() / 2 : 0;
      return own('left') + pixels(panel.style.marginLeft) - back - page('scrollX');
    }
    const moved = pixels((panel.style.translate || '0px').split(' ')[0]);
    const hung = placement.endsWith('end') ? left + wide - panelWidth() : left;
    return (at ? left + at.x + gap : hung) + moved;
  };
  // The size a browser lays it out at is the one it is drawn at: nothing scales a panel.
  Object.defineProperties(panel, {
    offsetWidth: { configurable: true, get: () => panel.getBoundingClientRect().width },
    offsetHeight: { configurable: true, get: () => panel.getBoundingClientRect().height },
  });
  host.getBoundingClientRect = () => rect(left, anchor.top, wide, anchor.height);
  Object.defineProperty(host, 'offsetWidth', { configurable: true, value: wide / scale });
  panel.getBoundingClientRect = () => rect(leftOf(), topOf(), panelWidth(), panelHeight());
  box.getBoundingClientRect = () =>
    rect(leftOf(), topOf() + pixels(panel.style.paddingTop), panelWidth(), boxHeight());
  return { panel, box, host, anchorAt: (top) => (anchor.top = top) };
}

const spanOf = (element: HTMLElement): [number, number] => {
  const at = element.getBoundingClientRect();
  return [at.top, at.bottom];
};

const acrossOf = (element: HTMLElement): [number, number] => {
  const at = element.getBoundingClientRect();
  return [at.left, at.right];
};

function sizeWindow(width: number, height: number): void {
  Object.defineProperty(document.documentElement, 'clientWidth', {
    configurable: true,
    value: width,
  });
  Object.defineProperty(document.documentElement, 'clientHeight', {
    configurable: true,
    value: height,
  });
}

/** Two frames: the anchors of the open panels are looked at in each. */
const frames = (): Promise<void> =>
  new Promise((done) => requestAnimationFrame(() => requestAnimationFrame(() => done())));

/** What the stylesheet does as it shows a hover-revealed panel. */
function reveal(panel: HTMLElement): void {
  panel.style.visibility = 'visible';
  const shown = new Event('animationstart', { bubbles: true });
  panel.dispatchEvent(Object.assign(shown, { animationName: 'eq-revealed' }));
}

beforeEach(() => sizeWindow(360, 400));

// Nothing of one case is left open for the next.
afterEach(() => {
  document.body.innerHTML = '';
  commitAnchoredPanels();
});

describe('an anchored panel keeps inside the start and end edges (#1933)', () => {
  // The issue's measurements: a 334px calendar from the opener's start, at 390, 768 and 1280.
  it.each([
    [306, 390, 48],
    [669, 768, 426],
    [955, 1280, 938],
  ])('one past the end edge comes back to end at the inset: %d in %d', (start, width, expected) => {
    expect(PanelPlacement$across(start, 334, width)).toBe(expected);
  });

  it('stands there, and goes back to its anchor in a window wide enough to hold it', () => {
    sizeWindow(390, 844);
    const { panel } = hang({ left: 306, width: 334 });
    placePanel(panel);
    expect(acrossOf(panel)).toEqual([48, 382]);
    placePanel(panel);
    expect(acrossOf(panel)).toEqual([48, 382]);
    sizeWindow(1280, 844);
    placePanel(panel);
    expect(acrossOf(panel)).toEqual([306, 640]);
  });

  it.each([
    ['b-start', 'ltr', 100],
    ['b-end', 'ltr', 80],
    ['t-end', 'ltr', 80],
    ['b-start', 'rtl', 80],
    ['t-end', 'rtl', 100],
    ['b-center', 'ltr', 90],
    ['t-center', 'rtl', 90],
  ])('hangs by the end its placement names: %s, %s, from %d', (placement, direction, expected) => {
    const { panel, host } = hang({ placement, left: 100, wide: 60, width: 80 });
    host.style.direction = direction;
    placePanel(panel);
    expect(acrossOf(panel)).toEqual([expected, expected + 80]);
  });

  it('is as wide as its field where the vocabulary says so, as wide as the field is drawn', () => {
    const { panel } = hang({ left: 10, wide: 300, width: 200, scale: 1.5 });
    panel.classList.add('eq-anchor-match');
    placePanel(panel);
    expect(acrossOf(panel)).toEqual([10, 310]);
  });
});

describe('an anchored panel opens where it has room (#2696)', () => {
  // The cases of the Photon half, AnAnchoredPanelOpensWhereItHasRoomTests, over the same window of 360 by 400.
  it.each([
    [100, 'b-start', 144, 'under the anchor, where its placement names and it fits'],
    [300, 'b-start', 176, 'over the anchor: 48 are left under it, for 120'],
    [300, 't-start', 176, 'over the anchor, where its placement names and it fits'],
    [60, 't-start', 104, 'under the anchor: 48 are left over it, for 120'],
    [60, 't-center', 104, 'a hint too'],
    [300, 'b-end', 176, 'whichever end it hangs from'],
  ])('an anchor at %d, %s, puts it at %d: %s', (top, placement, expected) => {
    const { panel, box } = hang({ anchor: { top, height: 40 }, placement });
    placePanel(panel);
    expect(spanOf(panel)).toEqual([expected, expected + 120]);
    expect(box.style.maxHeight).toBe('');
  });

  it.each([
    [100, 104],
    [330, 206],
  ])('a menu at the pointer, %d down its target, stands at %d', (at, expected) => {
    const { panel } = hang({ anchor: { top: 0, height: 400 }, at: { x: 30, y: at } });
    placePanel(panel);
    expect([spanOf(panel)[0], acrossOf(panel)[0]]).toEqual([expected, 44]);
  });

  it('a menu at a point of a target drawn larger stands at that point as it is drawn', () => {
    const { panel } = hang({ anchor: { top: 0, height: 400 }, at: { x: 30, y: 50 }, scale: 2 });
    placePanel(panel);
    expect([spanOf(panel)[0], acrossOf(panel)[0]]).toEqual([104, 74]);
  });

  it('a list at the foot of a field opens over the whole field', () => {
    const { panel } = hang({ anchor: { top: 300, height: 40 }, at: { x: 0, y: 40 } });
    placePanel(panel);
    expect(spanOf(panel)[1]).toBe(296);
  });

  it('a list longer than both sides takes the larger one, and its own box scrolls', () => {
    const { panel, box } = hang({ anchor: { top: 120, height: 40 }, height: 480 });
    placePanel(panel);
    expect(spanOf(panel)).toEqual([164, 392]);
    expect(box.style.maxHeight).toBe('228px');
    expect(box.style.overflowY).toBe('auto');
    expect(panel.style.maxHeight).toBe('');
  });

  it('over its anchor, a cut list still ends at the anchor', () => {
    const { panel } = hang({ anchor: { top: 260, height: 40 }, height: 480 });
    placePanel(panel);
    expect(spanOf(panel)).toEqual([8, 256]);
  });

  it('a panel that draws no box of its own is cut and scrolls whole', () => {
    const { panel, box } = hang({ anchor: { top: 120, height: 40 }, height: 480 });
    box.style.backgroundColor = '';
    placePanel(panel);
    expect(spanOf(panel)).toEqual([164, 392]);
    expect(panel.style.overflowY).toBe('auto');
    expect(box.style.maxHeight).toBe('');
  });

  it.each([
    ['b-start', 192],
    ['t-start', 8],
  ])('with an anchor that leaves no side, %s stands over it at %d', (placement, expected) => {
    const { panel } = hang({ anchor: { top: 40, height: 320 }, placement, height: 200 });
    placePanel(panel);
    expect(spanOf(panel)).toEqual([expected, expected + 200]);
  });

  it('a hint that turns keeps the bridge between it and its anchor', () => {
    const { panel } = hang({
      anchor: { top: 60, height: 40 },
      placement: 't-center',
      gap: 6,
      hover: true,
    });
    panel.style.paddingTop = '0px';
    placePanel(panel);
    expect(spanOf(panel)).toEqual([100, 226]);
    expect(panel.style.paddingTop).toBe('6px');
    expect(panel.style.paddingBottom).toBe('0px');
  });

  it('a box keeps the padding a content box adds to its height inside the room', () => {
    const { panel, box } = hang({ anchor: { top: 120, height: 40 }, height: 480 });
    box.style.boxSizing = 'content-box';
    box.style.paddingTop = box.style.paddingBottom = '10px';
    placePanel(panel);
    expect(box.style.maxHeight).toBe('208px');
  });

  it('one taller than the window is cut at its own box too, not at the bound the stylesheet holds it to', () => {
    const { panel, box } = hang({ anchor: { top: 120, height: 40 }, height: 900 });
    const bounded = panel.getBoundingClientRect;
    panel.getBoundingClientRect = () => {
      const whole = bounded();
      return panel.style.maxHeight === 'none'
        ? whole
        : rect(whole.left, whole.top, whole.width, Math.min(whole.height, 400));
    };
    Object.defineProperty(panel, 'scrollHeight', {
      configurable: true,
      get: () => box.getBoundingClientRect().height,
    });
    Object.defineProperty(panel, 'clientHeight', {
      configurable: true,
      get: () => panel.getBoundingClientRect().height,
    });
    placePanel(panel);
    expect(box.style.maxHeight).toBe('228px');
    expect(spanOf(panel)).toEqual([164, 392]);
  });

  it('one whose scrollbar takes width grows by it, and still ends inside the window', () => {
    const { panel, box } = hang({ anchor: { top: 120, height: 40 }, left: 150, height: 480 });
    Object.defineProperty(box, 'offsetWidth', { configurable: true, value: 200 });
    Object.defineProperty(box, 'clientWidth', {
      configurable: true,
      get: () => (box.style.overflowY === 'auto' ? 185 : 200),
    });
    const measured = panel.getBoundingClientRect;
    panel.getBoundingClientRect = () => {
      const at = measured();
      return rect(
        at.left,
        at.top,
        Math.max(at.width, Number.parseFloat(panel.style.minWidth) || 0),
        at.height,
      );
    };
    placePanel(panel);
    expect(panel.style.minWidth).toBe('215px');
    expect(panel.getBoundingClientRect().right).toBe(352);
  });

  it('one as wide as its field stays as wide where a scrollbar takes room in it', () => {
    const { panel, box } = hang({ anchor: { top: 120, height: 40 }, wide: 200, height: 480 });
    panel.classList.add('eq-anchor-match');
    Object.defineProperty(box, 'offsetWidth', { configurable: true, value: 200 });
    Object.defineProperty(box, 'clientWidth', { configurable: true, value: 185 });
    placePanel(panel);
    expect(box.style.overflowY).toBe('auto');
    expect(acrossOf(panel)).toEqual([10, 210]);
  });

  it('puts back what it wrote, and nothing the app has written since', () => {
    const { panel, box, anchorAt } = hang({ anchor: { top: 120, height: 40 }, height: 300 });
    box.style.maxHeight = '900px';
    placePanel(panel);
    expect(box.style.maxHeight).toBe('228px');
    anchorAt(0);
    placePanel(panel);
    expect(box.style.maxHeight).toBe('900px');
    expect(box.style.overflowY).toBe('');
    anchorAt(120);
    placePanel(panel);
    box.style.maxHeight = '100px';
    placePanel(panel);
    expect(box.style.maxHeight).toBe('100px');
  });

  it('leaves nothing on one it lifted from the stylesheet bound and then cut itself', () => {
    const { panel, box, anchorAt } = hang({ anchor: { top: 120, height: 40 }, height: 300 });
    box.style.backgroundColor = '';
    // Taller than the bound the stylesheet holds it to, as long as it is not lifted from it.
    Object.defineProperty(panel, 'scrollHeight', { configurable: true, value: 300 });
    Object.defineProperty(panel, 'clientHeight', { configurable: true, value: 280 });
    placePanel(panel);
    expect(panel.style.maxHeight).toBe('228px');
    anchorAt(0);
    Object.defineProperty(panel, 'clientHeight', { configurable: true, value: 300 });
    placePanel(panel);
    expect([panel.style.maxHeight, panel.style.overflow]).toEqual(['', 'visible']);
  });

  it('a list placed again keeps how far it was scrolled', () => {
    const { panel, box } = hang({ anchor: { top: 120, height: 40 }, height: 480 });
    placePanel(panel);
    box.scrollTop = 90;
    // A browser that lays out a box that scrolls no more takes it back to its start.
    const measured = panel.getBoundingClientRect;
    panel.getBoundingClientRect = () => {
      if (box.style.overflowY !== 'auto') box.scrollTop = 0;
      return measured();
    };
    placePanel(panel);
    expect(box.scrollTop).toBe(90);
  });

  it('finds the box that draws the panel through what draws nothing of its own', () => {
    const { panel, box } = hang({ anchor: { top: 120, height: 40 }, height: 480 });
    const group = document.createElement('div');
    group.getBoundingClientRect = () => box.getBoundingClientRect();
    const component = document.createElement('div');
    component.style.display = 'contents';
    component.getBoundingClientRect = () => rect(0, 0, 0, 0);
    panel.appendChild(component);
    component.appendChild(group);
    group.appendChild(box);
    placePanel(panel);
    expect(box.style.maxHeight).toBe('228px');
    expect(group.style.maxHeight).toBe('');
  });

  it('cuts the panel itself around a box that is not as tall as it', () => {
    const { panel, box } = hang({ anchor: { top: 120, height: 40 }, height: 480 });
    const inside = document.createElement('div');
    inside.style.backgroundColor = 'rgb(255, 255, 255)';
    inside.getBoundingClientRect = () => rect(18, spanOf(box)[0] + 8, 184, 464);
    box.style.backgroundColor = '';
    box.appendChild(inside);
    placePanel(panel);
    expect(panel.style.maxHeight).toBe('228px');
    expect(inside.style.maxHeight).toBe('');
  });
});

describe('when a panel is placed', () => {
  it('the open ones once a pass is written, and a hover-revealed one as it shows', () => {
    const open = hang({ anchor: { top: 300, height: 40 } });
    const tip = hang({ anchor: { top: 300, height: 40 }, hover: true });
    tip.panel.style.visibility = 'hidden';
    const rest = tip.panel.style.cssText;
    commitAnchoredPanels();
    expect(spanOf(open.panel)[0]).toBe(176);
    expect([tip.panel.style.cssText, isRaised(tip.panel)]).toEqual([rest, false]);
    reveal(tip.panel);
    expect(spanOf(tip.panel)[1]).toBe(300);
    expect([...topLayer]).toEqual([open.panel, tip.panel]);
  });

  it('a hover-revealed one that showed before the runtime listened, as in a page the server wrote', async () => {
    const [shown, hidden] = [hang({ hover: true }), hang({ hover: true })];
    hidden.panel.style.visibility = 'hidden';
    vi.resetModules();
    (await import('./anchor-panels')).commitAnchoredPanels();
    expect([isRaised(shown.panel), isRaised(hidden.panel)]).toEqual([true, false]);
  });

  it('a hover-revealed one that grows while it shows, until it hides', async () => {
    const box = { width: 60 };
    const { panel } = hang({ hover: true, left: 300 });
    panel.getBoundingClientRect = () => rect(300, 140, box.width, 30);
    reveal(panel);
    expect(pixels(panel.style.left)).toBe(292);
    box.width = 200;
    commitAnchoredPanels();
    expect(pixels(panel.style.left)).toBe(152);
    panel.style.visibility = 'hidden';
    await frames();
    expect([panel.style.left, panel.hasAttribute('popover')]).toEqual(['', false]);
  });

  it('an open one inside a hover-revealed one too, whose own host says it is open', () => {
    const tip = hang({ hover: true });
    const nested = hang({ anchor: { top: 300, height: 40 } });
    tip.panel.appendChild(nested.host);
    commitAnchoredPanels();
    expect(spanOf(nested.panel)[0]).toBe(176);
  });

  it('when its anchor moves, by a scroll or by anything else, with no pass, and nothing is written while it stands', async () => {
    const { panel, anchorAt } = hang({ anchor: { top: 100, height: 40 } });
    commitAnchoredPanels();
    expect(spanOf(panel)[0]).toBe(144);
    const writes = new MutationObserver(() => {});
    writes.observe(panel, { attributes: true, subtree: true });
    await frames();
    expect(writes.takeRecords()).toHaveLength(0);
    writes.disconnect();
    anchorAt(300);
    await frames();
    expect(spanOf(panel)[0]).toBe(176);
  });

  it('and by no pass that moves nothing: to measure a list uncut would lose the wheel that is moving it', () => {
    const { panel, box } = hang({ anchor: { top: 120, height: 40 }, height: 480 });
    commitAnchoredPanels();
    const cuts = vi.spyOn(box.style, 'setProperty');
    commitAnchoredPanels();
    expect(cuts).not.toHaveBeenCalled();
    panel.classList.replace('eq-anchor-b-start', 'eq-anchor-b-end');
    commitAnchoredPanels();
    expect(cuts).toHaveBeenCalled();
  });

  it('and by a pass that makes what it scrolls longer, moves what it opens towards, or turns the page', () => {
    const { panel, box, host } = hang({ anchor: { top: 120, height: 40 }, height: 480 });
    commitAnchoredPanels();
    const cuts = vi.spyOn(box.style, 'setProperty');
    const again = (change: () => void): boolean => {
      change();
      cuts.mockClear();
      commitAnchoredPanels();
      return cuts.mock.calls.length > 0;
    };
    const longer = () =>
      Object.defineProperty(box, 'scrollHeight', { configurable: true, value: 900 });
    expect(again(longer)).toBe(true);
    expect(again(() => (panel.style.marginTop = '9px'))).toBe(true);
    expect(again(() => (host.style.direction = 'rtl'))).toBe(true);
    expect(again(() => {})).toBe(false);
  });

  it('and one that holds nothing asks for no frame, until something is in it with a pass or with none', async () => {
    const observed: Element[] = [];
    let told = (_: { target: Element }[]): void => {};
    vi.stubGlobal(
      'ResizeObserver',
      class {
        constructor(tell: typeof told) {
          told = tell;
        }
        observe = (element: Element) => observed.push(element);
        unobserve = (element: Element) => observed.splice(observed.indexOf(element), 1);
      },
    );
    vi.resetModules();
    const { commitAnchoredPanels: commit } = await import('./anchor-panels');
    const { panel } = hang();
    const full = panel.getBoundingClientRect;
    panel.getBoundingClientRect = () => rect(0, 0, 0, 0);
    const asks = vi.spyOn(globalThis, 'requestAnimationFrame');
    commit();
    commit();
    expect([asks.mock.calls.length, isRaised(panel), observed]).toEqual([0, false, [panel]]);
    told([{ target: panel }]);
    expect([asks.mock.calls.length, observed]).toEqual([0, [panel]]);
    panel.getBoundingClientRect = full;
    told([{ target: panel }]);
    expect([asks.mock.calls.length, isRaised(panel), observed]).toEqual([1, true, []]);
    asks.mockRestore();
    vi.unstubAllGlobals();
    panel.remove();
    commit();
  });

  it('at once in a box that says it moved its content, and nowhere else', () => {
    const [moved, still] = [hang(), hang()];
    commitAnchoredPanels();
    moved.anchorAt(120);
    still.anchorAt(120);
    placePanelsIn(moved.host);
    expect([spanOf(moved.panel)[0], spanOf(still.panel)[0]]).toEqual([164, 144]);
  });

  it('again as the scroll view it is in reaches where it was asked to open', async () => {
    let drawn = false;
    registerSurface('camera', { settle: () => undefined, owes: () => !drawn });
    const { panel, host, anchorAt } = hang({ anchor: { top: 200, height: 40 } });
    const view = document.createElement('div');
    let top = 0;
    Object.defineProperty(view, 'clientHeight', { get: () => 600 });
    Object.defineProperty(view, 'scrollTop', {
      get: () => top,
      set: (to: number) => {
        top = drawn ? to : 0;
        anchorAt(200 - top);
      },
    });
    document.body.append(view);
    view.append(host);
    view.setAttribute('data-eq-scroll', declareScrollViewport(positionsOf(new Text('a view', 'bodyM'))[0], { horizontal: false, offset: 100 }));
    commitScrollViewports();
    commitAnchoredPanels();
    expect([top, spanOf(panel)[0]], 'what it holds is not there yet').toEqual([0, 244]);

    drawn = true;
    await Promise.resolve();
    expect([top, spanOf(panel)[0]]).toEqual([100, 144]);
  });

  it('when the window changes height', () => {
    const { panel } = hang({ anchor: { top: 200, height: 40 } });
    commitAnchoredPanels();
    expect(spanOf(panel)[0]).toBe(244);
    sizeWindow(360, 300);
    window.dispatchEvent(new Event('resize'));
    expect(spanOf(panel)[0]).toBe(76);
  });
});

/** A box at a place of its own that does not show what overflows it, or scrolls it, around what it is given. */
function around(
  held: HTMLElement,
  overflow: string,
  at: () => [left: number, top: number, width: number, height: number],
): HTMLElement {
  const box = document.createElement('div');
  box.style.overflowX = box.style.overflowY = overflow;
  box.getBoundingClientRect = () => rect(...at());
  held.before(box);
  box.appendChild(held);
  return box;
}

describe('an open panel is drawn over the page (#2806)', () => {
  it('in the top layer, over the scrim that takes the press outside it, and once', () => {
    const { panel, host } = hang();
    const scrim = document.createElement('div');
    scrim.className = 'eq-anchor-scrim';
    panel.before(scrim);
    const raises = vi.spyOn(HTMLElement.prototype, 'showPopover');
    commitAnchoredPanels();
    expect([...topLayer]).toEqual([scrim, panel]);
    commitAnchoredPanels();
    expect(raises).toHaveBeenCalledTimes(2);
    expect(panel.parentElement).toBe(host);
  });

  it('with a painted scrim left in the page, under its anchor', () => {
    const { panel, host } = hang();
    const [anchor, scrim] = [document.createElement('div'), document.createElement('div')];
    [anchor.className, scrim.className] = ['eq-anchor-above', 'eq-anchor-scrim'];
    host.prepend(anchor, scrim);
    commitAnchoredPanels();
    expect([...topLayer]).toEqual([panel]);
  });

  it('over a scrim that came after it', () => {
    const { panel } = hang();
    commitAnchoredPanels();
    const scrim = document.createElement('div');
    scrim.className = 'eq-anchor-scrim';
    panel.before(scrim);
    commitAnchoredPanels();
    expect([...topLayer]).toEqual([scrim, panel]);
  });

  it('again when a pass moves it in the document, which puts it back in the page', () => {
    const { panel, host } = hang();
    commitAnchoredPanels();
    document.body.prepend(host);
    topLayer.clear();
    commitAnchoredPanels();
    expect(isRaised(panel)).toBe(true);
  });

  it('laid out by the page, so it scrolls with it, or fixed where its anchor does not', () => {
    const [page, pinned] = [hang(), hang()];
    around(pinned.host, 'visible', () => [0, 0, 360, 400]).style.position = 'sticky';
    window.scrollX = 30;
    window.scrollY = 500;
    commitAnchoredPanels();
    const { position, left, top } = page.panel.style;
    expect([position, left, top]).toEqual(['absolute', '40px', '640px']);
    expect(pinned.panel.style.position).toBe('fixed');
    expect(spanOf(page.panel)[0]).toBe(144);
    expect(spanOf(pinned.panel)[0]).toBe(144);
    window.scrollX = window.scrollY = 0;
  });

  it.each(['hidden', 'clip', 'auto', 'scroll'])(
    'whole, out of a box of overflow %s',
    (overflow) => {
      const { panel, host } = hang();
      around(host, overflow, () => [0, 90, 360, 60]);
      commitAnchoredPanels();
      expect([isRaised(panel), ...spanOf(panel)]).toEqual([true, 144, 264]);
    },
  );

  it('on the side with room, and cut to it, out of a box that would show nothing of it there', () => {
    const low = hang({ anchor: { top: 300, height: 40 } });
    around(low.host, 'hidden', () => [0, 290, 360, 60]);
    const long = hang({ anchor: { top: 120, height: 40 }, height: 480 });
    around(long.host, 'hidden', () => [0, 110, 360, 60]);
    commitAnchoredPanels();
    expect(spanOf(low.panel)).toEqual([176, 296]);
    expect(spanOf(long.panel)).toEqual([164, 392]);
  });

  it('with nothing of its own cut, so its shadow shows, and cut itself where no box draws it (#2738)', () => {
    const [drawn, bare] = [hang(), hang({ height: 480 })];
    bare.box.style.backgroundColor = '';
    commitAnchoredPanels();
    expect([drawn.panel.style.overflow, bare.panel.style.overflowY]).toEqual(['visible', 'auto']);
  });

  /** An open dialog, `width` wide, written at the end of the page or inside what is given. */
  function layer(inside: HTMLElement = document.body, width = 360): HTMLElement {
    const element = document.createElement('div');
    element.className = 'eq-overlay';
    element.setAttribute('data-eq-trap', '');
    Object.defineProperty(element, 'offsetWidth', { value: width });
    inside.appendChild(element);
    return element;
  }

  /** A toast that says `words`. */
  function notice(words: string): HTMLElement {
    const element = document.createElement('div');
    element.className = 'eq-overlay eq-overlay-passthrough';
    element.innerHTML = '<div role="status" aria-live="polite"></div>';
    element.firstElementChild!.textContent = words;
    document.body.appendChild(element);
    return element;
  }

  it('under a dialog or a toast opened after it, and over a toast that was there before', () => {
    const before = notice('Saved');
    commitAnchoredPanels();
    const { panel } = hang();
    commitAnchoredPanels();
    expect([...topLayer]).toEqual([panel]);
    const [dialog, toast] = [layer(), notice('Sent')];
    commitAnchoredPanels();
    expect([...topLayer]).toEqual([panel, dialog, toast]);
    const inside = hang();
    dialog.appendChild(inside.host);
    commitAnchoredPanels();
    expect([...topLayer]).toEqual([panel, dialog, toast, inside.panel]);
    expect(isRaised(before)).toBe(false);
  });

  it('with a dialog left in the page while no panel is open', () => {
    const { host } = hang();
    commitAnchoredPanels();
    host.remove();
    const dialog = layer();
    commitAnchoredPanels();
    expect(isRaised(dialog)).toBe(false);
  });

  it('and a dialog that is on its way out goes back up, in its place, and its panel fades with it', () => {
    const { panel } = hang();
    commitAnchoredPanels();
    const dialog = layer();
    const menu = hang();
    dialog.appendChild(menu.host);
    commitAnchoredPanels();
    expect(menu.panel.style.filter).toBe('');
    document.body.append(dialog);
    topLayer.delete(dialog);
    topLayer.delete(menu.panel);
    dialog.setAttribute('data-eq-exiting', '');
    commitAnchoredPanels();
    expect([...topLayer]).toEqual([panel, dialog, menu.panel]);
    expect([menu.panel, panel].map(({ style }) => style.filter)).toEqual(['', '']);
  });

  it('as strongly as the layer it is in and what fades in one are drawn, in every frame', async () => {
    const [{ panel, host }, other] = [hang(), hang()];
    const dialog = layer();
    const card = document.createElement('div');
    card.setAttribute('data-eq-exit', 'fade');
    dialog.appendChild(card).appendChild(host);
    commitAnchoredPanels();
    dialog.style.opacity = '0.5';
    await frames();
    expect(panel.style.filter).toBe('opacity(0.5)');
    card.style.opacity = '0.5';
    await frames();
    expect([panel.style.filter, isRaised(panel)]).toEqual(['opacity(0.25)', true]);
    dialog.style.opacity = card.style.opacity = '';
    await frames();
    expect([panel.style.filter, other.panel.style.filter]).toEqual(['', '']);
  });

  it.each(['open', 'closed, and still mounted'])(
    'and what a pass writes in the element of a dialog raised over it is where the page has it: %s',
    (how) => {
      const { panel } = hang();
      commitAnchoredPanels();
      const dialog = layer();
      commitAnchoredPanels();
      expect(isRaised(dialog)).toBe(true);
      if (how !== 'open') {
        dialog.setAttribute('inert', '');
        commitAnchoredPanels();
        dialog.removeAttribute('inert');
      }
      dialog.className = 'eq-box';
      commitAnchoredPanels();
      expect([dialog.hasAttribute('popover'), dialog.hasAttribute('data-eq-raised')]).toEqual([
        false,
        false,
      ]);
      expect(isRaised(panel)).toBe(true);
    },
  );

  it('under a dialog that takes its own element, and the element of its scrim', () => {
    const [closes, stays] = [hang(), hang()];
    const scrim = document.createElement('div');
    scrim.className = 'eq-anchor-scrim';
    closes.panel.before(scrim);
    commitAnchoredPanels();
    for (const element of [closes.panel, scrim]) {
      element.className = 'eq-overlay';
      element.style.cssText = '';
    }
    commitAnchoredPanels();
    expect([...topLayer].filter(isRaised)).toEqual([stays.panel, scrim, closes.panel]);
    expect(closes.panel.style.cssText).toBe('');
  });

  it('under a dialog that takes the element of a toast which stood there before', () => {
    const element = layer();
    element.classList.add('eq-overlay-passthrough');
    element.removeAttribute('data-eq-trap');
    commitAnchoredPanels();
    const { panel } = hang();
    commitAnchoredPanels();
    expect(isRaised(element)).toBe(false);
    element.classList.remove('eq-overlay-passthrough');
    element.setAttribute('data-eq-trap', '');
    const toast = notice('Saved');
    commitAnchoredPanels();
    expect([...topLayer]).toEqual([panel, element, toast]);
  });

  it('under a layer that stays mounted each time it opens, which fades out where it stood', () => {
    const palette = layer();
    palette.setAttribute('inert', '');
    const { panel } = hang();
    commitAnchoredPanels();
    expect(isRaised(palette)).toBe(false);
    palette.removeAttribute('inert');
    commitAnchoredPanels();
    expect([...topLayer]).toEqual([panel, palette]);
    const inside = hang();
    palette.appendChild(inside.host);
    const beside = hang();
    commitAnchoredPanels();
    const order = [panel, beside.panel, palette, inside.panel];
    expect([...topLayer]).toEqual(order);
    palette.setAttribute('inert', '');
    commitAnchoredPanels();
    expect([...topLayer]).toEqual(order);
    palette.removeAttribute('inert');
    commitAnchoredPanels();
    expect([...topLayer]).toEqual(order);
  });

  it('under every open dialog, and each of these with its own panels in the order of the document, whichever opened first', () => {
    const [before, after] = [document.createElement('div'), document.createElement('div')];
    document.body.append(before, after);
    const front = layer(after);
    const menu = hang();
    front.appendChild(menu.host);
    commitAnchoredPanels();
    const back = layer(before);
    const message = hang();
    back.appendChild(message.host);
    const { panel, host } = hang();
    commitAnchoredPanels();
    const order = [panel, back, message.panel, front, menu.panel];
    expect([...topLayer]).toEqual(order);
    // A row above gave the page's panel another element.
    const anew = hang();
    host.remove();
    commitAnchoredPanels();
    expect([...topLayer].filter((each) => each.isConnected)).toEqual([
      anew.panel,
      ...order.slice(1),
    ]);
    front.remove();
    commitAnchoredPanels();
    expect([...topLayer].filter((each) => each.isConnected)).toEqual([
      anew.panel,
      back,
      message.panel,
    ]);
  });

  it('in its place still once its scrim comes and goes, with a toast and a dialog over it', () => {
    const { panel } = hang();
    commitAnchoredPanels();
    const [toast, dialog] = [notice('Saved'), layer()];
    commitAnchoredPanels();
    const scrim = document.createElement('div');
    scrim.className = 'eq-anchor-scrim';
    panel.before(scrim);
    commitAnchoredPanels();
    expect([...topLayer]).toEqual([scrim, panel, toast, dialog]);
    scrim.remove();
    commitAnchoredPanels();
    expect([...topLayer].filter(isRaised)).toEqual([panel, toast, dialog]);
  });

  it('under a toast that says something else in the element of the last one, and over one the page writes again', () => {
    const toast = notice('Saved');
    commitAnchoredPanels();
    const { panel } = hang();
    commitAnchoredPanels();
    toast.firstElementChild!.setAttribute('class', 'warm');
    commitAnchoredPanels();
    expect([...topLayer]).toEqual([panel]);
    toast.firstElementChild!.textContent = 'Not sent';
    commitAnchoredPanels();
    expect([...topLayer]).toEqual([panel, toast]);
  });

  it.each([
    ['over an open dialog it stands after', 360, true],
    ['with the page after a dialog in an arm the window hides', 0, false],
  ])('and a toast is %s', (_, width, over) => {
    layer(document.body, width);
    const toast = notice('Saved');
    commitAnchoredPanels();
    const { panel } = hang();
    commitAnchoredPanels();
    expect([...topLayer].indexOf(toast) > [...topLayer].indexOf(panel)).toBe(over);
  });

  it('under a toast that opens with it, and drawn still once a dialog over it left the page with no pass', async () => {
    const { panel } = hang();
    const toast = notice('Saved');
    commitAnchoredPanels();
    expect([...topLayer]).toEqual([panel, toast]);
    const dialog = layer();
    commitAnchoredPanels();
    dialog.remove();
    const shows = vi.spyOn(HTMLElement.prototype, 'showPopover');
    // Placed again by a scroll, say, which is no pass.
    const scrim = document.createElement('div');
    scrim.className = 'eq-anchor-scrim';
    panel.before(scrim);
    placePanel(panel);
    expect(shows.mock.contexts).toEqual([scrim, panel, toast]);
  });

  it('and nothing of an order that did not change goes up again', () => {
    hang();
    commitAnchoredPanels();
    layer().appendChild(hang().host);
    notice('Saved');
    commitAnchoredPanels();
    const shows = vi.spyOn(HTMLElement.prototype, 'showPopover');
    commitAnchoredPanels();
    expect(shows).not.toHaveBeenCalled();
    hang();
    commitAnchoredPanels();
    // The page's new panel, and over it the dialog, its panel and the toast.
    expect(shows).toHaveBeenCalledTimes(4);
  });

  it('with no layer raised for one that is closed, and still where it faded out', () => {
    const { host } = hang();
    commitAnchoredPanels();
    const palette = layer();
    commitAnchoredPanels();
    palette.setAttribute('inert', '');
    host.remove();
    commitAnchoredPanels();
    expect(isRaised(palette)).toBe(true);
    const dialog = layer();
    commitAnchoredPanels();
    expect(isRaised(dialog)).toBe(false);
    palette.removeAttribute('inert');
    commitAnchoredPanels();
    expect(isRaised(palette)).toBe(false);
  });

  it('and a copy carried over it stays over it for as long as it is in the page', () => {
    const [first, second] = [document.createElement('div'), document.createElement('div')];
    document.body.append(first, second);
    keepOnTop(first);
    keepOnTop(second);
    first.remove();
    const shows = vi.spyOn(HTMLElement.prototype, 'showPopover');
    const { panel } = hang();
    commitAnchoredPanels();
    expect(shows.mock.contexts).toEqual([panel, second]);
  });

  it('in a carried copy it hangs from the copy, as its component made it, and no pass places it', () => {
    const { panel, host } = hang({ anchor: { top: 120, height: 40 }, height: 480 });
    const item = around(host, 'visible', () => [0, 110, 360, 60]);
    const made = item.innerHTML;
    commitAnchoredPanels();
    const placed = item.innerHTML;
    expect(placed).not.toBe(made);
    const copy = item.cloneNode(true) as HTMLElement;
    hangCopied(item, copy);
    expect([copy.innerHTML, item.innerHTML]).toEqual([made, placed]);
    document.body.appendChild(copy);
    keepOnTop(copy);
    commitAnchoredPanels();
    expect([copy.innerHTML, isRaised(panel)]).toEqual([made, true]);
  });

  it('stays in the page, inside its edges, where the browser has no top layer', () => {
    delete (HTMLElement.prototype as Partial<HTMLElement>).showPopover;
    const { panel } = hang({ left: 300 });
    commitAnchoredPanels();
    expect([panel.hasAttribute('popover'), ...acrossOf(panel)]).toEqual([false, 152, 352]);
  });
});

describe('a panel leaves with its anchor (#2806)', () => {
  it.each(['a scroller', 'a table'])('goes back in the page while %s hides it', async (what) => {
    const { panel, host, anchorAt } = hang();
    const view = around(host, what === 'a table' ? 'hidden' : 'auto', () => [0, 80, 360, 300]);
    if (what === 'a table') view.setAttribute('data-eq-table', '');
    const own = panel.style.cssText;
    commitAnchoredPanels();
    const scrollTo = async (top: number): Promise<boolean> => {
      anchorAt(top);
      await frames();
      return isRaised(panel);
    };
    expect(await scrollTo(60)).toBe(true);
    expect(await scrollTo(30)).toBe(false);
    expect(panel.style.cssText).toBe(own);
    expect(await scrollTo(100)).toBe(true);
    expect(spanOf(panel)[0]).toBe(144);
  });

  it('and while a scroller too short to show it does, with no move of its own', async () => {
    const { panel, host } = hang({ anchor: { top: 260, height: 40 } });
    const view = { height: 300 };
    around(host, 'auto', () => [0, 0, 360, view.height]);
    commitAnchoredPanels();
    const at = async (height: number): Promise<boolean> => {
      view.height = height;
      await frames();
      return isRaised(panel);
    };
    expect([await at(300), await at(200), await at(300)]).toEqual([true, false, true]);
  });

  it('and not for a scroller around the dialog or the panel it is in, which scrolls neither', () => {
    const [dialog, outer] = [hang(), hang()];
    const layer = around(dialog.host, 'visible', () => [0, 0, 360, 400]);
    layer.style.position = 'fixed';
    around(layer, 'auto', () => [0, 0, 360, 50]);
    const nested = hang();
    outer.panel.appendChild(nested.host);
    around(outer.host, 'auto', () => [0, 0, 360, 110]);
    commitAnchoredPanels();
    nested.anchorAt(200);
    commitAnchoredPanels();
    expect([dialog, outer, nested].map(({ panel }) => isRaised(panel))).toEqual([true, true, true]);
  });

  it.each([
    ['in', 60, true],
    ['out of', 230, false],
  ])(
    'and %s the sight of the panel its anchor is in, whose own element scrolls',
    (_, left, shows) => {
      const [outer, inner] = [hang(), hang({ left, wide: 80, anchor: { top: 160, height: 40 } })];
      Object.assign(outer.panel.style, { overflowX: 'auto', overflowY: 'auto' });
      const sizes = { scrollWidth: 860, clientWidth: 200, clientHeight: 120 };
      for (const [size, value] of Object.entries(sizes))
        Object.defineProperty(outer.panel, size, { value });
      outer.panel.appendChild(inner.host);
      commitAnchoredPanels();
      expect([outer, inner].map(({ panel }) => isRaised(panel))).toEqual([true, shows]);
    },
  );

  it('and comes back under what was opened over it, a panel inside it and a dialog', async () => {
    const outer = hang();
    around(outer.host, 'auto', () => [0, 80, 360, 300]);
    const scrim = document.createElement('div');
    scrim.className = 'eq-anchor-scrim';
    outer.panel.before(scrim);
    commitAnchoredPanels();
    const inner = hang();
    outer.panel.appendChild(inner.host);
    commitAnchoredPanels();
    const dialog = document.createElement('div');
    dialog.className = 'eq-overlay';
    document.body.appendChild(dialog);
    commitAnchoredPanels();
    const order = [scrim, outer.panel, inner.panel, dialog];
    expect([...topLayer]).toEqual(order);
    outer.anchorAt(30);
    await frames();
    expect([scrim, outer.panel].map(isRaised)).toEqual([false, false]);
    outer.anchorAt(100);
    await frames();
    expect([...topLayer]).toEqual(order);
  });

  it('and not where its anchor is no taller than a line, at the edge of the scroller', () => {
    const { panel, host } = hang({ anchor: { top: 90, height: 0 } });
    around(host, 'auto', () => [0, 90, 360, 60]);
    commitAnchoredPanels();
    expect(isRaised(panel)).toBe(true);
    const past = hang({ anchor: { top: 50, height: 40 } });
    around(past.host, 'auto', () => [0, 90, 360, 60]);
    commitAnchoredPanels();
    expect(isRaised(past.panel)).toBe(false);
  });

  it('back in the page as it closes, in that frame and with no pass, once its glide is over, with no room of its own', async () => {
    const { panel } = hang();
    const own = panel.style.cssText;
    commitAnchoredPanels();
    const glides: unknown[] = [{ transitionProperty: 'visibility' }];
    panel.getAnimations = () => glides as Animation[];
    panel.style.visibility = 'hidden';
    await frames();
    expect(isRaised(panel)).toBe(true);
    glides.pop();
    await frames();
    expect([panel.style.cssText, isRaised(panel)]).toEqual([
      `${own} visibility: hidden; scale: 0;`,
      false,
    ]);
  });

  it('and over it in the pass that opens what holds it with a glide, which hides it still, and not for a loop in there', () => {
    const { panel, host } = hang();
    const layer = document.createElement('div');
    document.body.appendChild(layer);
    layer.append(host);
    layer.style.visibility = 'hidden';
    panel.style.visibility = 'hidden';
    host.style.visibility = 'hidden';
    host.getAnimations = () => [{ animationName: 'eq-loop' } as unknown as Animation];
    commitAnchoredPanels();
    expect([isRaised(panel), panel.style.scale], 'while what holds it is closed').toEqual([
      false,
      '0',
    ]);
    layer.getAnimations = () => [{ transitionProperty: 'visibility' } as unknown as Animation];
    commitAnchoredPanels();
    expect([isRaised(panel), panel.style.scale], 'as that opens').toEqual([true, '']);
    layer.style.visibility = host.style.visibility = 'visible';
    commitAnchoredPanels();
    expect([isRaised(panel), panel.style.scale], 'where the panel itself is closed').toEqual([
      false,
      '0',
    ]);
  });

  it('and takes no room while it is closed and mounted, where a scroller would scroll to it', () => {
    const { panel } = hang({ left: 300 });
    panel.style.visibility = 'hidden';
    commitAnchoredPanels();
    expect([isRaised(panel), panel.style.scale]).toEqual([false, '0']);

    panel.style.visibility = '';
    commitAnchoredPanels();
    expect([isRaised(panel), panel.style.scale], 'whole again before it is measured').toEqual([
      true,
      '',
    ]);
  });

  it('and an element a pass gave to other content keeps nothing of it', () => {
    const { panel } = hang();
    commitAnchoredPanels();
    panel.className = 'eq-col';
    panel.style.cssText = 'color: red;';
    commitAnchoredPanels();
    expect([panel.style.cssText, panel.hasAttribute('popover')]).toEqual(['color: red;', false]);
  });

  it('nor does one that was closed, and is measured once for as long as it is', () => {
    const { panel } = hang();
    panel.style.visibility = 'hidden';
    commitAnchoredPanels();
    const writes = vi.spyOn(panel.style, 'setProperty');
    commitAnchoredPanels();
    expect(writes).not.toHaveBeenCalled();
    writes.mockRestore();
    panel.className = 'eq-col';
    commitAnchoredPanels();
    expect(panel.style.scale).toBe('');
  });
});

describe('an open list shows the option the keyboard is on (#2696)', () => {
  /** A list of twelve options of 40 in a room of 228, which its box scrolls, named by the field it hangs from. */
  function list(): { box: HTMLElement; go: (option: number | null) => void } {
    const { panel, box, host } = hang({ anchor: { top: 120, height: 40 }, height: 480 });
    const field = document.createElement('input');
    host.prepend(field);
    panel.id = 'eq-panel-1';
    field.setAttribute('aria-controls', panel.id);
    Object.defineProperty(box, 'clientHeight', {
      configurable: true,
      get: () => box.getBoundingClientRect().height,
    });
    Object.defineProperty(box, 'scrollHeight', { configurable: true, value: 480 });
    for (let i = 0; i < 12; i++) {
      const option = document.createElement('div');
      option.id = `${panel.id}-${i}`;
      option.getBoundingClientRect = () =>
        rect(10, spanOf(box)[0] + i * 40 - box.scrollTop, 200, 40);
      box.appendChild(option);
    }
    return {
      box,
      go: (option) => {
        if (option === null) field.removeAttribute('aria-activedescendant');
        else field.setAttribute('aria-activedescendant', `${panel.id}-${option}`);
        commitAnchoredPanels();
      },
    };
  }

  it('opens on it, and follows it down and up by no more than it takes', () => {
    const { box, go } = list();
    go(9);
    expect(box.scrollTop).toBe(400 - 228);
    go(10);
    expect(box.scrollTop).toBe(440 - 228);
    go(6);
    expect(box.scrollTop).toBe(440 - 228);
    go(2);
    expect(box.scrollTop).toBe(80);
  });

  it('leaves the list where a person scrolled it while the option is the same one', () => {
    const { box, go } = list();
    go(9);
    box.scrollTop = 0;
    go(9);
    expect(box.scrollTop).toBe(0);
    go(null);
    go(9);
    expect(box.scrollTop).toBe(400 - 228);
  });
});

describe('a control that had the focus before its panel went up (#2807)', () => {
  afterEach(resetFocusRing);

  /** A panel in a card that cuts it at the control's own sides, whose control takes the focus before the panel is placed. */
  function focused(): { control: HTMLElement; panel: HTMLElement; host: HTMLElement } {
    const { panel, box, host } = hang({ left: 40, width: 200 });
    const card = document.createElement('div');
    card.setAttribute('style', 'position: relative; overflow-x: hidden; overflow-y: hidden');
    card.getBoundingClientRect = () => rect(40, 100, 200, 40);
    for (const [name, value] of Object.entries({ clientWidth: 200, clientHeight: 40, offsetWidth: 200, offsetHeight: 40 }))
      Object.defineProperty(card, name, { value });
    // What a browser computes where nothing is written, which this DOM leaves empty.
    for (const axis of ['overflow-x', 'overflow-y'])
      for (const each of [panel, box, host]) each.style.setProperty(axis, 'visible');
    const control = document.createElement('button');
    control.className = 'eq-pressable';
    control.append(document.createElement('div'));
    for (const each of [control, control.firstElementChild!])
      each.getBoundingClientRect = () => rect(40, 144, 200, 40);
    box.append(control);
    document.body.append(card);
    card.append(host);
    installFocusRing();
    control.focus();
    return { control, panel, host };
  }

  it('is measured again where the panel stands, and again once it is back in the page', () => {
    const { control, panel, host } = focused();
    expect(control.getAttribute(RING)).toBe('over');

    commitAnchoredPanels();
    expect(topLayer.has(panel)).toBe(true);
    expect(control.hasAttribute(RING)).toBe(false);

    // The anchor has no box any more, so the panel is in the page, under the card's clip.
    host.getBoundingClientRect = () => rect(40, 100, 0, 0);
    placePanel(panel);
    expect(panel.hasAttribute('popover')).toBe(false);
    expect(control.getAttribute(RING)).toBe('over');
  });
});
