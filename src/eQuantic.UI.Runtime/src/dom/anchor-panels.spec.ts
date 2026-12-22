import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { PanelPlacement$across } from '../shared/components/PanelPlacement$across';
import { commitAnchoredPanels, placePanel } from './anchor-panels';

/** What a case says of a panel: its anchor, where its placement hangs it, and its box. */
interface Hung {
  anchor?: { top: number; height: number };
  placement?: string;
  at?: number;
  left?: number;
  width?: number;
  height?: number;
  gap?: number;
  hover?: boolean;
}

const rect = (left: number, top: number, width: number, height: number): DOMRect =>
  ({
    left,
    top,
    width,
    height,
    right: left + width,
    bottom: top + height,
    x: left,
    y: top,
    toJSON: () => ({}),
  }) as DOMRect;

const moved = (panel: HTMLElement, axis: 0 | 1): number =>
  Number.parseFloat((panel.style.translate || '0px 0px').split(' ')[axis] ?? '0') || 0;

/**
 * A panel with one box in it. happy-dom lays nothing out, so the boxes are the ones a browser measures: a cut is the
 * box's height, the panel's follows it, and the panel stands where its placement puts one of that height, plus its move.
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
    height = 120,
    gap = 4,
    hover = false,
  } = options;
  const anchor = options.anchor ?? { top: 100, height: 40 };
  const host = document.createElement('div');
  host.className = hover ? 'eq-anchorhost eq-hoverreveal' : 'eq-anchorhost';
  const panel = document.createElement('div');
  panel.className = at === undefined ? `eq-anchor-panel eq-anchor-${placement}` : 'eq-anchor-panel';
  const over = placement.startsWith('t');
  panel.style.setProperty(`${hover ? 'padding' : 'margin'}-${over ? 'bottom' : 'top'}`, `${gap}px`);
  if (at !== undefined) panel.style.top = `${at}px`;
  const box = document.createElement('div');
  box.style.backgroundColor = 'rgb(255, 255, 255)';
  box.style.boxSizing = 'border-box';
  panel.appendChild(box);
  host.appendChild(panel);
  document.body.appendChild(host);

  const bridge = hover ? gap : 0;
  const cutOf = (element: HTMLElement): number => {
    const cut = Number.parseFloat(element.style.maxHeight);
    return Number.isNaN(cut) ? Infinity : cut;
  };
  const boxHeight = (): number => Math.min(height, cutOf(box));
  const panelHeight = (): number => Math.min(boxHeight() + bridge, cutOf(panel));
  const margin = hover ? 0 : gap;
  const topOf = (): number =>
    (over ? anchor.top - margin - panelHeight() : anchor.top + (at ?? anchor.height) + margin) +
    moved(panel, 1);
  host.getBoundingClientRect = () => rect(left, anchor.top, width, anchor.height);
  panel.getBoundingClientRect = () => rect(left + moved(panel, 0), topOf(), width, panelHeight());
  box.getBoundingClientRect = () =>
    rect(left + moved(panel, 0), topOf() + pad(panel), width, boxHeight());
  return { panel, box, host, anchorAt: (top) => (anchor.top = top) };
}

const pad = (panel: HTMLElement): number => Number.parseFloat(panel.style.paddingTop) || 0;

const spanOf = (element: HTMLElement): [number, number] => {
  const at = element.getBoundingClientRect();
  return [at.top, at.bottom];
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

beforeEach(() => sizeWindow(360, 400));

afterEach(() => {
  document.body.innerHTML = '';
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

  it('is moved by its translate, and measured again from where its placement put it', () => {
    sizeWindow(390, 844);
    const { panel } = hang({ left: 306, width: 334 });
    placePanel(panel);
    expect(moved(panel, 0)).toBe(-258);
    placePanel(panel);
    expect(moved(panel, 0)).toBe(-258);
    // Measured from the moved box instead, a window wide enough to hold the panel where its placement put it would
    // leave the old move standing.
    sizeWindow(1280, 844);
    placePanel(panel);
    expect(panel.style.translate).toBe('');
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
    const { panel } = hang({ anchor: { top: 0, height: 400 }, at });
    placePanel(panel);
    expect(spanOf(panel)[0]).toBe(expected);
  });

  it('a list at the foot of a field opens over the whole field', () => {
    const { panel } = hang({ anchor: { top: 300, height: 40 }, at: 40 });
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
    const own = panel.style.cssText;
    placePanel(panel);
    expect(panel.style.maxHeight).toBe('228px');
    anchorAt(0);
    Object.defineProperty(panel, 'clientHeight', { configurable: true, value: 300 });
    placePanel(panel);
    expect(panel.style.cssText).toBe(own);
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
  it('the open ones once a pass is written, and a hover-revealed one when it is reached', () => {
    const open = hang({ anchor: { top: 300, height: 40 } });
    const tip = hang({ anchor: { top: 300, height: 40 }, hover: true });
    commitAnchoredPanels();
    expect(spanOf(open.panel)[0]).toBe(176);
    expect(tip.panel.style.translate).toBe('');
    tip.host.dispatchEvent(new Event('pointerover', { bubbles: true }));
    expect(spanOf(tip.panel)[1]).toBe(300);
  });

  it('an open one inside a hover-revealed one too, whose own host says it is open', () => {
    const tip = hang({ hover: true });
    const nested = hang({ anchor: { top: 300, height: 40 } });
    tip.panel.appendChild(nested.host);
    commitAnchoredPanels();
    expect(spanOf(nested.panel)[0]).toBe(176);
  });

  it('when what holds its anchor scrolls, and not when it scrolls itself', () => {
    const { panel, box, anchorAt } = hang({ anchor: { top: 100, height: 40 } });
    commitAnchoredPanels();
    expect(spanOf(panel)[0]).toBe(144);
    anchorAt(300);
    box.dispatchEvent(new Event('scroll'));
    expect(spanOf(panel)[0]).toBe(344);
    document.dispatchEvent(new Event('scroll'));
    expect(spanOf(panel)[0]).toBe(176);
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
