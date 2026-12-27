/**
 * A gesture's state change reaches the DOM in the task of the event that asked for it (#2284).
 *
 * Flutter's `setState` marks the element dirty and the build runs in the same frame, before it is laid out
 * and painted; Blazor renders inside the event's own task. The web runtime rendered on the NEXT animation
 * frame instead, so a click's result was in the DOM only once that frame's callbacks ran, and anything that
 * waited for the DOM to change and then for a frame (a test, an observer, the benchmark) saw it one frame
 * late: 32 ms where both Blazor apps measured 16.
 *
 * Here the frame never comes (requestAnimationFrame records and never calls back), which is the condition
 * the fix exists for: what a click asked for must already be in the DOM when the event's task ends, with
 * no frame and no timer in between.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent, StatelessComponent } from './component';
import { RENDERS_IN_ONE_TASK } from './render-scheduler';
import { Column, Pressable, Text } from '../shared/vocabulary';

/** The frames asked for and not yet drawn: a test draws them when it says the frame has come. */
let frames: FrameRequestCallback[] = [];
const drawFrame = () => {
  const due = frames;
  frames = [];
  for (const callback of due) callback(performance.now());
};

/** The microtask checkpoint at the end of the event's task, and nothing after it. */
const endOfTask = () => new Promise<void>((resolve) => queueMicrotask(resolve));

function press(container: HTMLElement, label: string): void {
  const trigger = Array.from(container.querySelectorAll('button,[role="button"]')).find(
    (element) => element.getAttribute('aria-label') === label,
  ) as HTMLElement;
  trigger.click();
}

function mounted(component: { mount(container: HTMLElement): void }): HTMLElement {
  const container = document.createElement('div');
  document.body.appendChild(container);
  component.mount(container);
  return container;
}

let builds = 0;

/** A page whose own state a press changes: the page root renders itself. */
class TogglePage extends StatefulComponent {
  on = false;

  build(): Column {
    builds++;
    const column = new Column(0);
    column.add(
      new Pressable(new Text(this.on ? 'status on' : 'status off', 'label'), () => this.setState(() => (this.on = !this.on)), 'toggle'),
    );
    return column;
  }
}

/** A nested component whose press changes its state three times: its position is marked, the page renders. */
class Counter extends StatefulComponent {
  count = 0;

  build(): Column {
    builds++;
    const column = new Column(0);
    column.add(
      new Pressable(
        new Text(`count ${this.count}`, 'label'),
        () => {
          this.setState(() => this.count++);
          this.setState(() => this.count++);
          this.setState(() => this.count++);
        }, 'bump'),
    );
    return column;
  }
}

class PageAroundACounter extends StatelessComponent {
  build(): Column {
    const column = new Column(0);
    column.add(new Text('page', 'label'));
    column.add(new Counter() as unknown as Text);
    return column;
  }
}

/** A component that asks for another build while it builds, once per press. */
class AsksWhileBuilding extends StatefulComponent {
  presses = 0;
  askedFor = 0;
  built = 0;

  build(): Column {
    builds++;
    this.built++;
    if (this.askedFor < this.presses) {
      this.askedFor = this.presses;
      this.setState(() => {});
    }
    const column = new Column(0);
    column.add(
      new Pressable(new Text(`pressed ${this.presses}, build ${this.built}`, 'label'), () => this.setState(() => this.presses++), 'press'),
    );
    return column;
  }
}

/** A component whose every build asks for another once the DOM is written: a loop no frame paces. */
class AsksAfterEveryWrite extends StatefulComponent {
  running = false;
  writes = 0;

  build(): Column {
    builds++;
    if (this.running) {
      queueMicrotask(() => {
        if (this.running) this.setState(() => this.writes++);
      });
    }
    const column = new Column(0);
    column.add(new Pressable(new Text(`writes ${this.writes}`, 'label'), () => this.setState(() => (this.running = true)), 'start'));
    return column;
  }
}

describe('a gesture reaches the DOM in its own task', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
    frames = [];
    builds = 0;
    vi.stubGlobal('requestAnimationFrame', (callback: FrameRequestCallback) => frames.push(callback));
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("writes a page's own state change before the next frame", async () => {
    const container = mounted(new TogglePage());
    expect(container.textContent).toContain('status off');

    press(container, 'toggle');
    await endOfTask();

    expect(container.textContent).toContain('status on');
  });

  it("writes a nested component's state change before the next frame, building it once for three calls", async () => {
    const container = mounted(new PageAroundACounter());
    expect(container.textContent).toContain('count 0');
    const before = builds;

    press(container, 'bump');
    await endOfTask();

    expect(container.textContent).toContain('count 3');
    expect(builds - before).toBe(1);
  });

  it('leaves a state change asked for while building to the next frame', async () => {
    const container = mounted(new AsksWhileBuilding());
    const before = builds;

    press(container, 'press');
    await endOfTask();

    // The press is written in its task; the build its build asked for waits for the frame, as it did.
    expect(container.textContent).toContain('pressed 1, build 2');
    expect(builds - before).toBe(1);

    drawFrame();
    await endOfTask();
    expect(container.textContent).toContain('pressed 1, build 3');
    expect(builds - before).toBe(2);
  });

  it('paces a render loop by frames once it outruns the task, rather than hanging the page', async () => {
    const page = new AsksAfterEveryWrite();
    const container = mounted(page);
    const before = builds;

    press(container, 'start');
    for (let i = 0; i < 200; i++) await endOfTask();

    // Some renders ran in the task, at most the bound; the next waits for a frame.
    const inTheTask = builds - before;
    expect(inTheTask).toBeGreaterThan(1);
    expect(inTheTask).toBeLessThanOrEqual(RENDERS_IN_ONE_TASK);
    expect(frames.length).toBeGreaterThan(0);

    // A frame starts a task: the loop goes on in it, as far as the bound again, and waits for the next frame.
    const queued = builds;
    drawFrame();
    for (let i = 0; i < 200; i++) await endOfTask();
    expect(builds - queued).toBeGreaterThan(0);
    expect(builds - queued).toBeLessThanOrEqual(RENDERS_IN_ONE_TASK);
    expect(frames.length).toBeGreaterThan(0);

    // Stopped, and what it still waits for drawn: the backstop timer of a render nobody drew fires after the file has ended,
    // when the page is gone.
    page.running = false;
    drawFrame();
    await endOfTask();
    expect(frames).toHaveLength(0);
  });
});
