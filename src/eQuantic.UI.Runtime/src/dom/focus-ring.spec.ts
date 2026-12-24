/**
 * Where a control's focus ring is drawn (#2807): inside the control where the clips around it leave no room outside.
 * The boxes are given, since a spec's page has no layout; `tests/e2e/tests/focus-ring.spec.ts` asks the browsers.
 */
import { afterEach, beforeAll, beforeEach, describe, expect, it, vi } from 'vitest';
import { RING_INSIDE, installFocusRing } from './focus-ring';

type Box = [left: number, top: number, width: number, height: number];

/** An element standing at `box`, with `style`, holding `children`. */
function el(tag: string, box: Box, style = '', ...children: Element[]): HTMLElement {
  const made = document.createElement(tag);
  // What a browser computes for these where nothing is written, which this DOM leaves empty.
  made.setAttribute('style', `overflow: visible; transform: none; ${style}`);
  const [x, y, width, height] = box;
  made.getBoundingClientRect = () => new DOMRect(x, y, width, height);
  for (const [name, value] of Object.entries({
    clientWidth: width, clientHeight: height, scrollWidth: width, scrollHeight: height, clientLeft: 0, clientTop: 0,
  })) Object.defineProperty(made, name, { value, configurable: true });
  made.append(...children);
  return made;
}

/** The content of `scroller` is this long. */
function holding(scroller: HTMLElement, scrollWidth: number, scrollHeight: number): HTMLElement {
  Object.defineProperty(scroller, 'scrollWidth', { value: scrollWidth, configurable: true });
  Object.defineProperty(scroller, 'scrollHeight', { value: scrollHeight, configurable: true });
  return scroller;
}

/** A `Pressable` at `box`, with its child filling it. */
function pressable(box: Box, childStyle = '', style = ''): HTMLElement {
  const made = el('button', box, style, el('div', box, childStyle));
  made.className = 'eq-pressable';
  return made;
}

/** Puts `root` on the page and the focus on `control`, and answers where its ring goes. */
function focus(root: Element, control: HTMLElement): { inset: string; radius: string } | 'outside' {
  document.body.append(root);
  control.dispatchEvent(new FocusEvent('focusin', { bubbles: true }));
  return control.getAttribute(RING_INSIDE) === 'over'
    ? { inset: control.style.getPropertyValue('--eq-ring-inset'), radius: control.style.getPropertyValue('--eq-ring-radius') }
    : 'outside';
}

const WHOLE = '0px 0px 0px 0px';

describe('the focus ring of a control', () => {
  beforeAll(installFocusRing);
  beforeEach(() => page(1000, 800));
  afterEach(() => {
    document.body.replaceChildren();
    vi.restoreAllMocks();
  });

  /** The window, and how long the page is. */
  function page(width: number, height: number, scrollHeight = height): void {
    const root = document.documentElement;
    for (const [name, value] of Object.entries({
      clientWidth: width, clientHeight: height, scrollWidth: width, scrollHeight,
    })) vi.spyOn(root, name as 'clientWidth', 'get').mockReturnValue(value);
  }

  it('is outside where nothing clips it', () => {
    const control = pressable([100, 100, 80, 30]);
    expect(focus(control, control)).toBe('outside');
  });

  it('is inside a control that fills a box that clips', () => {
    const control = pressable([100, 100, 300, 200]);
    expect(focus(el('div', [100, 100, 300, 200], 'overflow: hidden', control), control)).toEqual({ inset: WHOLE, radius: WHOLE });
  });

  it('is inside a link the same way, measured on the link', () => {
    const link = el('a', [100, 100, 300, 200], '', el('div', [120, 120, 10, 10]));
    link.className = 'eq-link';
    expect(focus(el('div', [100, 100, 300, 200], 'overflow: hidden', link), link)).toEqual({ inset: WHOLE, radius: WHOLE });
  });

  it.each([
    [4, 'outside'],
    [3, { inset: WHOLE, radius: WHOLE }],
  ])('needs the room of the whole ring: %i around it', (room, expected) => {
    const control = pressable([100, 100, 300, 200]);
    const clip = el('div', [100 - room, 100 - room, 300 + 2 * room, 200 + 2 * room], 'overflow: hidden', control);
    expect(focus(clip, control)).toEqual(expected);
  });

  it('is outside a control cut on one side, or on two that meet in a corner', () => {
    const control = pressable([100, 100, 80, 30]);
    expect(focus(el('div', [100, 100, 300, 200], 'overflow: hidden', control), control)).toBe('outside');
  });

  it('is inside a row that goes from one edge of a scrolling list to the other', () => {
    const control = pressable([100, 140, 300, 40]);
    const list = holding(el('div', [100, 100, 300, 200], 'overflow-x: auto; overflow-y: auto', control), 300, 2000);
    expect(focus(list, control)).toEqual({ inset: WHOLE, radius: WHOLE });
  });

  it('stays outside a control the list scrolls past both edges', () => {
    const control = pressable([120, 0, 200, 600]);
    const list = holding(el('div', [100, 100, 300, 200], 'overflow-x: auto; overflow-y: auto', control), 300, 2000);
    expect(focus(list, control)).toBe('outside');
  });

  it('is drawn on what the clip leaves of a larger control', () => {
    const control = pressable([50, 40, 400, 300]);
    expect(focus(el('div', [100, 100, 300, 200], 'overflow: hidden', control), control))
      .toEqual({ inset: '60px 50px 40px 50px', radius: WHOLE });
  });

  it("follows the rounder of the control's corner and the clip's", () => {
    const inClip = (own: string): unknown => {
      const control = pressable([100, 100, 300, 200], own);
      const answer = focus(el('div', [100, 100, 300, 200], 'overflow: hidden; border-radius: 16px', control), control);
      document.body.replaceChildren();
      return answer;
    };
    expect(inClip('border-radius: 4px')).toEqual({ inset: WHOLE, radius: '16px 16px 16px 16px' });
    expect(inClip('border-radius: 24px 0 0 0')).toEqual({ inset: WHOLE, radius: '24px 16px 16px 16px' });
  });

  it('asks what holds an absolute control, and passes a box that does not', () => {
    const control = pressable([100, 100, 300, 200], '', 'position: absolute');
    const unheld = el('div', [100, 100, 300, 200], 'overflow: hidden; position: static', control);
    expect(focus(el('div', [0, 0, 900, 700], 'position: relative', unheld), control)).toBe('outside');
    document.body.replaceChildren();

    const held = el('div', [100, 100, 300, 200], 'overflow: hidden; position: relative',
      el('div', [100, 100, 300, 200], 'position: static', control));
    expect(focus(held, control)).toEqual({ inset: WHOLE, radius: WHOLE });
  });

  it('asks the window of a fixed control, and no box around it but one that is transformed', () => {
    const across = pressable([0, 0, 1000, 60], '', 'position: fixed');
    expect(focus(across, across)).toEqual({ inset: WHOLE, radius: WHOLE });
    document.body.replaceChildren();

    const within = (style: string): unknown => {
      const control = pressable([100, 100, 300, 200], '', 'position: fixed');
      const answer = focus(el('div', [100, 100, 300, 200], `overflow: hidden; position: relative; ${style}`, control), control);
      document.body.replaceChildren();
      return answer;
    };
    expect(within('')).toBe('outside');
    expect(within('transform: translateX(10px)')).toEqual({ inset: WHOLE, radius: WHOLE });
  });

  it('is inside a control from one side of the window to the other, and not one taller than a page that scrolls', () => {
    const wide = pressable([0, 100, 1000, 40]);
    expect(focus(wide, wide)).toEqual({ inset: WHOLE, radius: WHOLE });
    document.body.replaceChildren();

    page(1000, 800, 3000);
    const tall = pressable([100, -100, 200, 1200]);
    expect(focus(tall, tall)).toBe('outside');
  });

  it('is measured again when the focus comes back', () => {
    const control = pressable([100, 100, 300, 200]);
    const clip = el('div', [100, 100, 300, 200], 'overflow: hidden', control);
    expect(focus(clip, control)).toEqual({ inset: WHOLE, radius: WHOLE });
    clip.style.overflow = 'visible';
    clip.style.setProperty('overflow-x', 'visible');
    clip.style.setProperty('overflow-y', 'visible');
    expect(focus(clip, control)).toBe('outside');
  });

  /** A stop with the browser's own ring, or with `outline` as its styles say it, which this DOM knows no `auto` of. */
  function stop(tag: string, tabindex: string, style = '', outline = 'auto'): HTMLElement {
    const made = el(tag, [100, 100, 300, 200], style);
    made.setAttribute('tabindex', tabindex);
    const computed = globalThis.getComputedStyle;
    vi.spyOn(globalThis, 'getComputedStyle').mockImplementation((asked) => {
      const read = computed(asked);
      return asked !== made ? read
        : new Proxy(read, { get: (styles, name) => (name === 'outlineStyle' ? outline : Reflect.get(styles, name)) });
    });
    return made;
  }

  const clipped = (control: HTMLElement): HTMLElement => el('div', [100, 100, 300, 200], 'overflow: hidden', control);

  it('is inside a row of tabs or a table that fills a box that clips, which the browser rings', () => {
    const tabs = stop('div', '0');
    expect(focus(clipped(tabs), tabs)).toEqual({ inset: WHOLE, radius: WHOLE });
  });

  it.each([
    ['on the edge of a list that scrolls what it holds', 2000, 'edge'],
    ['in a layer over a list that has it all in view', 200, 'over'],
  ])('is %s', (_, content, where) => {
    const list = holding(stop('div', '0', 'overflow-x: auto; overflow-y: auto'), 300, content);
    focus(clipped(list), list);
    expect(list.getAttribute(RING_INSIDE)).toBe(where);
  });

  it.each([
    ['a field', () => stop('input', '0')],
    ['a layer that takes the focus and is no stop', () => stop('div', '-1')],
    ['a stop whose styles say how its focus looks', () => stop('div', '0', '', 'solid')],
    ['a stop whose styles show none', () => stop('div', '0', '', 'none')],
  ])('leaves %s as it is', (_, made) => {
    const control = made();
    focus(clipped(control), control);
    expect(control.hasAttribute(RING_INSIDE)).toBe(false);
  });
});
