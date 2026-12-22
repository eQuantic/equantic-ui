import { afterEach, describe, expect, it } from 'vitest';
import {
  ANCHOR_VIEWPORT_INSET,
  commitAnchoredPanels,
  insetShift,
  keepInside,
} from './anchor-inset';

/** A panel measured where its placement put it: happy-dom lays nothing out, so the box is the one a browser measured. */
function panelAt(left: number, width: number): HTMLElement {
  const host = document.createElement('div');
  host.className = 'eq-anchorhost';
  const panel = document.createElement('div');
  panel.className = 'eq-anchor-panel';
  host.appendChild(panel);
  document.body.appendChild(host);
  panel.getBoundingClientRect = () => {
    const shift = Number.parseFloat(panel.style.translate || '0');
    return {
      left: left + shift,
      right: left + shift + width,
      width,
      height: 300,
      top: 0,
      bottom: 300,
      x: left,
      y: 0,
      toJSON: () => ({}),
    } as DOMRect;
  };
  return panel;
}

function viewport(width: number): void {
  Object.defineProperty(document.documentElement, 'clientWidth', {
    configurable: true,
    value: width,
  });
}

describe('an anchored panel keeps inside the viewport (#1933)', () => {
  afterEach(() => {
    document.body.innerHTML = '';
  });

  it('is the C# Anchored.ViewportInset', () => {
    expect(ANCHOR_VIEWPORT_INSET).toBe(8);
  });

  // The issue's measurements: a 334px calendar from the opener's start, at 390, 768 and 1280.
  it.each([
    [306, 640, 390, 48 - 306],
    [669, 1003, 768, 426 - 669],
    [955, 1289, 1280, 938 - 955],
  ])(
    'moves a panel past the end edge back to end at the inset: %d..%d in %d',
    (left, right, width, shift) => {
      expect(insetShift(left, right, width)).toBe(shift);
    },
  );

  it('starts a panel past the start edge, or wider than the room, at the start inset', () => {
    expect(insetShift(-8, 326, 390)).toBe(16);
    expect(insetShift(-100, 400, 360)).toBe(108);
  });

  it('leaves a panel inside the viewport where it is', () => {
    expect(insetShift(100, 300, 1280)).toBe(0);
  });

  it('moves the panel by its translate, and measures it again from where its placement put it', () => {
    viewport(390);
    const panel = panelAt(306, 334);
    keepInside(panel);
    expect(panel.style.translate).toBe('-258px 0');
    keepInside(panel);
    expect(panel.style.translate).toBe('-258px 0');
    // Measured from the moved box instead, a viewport wide enough to hold the panel where its placement put it would
    // leave the old move standing.
    viewport(1280);
    keepInside(panel);
    expect(panel.style.translate).toBe('');
  });

  it('moves the open panels once a pass is written, and leaves a hover-revealed one to the moment it is reached', () => {
    viewport(390);
    const open = panelAt(306, 334);
    const tip = panelAt(306, 334);
    tip.parentElement!.classList.add('eq-hoverreveal');
    commitAnchoredPanels();
    expect(open.style.translate).toBe('-258px 0');
    expect(tip.style.translate).toBe('');
    tip.parentElement!.dispatchEvent(new Event('pointerover', { bubbles: true }));
    expect(tip.style.translate).toBe('-258px 0');
  });

  it('moves an open panel inside a hover-revealed one, whose own host says it is open', () => {
    viewport(390);
    const tip = panelAt(10, 200);
    tip.parentElement!.classList.add('eq-hoverreveal');
    const nested = panelAt(306, 334);
    tip.appendChild(nested.parentElement!);
    commitAnchoredPanels();
    expect(nested.style.translate).toBe('-258px 0');
  });
});

/** A box at `left`, `top` that keeps its place, holding what it is given. */
function boxAt(
  overflow: string,
  [left, top, width, height]: number[],
  held: HTMLElement,
): HTMLElement {
  const box = document.createElement('div');
  Object.assign(box.style, { overflowX: overflow, overflowY: overflow });
  box.getBoundingClientRect = () => new DOMRect(left, top, width, height);
  held.before(box);
  box.appendChild(held);
  return box;
}

/** An open panel under a host 100 by 30: placed 34 under the host's top, or, fixed, at its own `left` and `top`. */
function hung(at: { x: number; y: number }, [width, height]: number[]): HTMLElement {
  const panel = panelAt(at.x, width);
  const host = panel.parentElement!;
  host.getBoundingClientRect = () => new DOMRect(at.x, at.y, 100, 30);
  Object.defineProperty(host, 'offsetWidth', { value: 100 });
  panel.getBoundingClientRect = () => {
    const { position, left, top, translate } = panel.style;
    const [x, y] =
      position === 'fixed' ? [Number.parseFloat(left), Number.parseFloat(top)] : [at.x, at.y + 34];
    return new DOMRect(x + Number.parseFloat(translate || '0'), y, width, height);
  };
  return panel;
}

/** Two frames: the hosts of the lifted panels are looked at in each. */
const frames = () =>
  new Promise<void>((done) => requestAnimationFrame(() => requestAnimationFrame(() => done())));

describe('a panel leaves a box that cuts it (#2681)', () => {
  const where = (panel: HTMLElement) => [
    panel.style.position,
    panel.getBoundingClientRect().x,
    panel.getBoundingClientRect().y,
  ];

  afterEach(() => {
    document.body.innerHTML = '';
    commitAnchoredPanels();
  });

  it.each(['hidden', 'clip'])(
    'stands fixed at the place its placement put it, over a box of overflow %s',
    (overflow) => {
      viewport(1280);
      const panel = hung({ x: 40, y: 60 }, [160, 120]);
      boxAt(overflow, [30, 50, 120, 50], panel.parentElement!);
      commitAnchoredPanels();
      expect(where(panel)).toEqual(['fixed', 40, 94]);
      // A second pass finds it lifted, and measures it from its placement again.
      commitAnchoredPanels();
      expect(where(panel)).toEqual(['fixed', 40, 94]);
    },
  );

  it('writes nothing on a panel that no box cuts, inside a box that cuts or outside any', () => {
    viewport(1280);
    const [inside, outside] = [
      hung({ x: 40, y: 60 }, [160, 120]),
      hung({ x: 40, y: 60 }, [160, 120]),
    ];
    boxAt('hidden', [0, 0, 400, 400], inside.parentElement!);
    commitAnchoredPanels();
    expect([inside.style.cssText, outside.style.cssText]).toEqual(['', '']);
  });

  it('is as wide as its field where the vocabulary says so, which a fixed box would read of the viewport', () => {
    viewport(1280);
    const panel = hung({ x: 40, y: 60 }, [160, 120]);
    panel.classList.add('eq-anchor-match');
    boxAt('hidden', [30, 50, 120, 50], panel.parentElement!);
    commitAnchoredPanels();
    expect(panel.style.minWidth).toBe('100px');
  });

  it('leaves the panels of a scroller to the scroller, even with a box that cuts around it', () => {
    viewport(1280);
    const panel = hung({ x: 40, y: 60 }, [160, 120]);
    const view = boxAt('auto', [30, 50, 120, 50], panel.parentElement!);
    boxAt('hidden', [30, 50, 120, 50], view);
    commitAnchoredPanels();
    expect(panel.style.cssText).toBe('');
  });

  it('comes back inside the viewport from where it stands, and no box cuts what the move brings inside', () => {
    viewport(390);
    const cut = hung({ x: 306, y: 60 }, [160, 120]);
    boxAt('hidden', [300, 50, 90, 50], cut.parentElement!);
    const held = hung({ x: 306, y: 60 }, [160, 120]);
    boxAt('hidden', [0, 0, 390, 400], held.parentElement!);
    commitAnchoredPanels();
    expect(where(cut)).toEqual(['fixed', 390 - 8 - 160, 94]);
    expect(where(held)).toEqual(['', 390 - 8 - 160, 94]);
  });

  it('follows its host in a scroll, goes back with it out of the scroller, and leaves it again when it returns', async () => {
    viewport(1280);
    const at = { x: 40, y: 60 };
    const panel = hung(at, [160, 120]);
    const cell = boxAt('hidden', [30, 50, 120, 50], panel.parentElement!);
    cell.getBoundingClientRect = () => new DOMRect(30, at.y - 10, 120, 50);
    const view = boxAt('auto', [0, 40, 400, 300], cell);
    commitAnchoredPanels();
    const scrollTo = async (y: number) => {
      at.y = y;
      await frames();
      return where(panel);
    };
    expect(await scrollTo(45)).toEqual(['fixed', 40, 79]);
    expect(await scrollTo(-200)).toEqual(['', 40, -166]);
    expect(await scrollTo(60)).toEqual(['fixed', 40, 94]);
    expect(view.isConnected).toBe(true);
  });

  it('follows its host when something else moves it, with no pass and no scroll, and is written nothing while it stands', async () => {
    viewport(1280);
    const at = { x: 40, y: 60 };
    const panel = hung(at, [160, 120]);
    boxAt('hidden', [30, 50, 120, 50], panel.parentElement!);
    commitAnchoredPanels();
    const written = new MutationObserver(() => {});
    written.observe(panel, { attributes: true });
    await frames();
    expect(written.takeRecords()).toHaveLength(0);
    written.disconnect();
    at.y = 160;
    await frames();
    expect(where(panel)).toEqual(['fixed', 40, 194]);
  });

  it('goes back to its host in the frame it closes, with no pass', async () => {
    viewport(1280);
    const panel = hung({ x: 40, y: 60 }, [160, 120]);
    boxAt('hidden', [30, 50, 120, 50], panel.parentElement!);
    commitAnchoredPanels();
    panel.style.visibility = 'hidden';
    await frames();
    expect(panel.style.cssText).toBe('visibility: hidden;');
  });

  it('comes back inside the viewport while it is closed too, where it stays mounted to glide, and stays in its box', () => {
    viewport(390);
    const panel = hung({ x: 306, y: 60 }, [160, 120]);
    boxAt('hidden', [300, 50, 90, 50], panel.parentElement!);
    panel.style.visibility = 'hidden';
    commitAnchoredPanels();
    expect(where(panel)).toEqual(['', 390 - 8 - 160, 94]);
  });

  it('is left alone while it is closed, and goes back to its host when it closes', () => {
    viewport(1280);
    const panel = hung({ x: 40, y: 60 }, [160, 120]);
    boxAt('hidden', [30, 50, 120, 50], panel.parentElement!);
    panel.style.visibility = 'hidden';
    commitAnchoredPanels();
    expect(panel.style.position).toBe('');
    panel.style.visibility = 'visible';
    commitAnchoredPanels();
    expect(panel.style.position).toBe('fixed');
    panel.style.visibility = 'hidden';
    commitAnchoredPanels();
    expect(panel.style.cssText).toBe('visibility: hidden;');
  });

  it('leaves the cell when the pointer reaches it, as a tooltip does, and follows the passes from then on', () => {
    viewport(1280);
    const at = { x: 40, y: 60 };
    const tip = hung(at, [160, 120]);
    tip.parentElement!.classList.add('eq-hoverreveal');
    boxAt('hidden', [30, 50, 120, 50], tip.parentElement!);
    commitAnchoredPanels();
    expect(tip.style.position).toBe('');
    tip.parentElement!.dispatchEvent(new Event('pointerover', { bubbles: true }));
    expect(where(tip)).toEqual(['fixed', 40, 94]);
    at.y = 70;
    commitAnchoredPanels();
    expect(where(tip)).toEqual(['fixed', 40, 104]);
  });
});
