import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { installCutBoxReturn } from './cut-boxes';

/** A box around two buttons, scrolled by 40 as a browser scrolls it to show the second, and a button after it. */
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
  buttons[1].focus();
  box.scrollLeft = 40;
  box.scrollTop = 12;
  return { box, buttons };
}

describe('a box that cuts goes back to its start when the focus leaves it (#2681)', () => {
  beforeEach(() => installCutBoxReturn());
  afterEach(() => {
    document.body.innerHTML = '';
  });

  it('goes back when the focus moves out, or is lost', () => {
    for (const leave of [
      (buttons: HTMLButtonElement[]) => buttons[2].focus(),
      (buttons: HTMLButtonElement[]) => buttons[1].blur(),
    ]) {
      const { box, buttons } = page('eq-box', 'hidden');
      leave(buttons);
      expect([box.scrollLeft, box.scrollTop]).toEqual([0, 0]);
      document.body.innerHTML = '';
    }
  });

  it('stays where it is while the focus moves inside it', () => {
    const { box, buttons } = page('eq-box', 'hidden');
    buttons[0].focus();
    expect([box.scrollLeft, box.scrollTop]).toEqual([40, 12]);
  });

  it.each([
    ['a scroller', 'eq-box', 'auto'],
    ["an app's own element", 'gallery', 'hidden'],
  ])('leaves the scroll of %s to it', (_, className, overflow) => {
    const { box, buttons } = page(className, overflow);
    buttons[2].focus();
    expect([box.scrollLeft, box.scrollTop]).toEqual([40, 12]);
  });
});
