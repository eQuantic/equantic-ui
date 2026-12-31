/**
 * What a frame of an `AnimatedBuilder` owes the page (#2751). A frame lowers the builder's subtree with no render of
 * the page, so everything a render does around a subtree has to be true of a frame too: what stands around the builder
 * wrote into what it drew (a label's id, a control's lift, a merged reading's parts), what the subtree declares is
 * settled once it is written (a canvas painted, a room measured, a dialog's focus), and its components mount and leave.
 *
 * Every case has the frame clock in the test's hand, and says what it expects from what a render would have left.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent, StatelessComponent } from '../core/component';
import { getRootServiceProvider } from '../core/service-provider';
import { installFocusManager, resetFocusManager } from '../dom/focus-manager';
import { activeShortcuts, resetShortcuts } from '../dom/shortcuts';
import { settledUnder } from '../utils/test-reduced-motion';
import { AnimatedBuilder } from './animated-builder-node';
import { Canvas } from './canvas-node';
import { FocusNode } from './components/FocusNode';
import { TableScroll } from './components/TableScroll';
import { UniformTableSpans } from './components/UniformTableSpans';
import { CustomMultiChildLayout } from './custom-layout-nodes';
import { photonTheme } from './design-system.generated';
import { WebFrameTicker } from './devices/frame-ticker';
import { Focus } from './focus-nodes';
import { LayoutBuilder } from './layout-builder-node';
import { MultiChildLayoutDelegate } from './layout-delegates';
import { componentLowerings } from './lowered-records';
import { COLOR_SCOPE } from './markers';
import type { VisualNodeValue } from './nodes';
import { Overlay } from './overlay-nodes';
import { MotionSpec, TransitionSpec } from './runtime-exports';
import { TableViewport } from './table-nodes';
import { ColorToken, FramePost, Point, Size, WebContent, type AppTheme, type BoxConstraints } from './value-types';
import { VisualNodeComponent } from './visual-node-component';
import { WebFrame } from './web-frame-node';
import {
  Anchored,
  Box,
  BoxStyle,
  Column,
  Image,
  InView,
  KeyChord,
  LabelPart,
  LayoutId,
  MergeSemantics,
  Pressable,
  ScrollView,
  Shortcut,
  Text,
  TextEntry,
  Theme,
  type VisualNode,
} from './vocabulary';

const LINEAR = { x1: 0, y1: 0, x2: 1, y2: 1 };
const INK = new ColorToken(
  { r: 0, g: 0, b: 0, a: 255 } as never,
  { r: 0, g: 0, b: 0, a: 255 } as never,
);

let queue: Array<{ id: number; run: (now: number) => void }> = [];
let nextId = 1;
let clock = 0;

/** Lets what a write queued run: each settling step is a microtask of its own. */
async function settled(): Promise<void> {
  for (let i = 0; i < 6; i++) await Promise.resolve();
}

/**
 * Runs the frames asked for before this call, at `now`, and the microtasks they queued: what the browser has when it
 * paints the frame. A frame is a task of its own, which the page's render scheduler counts by.
 *
 * `behind` is how long after the frame's time its callbacks run: a browser's clock is past the time it hands them.
 */
async function frame(now: number, behind = 0): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve, 0));
  clock = now + behind;
  const due = queue;
  queue = [];
  for (const entry of due) entry.run(now);
  await settled();
}

beforeEach(() => {
  queue = [];
  clock = 0;
  document.body.innerHTML = '';
  resetShortcuts();
  vi.stubGlobal('requestAnimationFrame', (run: (now: number) => void) => {
    const id = nextId++;
    queue.push({ id, run });
    return id;
  });
  vi.stubGlobal('cancelAnimationFrame', (id: number) => {
    queue = queue.filter((entry) => entry.id !== id);
  });
  vi.spyOn(performance, 'now').mockImplementation(() => clock);
  vi.spyOn(Element.prototype, 'getBoundingClientRect').mockReturnValue(new DOMRect(0, 0, 100, 100));
  settledUnder(false);
  getRootServiceProvider().registerInstance('IFrameTicker', new WebFrameTicker());
});

afterEach(() => {
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

/** A page whose tree is what `tree` answers, which counts its builds and can be told to build again. */
class Page extends StatefulComponent {
  builds = 0;

  constructor(private readonly tree: () => VisualNode) {
    super();
  }

  adoptConfig(): void {}

  again(): void {
    this.setState(() => {});
  }

  build(): VisualNodeValue {
    this.builds++;
    return this.tree() as unknown as VisualNodeValue;
  }
}

/** A component that says when it mounts and leaves, and can be told to build again. */
class Told extends StatefulComponent {
  static log: string[] = [];
  static kept: Told | null = null;
  parts = 1;

  constructor(private readonly draws: (parts: number) => VisualNode = () => text('told')) {
    super();
    Told.kept ??= this;
  }

  adoptConfig(): void {}

  onMount(): void {
    Told.log.push('mounts');
  }

  onUnmount(): void {
    Told.log.push('leaves');
  }

  show(parts: number): void {
    this.setState(() => {
      this.parts = parts;
    });
  }

  build(): VisualNodeValue {
    return this.draws(this.parts) as unknown as VisualNodeValue;
  }
}

beforeEach(() => {
  Told.log = [];
  Told.kept = null;
});

/** A component that may build nothing, which is no element at all. */
class Nothing extends StatelessComponent {
  constructor(private readonly draws: VisualNode | null) {
    super();
  }

  build(): VisualNodeValue {
    return this.draws as unknown as VisualNodeValue;
  }
}

const text = (value: string): VisualNode => new Text(value, 'label') as unknown as VisualNode;

function column(...children: unknown[]): VisualNode {
  const drawn = new Column(0);
  for (const child of children) drawn.add(child as never);
  return drawn as unknown as VisualNode;
}

/** A builder that goes from 0 to 1 over 200 ms, evenly, unless told how long: 0.5 at 100 ms. */
const moving = (
  builder: (value: number) => unknown,
  onEnd: (() => void) | null = null,
  over = 200,
): VisualNode =>
  new AnimatedBuilder(
    1,
    builder as (value: number) => VisualNode,
    new MotionSpec(over, LINEAR as never),
    0,
    'none',
    onEnd,
  ) as unknown as VisualNode;

/** The page mounted and its first frame drawn, at the value the run starts from. */
async function mounted(tree: () => VisualNode): Promise<{ page: Page; container: HTMLElement }> {
  const page = new Page(tree);
  const container = document.createElement('div');
  document.body.appendChild(container);
  page.mount(container);
  await settled();
  await frame(0);
  return { page, container };
}

/** The room every scroller and table finds inside its own box: nothing is laid out here. */
function roomOf(width: number, height: number): void {
  vi.spyOn(HTMLElement.prototype, 'clientWidth', 'get').mockReturnValue(width);
  vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockReturnValue(height);
}

/** Each child under the one before it. */
class Stacked extends MultiChildLayoutDelegate {
  constructor(private readonly count: number) {
    super();
  }

  override layout(constraints: BoxConstraints): Size {
    let top = 0;
    for (let i = 0; i < this.count; i++) {
      const child = this.layoutChild(i, constraints);
      this.positionChild(i, new Point(0, top));
      top += child.height;
    }
    return new Size(constraints.maxWidth, top);
  }
}

function stacked(...lines: string[]): VisualNode {
  const layout = new CustomMultiChildLayout(new Stacked(lines.length));
  lines.forEach((line, i) => layout.add(new LayoutId(i, text(line) as never)));
  return layout as unknown as VisualNode;
}

const input = (container: HTMLElement) => container.querySelector('input')!;

/** What an element is named by: the text of what its `aria-labelledby` lists, or null where one is not on the page. */
const nameOf = (element: Element): string | null =>
  (element.getAttribute('aria-labelledby') ?? '-')
    .split(' ')
    .map((id) => document.getElementById(id)?.textContent ?? null)
    .join(' ') || null;

/** What a render of the page leaves of what a frame drew, for the frame's markup to be held to. */
async function heldToARender(page: Page, container: HTMLElement): Promise<void> {
  const drawn = container.innerHTML;
  page.again();
  await settled();
  expect(drawn).toBe(container.innerHTML);
}

describe('what stands around an AnimatedBuilder, on a frame', () => {
  it('leaves the hover of a box in a control to the control', async () => {
    const { page, container } = await mounted(
      () =>
        new Pressable(
          moving(
            (value) =>
              new Box(
                new BoxStyle({ width: 10 + value, hover: { background: INK } } as never),
                text('x') as never,
              ),
          ) as never,
          () => {},
        ) as never,
    );
    await frame(100);
    await heldToARender(page, container);
  });

  it('keeps the lift a control gives what it holds', async () => {
    const { page, container } = await mounted(
      () =>
        new Pressable(
          moving(
            (value) => new Box(new BoxStyle({ width: 10 + value } as never), text('x') as never),
          ) as never,
          () => {},
        ) as never,
    );
    expect(container.querySelector('.eq-lift')).not.toBeNull();
    await frame(100);
    expect(container.querySelector('.eq-lift')).not.toBeNull();
    await heldToARender(page, container);
  });

  it('keeps a merged reading named by its parts', async () => {
    const { container } = await mounted(
      () =>
        new MergeSemantics(
          column(
            text('Total'),
            moving((value) => text(`${value}`)),
          ),
        ) as never,
    );
    const group = () => container.querySelector('[role="group"]')!;
    expect(nameOf(group())).toBe('Total 0');
    await frame(100);
    expect(nameOf(group())).toBe('Total 0.5');
  });

  it('names a merged reading by a part that says something only from a frame on', async () => {
    const { container } = await mounted(
      () =>
        new MergeSemantics(
          column(
            text('Total'),
            moving((value) => text(value > 0.4 ? 'ready' : '')),
          ),
        ) as never,
    );
    const group = () => container.querySelector('[role="group"]')!;
    expect(nameOf(group())).toBe('Total');
    await frame(100);
    expect(nameOf(group())).toBe('Total ready');
  });

  it('names a merged reading by a picture that has a name only from a frame on', async () => {
    const { container } = await mounted(
      () =>
        new MergeSemantics(
          column(
            text('Total'),
            moving((value) => new Image('/a.png', 10, 10, 'cover', value > 0.4 ? 'paid' : ' ')),
          ),
        ) as never,
    );
    const parts = () =>
      container.querySelector('[role="group"]')!.getAttribute('aria-labelledby')!.split(' ');
    expect(parts()).toHaveLength(1);
    await frame(100);
    expect(parts()).toHaveLength(2);
    expect(document.getElementById(parts()[1])?.getAttribute('alt')).toBe('paid');
  });

  it('names a merged reading by a part that appears in a frame', async () => {
    const { container } = await mounted(
      () =>
        new MergeSemantics(
          column(
            text('Total'),
            moving((value) =>
              value > 0.4 ? column(text('12'), text('euros')) : column(text('none')),
            ),
          ),
        ) as never,
    );
    const group = () => container.querySelector('[role="group"]')!;
    expect(nameOf(group())).toBe('Total none');
    await frame(100);
    expect(nameOf(group())).toBe('Total 12 euros');
  });

  it('lifts the box a control holds when it changes places in a frame', async () => {
    const box = () =>
      new Box(new BoxStyle({ width: 10 } as never), text('x') as never) as unknown as VisualNode;
    const { page, container } = await mounted(
      () =>
        new Pressable(
          moving((value) => (value > 0.4 ? new InView(box() as never, () => {}) : box())) as never,
          () => {},
        ) as never,
    );
    await frame(100);
    expect(container.querySelector('.eq-lift')).not.toBeNull();
    await heldToARender(page, container);
  });

  it('makes a scroller a Tab stop from the frame in which nothing inside takes the keyboard', async () => {
    const { page, container } = await mounted(
      () =>
        new ScrollView(
          moving((value) =>
            value > 0.4 ? text('gone') : new Pressable(text('press') as never, () => {}),
          ) as never,
        ) as never,
    );
    await frame(100);
    await heldToARender(page, container);
    expect(container.querySelector('[tabindex="0"]')).not.toBeNull();
  });

  it('fills a scroller from the frame in which its item states no height of its own', async () => {
    const { page, container } = await mounted(
      () =>
        new ScrollView(
          moving(
            (value) =>
              new Box(
                new BoxStyle((value > 0.4 ? { width: 20 } : { width: 20, height: 40 }) as never),
                text('x') as never,
              ),
          ) as never,
          'vertical',
          { fillViewport: true },
        ) as never,
    );
    await frame(100);
    await heldToARender(page, container);
  });

  it('keeps what a scroller fills from shrinking, from the frame in which it stops saying so itself', async () => {
    const width = (value: number) => (value > 0.4 ? { kind: 'windowMinus', value: 0 } : 20);
    const { page, container } = await mounted(
      () =>
        new ScrollView(
          moving(
            (value) => new Box(new BoxStyle({ width: width(value) } as never), text('x') as never),
          ) as never,
          'vertical',
          { fillViewport: true },
        ) as never,
    );
    await frame(100);
    await heldToARender(page, container);
  });

  it('keeps it for a builder inside another whose own run is over', async () => {
    const width = (value: number) => (value > 0.6 ? { kind: 'windowMinus', value: 0 } : 20);
    const inner = () =>
      moving(
        (value) => new Box(new BoxStyle({ width: width(value) } as never), text('x') as never),
      );
    const { page, container } = await mounted(
      () =>
        new ScrollView(moving(inner, null, 100) as never, 'vertical', {
          fillViewport: true,
        }) as never,
    );
    // The render finds the outer run at rest, owing only its end: the frame after it is the inner builder's alone.
    clock = 100;
    page.again();
    await settled();
    await frame(150);
    await heldToARender(page, container);
  });

  it('keeps the name a label beside it gives a field', async () => {
    const { page, container } = await mounted(() =>
      column(
        new LabelPart(text('Email')),
        moving((value) => new TextEntry(`${value}`, () => {})),
      ),
    );
    expect(nameOf(input(container))).toBe('Email');
    for (const ms of [100, 150]) {
      await frame(ms);
      expect(nameOf(input(container))).toBe('Email');
    }
    await heldToARender(page, container);
  });

  it('gives a field that appears in a frame the name a label beside the builder says', async () => {
    const { container } = await mounted(() =>
      column(
        new LabelPart(text('Email')),
        moving((value) => (value > 0.4 ? new TextEntry('', () => {}) : text('before'))),
      ),
    );
    await frame(100);
    expect(nameOf(input(container))).toBe('Email');
  });

  it('keeps the name when a component in it draws of its own accord after a frame', async () => {
    const { container } = await mounted(() =>
      column(
        new LabelPart(text('Email')),
        moving(() => new Told((parts) => column(new TextEntry(`${parts}`, () => {})))),
      ),
    );
    await frame(100);
    Told.kept!.show(2);
    await settled();
    expect(input(container).value).toBe('2');
    expect(nameOf(input(container))).toBe('Email');
  });

  it('gives a field a builder inside another first shows the name of the label beside them', async () => {
    const { container } = await mounted(() =>
      column(
        new LabelPart(text('Email')),
        moving(
          () => moving((value) => (value > 0.7 ? new TextEntry('', () => {}) : text('before'))),
          null,
          100,
        ),
      ),
    );
    await frame(50);
    await frame(100);
    await frame(116);
    await frame(150);
    expect(nameOf(input(container))).toBe('Email');
  });

  it('names the field beside it by a label it holds', async () => {
    const { container } = await mounted(() =>
      column(
        moving((value) => new LabelPart(text(`Email ${value}`))),
        new TextEntry('', () => {}),
      ),
    );
    expect(nameOf(input(container))).toBe('Email 0');
    await frame(100);
    expect(nameOf(input(container))).toBe('Email 0.5');
  });

  it('names the field beside it by its label, wherever in it the label stands', async () => {
    const box = () => new Box(new BoxStyle({ width: 10 } as never), text('Step 1') as never);
    const { page, container } = await mounted(() =>
      column(
        moving((value) => {
          const label = new LabelPart(text('Email'));
          return value > 0.4 ? column(box(), label) : column(label, box());
        }),
        new TextEntry('', () => {}),
      ),
    );
    expect(nameOf(input(container))).toBe('Email');
    await frame(100);
    expect(nameOf(input(container))).toBe('Email');
    await heldToARender(page, container);
  });

  it('names the field by its label when what stood before the label draws nothing any more', async () => {
    const box = () => new Box(new BoxStyle({ width: 10 } as never), text('Step 1') as never);
    const { page, container } = await mounted(() =>
      column(
        moving((value) => {
          const label = new LabelPart(text('Email'));
          const none = new Nothing(null);
          return value > 0.4 ? column(box(), label, none) : column(none, label, box());
        }),
        new TextEntry('', () => {}),
      ),
    );
    expect(nameOf(input(container))).toBe('Email');
    await frame(100);
    expect(nameOf(input(container))).toBe('Email');
    await heldToARender(page, container);
  });

  it('is named by a label outside the component that holds the builder', async () => {
    class Holds extends StatefulComponent {
      adoptConfig(): void {}
      build(): VisualNodeValue {
        return moving((value) =>
          value > 0.4 ? new TextEntry('', () => {}) : text('before'),
        ) as unknown as VisualNodeValue;
      }
    }
    const { container } = await mounted(() => column(new LabelPart(text('Email')), new Holds()));
    await frame(100);
    expect(nameOf(input(container))).toBe('Email');
  });
});

describe('a builder inside another, on a frame the other hands to the page', () => {
  /** A builder over a second that shows `inside` from 100 ms on, so what is inside asks for its frames after it. */
  const later = (inside: () => VisualNode) =>
    mounted(() =>
      column(moving((value) => (value >= 0.1 ? inside() : text('before')), null, 1000)),
    );

  it('draws what first appears in it once', async () => {
    const { page, container } = await later(() =>
      moving((value) => (value > 0.4 ? column(text('one'), text('two')) : column(text('one')))),
    );
    await frame(100, 4);
    expect(container.textContent).toBe('one');
    await frame(230, 4);
    expect(container.textContent).toBe('onetwo');
    await heldToARender(page, container);
  });

  it('leaves the frames of a builder elsewhere on the page alone', async () => {
    const { page, container } = await mounted(() =>
      column(
        new Nothing(
          column(
            new MergeSemantics(
              column(
                text('Total'),
                moving((value) => (value > 0.4 ? column(text('12')) : column())),
              ) as never,
            ),
          ),
        ),
        moving((value) => text(`${value}`)),
      ),
    );
    const whole = vi.spyOn(page, 'render');
    await frame(100);
    expect(container.textContent).toBe('Total120.5');
    expect(whole).not.toHaveBeenCalled();
  });

  it('tells its end once, after the page drew the value it rests at', async () => {
    const said: string[] = [];
    const { container } = await later(() =>
      moving(
        (value) => (value === 1 ? column(text('one'), text('two')) : column(text('one'))),
        () => said.push(container.textContent ?? ''),
      ),
    );
    await frame(100, 4);
    for (const ms of [310, 326, 342]) await frame(ms, 4);
    expect(said).toEqual(['onetwo']);
  });
});

describe('what an AnimatedBuilder draws, once a frame is written', () => {
  it('paints a canvas at each value', async () => {
    const { container } = await mounted(() =>
      column(
        moving(
          (value) =>
            new Canvas((p) => p.fillCircle(new Point(50, 50), 5 + 10 * value, INK as never)),
        ),
      ),
    );
    const radius = () => container.querySelector('circle')?.getAttribute('r');
    const seen = [radius()];
    for (const ms of [100, 200]) {
      await frame(ms);
      seen.push(radius());
    }
    expect(seen).toEqual(['5', '10', '15']);
  });

  it('measures a layout builder that first appears in a frame', async () => {
    const { container } = await mounted(() =>
      column(
        moving((value) => (value > 0.4 ? new LayoutBuilder(() => text('inside')) : text('before'))),
      ),
    );
    expect(container.textContent).toBe('before');
    await frame(100);
    expect(container.textContent).toBe('inside');
  });

  it('lays a layout builder out again for a room given after a frame', async () => {
    const resized: Array<() => void> = [];
    vi.stubGlobal(
      'ResizeObserver',
      class {
        constructor(told: () => void) {
          resized.push(told);
        }
        observe(): void {}
        disconnect(): void {}
      },
    );
    const { container } = await mounted(() =>
      column(moving(() => new LayoutBuilder((room) => text(`${room.maxWidth}`)))),
    );
    // A box is measured with its content taken out, twice, so a side that does not move is its parent's.
    expect(container.textContent).toBe('100');
    await frame(100);
    vi.spyOn(Element.prototype, 'getBoundingClientRect').mockReturnValue(
      new DOMRect(0, 0, 60, 100),
    );
    for (const told of resized) told();
    await settled();
    expect(container.textContent).toBe('60');
  });

  it('watches what first appears in a frame', async () => {
    const watched: Element[] = [];
    vi.stubGlobal(
      'IntersectionObserver',
      class {
        observe(target: Element): void {
          watched.push(target);
        }
        disconnect(): void {}
      },
    );
    const { container } = await mounted(() =>
      column(
        moving((value) =>
          value > 0.4 ? new InView(text('seen') as never, () => {}) : text('before'),
        ),
      ),
    );
    await frame(100);
    expect(watched).toEqual([container.querySelector('[data-eq-inview]')]);
  });

  it('places the children of a custom layout that first appears in a frame, and shows it', async () => {
    const { container } = await mounted(() =>
      column(moving((value) => (value > 0.4 ? stacked('one', 'two') : text('before')))),
    );
    expect(container.querySelector('[data-eq-custom-layout]')).toBeNull();
    await frame(100);
    const box = container.querySelector<HTMLElement>('[data-eq-custom-layout]')!;
    expect(box.style.visibility).toBe('visible');
    // Every box measures 100 tall here, so the second stands under the first.
    expect(Array.from(box.children, (child) => (child as HTMLElement).style.top)).toEqual([
      '0px',
      '100px',
    ]);
  });

  it('tells a scroll view that first appears in a frame its room, and starts it at its offset', async () => {
    roomOf(400, 300);
    const told: number[] = [];
    const { container } = await mounted(() =>
      column(
        moving((value) =>
          value > 0.4
            ? new ScrollView(text('rows') as never, 'vertical', {
                offset: 40,
                onViewportChanged: (room) => told.push(room.height),
              })
            : text('before'),
        ),
      ),
    );
    await frame(100);
    expect(told).toEqual([300]);
    expect(container.querySelector('[data-eq-scroll]')!.scrollTop).toBe(40);
  });

  it('tells a table that first appears in a frame its room', async () => {
    roomOf(400, 300);
    const told: string[] = [];
    await mounted(() =>
      column(
        moving((value) =>
          value > 0.4
            ? new TableViewport(
                new UniformTableSpans(1000, 28),
                new UniformTableSpans(100, 96),
                new TableScroll(),
                { onViewportChanged: (room: Size) => told.push(`${room.width}x${room.height}`) },
              )
            : text('before'),
        ),
      ),
    );
    await frame(100);
    // Less the 12 its own scrollbar takes on each axis.
    expect(told).toEqual(['388x288']);
  });

  it('posts to the document of a web frame that first appears in a frame', async () => {
    const inside = { postMessage: vi.fn() };
    // The test's document refuses to load an address into a frame, and says so on the console.
    vi.spyOn(console, 'error').mockImplementation(() => {});
    vi.spyOn(HTMLIFrameElement.prototype, 'contentWindow', 'get').mockReturnValue(inside as never);
    await mounted(() =>
      column(
        moving((value) =>
          value > 0.4
            ? new WebFrame(
                WebContent.url('/edit'),
                'Site',
                3,
                undefined,
                null,
                new FramePost(1, 'refresh', ''),
              )
            : text('before'),
        ),
      ),
    );
    expect(inside.postMessage).not.toHaveBeenCalled();
    await frame(100);
    expect(inside.postMessage).toHaveBeenCalledTimes(1);
  });

  it('moves the focus into a dialog that appears in a frame, and back when it leaves in one', async () => {
    const { container } = await mounted(() =>
      column(
        new Pressable(text('opener') as never, () => {}),
        moving((value) =>
          value > 0.4 && value < 0.9
            ? new Overlay(new Pressable(text('ok') as never, () => {}) as never)
            : text('page'),
        ),
      ),
    );
    const [opener] = container.querySelectorAll('button');
    opener.focus();
    await frame(100);
    await frame(110);
    expect(document.activeElement?.textContent).toBe('ok');
    await frame(200);
    await frame(210);
    expect(document.activeElement).toBe(opener);
  });

  it('puts a panel that starts to glide open in a frame over the page', async () => {
    const raised: string[] = [];
    vi.spyOn(HTMLElement.prototype, 'offsetWidth', 'get').mockReturnValue(100);
    vi.spyOn(HTMLElement.prototype, 'offsetHeight', 'get').mockReturnValue(100);
    HTMLElement.prototype.showPopover = function (this: HTMLElement): void {
      raised.push(this.textContent!);
    };
    const panel = (open: boolean) =>
      new Anchored(
        ...([text('a'), text('it'), 'bottomStart', null, 4, open, null] as never as [never, never]),
        ...([
          false,
          false,
          'none',
          -1,
          false,
          null,
          new TransitionSpec(LINEAR as never, 120),
        ] as never[]),
      );
    try {
      await mounted(() => column(moving((value) => panel(value > 0.4))));
      expect(raised).toEqual([]);
      await frame(100);
      expect(raised).toContain('it');
    } finally {
      delete (HTMLElement.prototype as Partial<HTMLElement>).showPopover;
    }
  });

  it('leaves the focus an end asks for to the render the end asks for', async () => {
    resetFocusManager();
    installFocusManager();
    const field = new FocusNode();
    let opened = false;
    const { page } = await mounted(() => {
      const control = new Focus(new Pressable(text('field') as never, () => {}) as never, field);
      const ends = moving(
        (value) => text(`${value}`),
        () => {
          opened = true;
          page.again();
          field.requestFocus();
        },
      );
      return opened ? column(ends, column(control)) : column(ends, control);
    });
    await frame(200);
    expect(document.activeElement?.textContent).toBe('field');
    expect(field.hasFocus).toBe(true);
    resetFocusManager();
  });

  it('answers a chord with the handler of the latest frame, and binds it once', async () => {
    const pressed: number[] = [];
    const { page } = await mounted(() =>
      column(
        moving(
          (value) =>
            new Shortcut(text('x') as never, new KeyChord('k') as never, () => pressed.push(value)),
        ),
      ),
    );
    await frame(100);
    await frame(150);
    expect(activeShortcuts()).toHaveLength(1);
    activeShortcuts()[0].handler();
    expect(pressed).toEqual([0.75]);
    page.again();
    await settled();
    expect(activeShortcuts()).toHaveLength(1);
  });

  it('binds a chord once when the page draws the frame by the component that holds it', async () => {
    const { page, container } = await mounted(() =>
      column(
        new Told(() =>
          column(
            new ScrollView(
              moving((value) => {
                const holds =
                  value > 0.4 ? text('gone') : new Pressable(text('press') as never, () => {});
                return new Shortcut(holds as never, new KeyChord('k') as never, () => {});
              }) as never,
            ),
          ),
        ),
      ),
    );
    const builds = page.builds;
    await frame(100);
    expect(container.querySelector('[tabindex="0"]')).not.toBeNull();
    expect(page.builds).toBe(builds);
    expect(activeShortcuts()).toHaveLength(1);
  });

  it('draws what first appears where the builder drew nothing', async () => {
    const { page, container } = await mounted(() =>
      column(moving((value) => new Nothing(value > 0.4 ? text(`${value}`) : null))),
    );
    expect(container.textContent).toBe('');
    await frame(100);
    expect(container.textContent).toBe('0.5');
    await heldToARender(page, container);
  });

  it('leaves nothing where the builder draws nothing from a frame on', async () => {
    const { page, container } = await mounted(() =>
      column(moving((value) => new Nothing(value > 0.4 ? null : text(`${value}`)))),
    );
    expect(container.textContent).toBe('0');
    await frame(100);
    expect(container.textContent).toBe('');
    await heldToARender(page, container);
  });

  it('binds a chord that first appears in a frame', async () => {
    await mounted(() =>
      column(
        moving((value) =>
          value > 0.4
            ? new Shortcut(text('x') as never, new KeyChord('k') as never, () => {})
            : text('x'),
        ),
      ),
    );
    expect(activeShortcuts()).toHaveLength(0);
    await frame(100);
    expect(activeShortcuts()).toHaveLength(1);
    await frame(150);
    expect(activeShortcuts()).toHaveLength(1);
  });

  it('binds a chord that first answers in a frame, in its place among the others', async () => {
    const pressed: string[] = [];
    const chord = () => new KeyChord('k') as never;
    await mounted(() =>
      column(
        moving(
          (value) =>
            new Shortcut(
              text('x') as never,
              chord(),
              () => pressed.push('inside'),
              false,
              value > 0.4,
            ),
        ),
        new Shortcut(text('y') as never, chord(), () => pressed.push('beside')),
      ),
    );
    expect(activeShortcuts()).toHaveLength(1);
    await frame(100);
    for (const binding of activeShortcuts()) binding.handler();
    expect(pressed).toEqual(['inside', 'beside']);
  });
});

describe('the components in an AnimatedBuilder, on a frame', () => {
  it('mounts one that appears and takes one that leaves', async () => {
    await mounted(() =>
      column(moving((value) => (value > 0.4 && value < 0.9 ? new Told() : text('before')))),
    );
    expect(Told.log).toEqual([]);
    await frame(100);
    expect(Told.log).toEqual(['mounts']);
    await frame(200);
    expect(Told.log).toEqual(['mounts', 'leaves']);
  });

  it('takes the components of a panel that closes', async () => {
    await mounted(() =>
      column(
        moving(
          (value) =>
            new Anchored(
              text('anchor') as never,
              new Told() as never,
              'bottomStart',
              null,
              4,
              value < 0.4,
            ),
        ),
      ),
    );
    expect(Told.log).toEqual(['mounts']);
    await frame(100);
    expect(Told.log).toEqual(['mounts', 'leaves']);
  });

  it('leaves what an open panel beside it holds', async () => {
    const { container } = await mounted(() =>
      column(
        new Anchored(text('anchor') as never, new Told() as never, 'bottomStart', null, 4, true),
        moving((value) => text(`${value}`)),
      ),
    );
    await frame(100);
    expect(container.textContent).toContain('0.5');
    expect(Told.log).toEqual(['mounts']);
  });

  it('draws on over what a component in it drew of its own accord', async () => {
    const { container } = await mounted(() =>
      column(
        moving(
          () =>
            new Told((parts) => column(...Array.from({ length: parts }, (_, i) => text(`${i}`)))),
        ),
      ),
    );
    await frame(50);
    Told.kept!.show(3);
    await settled();
    expect(container.textContent).toBe('012');
    await frame(100);
    expect(container.textContent).toBe('012');
    Told.kept!.show(1);
    await settled();
    await frame(150);
    expect(container.textContent).toBe('0');
  });
});

describe('the end of a run', () => {
  it('is told when a render lands between it and the next frame', async () => {
    const ended = vi.fn();
    const { page } = await mounted(() => column(moving((value) => text(`${value}`), ended)));
    await frame(190);
    clock = 203;
    page.again();
    await settled();
    expect(ended).not.toHaveBeenCalled();
    await frame(206);
    expect(ended).toHaveBeenCalledTimes(1);
    await frame(222);
    expect(ended).toHaveBeenCalledTimes(1);
    expect(queue).toHaveLength(0);
  });

  it('is told once with a label naming what the builder draws', async () => {
    const ended = vi.fn();
    const { container } = await mounted(() =>
      column(
        new LabelPart(text('Email')),
        moving((value) => new TextEntry(`${value}`, () => {}), ended),
      ),
    );
    for (const ms of [100, 200, 216, 232]) await frame(ms);
    expect(input(container).value).toBe('1');
    expect(ended).toHaveBeenCalledTimes(1);
    expect(queue).toHaveLength(0);
  });
});

describe('what a frame costs', () => {
  it('builds no component above and lowers the builder alone, whatever stands around it', async () => {
    const { page } = await mounted(() =>
      column(
        new Told(),
        moving(
          (value) => new Shortcut(text(`${value}`) as never, new KeyChord('k') as never, () => {}),
        ),
        new LabelPart(text('Email')),
        moving((value) => new TextEntry(`${value}`, () => {})),
        new Pressable(
          moving(
            (value) => new Box(new BoxStyle({ width: 10 + value } as never), text('x') as never),
          ) as never,
          () => {},
        ),
      ),
    );
    const [builds, lowerings] = [page.builds, componentLowerings()];
    for (const ms of [50, 100, 150, 200]) await frame(ms);
    expect(page.builds).toBe(builds);
    expect(componentLowerings()).toBe(lowerings);
  });

  it('builds no component above for the frame that asks the page, either', async () => {
    const { page, container } = await mounted(() =>
      column(
        new LabelPart(text('Email')),
        moving((value) => (value > 0.4 ? new TextEntry('', () => {}) : text('before'))),
      ),
    );
    const builds = page.builds;
    for (const ms of [50, 100, 150]) await frame(ms);
    expect(nameOf(input(container))).toBe('Email');
    expect(page.builds).toBe(builds);
  });

  it('draws in a bridge nothing renders again', async () => {
    const container = document.createElement('div');
    document.body.appendChild(container);
    const bridge = new VisualNodeComponent(
      column(
        new LabelPart(text('Email')),
        moving((value) => (value > 0.4 ? new TextEntry(`${value}`, () => {}) : text('before'))),
      ) as never,
    );
    const { getReconciler } = await import('../dom/reconciler');
    container.appendChild(getReconciler().createDomElement(bridge.render()));
    await settled();
    await frame(0);
    await frame(100);
    expect(input(container).value).toBe('0.5');
  });
});

describe('a builder in a section of other colours', () => {
  // The section's own background, which a page around it reads as a colour of no theme (#2310, #2311).
  const PLUM = new ColorToken({ r: 90, g: 20, b: 80, a: 255 } as never, { r: 240, g: 200, b: 235, a: 255 } as never);
  const BRAND = { ...photonTheme, textPrimary: PLUM, background: PLUM } as AppTheme;
  const panel = (value: number): VisualNode => {
    const style = Object.assign(new BoxStyle(), { background: PLUM, opacity: value });
    return new Box(style, text('panel') as never) as unknown as VisualNode;
  };
  const classesOf = (element: Element): string[] => [...element.classList].sort();

  it('draws each frame in the colours of the section, inside the scope the page wrote', async () => {
    const { container } = await mounted(() => new Theme(BRAND, moving(panel) as never) as unknown as VisualNode);
    await frame(100);
    const scoped = container.querySelector(`.${COLOR_SCOPE}`)!;
    const drawn = classesOf(scoped.firstElementChild!);

    const rendered = await mounted(() => new Theme(BRAND, panel(0.5) as never) as unknown as VisualNode);
    const whole = classesOf(rendered.container.querySelector(`.${COLOR_SCOPE}`)!);

    expect(scoped.textContent).toBe('panel');
    expect(drawn, 'the frame drew it').not.toContain(COLOR_SCOPE);
    expect(whole, 'a frame reads a colour as a render does').toEqual(expect.arrayContaining(drawn));
  });
});

describe('a component lowered alone', () => {
  it('gives a field it first shows the name a label beside it says', async () => {
    const { container } = await mounted(() =>
      column(
        new LabelPart(text('Email')),
        new Told((parts) => (parts > 1 ? (new TextEntry('', () => {}) as never) : text('before'))),
      ),
    );
    Told.kept!.show(2);
    await settled();
    expect(nameOf(input(container))).toBe('Email');
  });

  // A shortcut that comes in a frame is the page's to declare, so the component above the builder is lowered again alone, and
  // a layer's stands where the last frame left it (#3391).
  for (const [holder, hold] of Object.entries({
    'an overlay': (holds: VisualNode) => new Overlay(holds as never),
    'an open panel': (holds: VisualNode) =>
      new Anchored(text('anchor') as never, holds as never, 'bottomStart', null, null, true),
    'another builder': (holds: VisualNode) => new AnimatedBuilder(1, () => holds),
  }))
    it(`draws a frame that brings a shortcut, in a component ${holder} holds`, async () => {
      const { page, container } = await mounted(
        () =>
          hold(
            column(
              new Nothing(
                column(
                  moving((value) =>
                    value > 0.4
                      ? new Shortcut(text('after') as never, new KeyChord('k') as never, () => {})
                      : text('before'),
                  ),
                ),
              ),
            ),
          ) as unknown as VisualNode,
      );
      expect(document.body.textContent).toContain('before');
      await frame(100);
      expect(document.body.textContent).toContain('after');
      expect(page.builds).toBe(1);
      await heldToARender(page, container);
    });
});
