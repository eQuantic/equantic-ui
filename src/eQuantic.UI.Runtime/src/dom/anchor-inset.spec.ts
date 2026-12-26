import { afterEach, describe, expect, it, vi } from 'vitest';
import {
  ANCHOR_VIEWPORT_INSET,
  commitAnchoredPanels,
  insetShift,
  keepInside,
  placePanelsIn,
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

/** What a browser says as the styles show a hover-revealed panel, whatever they show it for: their animation starts. */
function reveal(panel: HTMLElement): void {
  const shown = new Event('animationstart', { bubbles: true });
  panel.dispatchEvent(Object.assign(shown, { animationName: 'eq-revealed' }));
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

  it('moves the open panels once a pass is written, and leaves a hover-revealed one to the moment it shows', () => {
    viewport(390);
    const open = panelAt(306, 334);
    const tip = panelAt(306, 334);
    tip.parentElement!.classList.add('eq-hoverreveal');
    tip.style.visibility = 'hidden';
    commitAnchoredPanels();
    expect(open.style.translate).toBe('-258px 0');
    expect(tip.style.translate).toBe('');
    tip.style.visibility = 'visible';
    reveal(tip);
    expect(tip.style.translate).toBe('-258px 0');
  });

  it('moves a hover-revealed one that showed before the runtime listened, as in a page the server wrote', async () => {
    viewport(390);
    const [shown, hidden] = [panelAt(306, 334), panelAt(306, 334)];
    for (const tip of [shown, hidden]) tip.parentElement!.classList.add('eq-hoverreveal');
    hidden.style.visibility = 'hidden';
    vi.resetModules();
    (await import('./anchor-inset')).commitAnchoredPanels();
    expect([shown.style.translate, hidden.style.translate]).toEqual(['-258px 0', '']);
  });

  it('moves a hover-revealed one a pass makes wider while it shows, and leaves it alone once it hides', () => {
    viewport(390);
    const box = { left: 100, width: 60 };
    const tip = panelAt(0, 0);
    tip.parentElement!.classList.add('eq-hoverreveal');
    tip.getBoundingClientRect = () =>
      new DOMRect(box.left + Number.parseFloat(tip.style.translate || '0'), 0, box.width, 30);
    reveal(tip);
    expect(tip.style.cssText).toBe('');
    box.width = 334;
    commitAnchoredPanels();
    expect(tip.style.translate).toBe('-52px 0');
    Object.assign(box, { width: 60 });
    tip.style.visibility = 'hidden';
    commitAnchoredPanels();
    box.width = 334;
    commitAnchoredPanels();
    expect(tip.style.translate).toBe('');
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
    const { position, left, top, translate, maxHeight } = panel.style;
    const [x, y] =
      position === 'fixed' ? [Number.parseFloat(left), Number.parseFloat(top)] : [at.x, at.y + 34];
    const shown = Math.min(height, Number.parseFloat(maxHeight || 'Infinity'));
    return new DOMRect(x + Number.parseFloat(translate || '0'), y, width, shown);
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

  it('leaves a box whose border it would stand under, since a box cuts inside its borders', () => {
    viewport(1280);
    const held = [0, 1].map(() => hung({ x: 40, y: 60 }, [160, 120]));
    const boxes = held.map((panel) => boxAt('hidden', [30, 50, 175, 400], panel.parentElement!));
    boxes[1].style.borderRight = '10px solid black';
    commitAnchoredPanels();
    expect(held.map((panel) => panel.style.position)).toEqual(['', 'fixed']);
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

  it('goes back with its host when the scroller gets too short to show it, and leaves it again when it is tall enough', async () => {
    viewport(1280);
    const panel = hung({ x: 40, y: 260 }, [160, 120]);
    const cell = boxAt('hidden', [30, 250, 120, 50], panel.parentElement!);
    const shape = { height: 300 };
    boxAt('auto', [], cell).getBoundingClientRect = () => new DOMRect(0, 0, 400, shape.height);
    commitAnchoredPanels();
    expect(where(panel)).toEqual(['fixed', 40, 294]);
    shape.height = 200;
    await frames();
    expect(where(panel)).toEqual(['', 40, 294]);
    shape.height = 300;
    await frames();
    expect(where(panel)).toEqual(['fixed', 40, 294]);
  });

  it('is placed again at once in a box that says it moved its content, and nowhere else', () => {
    viewport(1280);
    const [at, other] = [
      { x: 40, y: 60 },
      { x: 40, y: 60 },
    ];
    const [moved, still] = [hung(at, [160, 120]), hung(other, [160, 120])];
    const [view] = [moved, still].map((panel) =>
      boxAt('hidden', [30, 50, 120, 50], panel.parentElement!),
    );
    commitAnchoredPanels();
    at.y = other.y = 80;
    placePanelsIn(view);
    expect(where(moved)).toEqual(['fixed', 40, 114]);
    expect(where(still)).toEqual(['fixed', 40, 94]);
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

  it('leaves the cell when the styles show it, as a tooltip does, and follows the passes from then on', () => {
    viewport(1280);
    const at = { x: 40, y: 60 };
    const tip = hung(at, [160, 120]);
    tip.parentElement!.classList.add('eq-hoverreveal');
    boxAt('hidden', [30, 50, 120, 50], tip.parentElement!);
    commitAnchoredPanels();
    expect(tip.style.position).toBe('');
    reveal(tip);
    expect(where(tip)).toEqual(['fixed', 40, 94]);
    at.y = 70;
    commitAnchoredPanels();
    expect(where(tip)).toEqual(['fixed', 40, 104]);
  });

  it('stands above its host when it would end below the window, and hides nothing of it', () => {
    viewport(1280);
    const y = window.innerHeight - 60;
    const panel = hung({ x: 40, y }, [160, 120]);
    boxAt('hidden', [30, y - 10, 120, 50], panel.parentElement!);
    commitAnchoredPanels();
    expect(where(panel)).toEqual(['fixed', 40, y - 4 - 120]);
  });

  it('comes up into the window when it fits on neither side, and leaves with a host that leaves it', async () => {
    viewport(1280);
    const inside = window.innerHeight - ANCHOR_VIEWPORT_INSET;
    const tall = window.innerHeight - 20;
    const at = { x: 40, y: 80 };
    const panel = hung(at, [160, tall]);
    const cell = boxAt('hidden', [30, 0, 120, 50], panel.parentElement!);
    cell.getBoundingClientRect = () => new DOMRect(30, at.y - 10, 120, 50);
    commitAnchoredPanels();
    expect(where(panel)).toEqual(['fixed', 40, inside - tall]);
    // Its host is 30 tall: past the edge, the panel ends where its host does, so the two leave the window together.
    at.y = inside - 10;
    await frames();
    expect(where(panel)).toEqual(['fixed', 40, inside + 20 - tall]);
  });

  it('is no taller than the window leaves it, and scrolls inside from there', () => {
    viewport(1280);
    const panel = hung({ x: 40, y: 60 }, [160, window.innerHeight]);
    boxAt('hidden', [30, 50, 120, 50], panel.parentElement!);
    commitAnchoredPanels();
    expect(where(panel)).toEqual(['fixed', 40, ANCHOR_VIEWPORT_INSET]);
    expect(panel.style.maxHeight).toBe(`${window.innerHeight - 2 * ANCHOR_VIEWPORT_INSET}px`);
  });

  it('is no taller than the window leaves it where a box around it draws it larger', () => {
    viewport(1280);
    const panel = hung({ x: 40, y: 60 }, [160, window.innerHeight]);
    boxAt('hidden', [30, 50, 120, 50], panel.parentElement!);
    // Laid out 80 wide and drawn 160: what is written on it is drawn twice as large.
    Object.defineProperty(panel, 'offsetWidth', { value: 80 });
    const drawn = panel.getBoundingClientRect;
    panel.getBoundingClientRect = () => {
      const { x, y, width } = drawn();
      const tallest = 2 * Number.parseFloat(panel.style.maxHeight || 'Infinity');
      return new DOMRect(x, y, width, Math.min(window.innerHeight, tallest));
    };
    commitAnchoredPanels();
    expect(panel.getBoundingClientRect().height).toBe(
      window.innerHeight - 2 * ANCHOR_VIEWPORT_INSET,
    );
  });

  it("is a dialog's own, whatever scrolls around the dialog in the document", () => {
    viewport(1280);
    const panel = hung({ x: 640, y: 60 }, [160, 120]);
    const cell = boxAt('hidden', [630, 50, 120, 50], panel.parentElement!);
    const layer = boxAt('visible', [0, 0, 1280, 720], cell);
    // A list 240 wide that scrolls, one of whose rows opened the dialog.
    boxAt('auto', [0, 0, 240, 720], layer);
    commitAnchoredPanels();
    expect(panel.style.position, 'the list hides what stands past it').toBe('');
    layer.style.position = 'fixed';
    commitAnchoredPanels();
    expect(where(panel)).toEqual(['fixed', 640, 94]);
  });

  it('is forgotten when a pass gives its element to other content, whose own style stays', () => {
    viewport(1280);
    const [bare, styled] = [hung({ x: 40, y: 60 }, [160, 120]), hung({ x: 40, y: 60 }, [160, 120])];
    for (const panel of [bare, styled]) boxAt('hidden', [30, 50, 120, 50], panel.parentElement!);
    commitAnchoredPanels();
    expect([bare.style.position, styled.style.position]).toEqual(['fixed', 'fixed']);
    bare.className = 'eq-box';
    styled.className = 'eq-box';
    styled.setAttribute('style', 'position: fixed; top: 4px;');
    commitAnchoredPanels();
    expect([bare.style.cssText, styled.style.cssText]).toEqual(['', 'position: fixed; top: 4px;']);
  });

  it('stands at its placement inside a box that a transform scales', () => {
    viewport(1280);
    const panel = hung({ x: 40, y: 60 }, [160, 120]);
    boxAt('hidden', [30, 50, 120, 50], panel.parentElement!);
    // The scaled box starts at 20, 10, and draws at 0.8 across and at 2 down what is written inside it.
    const drawn = (from: number, written: string, scale: number) =>
      from + Number.parseFloat(written) * scale;
    panel.getBoundingClientRect = () => {
      const { position, left, top } = panel.style;
      return position === 'fixed'
        ? new DOMRect(drawn(20, left, 0.8), drawn(10, top, 2), 160, 120)
        : new DOMRect(40, 94, 160, 120);
    };
    commitAnchoredPanels();
    expect(panel.getBoundingClientRect().x).toBeCloseTo(40);
    expect(panel.getBoundingClientRect().y).toBeCloseTo(94);
  });

  it("leaves the cell where a table view holds it, and goes back with its field under the view's header", async () => {
    viewport(1280);
    const at = { x: 40, y: 60 };
    const panel = hung(at, [160, 120]);
    const cell = boxAt('hidden', [30, 50, 120, 50], panel.parentElement!);
    cell.getBoundingClientRect = () => new DOMRect(30, at.y - 10, 120, 50);
    const band = boxAt('hidden', [0, 40, 400, 200], cell);
    boxAt('hidden', [0, 0, 400, 240], band).setAttribute('data-eq-table', '1');
    commitAnchoredPanels();
    expect(where(panel)).toEqual(['fixed', 40, 94]);
    // The view scrolls its cells itself, and the field goes under the header, which ends at 40.
    at.y = 0;
    await frames();
    expect(where(panel)).toEqual(['', 40, 34]);
  });

  it('is cut by a table view as by a scroller, with no box that cuts between them', () => {
    viewport(1280);
    const panel = hung({ x: 40, y: 60 }, [160, 120]);
    const band = boxAt('hidden', [30, 50, 120, 50], panel.parentElement!);
    boxAt('hidden', [0, 0, 400, 100], band).setAttribute('data-eq-table', '1');
    commitAnchoredPanels();
    expect(panel.style.cssText).toBe('');
  });

  it.each([
    ['a tooltip, which carries its distance inside it', 4, 30, 4],
    ['a panel at no distance, in a page zoomed to a third of a pixel', 0, 29.7, 0],
  ])('stands above its host at the same distance: %s', (_, padding, under, distance) => {
    viewport(1280);
    const y = window.innerHeight - 60;
    const panel = hung({ x: 40, y: y + under - 34 }, [160, 120]);
    panel.parentElement!.getBoundingClientRect = () => new DOMRect(40, y, 100, 30);
    panel.style.paddingTop = `${padding}px`;
    boxAt('hidden', [30, y - 10, 120, 50], panel.parentElement!);
    commitAnchoredPanels();
    expect(panel.style.position).toBe('fixed');
    expect(y - panel.getBoundingClientRect().bottom).toBeCloseTo(distance, 0);
  });

  it('is placed by where its glide ends, not by where it starts', () => {
    viewport(1280);
    const y = window.innerHeight - 60;
    const panel = hung({ x: 40, y }, [160, 120]);
    boxAt('hidden', [30, y - 10, 120, 50], panel.parentElement!);
    // The first frame of a glide draws it 8 higher than it rests.
    const rest = panel.getBoundingClientRect;
    panel.getBoundingClientRect = () => {
      const { x, y, width, height } = rest();
      return new DOMRect(x, y - 8, width, height);
    };
    panel.getAnimations = () => [{} as Animation];
    panel.style.transform = 'matrix(1, 0, 0, 1, 0, -8)';
    vi.stubGlobal(
      'DOMMatrixReadOnly',
      class {
        e = 0;
        f: number;
        constructor(written: string) {
          this.f = Number(written.match(/(-?\d+)\)$/)![1]);
        }
      },
    );
    commitAnchoredPanels();
    vi.unstubAllGlobals();
    expect(rest().y, 'where it rests').toBe(y - 4 - 120);
  });

  it('keeps what it shows of a list longer than the window when a pass places it again', () => {
    viewport(1280);
    const long = window.innerHeight + 200;
    const panel = hung({ x: 40, y: 60 }, [160, long]);
    boxAt('hidden', [30, 50, 120, 50], panel.parentElement!);
    let scrolled = 0;
    // A browser scrolls no further than the end, which is nearer in a taller box, and the stylesheet's is the window's.
    const end = () =>
      long - Math.min(window.innerHeight, Number.parseFloat(panel.style.maxHeight || 'Infinity'));
    Object.defineProperty(panel, 'scrollTop', {
      get: () => (scrolled = Math.min(scrolled, end())),
      set: (to: number) => (scrolled = to),
    });
    panel.getBoundingClientRect = ((placed) => () => {
      void panel.scrollTop;
      return placed();
    })(panel.getBoundingClientRect);
    commitAnchoredPanels();
    panel.scrollTop = end();
    const shown = panel.scrollTop;
    expect(shown).toBe(200 + 2 * ANCHOR_VIEWPORT_INSET);
    commitAnchoredPanels();
    expect(panel.scrollTop).toBe(shown);
  });

  it('leaves the box it was whole in when it grows past it, with no pass', async () => {
    viewport(1280);
    let height = 30;
    const panel = hung({ x: 40, y: 60 }, [160, 30]);
    boxAt('hidden', [0, 0, 400, 160], panel.parentElement!);
    Object.defineProperty(panel, 'offsetHeight', { get: () => height });
    const placed = panel.getBoundingClientRect;
    panel.getBoundingClientRect = () => {
      const { x, y, width } = placed();
      return new DOMRect(x, y, width, height);
    };
    commitAnchoredPanels();
    expect(panel.style.cssText).toBe('');
    // A picture 80 tall arrives in it.
    height = 110;
    await frames();
    expect(where(panel)).toEqual(['fixed', 40, 94]);
  });

  it('leaves nothing of a move across on an element a pass gives to other content', () => {
    viewport(390);
    const panel = hung({ x: 306, y: 60 }, [160, 120]);
    commitAnchoredPanels();
    expect(panel.style.translate).toBe(`${390 - 8 - 160 - 306}px 0`);
    panel.className = 'eq-box';
    commitAnchoredPanels();
    expect(panel.style.cssText).toBe('');
  });

  it('is placed again when what it holds grows, with no pass: one above its host grows upward', async () => {
    viewport(1280);
    let height = 30;
    const panel = hung({ x: 40, y: 400 }, [160, 30]);
    boxAt('hidden', [30, 390, 120, 50], panel.parentElement!);
    Object.defineProperty(panel, 'offsetHeight', { get: () => height });
    panel.getBoundingClientRect = () => {
      const { position, left, top } = panel.style;
      return position === 'fixed'
        ? new DOMRect(Number.parseFloat(left), Number.parseFloat(top), 160, height)
        : new DOMRect(40, 400 - 4 - height, 160, height);
    };
    commitAnchoredPanels();
    expect(where(panel)).toEqual(['fixed', 40, 366]);
    // A picture 80 tall arrives in it.
    height = 110;
    await frames();
    expect(where(panel)).toEqual(['fixed', 40, 286]);
  });
});
