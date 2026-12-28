/**
 * What made a wheel event (#1662), over the numbers browsers send. The rows of Chrome on Windows were measured there, with a
 * touchpad Windows makes itself, and the others are what each engine's source writes.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { controlKey, wheelEvent, type WheelSays } from './listener-stage';
import { followControl, pinchScale, resetWheelSource, wheelSource } from './wheel-source';

beforeEach(() => followControl());
afterEach(() => {
  resetWheelSource();
  delete (window as { mozInnerScreenX?: number }).mozInnerScreenX;
});

const sourceOf = (says: WheelSays) => wheelSource(wheelEvent(says));

describe('what made a wheel event', () => {
  for (const [who, says, source] of [
    ['a touchpad on Windows', { dy: -4, wy: 4 }, 'swipe'],
    ['a touchpad on Windows, across', { dx: -4, wx: 4 }, 'swipe'],
    ['a touchpad on Windows, the page at 200%', { dy: -4.5, wy: 4 }, 'swipe'],
    ['a touchpad on Windows, the page at 50%', { dy: -34, wy: 34 }, 'swipe'],
    ['a trackpad on a Mac', { dx: 2, dy: 7, wx: -6, wy: -21 }, 'swipe'],
    ['a wheel on Windows', { dy: 100, wy: -120 }, 'wheel'],
    ['a wheel on Windows, the page at 200%', { dy: 50, wy: -60 }, 'wheel'],
    ['a wheel on Windows, the page at 250%', { dy: 40, wy: -48 }, 'wheel'],
    ['a wheel on Windows, the page at 50%', { dy: 200, wy: -240 }, 'wheel'],
    ['a fine wheel on Windows', { dy: 12.5, wy: -15 }, 'wheel'],
    ['a fine wheel on Windows, the page at 300%', { dy: 4.1667, wy: -5 }, 'wheel'],
    ['a wheel on Linux', { dy: 120, wy: -120 }, 'wheel'],
    ['a wheel a Mac accelerates', { dy: 4.000244140625, wy: -120 }, 'wheel'],
    ['a wheel a Mac accelerates to a third of its notch', { dy: 40, wy: -120 }, 'wheel'],
    ['a wheel in Firefox', { dy: 3, wy: -120, mode: 1 }, 'wheel'],
    ['a trackpad in Firefox', { dy: 7, wy: -21 }, 'swipe'],
    ['a pinch', { dy: -7.276, wy: 120, ctrl: true }, 'pinch'],
  ] as const) {
    it(`is a ${source} for ${who}`, () => expect(sourceOf(says)).toBe(source));
  }

  it('goes on being a swipe when its numbers fall on a notch, and is a wheel a while later', () => {
    expect(sourceOf({ dy: 110, wy: -110, at: 1000 })).toBe('swipe');
    expect(sourceOf({ dy: 120, wy: -120, at: 1017 })).toBe('swipe');
    expect(sourceOf({ dy: 120, wy: -120, at: 1200 })).toBe('wheel');
    expect(sourceOf({ dy: 120, wy: -120, at: 1210 })).toBe('wheel');
  });

  it('answers the same for one event however many ask', () => {
    sourceOf({ dy: 7, wy: -7, at: 1000 });
    const event = wheelEvent({ dy: 120, wy: -120, at: 1010 });
    expect([wheelSource(event), wheelSource(event)]).toEqual(['swipe', 'swipe']);
  });

  it('is a wheel while a person holds the Control key, and a pinch once they let it go', () => {
    controlKey(true);
    expect(sourceOf({ dy: 100, wy: -120, ctrl: true })).toBe('wheel');
    controlKey(false);
    expect(sourceOf({ dy: -7, wy: 120, ctrl: true })).toBe('pinch');
  });

  it('forgets a Control key let go in another window', () => {
    controlKey(true);
    window.dispatchEvent(new Event('blur'));
    expect(sourceOf({ dy: -7, wy: 120, ctrl: true })).toBe('pinch');
  });
});

describe('how much a pinch scaled', () => {
  /** `deltaY` as `touchpad_pinch_event_queue.cc` writes it, on a page zoomed `zoom` times. */
  const chromium = (scale: number, zoom: number) =>
    wheelEvent({ dy: (-100 * Math.log(scale)) / zoom, wy: (scale > 1 ? 120 : -120) / zoom, ctrl: true });

  for (const zoom of [0.5, 1, 2])
    it(`reads Chromium's own scale, whatever the page's zoom (${zoom * 100}%)`, () => {
      expect(pinchScale(chromium(1.25, zoom), 1)).toBeCloseTo(1.25, 6);
      expect(pinchScale(chromium(0.8, zoom), 3)).toBeCloseTo(0.8, 6);
    });

  it('reads several Chromium added up while the page was busy, one that went back among them', () => {
    expect(pinchScale(chromium(1.1, 1), 1)).toBeCloseTo(1.1, 6);
    expect(pinchScale(wheelEvent({ dy: -100 * Math.log(1.5), wy: 240, ctrl: true }), 1.1)).toBeCloseTo(1.5, 6);
    expect(pinchScale(wheelEvent({ dy: -100 * Math.log(1.2), wy: 0, ctrl: true }), 1.6)).toBeCloseTo(1.2, 6);
  });

  it("follows the page's zoom when a person changes it", () => {
    expect(pinchScale(chromium(1.25, 2), 1)).toBeCloseTo(1.25, 6);
    vi.stubGlobal('devicePixelRatio', 0.5);
    expect(pinchScale(chromium(1.25, 0.5), 1)).toBeCloseTo(1.25, 6);
    vi.unstubAllGlobals();
  });

  it("reads Firefox's, which says how much the whole gesture's scale grew", () => {
    (window as { mozInnerScreenX?: number }).mozInnerScreenX = 0;
    // From twice the size to two and a half times it.
    expect(pinchScale(wheelEvent({ dy: -50, wy: 150, ctrl: true }), 2)).toBeCloseTo(1.25, 6);
    expect(pinchScale(wheelEvent({ dy: 500, wy: -1500, ctrl: true }), 2)).toBeGreaterThan(0);
  });
});
