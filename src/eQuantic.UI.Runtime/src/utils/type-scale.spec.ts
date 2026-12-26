/**
 * The page's frame answers the person's text size (#343): 1 while a served page hydrates, since the server built
 * it at the platform's default, and the browser's answer once the page settles, followed by the `ResizeObserver`
 * on a probe `var(--eq-rem)` wide, which calls once for each change of the root's font size. The browser is
 * asked once.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { forgetTypeScale, settleTypeScale, typeFactor } from './type-scale';

/** The browser's text size as the probe reports it, and the observer it hands back. */
function browserAt(rootPx: number) {
  let width = rootPx;
  let notify: (() => void) | null = null;
  let probes = 0;
  vi.spyOn(HTMLElement.prototype, 'getBoundingClientRect').mockImplementation(() => ({ width }) as DOMRect);
  vi.stubGlobal(
    'ResizeObserver',
    class {
      constructor(callback: () => void) {
        notify = callback;
        probes++;
      }
      observe() {}
      disconnect() {}
    },
  );
  return {
    get observers() {
      return probes;
    },
    set(next: number) {
      width = next;
      notify?.();
    },
  };
}

beforeEach(() => forgetTypeScale());
afterEach(() => {
  forgetTypeScale();
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

describe("the frame's answer for the text size", () => {
  it('is 1 until the page settles, and nothing is read before', () => {
    const browser = browserAt(24);

    expect(typeFactor()).toBe(1);
    expect(browser.observers).toBe(0);
  });

  it("renders the page once when it settles at a default font size of 24px, and answers the browser's 1.5", () => {
    const browser = browserAt(24);
    const render = vi.fn();

    expect(settleTypeScale(render)).toBe(true);
    expect(render).toHaveBeenCalledTimes(1);
    expect(typeFactor()).toBe(1.5);
    expect(browser.observers).toBe(1);
  });

  it('renders nothing when it settles at 16px', () => {
    browserAt(16);
    const render = vi.fn();

    expect(settleTypeScale(render)).toBe(false);
    expect(render).not.toHaveBeenCalled();
    expect(typeFactor()).toBe(1);
  });

  it('renders the page on every change of the root, in single precision, and on nothing else', () => {
    const browser = browserAt(16);
    const render = vi.fn();
    settleTypeScale(render);

    browser.set(21);
    expect(render).toHaveBeenCalledTimes(1);
    expect(typeFactor()).toBe(Math.fround(21 / 16));
    expect(typeFactor()).toBe(1.3125);

    browser.set(21);
    expect(render, 'the same size again changes nothing').toHaveBeenCalledTimes(1);

    browser.set(20.8);
    expect(render).toHaveBeenCalledTimes(2);
    expect(typeFactor()).toBe(Math.fround(20.8 / 16));
    expect(browser.observers, 'asked once').toBe(1);
  });
});
