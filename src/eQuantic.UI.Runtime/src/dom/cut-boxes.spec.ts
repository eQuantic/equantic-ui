import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { scheduleCutBoxReturn } from './cut-boxes';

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
      const { box, buttons } = page('eq-box', 'hidden');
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
    const [left, held] = [page('eq-box', 'hidden'), page('eq-box', 'hidden')];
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
    const { box, buttons } = page('eq-box', 'hidden');
    scroll(box);
    expect(standsAt(box), 'nothing has the focus').toEqual([0, 0]);
    buttons[2].focus();
    scroll(box);
    expect(standsAt(box), 'something else has it').toEqual([0, 0]);
  });

  it('goes back once a render has taken the focused control away, which no event says', async () => {
    const { box, buttons } = page('eq-box', 'hidden');
    buttons[1].focus();
    scroll(box);
    buttons[1].remove();
    scheduleCutBoxReturn();
    await written();
    expect(standsAt(box)).toEqual([0, 0]);
  });

  it.each([
    ['a scroller', 'eq-box', 'auto'],
    ["an app's own element", 'gallery', 'hidden'],
  ])('leaves the scroll of %s to it', (_, className, overflow) => {
    const { box, buttons } = page(className, overflow);
    buttons[1].focus();
    scroll(box);
    buttons[2].focus();
    expect(standsAt(box)).toEqual([40, 12]);
  });
});
