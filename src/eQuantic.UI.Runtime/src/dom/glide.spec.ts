/**
 * A glide of the runtime's own over content that changes its size (#676, #2067), on a view that scrolls as a browser's does: a
 * smooth scroll takes a frame of the test at a time, and any other move ends it. What a real browser draws of it is
 * `node-in-view.spec.ts`'s.
 */
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { glide, type GlidingView } from './glide';

const VIEW = 400;

/** A view of 400 by 400 that holds `extent` each way, whose glides cover half of what is left at each `frame`. */
function scroller(extent = 3000, dir = 'ltr') {
  const view = document.createElement('div') as unknown as GlidingView;
  view.setAttribute('dir', dir);
  const at = { left: 0, top: 0 };
  let going: { left: number; top: number } | null = null;
  const least = dir === 'rtl' ? VIEW - extent : 0;
  const reach = (left: number, top: number) => {
    at.left = Math.min(Math.max(left, least), least + extent - VIEW);
    at.top = Math.min(Math.max(top, 0), extent - VIEW);
  };
  for (const [name, value] of Object.entries({
    clientWidth: VIEW,
    clientHeight: VIEW,
    scrollWidth: extent,
    scrollHeight: extent,
  }))
    Object.defineProperty(view, name, { configurable: true, value });
  const moves = (name: 'scrollLeft' | 'scrollTop', side: 'left' | 'top') =>
    Object.defineProperty(view, name, {
      configurable: true,
      get: () => at[side],
      set: (value: number) => {
        going = null;
        reach(side === 'left' ? value : at.left, side === 'top' ? value : at.top);
      },
    });
  moves('scrollLeft', 'left');
  moves('scrollTop', 'top');
  view.scrollTo = ((to: ScrollToOptions) => {
    going = to.behavior === 'smooth' ? { left: to.left!, top: to.top! } : null;
    if (!going) reach(to.left!, to.top!);
  }) as typeof view.scrollTo;
  document.body.append(view);
  /** One frame: half of what is left, and the last pixels at once, at the end of what the view holds too. */
  const frame = () => {
    if (!going) return;
    const { left, top } = going;
    const half = (from: number, to: number) => (Math.abs(to - from) < 2 ? to : (from + to) / 2);
    const stood = { ...at };
    reach(half(at.left, left), half(at.top, top));
    if ((at.left !== left || at.top !== top) && (at.left !== stood.left || at.top !== stood.top))
      return;
    going = null;
    view.dispatchEvent(new Event('scrollend'));
  };
  return {
    view,
    at,
    frame,
    /** What `correctOffset` does: moves the view, whose end of that move is said a frame later, and hands the glide on. */
    grow(by: number, horizontal = false) {
      if (horizontal) view.scrollLeft += dir === 'rtl' ? -by : by;
      else view.scrollTop += by;
      view.__eqGlide?.goOn(by, horizontal);
      view.dispatchEvent(new Event('scrollend'));
    },
    rest() {
      for (let frames = 0; frames < 40; frames++) frame();
    },
  };
}

beforeEach(() => {
  document.body.innerHTML = '';
});
afterEach(() => {
  document.body.innerHTML = '';
});

describe('a glide over content that changes its size', () => {
  it('goes on to the same content, each time a box before it grew', () => {
    const { view, at, frame, grow, rest } = scroller();
    glide(view, { left: 0, top: 1000 });
    frame();
    expect(at.top).toBe(500);
    grow(80);
    expect(at.top).toBe(580);
    frame();
    grow(-30);
    rest();

    expect(at.top).toBe(1050);
  });

  it('goes on along the line, from either side of it', () => {
    for (const [dir, to, end] of [
      ['ltr', 1000, 1080],
      ['rtl', -1000, -1080],
    ] as const) {
      const { view, at, frame, grow, rest } = scroller(3000, dir);
      glide(view, { left: to, top: 0 });
      frame();
      grow(80, true);
      rest();
      expect(at.left).toBe(end);
    }
  });

  it('goes on to the start, and to the end, where the content leaves it no further', () => {
    const near = scroller();
    near.view.scrollTop = 500;
    glide(near.view, { left: 0, top: 40 });
    near.frame();
    near.grow(-80);
    near.rest();
    expect(near.at.top).toBe(0);
    expect(near.view.__eqGlide, 'it arrived').toBeUndefined();

    const far = scroller(1500);
    glide(far.view, { left: 0, top: 1090 });
    far.frame();
    far.grow(80);
    far.rest();
    expect(far.at.top).toBe(1100);
    expect(far.view.__eqGlide, 'it arrived').toBeUndefined();
  });

  it('is over once it arrived: a box that grows then moves the view by itself', () => {
    const { view, at, grow, rest } = scroller();
    glide(view, { left: 0, top: 1000 });
    rest();
    view.scrollTop = 200;
    grow(80);
    rest();

    expect(at.top).toBe(280);
  });

  it('is over once it arrived where no event says that a scroll ended', () => {
    const { view, at, rest } = scroller();
    view.addEventListener('scrollend', (event) => event.stopImmediatePropagation(), true);
    glide(view, { left: 0, top: 1000 });
    rest();
    // The correction that finds it there ends it, so the next one has nothing to send on.
    view.scrollTop += 80;
    view.__eqGlide?.goOn(80, false);

    expect(at.top).toBe(1080);
    expect(view.__eqGlide).toBeUndefined();
  });

  it.each(['wheel', 'touchstart', 'pointerdown', 'keydown'])(
    "is the person's to end, with a %s",
    (name) => {
      const { view, at, frame, grow, rest } = scroller();
      const row = document.createElement('div');
      view.append(row);
      glide(view, { left: 0, top: 1000 });
      frame();
      row.dispatchEvent(new Event(name));
      view.scrollTop = 480;
      grow(80);
      rest();

      expect(at.top).toBe(560);
    },
  );

  it('is none where the view stands there to the pixel, since no event would say it ended', () => {
    const { view, at, frame, rest } = scroller();
    view.scrollTop = 500;
    glide(view, { left: 0, top: 500.4 });
    expect(view.__eqGlide).toBeUndefined();

    // And one on its way somewhere else stops there.
    glide(view, { left: 0, top: 1000 });
    frame();
    glide(view, { left: 0, top: at.top + 0.4 });
    expect(view.__eqGlide).toBeUndefined();
    rest();
    expect(at.top).toBeCloseTo(750.6, 1);
  });

  it('gives way to a later one, which goes past where it was going', () => {
    const { view, at, frame, grow, rest } = scroller();
    glide(view, { left: 0, top: 580 });
    glide(view, { left: 0, top: 1000 });
    frame();
    grow(80);
    expect(at.top).toBe(580);
    grow(80);
    rest();

    expect(at.top).toBe(1160);
  });
});
