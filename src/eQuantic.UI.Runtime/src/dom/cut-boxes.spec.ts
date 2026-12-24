import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { atomicClass, declarationFor } from '../shared/style-atomizer';
import { scheduleCutBoxReturn } from './cut-boxes';

/** The classes the lowering writes on a layout box that cuts what it holds (`BoxStyle.Clip`). */
const HIDES = atomicClass(declarationFor('overflow', 'hidden'));
const CUT = `eq-box ${HIDES}`;

/** A box around two buttons, and a button after it. */
function page(
  className: string,
  overflow: string,
): { box: HTMLElement; buttons: HTMLButtonElement[] } {
  const box = document.createElement('div');
  box.className = className;
  Object.assign(box.style, { overflowX: overflow, overflowY: overflow });
  const buttons = [0, 1, 2].map(() => document.createElement('button'));
  box.append(buttons[0], buttons[1]);
  document.body.append(box, buttons[2]);
  return { box, buttons };
}

/** Scrolls `box` as a browser does, which tells the page once it has. */
function scroll(box: HTMLElement): void {
  box.scrollLeft = 40;
  box.scrollTop = 12;
  box.dispatchEvent(new Event('scroll'));
}

const standsAt = (box: HTMLElement) => [box.scrollLeft, box.scrollTop];

/** What the end of a pass queued has run. */
const written = () => new Promise<void>((done) => setTimeout(done));

describe('a box that cuts stands at its start unless the focus is in it (#2681)', () => {
  beforeEach(() => scheduleCutBoxReturn());
  afterEach(async () => {
    document.body.innerHTML = '';
    await written();
  });

  it('shows the control the keyboard is on, and goes back when the focus moves out, or is lost', () => {
    for (const leave of [
      (buttons: HTMLButtonElement[]) => buttons[2].focus(),
      () => (document.activeElement as HTMLElement).blur(),
    ]) {
      const { box, buttons } = page(CUT, 'hidden');
      buttons[1].focus();
      scroll(box);
      expect(standsAt(box)).toEqual([40, 12]);
      buttons[0].focus();
      expect(standsAt(box), 'the focus moved inside it').toEqual([40, 12]);
      leave(buttons);
      expect(standsAt(box)).toEqual([0, 0]);
      document.body.innerHTML = '';
    }
  });

  it('goes back when the browser had scrolled it before the runtime listened, as in a page the server wrote', async () => {
    const [left, held] = [page(CUT, 'hidden'), page(CUT, 'hidden')];
    for (const { box } of [left, held]) box.scrollLeft = 40;
    held.buttons[1].focus();
    vi.resetModules();
    (await import('./cut-boxes')).scheduleCutBoxReturn();
    await written();
    expect(standsAt(left.box), 'the keyboard had left it').toEqual([0, 0]);
    expect(standsAt(held.box), 'the keyboard is in it').toEqual([40, 0]);
    held.buttons[2].focus();
    expect(standsAt(held.box)).toEqual([0, 0]);
  });

  it('goes back at once when it was not the focus that scrolled it, as a selection past its edge does', () => {
    const { box, buttons } = page(CUT, 'hidden');
    scroll(box);
    expect(standsAt(box), 'nothing has the focus').toEqual([0, 0]);
    buttons[2].focus();
    scroll(box);
    expect(standsAt(box), 'something else has it').toEqual([0, 0]);
  });

  it('keeps its scroll while an open panel scrolls in it, the keyboard being in the field it hangs from (#2696)', () => {
    const { box, buttons } = page(CUT, 'hidden');
    // What a panel taller than its room writes on the box that draws it (`anchor-panels.ts`).
    box.style.overflowY = 'auto';
    buttons[2].focus();
    scroll(box);
    expect(standsAt(box)).toEqual([40, 12]);
    buttons[1].focus();
    buttons[2].focus();
    expect(standsAt(box), 'the focus came into it and left').toEqual([40, 12]);
  });

  it('goes back once a render has taken the focused control away, which no event says', async () => {
    const { box, buttons } = page(CUT, 'hidden');
    buttons[1].focus();
    scroll(box);
    buttons[1].remove();
    scheduleCutBoxReturn();
    await written();
    expect(standsAt(box)).toEqual([0, 0]);
  });

  /** Gives an element the place a browser would lay it out at, before any scroll of `within`. */
  function layAt(element: Element, left: number, width: number, within?: HTMLElement): void {
    element.getBoundingClientRect = () =>
      new DOMRect(left - (within?.scrollLeft ?? 0), 10 - (within?.scrollTop ?? 0), width, 20);
  }

  /** A box 100 wide at 200, and its two buttons, the second one at `left` and `width` wide. */
  function narrow(left: number, width: number): ReturnType<typeof page> {
    const made = page(CUT, 'hidden');
    made.box.getBoundingClientRect = () => new DOMRect(200, 0, 100, 40);
    layAt(made.buttons[0], 212, 40, made.box);
    layAt(made.buttons[1], left, width, made.box);
    return made;
  }

  it.each([
    ['one past its end', 260, 60, 24],
    ['one that shows whole, and its ring in part', 238, 60, 2],
    ['one wider than the box, from its start', 240, 120, 36],
    ['one its box has no room for the whole ring of, in the middle of it', 240, 96, 38],
    ['one that shows whole', 230, 60, 0],
  ])('shows a control it cut a part of, once the keyboard is on it: %s', (_, left, width, by) => {
    const { box, buttons } = narrow(left, width);
    buttons[1].focus();
    expect(standsAt(box)).toEqual([by, 0]);
    buttons[0].focus();
    expect(standsAt(box), 'the one before it is past the start now').toEqual([Math.min(by, 8), 0]);
    buttons[2].focus();
    expect(standsAt(box)).toEqual([0, 0]);
  });

  it('shows the start of a control wider than the box where a line starts at its right', () => {
    const { box, buttons } = narrow(140, 120);
    box.style.direction = 'rtl';
    buttons[1].focus();
    expect(standsAt(box)).toEqual([-36, 0]);
  });

  it('counts the border of the box, which shows nothing of what it holds', () => {
    const { box, buttons } = narrow(230, 60);
    box.style.borderRightWidth = '10px';
    buttons[1].focus();
    expect(standsAt(box)).toEqual([4, 0]);
  });

  it('stays where it is for a control of a panel opened in it, which leaves it, or of a dialog', () => {
    for (const leave of [
      (layer: HTMLElement) => (layer.className = 'eq-anchor-panel'),
      (layer: HTMLElement) => (layer.style.position = 'fixed'),
    ]) {
      const { box, buttons } = narrow(260, 60);
      const layer = document.createElement('div');
      leave(layer);
      box.append(layer);
      layer.append(buttons[1]);
      buttons[1].focus();
      expect(standsAt(box)).toEqual([0, 0]);
      document.body.innerHTML = '';
    }
  });

  it.each([
    ['a scroller', 'eq-box', 'auto'],
    ["an app's own element", `gallery ${HIDES}`, 'hidden'],
  ])('leaves the scroll of %s to it', (_, className, overflow) => {
    const { box, buttons } = page(className, overflow);
    buttons[1].focus();
    scroll(box);
    buttons[2].focus();
    expect(standsAt(box)).toEqual([40, 12]);
  });
});
