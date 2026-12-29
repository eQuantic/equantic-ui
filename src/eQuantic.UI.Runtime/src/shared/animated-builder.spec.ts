/**
 * An `AnimatedBuilder` in the browser (#1559): the page draws the child built for the value the node appears at, and
 * the runtime moves it on the frame ticker's frames, with the transpiled `ValueAnimation` that Photon follows too.
 * Every scenario of the motion spec that the browser runs is here, with the frame clock in the test's hand: a
 * `requestAnimationFrame` that runs when the test says, at the time the test says, and a `performance.now` that
 * reads the same time, so a run that starts between two frames and the frames that follow it count from one origin.
 *
 * The numbers are not read from the code under test: the standard curve's value at one half is the root of the
 * cubic Bezier `(0.2, 0, 0, 1)` solved by bisection in another language, and the linear curve is the Bezier
 * `(0, 0, 1, 1)`.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from '../core/component';
import { getRootServiceProvider } from '../core/service-provider';
import { WebFrameTicker } from './devices/frame-ticker';
import { AnimatedBuilder } from './animated-builder-node';
import { Box, Curve, Column, Flexible, Group, MotionSpec, Row, Text } from './runtime-exports';
import type { AnimationRepeatValue } from './enums.generated';
import type { VisualNodeValue } from './nodes';
import { effectiveStyle } from './style-atomizer';
import { browserAnswering, settledUnder, type StubbedMotionQuery } from '../utils/test-reduced-motion';
import { settleReducedMotion } from '../utils/reduced-motion';
import { thrownType } from '../utils/test-thrown-type';

/** The standard curve's eased value at one half: bisection on the Bezier (0.2, 0, 0, 1), in Python. */
const STANDARD_AT_HALF = 0.8778336048;
const LINEAR = { x1: 0, y1: 0, x2: 1, y2: 1 };

/** The end of the task that asked for a render, where the render runs since #2290. */
const endOfTask = () => new Promise<void>((resolve) => queueMicrotask(resolve));

/** The frame clock: what `requestAnimationFrame` has been asked for, and the time `performance.now` reads. */
let queue: Array<{ id: number; run: (now: number) => void }> = [];
let nextId = 1;
let clock = 0;
let motion: StubbedMotionQuery;

/** Runs the frames asked for before this call, at `now`, in the order they were asked for. */
function frame(now: number): void {
  clock = now;
  const due = queue;
  queue = [];
  for (const entry of due) entry.run(now);
}

beforeEach(() => {
  queue = [];
  nextId = 1;
  clock = 0;
  document.body.innerHTML = '';
  vi.stubGlobal('requestAnimationFrame', (run: (now: number) => void) => {
    const id = nextId++;
    queue.push({ id, run });
    return id;
  });
  vi.stubGlobal('cancelAnimationFrame', (id: number) => {
    queue = queue.filter((entry) => entry.id !== id);
  });
  vi.spyOn(performance, 'now').mockImplementation(() => clock);
  // The browser asks for no less motion, and the page has settled: the frame answers the browser (#499).
  motion = settledUnder(false);
  getRootServiceProvider().registerInstance('IFrameTicker', new WebFrameTicker());
});

afterEach(() => {
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

interface Options {
  from?: number | null;
  motion?: MotionSpec;
  repeat?: AnimationRepeatValue;
  onEnd?: () => void;
}

/** What each build of the node's builder was handed, in order. */
let handed: number[] = [];
/** Every page built: how many times each one's own build ran. */
let pageBuilds = 0;
let siblingBuilds = 0;
let ringBuilds = 0;

/** A component beside the node: a frame must never build it. */
class Sibling extends StatefulComponent {
  adoptConfig(): void {}
  build(): VisualNodeValue {
    siblingBuilds++;
    return new Text('beside', 'label') as unknown as VisualNodeValue;
  }
}

/** The component that holds the node: a position of its own above it, which a frame must never build. */
class Ring extends StatefulComponent {
  constructor(
    public target: number,
    public options: Options,
  ) {
    super();
  }

  adoptConfig(next: Ring): void {
    this.target = next.target;
    this.options = next.options;
  }

  build(): VisualNodeValue {
    ringBuilds++;
    const { from, motion, repeat, onEnd } = this.options;
    return new AnimatedBuilder(
      this.target,
      (value) => {
        handed.push(value);
        return new Text(`v=${value.toFixed(4)}`, 'label');
      },
      motion ?? new MotionSpec(200, Curve.standard),
      from ?? null,
      repeat ?? 'none',
      onEnd ?? null,
    ) as unknown as VisualNodeValue;
  }
}

/** A page holding a ring beside a sibling, whose target the test moves. */
class Page extends StatefulComponent {
  target: number;

  constructor(
    target: number,
    private readonly options: Options = {},
  ) {
    super();
    this.target = target;
  }

  adoptConfig(): void {}

  retarget(value: number): void {
    this.setState(() => {
      this.target = value;
    });
  }

  build(): VisualNodeValue {
    pageBuilds++;
    const column = new Column(0);
    column.add(new Sibling() as never);
    column.add(new Ring(this.target, this.options) as never);
    return column as unknown as VisualNodeValue;
  }
}

function mount(page: Page): HTMLElement {
  const container = document.createElement('div');
  document.body.appendChild(container);
  page.mount(container);
  return container;
}

const wrapperOf = (container: HTMLElement) =>
  container.querySelector<HTMLElement>('[data-eq-animated-builder]')!;

/** The value the page shows now. */
const shown = (container: HTMLElement): number =>
  Number.parseFloat(/v=([-0-9.]+)/.exec(wrapperOf(container).textContent ?? '')![1]);

beforeEach(() => {
  handed = [];
  pageBuilds = 0;
  siblingBuilds = 0;
  ringBuilds = 0;
});

describe('an AnimatedBuilder in the browser', () => {
  it('draws the arrival value, then the standard curve at one half, then the target', () => {
    const container = mount(new Page(1, { from: 0 }));
    expect(shown(container)).toBe(0);

    frame(0);
    expect(shown(container)).toBe(0);
    frame(100);
    expect(shown(container)).toBeCloseTo(STANDARD_AT_HALF, 4);
    frame(200);
    expect(shown(container)).toBe(1);
  });

  it('draws its child in a wrapper that draws no box, which the runtime finds by position', () => {
    const container = mount(new Page(1, { from: 0 }));
    const wrapper = wrapperOf(container);

    expect(wrapper.tagName).toBe('DIV');
    expect(wrapper.getAttribute('class') ?? '').not.toBe('');
    expect(wrapper.children).toHaveLength(1);
  });

  it('asks for no frame when it has no from, and draws its target', () => {
    const container = mount(new Page(0.4));

    expect(shown(container)).toBe(0.4);
    expect(queue).toHaveLength(0);
    frame(16);
    expect(shown(container)).toBe(0.4);
    expect(queue).toHaveLength(0);
  });

  it('stops asking for frames when the run has come to rest', () => {
    mount(new Page(1, { from: 0 }));

    frame(0);
    expect(queue).toHaveLength(1);
    frame(100);
    expect(queue).toHaveLength(1);
    frame(200);
    expect(queue).toHaveLength(0);
  });

  it('builds no component in a frame', async () => {
    const container = mount(new Page(1, { from: 0 }));
    const pageBefore = pageBuilds;
    const siblingBefore = siblingBuilds;
    const ringBefore = ringBuilds;

    frame(0);
    frame(50);
    frame(100);
    frame(150);
    frame(200);
    // A build a frame asked for would run in the frame that follows it.
    frame(216);
    frame(232);

    expect(shown(container)).toBe(1);
    expect(pageBuilds).toBe(pageBefore);
    expect(siblingBuilds).toBe(siblingBefore);
    expect(ringBuilds).toBe(ringBefore);
    expect(queue).toHaveLength(0);
  });

  describe('in a share (#2590)', () => {
    // Each case in a task of its own, as a gesture is: one task runs a few renders, and the next waits for a frame.
    afterEach(() => new Promise<void>((resolve) => setTimeout(resolve)));

    const fixed = { width: { kind: 'fixed', value: 60 }, height: { kind: 'fixed', value: 24 } };

    /** A row of shares, each holding what `make` answers for a value that goes from 0 to 1. */
    class Shares extends StatefulComponent {
      builds = 0;

      constructor(private readonly made: Array<(moving: (child: (value: number) => unknown) => unknown) => unknown>) {
        super();
      }

      build(): VisualNodeValue {
        this.builds++;
        const moving = (child: (value: number) => unknown) =>
          new AnimatedBuilder(1, child as never, new MotionSpec(200, Curve.standard), 0, 'none', null);
        const row = new Row(0);
        for (const make of this.made) row.add(new Flexible(make(moving) as never) as never);
        return row as unknown as VisualNodeValue;
      }
    }

    const styleOf = (container: HTMLElement, label: string) =>
      effectiveStyle({
        attributes: { class: container.querySelector(`[aria-label="${label}"]`)!.className },
      } as never);
    const group = (label: string, size: object) => new Group(new Box(size as never) as never, { label });

    it('draws a frame as the page drew it, whatever moves in the share beside it', () => {
      const container = mount(
        new Shares([
          (moving) => moving(() => group('fills', {})),
          (moving) => moving(() => group('keeps', fixed)),
        ]) as never,
      );
      const drawn = styleOf(container, 'keeps');
      expect(drawn).toContain('justify-self: start');

      frame(0);
      frame(100);
      expect(styleOf(container, 'keeps')).toBe(drawn);
    });

    it.each([
      ['starts', {}, fixed],
      ['stops', fixed, {}],
    ])('sizes what wraps the value again when a frame %s stating a size, and builds nothing', async (_, before, after) => {
      const page = new Shares([
        (moving) =>
          new Group(moving((value) => new Box((value > 0.5 ? after : before) as never)) as never, { label: 'around' }),
      ]);
      const container = mount(page as never);
      const keeps = (size: object) => (size === fixed ? expect(styleOf(container, 'around')) : expect(styleOf(container, 'around')).not);
      keeps(before).toContain('justify-self: start');

      frame(0);
      frame(100);
      await endOfTask();
      keeps(after).toContain('justify-self: start');
      expect(page.builds).toBe(1);
    });

    it('builds nothing for a frame that sizes the wrapper itself, or whose wrapper keeps its size', async () => {
      const page = new Shares([
        (moving) => moving((value) => group('within', value > 0.5 ? fixed : {})),
        (moving) => new Group(moving(() => new Box(fixed as never)) as never, { label: 'around' }),
      ]);
      const container = mount(page as never);

      frame(0);
      frame(100);
      await endOfTask();
      expect(styleOf(container, 'within')).toContain('justify-self: start');
      expect(styleOf(container, 'around')).toContain('justify-self: start');
      expect(page.builds).toBe(1);
    });

    // The value inside is drawn again by the one around it, in a frame, where no render says whose page it is on.
    const timed = (ms: number, child: (value: number) => unknown) =>
      new AnimatedBuilder(1, child as never, new MotionSpec(ms, LINEAR), 0, 'none', null);
    const late = () => timed(400, (value) => new Box((value > 0.9 ? fixed : {}) as never));
    const around = (child: unknown) => new Group(child as never, { label: 'around' });

    it.each([
      ['inside', () => timed(100, () => around(late()))],
      ['outside', () => around(timed(100, late))],
    ])('sizes a wrapper %s a value that holds another, when the inner one starts stating a size', async (_, make) => {
      const page = new Shares([make]);
      const container = mount(page as never);
      expect(styleOf(container, 'around')).not.toContain('justify-self: start');

      for (const now of [0, 50, 100, 200, 300, 400, 500]) frame(now);
      await endOfTask();
      expect(styleOf(container, 'around')).toContain('justify-self: start');
      expect(page.builds).toBe(1);
    });
  });

  it('changes the DOM it drew in place: the wrapper and the sibling stay the same elements', () => {
    const container = mount(new Page(1, { from: 0 }));
    const wrapper = wrapperOf(container);
    const sibling = container.querySelector('.eq-type-label') ?? wrapper.previousElementSibling;

    frame(0);
    frame(100);
    frame(200);

    expect(wrapperOf(container)).toBe(wrapper);
    expect(wrapper.previousElementSibling).toBe(sibling);
  });

  describe('when a build hands it another target', () => {
    it('moves from where the value is, over the full duration, and never jumps', async () => {
      const page = new Page(1, { from: 0, motion: new MotionSpec(200, LINEAR) });
      const container = mount(page);

      frame(0);
      frame(100);
      expect(shown(container)).toBeCloseTo(0.5, 4);

      page.retarget(0);
      // The build runs at the end of the task that asked for it (#2290), at the clock's 100 ms.
      await endOfTask();
      frame(100);
      // The build ran at this frame's time and the node drew the same value it had: nothing jumped.
      expect(shown(container)).toBeCloseTo(0.5, 4);
      frame(200);
      expect(shown(container)).toBeCloseTo(0.25, 4);
      frame(300);
      expect(shown(container)).toBe(0);
      expect(handed.every((value) => value >= 0 && value <= 1)).toBe(true);
    });

    it('changes nothing when the target is the same one', () => {
      const page = new Page(1, { from: 0, motion: new MotionSpec(200, LINEAR) });
      const container = mount(page);

      frame(0);
      frame(100);
      expect(shown(container)).toBeCloseTo(0.5, 4);

      page.retarget(1);
      frame(150);
      expect(shown(container)).toBeCloseTo(0.75, 4);
      frame(200);
      expect(shown(container)).toBe(1);
    });
  });

  it('lets go of the ticker when a build hands it the value it is at', async () => {
    const page = new Page(1, { from: 0, motion: new MotionSpec(200, LINEAR) });
    const container = mount(page);
    frame(0);
    frame(100);
    expect(shown(container)).toBe(0.5);
    expect(queue).toHaveLength(1);

    page.retarget(0.5);
    await endOfTask();
    frame(100);

    expect(shown(container)).toBe(0.5);
    expect(queue).toHaveLength(0);
  });

  describe('with a repeat', () => {
    it('is refused without a from, which a repeat starts each run at (C# twin)', () => {
      expect(thrownType(() => new AnimatedBuilder(1, () => new Text('a', 'label'), null, null, 'reverse'))).toBe('System.ArgumentException');
    });

    it('hands the same value at 50 and 150 ms when it restarts', () => {
      const container = mount(
        new Page(1, { from: 0, motion: new MotionSpec(100, Curve.standard), repeat: 'restart' }),
      );

      frame(0);
      frame(50);
      const first = shown(container);
      frame(150);
      const second = shown(container);

      expect(first).toBeCloseTo(STANDARD_AT_HALF, 4);
      expect(second).toBe(first);
    });

    it('never comes to rest, so it never tells onEnd', () => {
      let ended = 0;
      mount(
        new Page(1, {
          from: 0,
          motion: new MotionSpec(100, LINEAR),
          repeat: 'reverse',
          onEnd: () => ended++,
        }),
      );

      for (let time = 0; time <= 1000; time += 50) frame(time);

      expect(ended).toBe(0);
      expect(queue).toHaveLength(1);
    });
  });

  describe('onEnd', () => {
    it('is told once, after the frame that drew the resting value', () => {
      const container = { current: null as HTMLElement | null };
      const seen: number[] = [];
      let ended = 0;
      container.current = mount(
        new Page(1, {
          from: 0,
          onEnd: () => {
            ended++;
            seen.push(shown(container.current!));
          },
        }),
      );

      frame(0);
      frame(100);
      expect(ended).toBe(0);
      frame(200);
      expect(ended).toBe(1);
      frame(300);
      expect(ended).toBe(1);
      expect(seen).toEqual([1]);
    });
  });

  describe('under Reduce Motion', () => {
    it('draws the target on the first frame, ignoring from, and tells onEnd after it', () => {
      motion.report(true);
      const seen: number[] = [];
      let ended = 0;
      const holder: { container?: HTMLElement } = {};
      holder.container = mount(
        new Page(1, {
          from: 0,
          onEnd: () => {
            ended++;
            seen.push(shown(holder.container!));
          },
        }),
      );
      const container = holder.container!;

      // The page is first drawn as the server draws it, which knows nothing of the reader's setting.
      expect(shown(container)).toBe(0);
      expect(ended).toBe(0);
      frame(0);

      expect(shown(container)).toBe(1);
      expect(ended).toBe(1);
      expect(seen).toEqual([1]);
      expect(queue).toHaveLength(0);
      // The frame's answer, asked of the browser when the page settled and never again (#499).
      expect(motion.asked).toBe(1);
    });

    it('moves as the server wrote it while the page hydrates, then is handed its target when the page settles (#499)', async () => {
      motion = browserAnswering(true);
      const page = new Page(1, { from: 0 });
      const container = mount(page);
      frame(0);
      frame(50);
      expect(shown(container), 'hydration builds with motion as the server wrote the page').toBeGreaterThan(0);
      expect(shown(container)).toBeLessThan(1);

      handed = [];
      expect(settleReducedMotion(() => (page as unknown as { _scheduleRender(): void })._scheduleRender())).toBe(true);
      await endOfTask();

      expect(handed).toEqual([1]);
      expect(shown(container)).toBe(1);
      expect(motion.asked).toBe(1);
    });

    it('holds a repeating run at its target', () => {
      motion.report(true);
      const container = mount(new Page(1, { from: 0, repeat: 'restart' }));

      frame(0);
      frame(50);
      frame(130);

      expect(shown(container)).toBe(1);
      expect(queue).toHaveLength(0);
    });

    it('brings a moving value to its target when the reader asks for it mid-run, and tells onEnd (C# twin)', () => {
      let ended = 0;
      const container = mount(new Page(1, { from: 0, onEnd: () => ended++ }));
      frame(0);
      frame(50);
      expect(shown(container)).toBeLessThan(1);

      // No build runs: the setting changed under a page that holds still.
      motion.report(true);
      frame(60);

      expect(shown(container)).toBe(1);
      expect(ended).toBe(1);
      expect(queue).toHaveLength(0);
    });

    it('holds a repeating run at its target from the frame the reader asks for it', () => {
      const container = mount(new Page(1, { from: 0, repeat: 'restart' }));
      frame(0);
      frame(50);

      motion.report(true);
      frame(60);
      expect(shown(container)).toBe(1);
      frame(160);

      expect(shown(container)).toBe(1);
      expect(queue).toHaveLength(0);
    });
  });

  describe('when the page leaves', () => {
    it('lets go of the ticker, so no frame is asked for', () => {
      const page = new Page(1, { from: 0 });
      mount(page);
      frame(0);
      expect(queue).toHaveLength(1);

      page.disposeQuietly();

      expect(queue).toHaveLength(0);
    });

    it('stops drawing for nobody when its wrapper is taken off the page without a word', () => {
      const container = mount(new Page(1, { from: 0, repeat: 'restart' }));
      frame(0);
      frame(50);
      expect(queue).toHaveLength(1);

      container.remove();
      frame(100);

      expect(queue).toHaveLength(0);
    });
  });

  describe('hydration', () => {
    it('adopts the server subtree for the arrival value, and moves on from there', () => {
      // What the server writes: the very markup a client lowering writes, without the marker only the client stamps.
      const served = document.createElement('div');
      document.body.appendChild(served);
      const first = new Page(1, { from: 0 });
      first.mount(served);
      const html = served.innerHTML.replace(/ data-eq-animated-builder="[^"]*"/, '');
      first.disposeQuietly();
      document.body.innerHTML = '';
      handed = [];

      const container = document.createElement('div');
      container.setAttribute('data-ssr', 'true');
      container.innerHTML = html;
      document.body.appendChild(container);
      expect(html).not.toContain('data-eq-animated-builder');
      const wrapperBefore = container.firstElementChild!.lastElementChild!;
      const childBefore = wrapperBefore.firstElementChild!;
      expect(wrapperBefore.textContent).toBe('v=0.0000');

      new Page(1, { from: 0 }).mount(container);

      expect(container.firstElementChild!.lastElementChild).toBe(wrapperBefore);
      expect(wrapperBefore.firstElementChild).toBe(childBefore);
      expect(wrapperBefore.getAttribute('data-eq-animated-builder')).not.toBeNull();
      expect(shown(container)).toBe(0);

      frame(0);
      frame(100);
      expect(wrapperBefore.firstElementChild).toBe(childBefore);
      expect(shown(container)).toBeCloseTo(STANDARD_AT_HALF, 4);
      frame(200);
      expect(shown(container)).toBe(1);
    });
  });
});
