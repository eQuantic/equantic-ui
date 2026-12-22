import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';
import { StatefulComponent } from './component';
import { Component, HtmlNode } from './types';

/**
 * Hidden-tab re-rendering (see render-scheduler.ts).
 *
 * A render a state change asks for runs at the end of the asking task (#2284), which a hidden tab runs
 * like any other. A render asked for WHILE a render runs waits for the next animation frame, and a
 * background tab gets NO animation frames: a frame-only schedule left that render's DOM frozen, and
 * latched `_renderScheduled`, swallowing every later setState into the frame that never arrived. These
 * tests pin the fallback of that frame path: rAF is stubbed so it can never fire, exactly like a real
 * backgrounded tab, and the render is asked for from inside another page's render.
 */

/** Minimal concrete leaf — the state's rendered output, kept independent of the component library. */
class Label extends Component {
  constructor(private readonly text: string) {
    super();
  }

  render(): HtmlNode {
    return {
      tag: 'p',
      attributes: {},
      events: {},
      // Text is a child node in this vocabulary; an element's own textContent is ignored.
      children: [
        { tag: '#text', attributes: {}, events: {}, children: [], textContent: this.text },
      ],
    };
  }
}

/** The stateful shape: state lives on the component, setState rebuilds directly. */
class SharedCounter extends StatefulComponent {
  count = 0;

  bump(): void {
    this.setState(() => {
      this.count++;
    });
  }

  build(): Component {
    return new Label(`shared: ${this.count}`);
  }
}

/**
 * A page whose render asks another page for a render: the request is made while a render runs, so it
 * takes the frame path, which is what these tests are about.
 */
class Echo extends StatefulComponent {
  ticks = 0;

  constructor(private readonly other: SharedCounter) {
    super();
  }

  tick(): void {
    this.setState(() => this.ticks++);
  }

  build(): Component {
    if (this.ticks > 0) this.other.bump();
    return new Label(`echo: ${this.ticks}`);
  }
}

/** Mounts a counter and a page whose next render bumps it from inside that render. */
function counterAskedForDuringARender(): { counter: SharedCounter; container: HTMLElement; echo: Echo } {
  const counter = new SharedCounter();
  const container = mountIn(counter);
  const echo = new Echo(counter);
  mountIn(echo);
  return { counter, container, echo };
}

/** The end of the current task: the microtask checkpoint where a gesture's render runs. */
const endOfTask = () => new Promise<void>((resolve) => queueMicrotask(resolve));

/** Shadow the prototype getter — happy-dom always reports 'visible' while a defaultView exists. */
function setHidden(hidden: boolean): void {
  Object.defineProperty(document, 'visibilityState', {
    configurable: true,
    get: () => (hidden ? 'hidden' : 'visible'),
  });
}

function mountIn<T extends { mount(container: HTMLElement): void }>(component: T): HTMLElement {
  const container = document.createElement('div');
  document.body.appendChild(container);
  component.mount(container);
  return container;
}

const flushTimers = () => new Promise((resolve) => setTimeout(resolve, 5));
/** Long enough to outlast the visible-path backstop (100ms). */
const flushBackstop = () => new Promise((resolve) => setTimeout(resolve, 150));

describe('re-render scheduling in a hidden tab', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.unstubAllGlobals();
    delete (document as unknown as Record<string, unknown>)['visibilityState'];
  });

  it('StatefulComponent: setState repaints at the end of its task in a hidden tab, with no frame', async () => {
    const raf = vi.fn();
    vi.stubGlobal('requestAnimationFrame', raf);
    setHidden(true);

    const counter = new SharedCounter();
    const container = mountIn(counter);
    expect(container.textContent).toContain('shared: 0');

    counter.bump();
    await endOfTask();
    expect(container.textContent).toContain('shared: 1');

    counter.bump();
    await endOfTask();
    expect(container.textContent).toContain('shared: 2');
    expect(raf).not.toHaveBeenCalled();
  });

  it('repaints a render asked for during a render through the timer fallback in a hidden tab', async () => {
    const raf = vi.fn();
    vi.stubGlobal('requestAnimationFrame', raf);
    setHidden(true);

    const { container, echo } = counterAskedForDuringARender();
    echo.tick();
    await endOfTask();
    expect(container.textContent).toContain('shared: 0'); // asked for during echo's render: it waits

    await flushTimers();
    expect(container.textContent).toContain('shared: 1');
    expect(raf).not.toHaveBeenCalled(); // hidden: no frame is asked for that would never come
  });

  it('backstops a frame requested while visible that the tab then swallows by going hidden', async () => {
    const raf = vi.fn(); // requested while visible, never delivered — hidden before the frame ran
    vi.stubGlobal('requestAnimationFrame', raf);
    setHidden(false);

    const { container, echo } = counterAskedForDuringARender();
    echo.tick();
    await endOfTask();
    expect(raf).toHaveBeenCalledTimes(1); // visible: the frame IS the path of a render asked for during one
    expect(container.textContent).toContain('shared: 0'); // ...but it never fires

    await flushBackstop();
    expect(container.textContent).toContain('shared: 1');
  });

  it('keeps rAF as the path of a render asked for during a render while visible', async () => {
    const raf = vi.fn((cb: FrameRequestCallback) => {
      cb(0);
      return 1;
    });
    vi.stubGlobal('requestAnimationFrame', raf);
    setHidden(false);

    const { container, echo } = counterAskedForDuringARender();
    echo.tick();
    await endOfTask();

    // The frame drove the flush — no timer wait needed.
    expect(raf).toHaveBeenCalledTimes(1);
    expect(container.textContent).toContain('shared: 1');
  });

  it('flushes pending work on visibilitychange without waiting for the throttled timer', async () => {
    vi.stubGlobal('requestAnimationFrame', vi.fn());
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] }); // background timers are throttled to >=1s; never advance them here
    setHidden(true);

    const { container, echo } = counterAskedForDuringARender();
    echo.tick();
    await endOfTask();
    expect(container.textContent).toContain('shared: 0'); // no frame, no timer

    setHidden(false);
    document.dispatchEvent(new Event('visibilitychange'));

    expect(container.textContent).toContain('shared: 1');
  });
});
