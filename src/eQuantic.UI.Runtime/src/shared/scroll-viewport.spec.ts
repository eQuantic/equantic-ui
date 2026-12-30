/**
 * The ScrollView's web out-channels — the half a WINDOWED LIST lives on. The native realizer has
 * reported (offset, viewport) all along; these specs conduct the DOM side: the scroll event feeds
 * `onScrolled`, the after-pass sweep measures the viewport and adopts the initial offset ONCE
 * (the browser owns the position after that — re-applying would fight the user).
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { lowerVisualNode, type LoweringContext } from './lowering';
import type { ScrollViewNode } from './nodes';
import { commitScrollViewports, declareScrollViewport, scheduleScrollViewportCommit } from './scroll-viewports';
import { photonTheme } from './design-system.generated';
import { effectiveStyle } from './style-atomizer';
import { registerSurface } from './surfaces';
import type { HtmlNode } from '../core/types';
import type { GlidingView } from '../dom/glide';
import { positionsOf, rendersOfOnePage } from './test-positions';
import { AdaptiveNode, Column, Drawing, Flexible, Image, Pinned, Row, Text } from './vocabulary';
import { Canvas } from './canvas-node';
import { WebFrame } from './web-frame-node';
import { ImageSource, SizeValue, WebContent } from './value-types';

function context(): LoweringContext {
  return { textPrimary: photonTheme.textPrimary } as LoweringContext;
}

/** A render after a render of one page: see `rendersOfOnePage`. */
function keptRenders(): (node: ScrollViewNode) => HtmlNode {
  const render = rendersOfOnePage();
  return (node) => render(() => lowerVisualNode(node, context()));
}

function scrollNode(overrides: Partial<ScrollViewNode>): ScrollViewNode {
  return {
    nodeKind: 'scrollView',
    child: { nodeKind: 'column', children: [] } as never,
    axis: 'vertical',
    ...overrides,
  } as ScrollViewNode;
}

describe('ScrollView web out-channels', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
  });

  it('feeds onScrolled from the scroll event', () => {
    const seen: number[] = [];
    const lowered = lowerVisualNode(scrollNode({ onScrolled: (o) => seen.push(o) }), context());

    const handler = (lowered as { events: Record<string, (e: Event) => void> }).events['scroll'];
    expect(handler).toBeDefined();

    const el = document.createElement('div');
    Object.defineProperty(el, 'scrollTop', { value: 240 });
    handler({ target: el } as unknown as Event);

    expect(seen).toEqual([240]);
  });

  /** A scroller for what was lowered, with a box as tall as `clientHeight`. */
  const scrollerOf = (lowered: unknown, clientHeight: number): HTMLElement => {
    const el = document.createElement('div');
    el.setAttribute('data-eq-scroll', (lowered as HtmlNode).attributes['data-eq-scroll']!);
    Object.defineProperty(el, 'clientHeight', { value: clientHeight, configurable: true });
    document.body.append(el);
    return el;
  };

  it('says where the view stands as it comes on screen, once', () => {
    const render = keptRenders();
    const seen: number[] = [];
    const node = () => scrollNode({ onScrolled: (o) => seen.push(o) });
    scrollerOf(render(node()), 400);
    commitScrollViewports();
    expect(seen).toEqual([0]);

    render(node());
    commitScrollViewports();
    expect(seen).toEqual([0]);
  });

  it('says where a reader had scrolled the view before the code of its page came', () => {
    const seen: number[] = [];
    const lowered = keptRenders()(scrollNode({ onScrolled: (o) => seen.push(o) }));
    scrollerOf(lowered, 400).scrollTop = 3000;
    commitScrollViewports();
    expect(seen).toEqual([3000]);
  });

  it('says where a request took a view just mounted, and not where it was before', () => {
    const seen: number[] = [];
    const lowered = keptRenders()(
      scrollNode({ onScrolled: (o) => seen.push(o), request: { version: 1, offset: 900 } as never }),
    );
    scrollerOf(lowered, 400);
    commitScrollViewports();
    expect(seen).toEqual([900]);
  });

  it('says nothing for a view with no box, and speaks once it has one', () => {
    const render = keptRenders();
    const seen: number[] = [];
    const node = () => scrollNode({ onScrolled: (o) => seen.push(o) });
    const el = scrollerOf(render(node()), 0);
    commitScrollViewports();
    expect(seen).toEqual([]);

    Object.defineProperty(el, 'clientHeight', { value: 400, configurable: true });
    render(node());
    commitScrollViewports();
    expect(seen).toEqual([0]);
  });

  it('reports the measured viewport after the pass, only when it changes', () => {
    const render = keptRenders();
    const seen: number[] = [];
    const lowered = render(
      scrollNode({ onViewportChanged: (viewport) => seen.push(viewport.height) }));
    const path = (lowered as { attributes: Record<string, string> }).attributes['data-eq-scroll'];
    expect(path).toBeDefined();

    const el = document.createElement('div');
    el.setAttribute('data-eq-scroll', path);
    Object.defineProperty(el, 'clientHeight', { value: 400, configurable: true });
    document.body.append(el);

    commitScrollViewports();
    expect(seen).toEqual([400]);

    // The next pass re-declares; an unchanged viewport stays silent.
    render(scrollNode({ onViewportChanged: (viewport) => seen.push(viewport.height) }));
    commitScrollViewports();
    expect(seen).toEqual([400]);

    // A real change (the window resized) reports again.
    render(scrollNode({ onViewportChanged: (viewport) => seen.push(viewport.height) }));
    Object.defineProperty(el, 'clientHeight', { value: 300, configurable: true });
    commitScrollViewports();
    expect(seen).toEqual([400, 300]);
  });

  /**
   * A scrollbar that takes space, over content whose height follows the width it is laid out in (#2066): neither width is
   * true to itself, and a grid that was told each one built again for as long as the page stood open.
   */
  it('settles on the width beside a scrollbar that comes and goes with what is laid out in it', () => {
    const render = keptRenders();
    const seen: number[] = [];
    const node = () => scrollNode({ onViewportChanged: (viewport) => seen.push(viewport.width) });
    const lowered = render(node());
    const el = document.createElement('div');
    el.setAttribute('data-eq-scroll', (lowered as { attributes: Record<string, string> }).attributes['data-eq-scroll']);
    document.body.append(el);
    // The view's own box, and the room in it: whole, or what a scrollbar of 15 leaves.
    const pass = (room: number, box = 680) => {
      Object.defineProperty(el, 'offsetWidth', { value: box, configurable: true });
      Object.defineProperty(el, 'offsetHeight', { value: 400, configurable: true });
      Object.defineProperty(el, 'clientWidth', { value: room, configurable: true });
      Object.defineProperty(el, 'clientHeight', { value: 400, configurable: true });
      render(node());
      commitScrollViewports();
    };

    // Laid out in 680 it overflows and the bar comes, laid out in 665 it fits and the bar goes, and so on.
    for (const room of [680, 665, 680, 665, 680, 665, 680]) pass(room);
    expect(seen).toEqual([680, 665, 680, 665]);

    // The box is what lets go of it: a view made wider is asked again.
    pass(765, 780);
    pass(780, 780);
    expect(seen).toEqual([680, 665, 680, 665, 765, 780]);
  });

  /**
   * A view made wider by exactly a scrollbar's width, whose content then grows past it once: the bar that comes leaves the
   * room the smaller box had, and that is no going back and forth, so the room is still reported when the bar goes.
   */
  it('does not take the room of an earlier box for a scrollbar that comes and goes', () => {
    const render = keptRenders();
    const seen: number[] = [];
    const node = () => scrollNode({ onViewportChanged: (viewport) => seen.push(viewport.width) });
    const lowered = render(node());
    const el = document.createElement('div');
    el.setAttribute('data-eq-scroll', (lowered as { attributes: Record<string, string> }).attributes['data-eq-scroll']);
    document.body.append(el);
    for (const [room, box] of [[680, 680], [695, 695], [680, 695], [695, 695]]) {
      Object.defineProperty(el, 'offsetWidth', { value: box, configurable: true });
      Object.defineProperty(el, 'offsetHeight', { value: 400, configurable: true });
      Object.defineProperty(el, 'clientWidth', { value: room, configurable: true });
      Object.defineProperty(el, 'clientHeight', { value: 400, configurable: true });
      render(node());
      commitScrollViewports();
    }

    expect(seen).toEqual([680, 695, 680, 695]);
  });

  /**
   * Both extents of the room inside the scroller (#2066): a sliver that lays tiles across a vertical view needs its
   * width, so a view that only widens reports again, where comparing the extent along the axis alone said nothing.
   */
  it('reports its size, and again when only its width changes', () => {
    const render = keptRenders();
    const seen: { width: number; height: number }[] = [];
    const report = (viewport: { width: number; height: number }) =>
      seen.push({ width: viewport.width, height: viewport.height });
    const lowered = render(scrollNode({ onViewportChanged: report }));
    const el = document.createElement('div');
    el.setAttribute('data-eq-scroll', (lowered as { attributes: Record<string, string> }).attributes['data-eq-scroll']);
    Object.defineProperty(el, 'clientWidth', { value: 300, configurable: true });
    Object.defineProperty(el, 'clientHeight', { value: 400, configurable: true });
    document.body.append(el);

    commitScrollViewports();
    expect(seen).toEqual([{ width: 300, height: 400 }]);

    render(scrollNode({ onViewportChanged: report }));
    Object.defineProperty(el, 'clientWidth', { value: 500, configurable: true });
    commitScrollViewports();
    expect(seen).toEqual([
      { width: 300, height: 400 },
      { width: 500, height: 400 },
    ]);
  });

  /**
   * The pass ends while its tree is still a value, and the render manager writes it after. The
   * commit ran at the end of the pass and measured the tree BEFORE, so a scroll view seen for the
   * first time was measured by the pass after it, and a pass that resized a viewport reported the
   * old size.
   */
  it('measures the viewport the pass WROTE, not the one before it', async () => {
    const seen: number[] = [];
    const lowered = lowerVisualNode(
      scrollNode({ onViewportChanged: (viewport) => seen.push(viewport.height) }),
      context(),
    );
    const path = (lowered as { attributes: Record<string, string> }).attributes['data-eq-scroll'];
    scheduleScrollViewportCommit();

    // The element arrives the way a rendered one does: after the pass returned.
    const el = document.createElement('div');
    el.setAttribute('data-eq-scroll', path);
    Object.defineProperty(el, 'clientHeight', { value: 400, configurable: true });
    document.body.append(el);
    expect(seen).toEqual([]);

    await Promise.resolve();

    expect(seen).toEqual([400]);
  });

  describe('a viewport that changes with no pass', () => {
    /** The observers the commit attached, each delivering by hand. */
    const observers: { target?: Element; deliver: () => void }[] = [];

    beforeEach(() => {
      observers.length = 0;
      vi.stubGlobal(
        'ResizeObserver',
        class {
          private readonly entry: { target?: Element; deliver: () => void };
          constructor(callback: ResizeObserverCallback) {
            this.entry = { deliver: () => callback([], this as unknown as ResizeObserver) };
            observers.push(this.entry);
          }
          observe(target: Element) {
            this.entry.target = target;
          }
          disconnect() {
            this.entry.target = undefined;
          }
        },
      );
    });

    afterEach(() => {
      vi.unstubAllGlobals();
    });

    /**
     * A window resized, or a splitter dragged: nothing re-renders, so nothing measured, and a code
     * editor filling an IDE's pane went on building the rows it had built for the old height.
     */
    it('reports its new size, watched from the pass that first measured it', () => {
      const seen: number[] = [];
      const lowered = lowerVisualNode(
        scrollNode({ onViewportChanged: (viewport) => seen.push(viewport.height) }),
        context(),
      );
      const path = (lowered as { attributes: Record<string, string> }).attributes['data-eq-scroll'];
      const el = document.createElement('div');
      el.setAttribute('data-eq-scroll', path);
      Object.defineProperty(el, 'clientHeight', { value: 400, configurable: true });
      document.body.append(el);
      commitScrollViewports();
      expect(seen).toEqual([400]);
      expect(observers).toHaveLength(1);
      expect(observers[0].target).toBe(el);

      Object.defineProperty(el, 'clientHeight', { value: 640, configurable: true });
      observers[0].deliver();
      expect(seen).toEqual([400, 640]);

      // A pane dragged wider and no taller is a new size too (#2066).
      Object.defineProperty(el, 'clientWidth', { value: 500, configurable: true });
      observers[0].deliver();
      expect(seen).toEqual([400, 640, 640]);

      // Once per element, however many passes declare it again.
      lowerVisualNode(scrollNode({ onViewportChanged: (viewport) => seen.push(viewport.height) }), context());
      commitScrollViewports();
      expect(observers).toHaveLength(1);
    });

    /**
     * A scroll view can keep its offset and stop asking for its viewport, and keep its marker with
     * the offset: its observer was left watching, told of every resize for nobody.
     */
    it('stops watching a scroll view that keeps its offset and stops asking', () => {
    const render = keptRenders();
      const lowered = render(scrollNode({ offset: 10, onViewportChanged: () => {} }));
      const path = (lowered as { attributes: Record<string, string> }).attributes['data-eq-scroll'];
      const el = document.createElement('div');
      el.setAttribute('data-eq-scroll', path);
      Object.defineProperty(el, 'clientHeight', { value: 400, configurable: true });
      document.body.append(el);
      commitScrollViewports();
      expect(observers[0].target).toBe(el);

      render(scrollNode({ offset: 10 }));
      commitScrollViewports();

      expect(observers[0].target).toBeUndefined();
    });

    /**
     * A scroll view that is simply unmounted is never resized again to find out: the first commit
     * after it left the document lets it go.
     */
    it('lets go of a scroll view that has left the document', async () => {
      const lowered = lowerVisualNode(scrollNode({ onViewportChanged: () => {} }), context());
      const path = (lowered as { attributes: Record<string, string> }).attributes['data-eq-scroll'];
      const el = document.createElement('div');
      el.setAttribute('data-eq-scroll', path);
      Object.defineProperty(el, 'clientHeight', { value: 400, configurable: true });
      document.body.append(el);
      commitScrollViewports();
      expect(observers[0].target).toBe(el);

      // The next pass lowers no scroll view at all, and the element leaves.
      el.remove();
      scheduleScrollViewportCommit();
      await Promise.resolve();

      expect(observers[0].target).toBeUndefined();
    });

    /**
     * A page has a root per page and per bridge, each with passes of its own. One root's pass lowers
     * none of another's scroll views, and letting go of every scroll view it did not declare took
     * the other root's away while it was still on screen.
     */
    it('keeps watching another root\'s scroll view through this root\'s pass', async () => {
      const lowered = lowerVisualNode(scrollNode({ onViewportChanged: () => {} }), context());
      const path = (lowered as { attributes: Record<string, string> }).attributes['data-eq-scroll'];
      const other = document.createElement('div');
      other.setAttribute('data-eq-scroll', path);
      Object.defineProperty(other, 'clientHeight', { value: 400, configurable: true });
      document.body.append(other);
      commitScrollViewports();
      expect(observers[0].target).toBe(other);

      // Another root's pass declares a scroll view of its own, at a position of its own, and none of
      // the first root's.
      const [another] = positionsOf(new Text('another root', 'bodyM'));
      const mine = document.createElement('div');
      mine.setAttribute(
        'data-eq-scroll',
        declareScrollViewport(another, { horizontal: false, onViewportChanged: () => {} })!,
      );
      Object.defineProperty(mine, 'clientHeight', { value: 300, configurable: true });
      document.body.append(mine);
      scheduleScrollViewportCommit();
      await Promise.resolve();

      expect(observers[0].target, "the first root's scroll view is still on screen").toBe(other);
      expect(observers[1].target).toBe(mine);
    });

    /**
     * A root unmounts with no pass after it, so no commit would ever notice the scroll views it took
     * away: the unmount itself lets them go.
     */
    it('lets go of the scroll views a root takes away as it unmounts', async () => {
      const { RenderManager } = await import('../dom/renderer');
      const lowered = lowerVisualNode(scrollNode({ onViewportChanged: () => {} }), context());
      const container = document.createElement('div');
      document.body.append(container);
      const renderer = new RenderManager();
      renderer.mount(lowered as never, container);
      const el = container.querySelector('[data-eq-scroll]') as HTMLElement;
      Object.defineProperty(el, 'clientHeight', { value: 400, configurable: true });
      commitScrollViewports();
      expect(observers[0].target).toBe(el);

      renderer.unmount();

      expect(observers[0].target).toBeUndefined();
      container.remove();
    });

    /**
     * Two passes that end in one task (two roots mounted together) get ONE commit. Each scheduled
     * its own, the first consumed every declaration, and the second read an empty tree and let go
     * of every scroll view on the page.
     */
    it('commits once for passes that end in the same task', async () => {
      const seen: number[] = [];
      const lowered = lowerVisualNode(scrollNode({ onViewportChanged: (viewport) => seen.push(viewport.height) }), context());
      const path = (lowered as { attributes: Record<string, string> }).attributes['data-eq-scroll'];
      const el = document.createElement('div');
      el.setAttribute('data-eq-scroll', path);
      Object.defineProperty(el, 'clientHeight', { value: 400, configurable: true });
      document.body.append(el);
      commitScrollViewports();
      expect(observers[0].target).toBe(el);

      lowerVisualNode(scrollNode({ onViewportChanged: (viewport) => seen.push(viewport.height) }), context());
      scheduleScrollViewportCommit();
      scheduleScrollViewportCommit();
      await Promise.resolve();
      await Promise.resolve();

      expect(observers[0].target).toBe(el);
    });

    /** With no queueMicrotask the commit still waits for the write, rather than measuring the tree
     * before it. */
    it('waits for the write where there is no queueMicrotask', async () => {
      vi.stubGlobal('queueMicrotask', undefined);
      const seen: number[] = [];
      const lowered = lowerVisualNode(scrollNode({ onViewportChanged: (viewport) => seen.push(viewport.height) }), context());
      const path = (lowered as { attributes: Record<string, string> }).attributes['data-eq-scroll'];
      scheduleScrollViewportCommit();

      const el = document.createElement('div');
      el.setAttribute('data-eq-scroll', path);
      Object.defineProperty(el, 'clientHeight', { value: 400, configurable: true });
      document.body.append(el);
      expect(seen).toEqual([]);

      await Promise.resolve();

      expect(seen).toEqual([400]);
    });

    it('and says nothing once the scroll view stops asking', () => {
      const seen: number[] = [];
      const lowered = lowerVisualNode(
        scrollNode({ onViewportChanged: (viewport) => seen.push(viewport.height) }),
        context(),
      );
      const path = (lowered as { attributes: Record<string, string> }).attributes['data-eq-scroll'];
      const el = document.createElement('div');
      el.setAttribute('data-eq-scroll', path);
      Object.defineProperty(el, 'clientHeight', { value: 400, configurable: true });
      document.body.append(el);
      commitScrollViewports();

      el.removeAttribute('data-eq-scroll');
      Object.defineProperty(el, 'clientHeight', { value: 640, configurable: true });
      observers[0].deliver();

      expect(seen).toEqual([400]);
      expect(observers[0].target).toBeUndefined();
    });
  });

  it('adopts the initial offset ONCE — the browser owns the position after', () => {
    const lowered = lowerVisualNode(scrollNode({ offset: 800 }), context());
    const path = (lowered as { attributes: Record<string, string> }).attributes['data-eq-scroll'];

    const el = document.createElement('div');
    el.setAttribute('data-eq-scroll', path);
    document.body.append(el);

    commitScrollViewports();
    expect(el.scrollTop).toBe(800);

    // The user scrolled; the next pass must NOT drag them back.
    el.scrollTop = 120;
    lowerVisualNode(scrollNode({ offset: 800 }), context());
    commitScrollViewports();
    expect(el.scrollTop).toBe(120);
  });

  /**
   * A request the app makes after adoption (C# `ScrollView.Request`, Flutter's `jumpTo`): honoured once
   * per version, so the reader's own scroll after it stays, and a new version moves the view again. The
   * offset alone was read on adoption and never after, so no component could scroll its view again.
   */
  it('goes where a request asks, once per version', () => {
    const render = keptRenders();
    const declare = (request?: { version: number; offset: number }) =>
      (render(scrollNode({ request })) as { attributes: Record<string, string> })
        .attributes['data-eq-scroll'];
    const el = document.createElement('div');
    el.setAttribute('data-eq-scroll', declare());
    document.body.append(el);
    commitScrollViewports();
    expect(el.scrollTop).toBe(0);

    declare({ version: 1, offset: 900 });
    commitScrollViewports();
    expect(el.scrollTop).toBe(900);

    // The reader scrolled; the same request built again moves nothing.
    el.scrollTop = 400;
    declare({ version: 1, offset: 900 });
    commitScrollViewports();
    expect(el.scrollTop).toBe(400);

    // A new version goes again.
    declare({ version: 2, offset: 60 });
    commitScrollViewports();
    expect(el.scrollTop).toBe(60);
  });

  // The offset is where a view starts, and a view drawn at 0 has started there (#2641). It asked for nothing until it was
  // built with an offset, which was taken for its first and moved it.
  it.each([
    ['nobody scrolled', 0],
    ['the reader scrolled', 300],
  ])('stays where it stands when a view drawn at 0 that %s is built again with an offset', (_, standing) => {
    const render = keptRenders();
    const el = document.createElement('div');
    document.body.append(el);
    const pass = (node: Partial<ScrollViewNode>) => {
      el.setAttribute('data-eq-scroll', render(scrollNode(node)).attributes['data-eq-scroll']!);
      commitScrollViewports();
    };
    pass({});
    el.scrollTop = standing;

    pass({ offset: 500 });
    expect(el.scrollTop).toBe(standing);
    pass({ offset: 500, request: { version: 1, offset: 200 } });
    expect(el.scrollTop, 'a request moves it, as it moves any view').toBe(200);
  });

  it('starts again at its own offset when it turns to the other axis, and shows no scroll of the one it left', () => {
    const render = keptRenders();
    const el = document.createElement('div');
    document.body.append(el);
    const standing = (node: Partial<ScrollViewNode>) => {
      el.setAttribute('data-eq-scroll', render(scrollNode(node)).attributes['data-eq-scroll']!);
      commitScrollViewports();
      return [el.scrollLeft, el.scrollTop];
    };
    const request = { version: 1, offset: 200 } as ScrollViewNode['request'];
    expect(standing({ offset: 80 })).toEqual([0, 80]);
    expect(standing({ offset: 80, request })).toEqual([0, 200]);

    // The request it honoured is honoured, on this axis as on the other.
    expect(standing({ axis: 'horizontal', offset: 40, request })).toEqual([40, 0]);
    expect(standing({ axis: 'horizontal', offset: 500, request })).toEqual([40, 0]);
    expect(standing({ axis: 'vertical', request })).toEqual([0, 0]);
  });

  it('marks every scroll view, one that asks for nothing too, for its position to adopt its element', () => {
    const lowered = lowerVisualNode(scrollNode({}), context());
    const attrs = (lowered as { attributes: Record<string, string> }).attributes;
    expect(attrs['data-eq-scroll']).toBeDefined();
  });

  it('tells a view that asks for its viewport again what it is, though it is what it was', () => {
    const render = keptRenders();
    const el = document.createElement('div');
    Object.defineProperty(el, 'clientHeight', { value: 400, configurable: true });
    document.body.append(el);
    const seen: number[] = [];
    const onViewportChanged = (viewport: { height: number }) => void seen.push(viewport.height);
    for (const node of [{ onViewportChanged }, {}, { onViewportChanged }]) {
      el.setAttribute('data-eq-scroll', render(scrollNode(node)).attributes['data-eq-scroll']!);
      commitScrollViewports();
    }
    expect(seen).toEqual([400, 400]);
  });
});

/**
 * A correction of the offset (C# `ScrollView.OffsetCorrection`, Flutter's `scrollOffsetCorrection`): a running total
 * whose changes the view moves by. happy-dom holds whatever a scroller is told, so the whole pixels a browser holds
 * are a setter that rounds; that a browser paints nothing between a resize and the corrected offset is the e2e's to
 * prove (task 6.3).
 */
describe('a scroll view takes a correction of its offset', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
  });

  /** One scroll view rendered again and again, each pass writing its marker on the element, as the reconciler does. */
  function page(standing = 1000) {
    const render = keptRenders();
    const view = scroller(standing);
    const write = (correction: number | null, overrides: Partial<ScrollViewNode> = {}, into: HTMLElement = view) => {
      const lowered = render(scrollNode({ offsetCorrection: correction, ...overrides }));
      const id = lowered.attributes['data-eq-scroll'];
      if (id === undefined) into.removeAttribute('data-eq-scroll');
      else into.setAttribute('data-eq-scroll', id);
      commitScrollViewports();
    };
    return { view, write };
  }

  /** An element 400 tall scrolled to `standing`, holding whole pixels as chromium's and firefox's scrollers do. */
  function scroller(standing: number): HTMLElement {
    const view = document.createElement('div');
    Object.defineProperty(view, 'clientHeight', { get: () => 400, configurable: true });
    Object.defineProperty(view, 'scrollHeight', { get: () => 100_000, configurable: true });
    let top = standing;
    Object.defineProperty(view, 'scrollTop', {
      get: () => top,
      set: (value: number) => {
        top = Math.round(value);
      },
      configurable: true,
    });
    document.body.append(view);
    return view;
  }

  /** Gives a scroller an end, which holds it as a browser's does, and which `is` brings nearer. */
  function endsAt(view: HTMLElement, standing: number, end: number): { is(next: number): void } {
    let top = standing;
    let last = end;
    Object.defineProperty(view, 'scrollTop', {
      get: () => top,
      set: (value: number) => {
        top = Math.max(0, Math.min(last, Math.round(value)));
      },
      configurable: true,
    });
    Object.defineProperty(view, 'scrollHeight', { get: () => last + 400, configurable: true });
    return {
      is(next: number) {
        last = next;
        top = Math.min(top, last);
      },
    };
  }

  it('moves by each change of the total, once', () => {
    const { view, write } = page();
    write(0);
    expect(view.scrollTop).toBe(1000);

    write(200);
    expect(view.scrollTop).toBe(1200);

    // The reader scrolled; the same total built again moves nothing.
    view.scrollTop = 1300;
    write(200);
    expect(view.scrollTop).toBe(1300);

    write(150);
    expect(view.scrollTop).toBe(1250);
  });

  it('moves nothing for the value it is first drawn with', () => {
    const { view, write } = page();
    write(200);
    expect(view.scrollTop).toBe(1000);

    write(250);
    expect(view.scrollTop).toBe(1050);
  });

  it('takes none while it states no total, and starts at the first one it states', () => {
    const { view, write } = page();
    write(null);
    expect(view.scrollTop).toBe(1000);

    write(200);
    expect(view.scrollTop).toBe(1000);

    write(250);
    expect(view.scrollTop).toBe(1050);
  });

  it('owes the change between two builds that pass before the first commit', () => {
    const render = keptRenders();
    const view = scroller(1000);
    render(scrollNode({ offsetCorrection: 0 }));
    const lowered = render(scrollNode({ offsetCorrection: 200 }));
    view.setAttribute('data-eq-scroll', lowered.attributes['data-eq-scroll']!);
    commitScrollViewports();

    expect(view.scrollTop).toBe(1200);
  });

  it('owes that change on an element another view gives up as well, and none of the other view\'s', () => {
    const { view, write } = page();
    write(0);
    write(500);
    expect(view.scrollTop).toBe(1500);

    const render = keptRenders();
    render(scrollNode({ offsetCorrection: 0, offset: 300 }));
    const lowered = render(scrollNode({ offsetCorrection: 200, offset: 300 }));
    view.setAttribute('data-eq-scroll', lowered.attributes['data-eq-scroll']!);
    commitScrollViewports();

    expect(view.scrollTop).toBe(500);
  });

  it('moves back when the total returns to nothing', () => {
    const { view, write } = page();
    write(0);
    write(200);
    write(0);

    expect(view.scrollTop).toBe(1000);
  });

  it('keeps what the scroller took and not what was asked, so ten steps of 0.4 move it by 4', () => {
    const { view, write } = page();
    write(0);
    for (let step = 1; step <= 10; step++) write(Math.fround(step * 0.4));

    expect(view.scrollTop).toBe(1004);
  });

  it('sends a glide of the runtime\'s own on by what the content grew, until a request takes the view elsewhere', () => {
    const { view, write } = page();
    const said: string[] = [];
    const gliding = view as GlidingView;
    gliding.__eqGlide = {
      goOn: (grown, horizontal) => void said.push(`on ${grown} ${horizontal ? 'across' : 'down'} from ${view.scrollTop}`),
      end: () => void said.push('ended'),
    };
    write(0);
    write(200);
    write(200);
    write(150);
    expect(said).toEqual(['on 200 down from 1200', 'on -50 down from 1150']);

    write(150, { request: { version: 1, offset: 300 } });
    expect(said).toEqual(['on 200 down from 1200', 'on -50 down from 1150', 'ended']);
  });

  it('ends that glide where another view takes its element', () => {
    const { view, write } = page();
    let ended = 0;
    write(0);
    (view as GlidingView).__eqGlide = { goOn: () => undefined, end: () => void ended++ };
    const lowered = keptRenders()(scrollNode({ offset: 300 }));
    view.setAttribute('data-eq-scroll', lowered.attributes['data-eq-scroll']!);
    commitScrollViewports();

    expect(ended).toBe(1);
  });

  it('counts no fraction of a pixel twice while the view is still on its way', async () => {
    let drawn = false;
    registerSurface('camera', { settle: () => undefined, owes: () => !drawn });
    const { view, write } = page();
    const content = endsAt(view, 1000, 1000);
    write(0);
    write(0.4);
    write(10.4);
    expect(view.scrollTop, 'as far as it goes for now').toBe(1000);

    drawn = true;
    content.is(2000);
    await Promise.resolve();
    expect(view.scrollTop).toBe(1010);
  });

  it('goes before a request, which wins', () => {
    const { view, write } = page();
    write(0);

    write(80, { request: { version: 1, offset: 300 } });
    expect(view.scrollTop).toBe(300);

    write(90, { request: { version: 1, offset: 300 } });
    expect(view.scrollTop).toBe(310);
  });

  // The content has moved by the time an end refuses a correction, and the reader may have scrolled since: kept, what was
  // refused would move the page again under the next box that resizes (Flutter corrects, then clamps, and owes nothing).
  it.each([
    ['the end', 2800, 50, 2800, 2300, 60, 2310],
    ['the start', 100, -200, 0, 500, -190, 510],
  ])('what %s refused of a change is let go, and the next one moves the view by itself', (_, standing, refused, left, read, next, to) => {
    const { view, write } = page(standing);
    endsAt(view, standing, 2800);
    write(0);
    write(refused);
    expect(view.scrollTop).toBe(left);

    view.scrollTop = read;
    view.dispatchEvent(new Event('scroll'));
    write(next);

    expect(view.scrollTop).toBe(to);
  });

  it.each([
    [2750, 200, 2550],
    [2800, 200, 2600],
    // 100 more went below the view, so the place it would go back to is past the end.
    [2750, 100, 2600],
  ])('from %i, cut by an end that came nearer, a shrink of %i leads to %i', (standing, shrunk, to) => {
    const { view, write } = page(standing);
    const end = endsAt(view, standing, 2800);
    write(0);

    // The box shrank: the browser pulls the scroller back at layout, and its scroll event comes a frame later.
    end.is(2600);
    expect(view.scrollTop).toBe(2600);
    write(-shrunk);
    expect(view.scrollTop).toBe(to);

    write(-shrunk - 50);
    expect(view.scrollTop).toBe(to - 50);
  });

  it('a cut the view has been heard after is where it stands', () => {
    const { view, write } = page(2800);
    const end = endsAt(view, 2800, 2800);
    write(0);
    end.is(2600);
    view.dispatchEvent(new Event('scroll'));

    write(-100);
    expect(view.scrollTop).toBe(2500);
  });

  // The position keeps where the view stands and the total it was moved by (#2641), as Photon's does, so the element it is
  // drawn in changes neither.
  it('an element newly adopted shows the view where it stood, moved by what changed since', () => {
    const { view, write } = page();
    write(0);
    write(200);
    view.remove();
    const next = scroller(0);

    write(230, {}, next);
    expect(next.scrollTop).toBe(1230);

    write(250, {}, next);
    expect(next.scrollTop).toBe(1250);
  });

  /** A view at 2750 of 2800 points, drawn again in an element whose content ends at 2600. */
  function replacedByAShorterOne() {
    const { view, write } = page(2750);
    endsAt(view, 2750, 2800);
    write(0);
    view.remove();
    const next = scroller(0);
    endsAt(next, 0, 2600);
    write(0, {}, next);
    expect(next.scrollTop).toBe(2600);
    return { next, write };
  }

  // A window that crosses a threshold draws the view in another arm, where its boxes are shorter: the arm's end pulls the
  // view back as it adopts the element, and the boxes say how much they shrank in the same frame.
  it('a shorter element that replaces the view\'s own cuts it as content that shrank does', () => {
    const { next, write } = replacedByAShorterOne();

    write(-200, {}, next);
    expect(next.scrollTop).toBe(2550);
  });

  it('a view heard in the shorter element stands where that one ends', () => {
    const { next, write } = replacedByAShorterOne();
    next.dispatchEvent(new Event('scroll'));

    write(-100, {}, next);
    expect(next.scrollTop).toBe(2500);
  });

  it('a view that turns counts from the total it turns with', () => {
    const { view, write } = page();
    write(0);
    write(200);
    expect(view.scrollTop).toBe(1200);

    write(500, { axis: 'horizontal', offset: 40 });
    expect([view.scrollLeft, view.scrollTop]).toEqual([40, 0]);

    write(560, { axis: 'horizontal', offset: 40 });
    expect(view.scrollLeft).toBe(100);
  });

  it('a view opened past the end of what it holds owes nothing to its first correction', () => {
    const { write } = page();
    const view = scroller(0);
    endsAt(view, 0, 100);
    write(0, { offset: 300 }, view);
    expect(view.scrollTop).toBe(100);

    write(-20, { offset: 300 }, view);
    expect(view.scrollTop).toBe(80);
  });
});

/**
 * Content that fills its viewport (#1143): the scroller is a flex line on its axis and its child grows to
 * the scroller's content box, which leaves a scrollbar that takes space out, never shrinks under its
 * content, and is stretched across. CROSS-PIN with the C# twin (ScrollViewRealizerTests).
 */
describe('a scroll view that fills its viewport', () => {
  const box = (style: Record<string, unknown>) => ({ nodeKind: 'box', style }) as never;

  it('lays its child out as a growing flex item, on its axis', () => {
    const vertical = lowerVisualNode(
      scrollNode({ child: box({ width: { kind: 'fill', value: 0 } }), height: { kind: 'fixed', value: 100 }, fillViewport: true }),
      context(),
    ) as HtmlNode;
    expect(effectiveStyle(vertical)).toContain('display: flex');
    expect(effectiveStyle(vertical)).toContain('flex-direction: column');
    expect(effectiveStyle(vertical.children[0])).toContain('flex-grow: 1');
    expect(effectiveStyle(vertical.children[0])).toContain('flex-shrink: 0');

    const sideways = lowerVisualNode(
      scrollNode({ child: box({ height: { kind: 'fixed', value: 20 } }), axis: 'horizontal', fillViewport: true }),
      context(),
    ) as HtmlNode;
    expect(effectiveStyle(sideways)).toContain('display: flex');
    // The room it stands in grows, and stretches it both ways.
    expect(effectiveStyle(sideways.children[0])).toContain('flex: 1 0 max-content');
    expect(effectiveStyle(sideways.children[0])).toContain('display: grid');
  });

  it('keeps a length the child states on the scroll axis, as Photon does', () => {
    const lowered = lowerVisualNode(
      scrollNode({ child: box({ width: { kind: 'fixed', value: 40 } }), axis: 'horizontal', fillViewport: true }),
      context(),
    ) as HtmlNode;
    const child = effectiveStyle(lowered.children[0].children[0]);
    expect(child).toContain('width: 40px');
    expect(child).not.toContain('100%');
  });

  it('gives what a horizontal view holds the width it takes, whether it fills the viewport or not (#2938)', () => {
    const line = Object.assign(new Text('a line of a log'), { maxLines: 1 });
    const lowered = lowerVisualNode(scrollNode({ child: line as never, axis: 'horizontal' }), context())!;

    // As a block it stopped at the view's end, and there was nothing to scroll to. It keeps its own height, and
    // it is lowered as anywhere else, so what a run draws again by itself is as wide. CROSS-PIN with ScrollViewRealizerTests.
    const view = effectiveStyle(lowered);
    expect(view).toContain('display: flex');
    expect(view).not.toContain('flex-direction');
    expect(effectiveStyle(lowered.children[0])).toBe('flex: 1 0 max-content');
    expect(lowered.children[0].children[0]).toEqual(lowerVisualNode(line as never, context()));
  });

  it.each([
    [300, true, true],
    [0, true, false],
    [300, false, false],
  ])('gives no room to a box that fills a sideways view and states its least width: %s, %s (#2722)', (minWidth, fillViewport, alone) => {
    const child = box({ width: { kind: 'fill', value: 0 }, minWidth });
    const lowered = lowerVisualNode(scrollNode({ child, axis: 'horizontal', fillViewport }), context())!;

    // As wide as the wider of the two: a room as wide as what it holds would draw every text in it on one line.
    // CROSS-PIN with ScrollViewRealizerTests.
    const first = effectiveStyle(lowered.children[0]);
    expect(first.includes('max-content')).toBe(!alone);
    if (alone) for (const it of ['width: 100%', 'min-width: 300px', 'flex-grow: 1', 'flex-shrink: 0']) expect(first).toContain(it);
  });

  it.each([
    ['fill', 300, 'eq-box eq-fill-least'],
    ['fill', 0, 'eq-box'],
    ['hug', 300, 'eq-box'],
  ])('says by its class that a box fills and states its least width: %s, %s (#2938)', (kind, minWidth, classes) => {
    // Whatever draws it stands between it and the view, and the theme's rule finds it there. CROSS-PIN with ScrollViewRealizerTests.
    const lowered = lowerVisualNode(box({ width: { kind, value: 0 }, minWidth }), context())!;

    expect((lowered.attributes['class'] ?? '').split(' ').filter((name) => /^eq-(box|fill-)/.test(name)).join(' ')).toBe(classes);
  });

  const artwork = { minX: 0, minY: 0, width: 24, height: 12, shapes: [] } as never;
  const draw = () => {};
  it.each([
    ['a canvas', new Canvas(draw), 'eq-ink eq-fill-w'],
    ['a canvas that listens', new Canvas(draw, undefined, undefined, { onPointerDown: () => {} }), 'eq-fill-w'],
    ['a canvas of a width of its own', new Canvas(draw, 96, 48), 'eq-ink'],
    ['a drawing', new Drawing(artwork, SizeValue.fill), 'eq-ink eq-fill-w'],
    ['a drawing of a width of its own', new Drawing(artwork, 240), 'eq-ink'],
    ['an image', new Image(new ImageSource('/a.jpg'), SizeValue.fill, 40), 'eq-ink eq-fill-w'],
    ['an image of a width of its own', new Image(new ImageSource('/a.jpg'), 240, 40), 'eq-ink'],
    ['a frame', new WebFrame(WebContent.url('/map'), 'Map'), 'eq-fill-w'],
    ['a frame of a width of its own', new WebFrame(WebContent.url('/map'), 'Map', 1, undefined, null, null, 240), ''],
  ])('finds %s in a room by its class, where the browser would give it a width of its own (#2938)', (_, picture, classes) => {
    // CROSS-PIN with ScrollViewRealizerTests, whose stylesheet holds the rule.
    const named = (node: HtmlNode) =>
      (node.attributes['class'] ?? '').split(' ').filter((name) => name === 'eq-ink' || name.split('-').length > 2).join(' ');
    const room = lowerVisualNode(scrollNode({ child: picture as never, axis: 'horizontal' }), context())!.children[0];

    expect(named(room)).toBe('eq-own-room');
    expect(named(room.children[0])).toBe(classes);
  });

  // The theme's rule reads a share by what every share writes, so an item of a row that takes none says so, at any shrink and basis:
  // a picture in it has no other width than its own (#2938). CROSS-PIN with ScrollViewRealizerTests.
  it.each([
    [0, 0, 1, true],
    [0, 0, 2, true],
    [0, 120, 1, true],
    [1, 0, 1, false],
  ])('says that an item of a row takes no share: flex %s, basis %s, shrink %s', (flex, basis, shrink, own) => {
    const says = (line: Row | Column) => {
      line.add(new Flexible(new Text('x', 'bodyM') as never, flex, basis, shrink) as never);
      return (lowerVisualNode(line as never, context())!.children[0].attributes['class'] ?? '').split(' ').includes('eq-own-width');
    };

    expect(says(new Row())).toBe(own);
    expect(says(new Column())).toBe(false);
  });

  it('leaves the width a horizontal view\'s child states, and the most it may be', () => {
    const of = (style: Record<string, unknown>) =>
      effectiveStyle(lowerVisualNode(scrollNode({ child: box(style), axis: 'horizontal' }), context())!.children[0].children[0]);

    const stated = of({ width: { kind: 'fixed', value: 500 } });
    expect(stated).toContain('width: 500px');
    expect(stated).not.toContain('max-width');

    const bounded = of({ maxWidth: { kind: 'fixed', value: 500 } });
    expect(bounded).toContain('max-width: 500px');
  });

  it("keeps the window's own size, a bare 100vh", () => {
    const lowered = lowerVisualNode(
      scrollNode({
        child: box({ height: { kind: 'windowMinus', value: 0 } }),
        height: { kind: 'fixed', value: 1000 },
        fillViewport: true,
      }),
      context(),
    ) as HtmlNode;
    const child = effectiveStyle(lowered.children[0]);
    expect(child).toContain('height: 100vh');
    expect(child).not.toContain('flex-grow');
  });

  it('leaves a pinned child as tall as its content, as Photon does (#2590)', () => {
    const lowered = lowerVisualNode(
      scrollNode({
        child: new Pinned(box({ height: { kind: 'fill', value: 0 } })) as never,
        height: { kind: 'fixed', value: 100 },
        fillViewport: true,
      }),
      context(),
    ) as HtmlNode;
    const child = effectiveStyle(lowered.children[0]);
    expect(child).toContain('height: fit-content');
    expect(child).toContain('flex-shrink: 0');
    expect(child).not.toContain('flex-grow');
  });

  it('grows the box inside a wrapper that draws no box, an InView', () => {
    const inView = { nodeKind: 'inView', child: box({ width: { kind: 'fill', value: 0 } }) } as never;
    const lowered = lowerVisualNode(
      scrollNode({ child: inView, height: { kind: 'fixed', value: 100 }, fillViewport: true }),
      context(),
    ) as HtmlNode;
    const found: HtmlNode[] = [];
    const walk = (node: HtmlNode) => {
      if (effectiveStyle(node).includes('width: 100%')) found.push(node);
      node.children.forEach(walk);
    };
    lowered.children.forEach(walk);
    expect(found).toHaveLength(1);
    expect(effectiveStyle(found[0])).toContain('flex-grow: 1');
    expect(effectiveStyle(found[0])).toContain('flex-shrink: 0');
  });

  it("grows each arm of an adaptive child, since the gates are display: contents", () => {
    const fill = { width: { kind: 'fill', value: 0 } };
    // As transpiled code makes one: the element engine asks the node for the arm it holds.
    const adaptive = new AdaptiveNode(box(fill) as never, null, box(fill) as never) as never;
    const lowered = lowerVisualNode(
      scrollNode({ child: adaptive, height: { kind: 'fixed', value: 100 }, fillViewport: true }),
      context(),
    ) as HtmlNode;
    const arms: HtmlNode[] = [];
    const walk = (node: HtmlNode) => {
      if (effectiveStyle(node).includes('width: 100%')) arms.push(node);
      node.children.forEach(walk);
    };
    lowered.children.forEach(walk);
    expect(arms).toHaveLength(2);
    for (const arm of arms) expect(effectiveStyle(arm)).toContain('flex-grow: 1');
  });

  it('lays its child out as a block when it does not fill', () => {
    const lowered = lowerVisualNode(scrollNode({ child: box({ width: { kind: 'fill', value: 0 } }) }), context()) as HtmlNode;
    expect(effectiveStyle(lowered)).not.toContain('display: flex');
    expect(effectiveStyle(lowered.children[0])).not.toContain('flex-grow');
  });
});

/**
 * A horizontal view counts from the READING START (#1569): under `rtl` the CSSOM's `scrollLeft` is 0 at the start and
 * negative toward the end, so the offset the component reads, declares and requests is its negation. The direction is
 * the nearest `[dir]` of the view where it is read, the way every other reading of it is (`reading-direction.ts`),
 * since a DOM with no layout engine computes none from `dir`.
 */
describe('a horizontal ScrollView counts from the reading start (#1569)', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
  });

  /** A page of one direction holding the view the lowering declared, adopted the way the commit finds it. */
  function pageOf(direction: 'ltr' | 'rtl', lowered: HtmlNode): HTMLElement {
    const page = document.createElement('div');
    page.setAttribute('dir', direction);
    const view = document.createElement('div');
    view.setAttribute('data-eq-scroll', lowered.attributes['data-eq-scroll'] ?? '');
    page.append(view);
    document.body.append(page);
    return view;
  }

  const horizontal = (overrides: Partial<ScrollViewNode> = {}): ScrollViewNode =>
    scrollNode({ axis: 'horizontal', ...overrides });

  it('reports the distance toward the end as a positive number where the view reads right to left', () => {
    const seen: number[] = [];
    const lowered = lowerVisualNode(horizontal({ onScrolled: (o) => seen.push(o) }), context());
    const handler = (lowered as { events: Record<string, (e: Event) => void> }).events['scroll'];

    const page = document.createElement('div');
    page.setAttribute('dir', 'rtl');
    const view = document.createElement('div');
    page.append(view);
    document.body.append(page);

    // The browser's own numbers: 0 at the start, then negative toward the end.
    for (const scrolled of [0, -100, -250.5]) {
      view.scrollLeft = scrolled;
      handler({ target: view } as unknown as Event);
    }
    expect(seen).toEqual([0, 100, 250.5]);
    expect(Object.is(seen[0], 0)).toBe(true);
  });

  it('reports scrollLeft as it is where the view reads left to right, inside an rtl page too', () => {
    const seen: number[] = [];
    const lowered = lowerVisualNode(horizontal({ onScrolled: (o) => seen.push(o) }), context());
    const handler = (lowered as { events: Record<string, (e: Event) => void> }).events['scroll'];

    const page = document.createElement('div');
    page.setAttribute('dir', 'rtl');
    const fence = document.createElement('div');
    fence.setAttribute('dir', 'ltr');
    const view = document.createElement('div');
    fence.append(view);
    page.append(fence);
    document.body.append(page);

    view.scrollLeft = 100;
    handler({ target: view } as unknown as Event);
    expect(seen).toEqual([100]);
  });

  it('scrolls to an Offset of 100 by setting scrollLeft to -100 where the view reads right to left', () => {
    const view = pageOf('rtl', lowerVisualNode(horizontal({ offset: 100 }), context()));

    commitScrollViewports();

    expect(view.scrollLeft).toBe(-100);
  });

  it('honours a ScrollRequest the same way, once per version', () => {
    const render = keptRenders();
    const declare = (request: { version: number; offset: number }) =>
      render(horizontal({ request }) as ScrollViewNode);
    const view = pageOf('rtl', declare({ version: 1, offset: 100 }));

    commitScrollViewports();
    expect(view.scrollLeft).toBe(-100);

    declare({ version: 2, offset: 0 });
    commitScrollViewports();
    expect(Object.is(view.scrollLeft, 0)).toBe(true);
  });

  it('leaves scrollLeft as the offset where the view reads left to right, and a vertical view alone', () => {
    const ltr = pageOf('ltr', lowerVisualNode(horizontal({ offset: 100 }), context()));
    commitScrollViewports();
    expect(ltr.scrollLeft).toBe(100);

    // A vertical view under rtl has no end to the side: scrollTop is the offset in both directions.
    const down = pageOf('rtl', lowerVisualNode(scrollNode({ offset: 40 }), context()));
    commitScrollViewports();
    expect(down.scrollTop).toBe(40);
    expect(down.scrollLeft).toBe(0);
  });
});

