/**
 * The page's frame answers whether the person asked for less motion (#499): false while a served page hydrates,
 * since the server built it with motion as written, and the browser's answer once the page settles, followed
 * through the media query's `change` event. The browser is asked once.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from '../core/component';
import type { RenderContext } from '../core/types';
import type { VisualNodeValue } from '../shared/nodes';
import type { ComponentContext } from '../shared/photon-context';
import { Column, Text } from '../shared/vocabulary';
import { forgetReducedMotion, reducedMotion, settleReducedMotion } from './reduced-motion';
import { browserAnswering } from './test-reduced-motion';

/** The end of the task that asked for a render, where the render runs. */
const endOfTask = () => new Promise<void>((resolve) => queueMicrotask(resolve));

afterEach(() => forgetReducedMotion());

describe("the frame's answer for less motion", () => {
  it('is false until the page settles, and the browser is not asked before', () => {
    const browser = browserAnswering(true);

    expect(reducedMotion()).toBe(false);
    expect(browser.asked).toBe(0);
  });

  it("renders the page once when it settles under a browser that asks for less motion, and answers the browser's", () => {
    const browser = browserAnswering(true);
    const render = vi.fn();

    expect(settleReducedMotion(render)).toBe(true);
    expect(render).toHaveBeenCalledTimes(1);
    expect(reducedMotion()).toBe(true);
    expect(browser.asked).toBe(1);
  });

  it('renders nothing when it settles under a browser with no preference', () => {
    browserAnswering(false);
    const render = vi.fn();

    expect(settleReducedMotion(render)).toBe(false);
    expect(render).not.toHaveBeenCalled();
    expect(reducedMotion()).toBe(false);
  });

  it('renders the page on every change the browser reports, and on nothing else, asking the browser once', () => {
    const browser = browserAnswering(false);
    const render = vi.fn();
    settleReducedMotion(render);

    browser.report(true);
    expect(render).toHaveBeenCalledTimes(1);
    expect(reducedMotion()).toBe(true);

    browser.report(true);
    expect(render, 'the same answer again changes nothing').toHaveBeenCalledTimes(1);

    browser.report(false);
    expect(render).toHaveBeenCalledTimes(2);
    expect(reducedMotion()).toBe(false);
    expect(browser.asked).toBe(1);
  });

  it('hears no change before the page settles', () => {
    const browser = browserAnswering(false);
    browser.report(true);

    expect(reducedMotion()).toBe(false);
    expect(browser.asked).toBe(0);
  });
});

describe('a page under the setting', () => {
  let seen: string[];

  /** Reads the request for less motion where it stands, below the page. */
  class Reader extends StatefulComponent {
    build(context: unknown): VisualNodeValue {
      seen.push(`reader ${(context as ComponentContext).reducedMotion}`);
      return new Text('reader', 'label') as unknown as VisualNodeValue;
    }
  }

  /** A page that reads the request itself, and holds a reader. */
  class Page extends StatefulComponent {
    build(context: unknown): VisualNodeValue {
      seen.push(`page ${(context as RenderContext).reducedMotion}`);
      const column = new Column(0);
      column.add(new Reader() as never);
      return column as unknown as VisualNodeValue;
    }
  }

  beforeEach(() => {
    seen = [];
    document.body.innerHTML = '';
  });

  function mount(page: Page): void {
    const container = document.createElement('div');
    document.body.appendChild(container);
    page.mount(container);
  }

  const renderOf = (page: Page) => () => (page as unknown as { _scheduleRender(): void })._scheduleRender();

  it('builds with motion as written while it hydrates, then once at the browser\'s answer when it settles', async () => {
    const browser = browserAnswering(true);
    const page = new Page();
    mount(page);
    expect(seen).toEqual(['page false', 'reader false']);

    seen = [];
    settleReducedMotion(renderOf(page));
    await endOfTask();

    expect(seen).toEqual(['page true', 'reader true']);
    expect(browser.asked).toBe(1);
  });

  it('builds the reader again with the new answer when the browser reports a change', async () => {
    const browser = browserAnswering(false);
    const page = new Page();
    mount(page);
    settleReducedMotion(renderOf(page));
    await endOfTask();
    expect(seen).toEqual(['page false', 'reader false']);

    seen = [];
    browser.report(true);
    await endOfTask();
    expect(seen).toEqual(['page true', 'reader true']);

    seen = [];
    browser.report(false);
    await endOfTask();
    expect(seen).toEqual(['page false', 'reader false']);
    expect(browser.asked).toBe(1);
  });
});
