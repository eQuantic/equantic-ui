/**
 * What is scrolled around a box stays where it is while the box is measured (#3420). The unit environment lays nothing out, so
 * what is read here is what the browser is given: an element past the end of each scroller that is away from its start, for as
 * long as the measure takes. What the browsers do with it is `measured-in-place.spec.ts`, in the end-to-end suite.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { HOLD } from './focusables';
import { holdingPlaces } from './held-places';

const at = (id: string): HTMLElement => document.getElementById(id)!;
/** The element that holds `scroller` now, or null. */
const holdOf = (scroller: Element): HTMLElement | null =>
  Array.from(scroller.children).find((child) => child.hasAttribute(HOLD)) as HTMLElement | undefined ?? null;

/** A scroller that scrolls over `width` by `height`, standing at `left` and `top`. */
function scrolls(element: HTMLElement, left: number, top: number, width = 400, height = 1324): void {
  vi.spyOn(element, 'scrollWidth', 'get').mockReturnValue(width);
  vi.spyOn(element, 'scrollHeight', 'get').mockReturnValue(height);
  element.scrollLeft = left;
  element.scrollTop = top;
}

beforeEach(() => {
  document.body.innerHTML = `
    <main id="outer"><section id="inner" style="position: static"><div id="first"></div><div id="second"></div></section></main>
    <aside id="beside"><div id="third"></div></aside>`;
});

afterEach(() => {
  document.documentElement.scrollTop = 0;
  vi.restoreAllMocks();
});

describe('what is scrolled around a measured box', () => {
  it('is held past its end while the measure runs, and let go after', () => {
    scrolls(at('inner'), 0, 680);
    let held: HTMLElement | null = null;
    let position = '';
    holdingPlaces([at('first')], () => {
      held = holdOf(at('inner'));
      position = at('inner').style.position;
    });

    expect(held!.style.top, 'past the end of what it scrolls over').toBe('1324px');
    expect(held!.style.left, 'nothing on the axis it is at the start of').toBe('0px');
    expect(held!.style.position, 'out of the flow').toBe('absolute');
    expect(position, 'the scroller is what it is placed in').toBe('relative');
    expect(document.querySelector(`[${HOLD}]`)).toBeNull();
    expect(at('inner').style.position, 'and is again what it was').toBe('static');
    expect(at('inner').scrollTop).toBe(680);
  });

  it('is every scroller around it, each once however many boxes it holds, and no other', () => {
    scrolls(at('inner'), 0, 680);
    scrolls(at('outer'), 0, 90);
    scrolls(at('beside'), 0, 40);
    scrolls(document.documentElement, 0, 12);
    let holders: (string | undefined)[] = [];
    holdingPlaces([at('first'), at('second'), null], () => {
      holders = Array.from(document.querySelectorAll(`[${HOLD}]`), (hold) => hold.parentElement?.id || hold.parentElement?.tagName);
    });
    expect(holders.sort()).toEqual(['HTML', 'inner', 'outer']);
  });

  it('is left alone where it stands at its start', () => {
    scrolls(at('inner'), 0, 0);
    let holds = -1;
    holdingPlaces([at('first')], () => (holds = document.querySelectorAll(`[${HOLD}]`).length));
    expect(holds).toBe(0);
  });

  it('is held sideways, and at the other end where the offset counts from it', () => {
    scrolls(at('inner'), -300, 0, 4000, 60);
    scrolls(at('outer'), 300, -20, 4000, 900);
    const places: string[] = [];
    holdingPlaces([at('first')], () => {
      for (const id of ['inner', 'outer']) {
        const { top, bottom, left, right } = holdOf(at(id))!.style;
        places.push([top, bottom, left, right].join(' | '));
      }
    });
    expect(places).toEqual(['0px |  |  | 4000px', ' | 900px | 4000px | ']);
  });

  it('keeps the position it has, and the page its own', () => {
    at('inner').style.position = 'sticky';
    scrolls(at('inner'), 0, 680);
    scrolls(document.documentElement, 0, 12);
    let positions: string[] = [];
    holdingPlaces([at('first')], () => (positions = [at('inner').style.position, document.documentElement.style.position]));
    expect(positions).toEqual(['sticky', '']);
    expect(at('inner').style.position).toBe('sticky');
  });

  it('is let go when the measure throws', () => {
    scrolls(at('inner'), 0, 680);
    expect(() => holdingPlaces([at('first')], () => { throw new Error('a delegate'); })).toThrow('a delegate');
    expect(document.querySelector(`[${HOLD}]`)).toBeNull();
    expect(at('inner').style.position).toBe('static');
  });
});
