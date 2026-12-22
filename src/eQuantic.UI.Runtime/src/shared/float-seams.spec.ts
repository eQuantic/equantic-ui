/**
 * WHERE C# SAYS FLOAT, THE RUNTIME HANDS C# A SINGLE.
 *
 * eqc rounds a float where C# code PRODUCES one (SinglePrecision). A value the BROWSER produces, a
 * scroll offset, a drag's travel, a pointer's position, enters C# code through one of the seams
 * below, and a raw double there is a value .NET could not hold: stored in float state, it survives
 * until the next operation rounds it, and a comparison or a print on the way sees the double.
 *
 * `FloatSeamsTests` (eQuantic.UI.Web.Tests) enumerates the vocabulary's float-taking callbacks by
 * reflection and requires each to name a test in this file, so a new callback fails there until it
 * is proven here.
 */
import { beforeEach, describe, expect, it } from 'vitest';
import { lowerVisualNode, type LoweringContext } from './lowering';
import type { DraggableNode, ScrollViewNode } from './nodes';
import { commitScrollViewports } from './scroll-viewports';
import { commitMeasured } from './measured';
import { photonTheme } from './design-system.generated';
import { CanvasPointer } from './canvas-pointer';
import { Point, Rect, Size } from './value-types';
import { SortableTheme } from './theme-slots';

/** A double that is not a single, so a seam that passes it through is visible. */
const RAW = 0.1;
const SINGLE = Math.fround(RAW);

function context(): LoweringContext {
  return { textPrimary: photonTheme.textPrimary } as LoweringContext;
}

function handlerOf(lowered: unknown, event: string): (e: Event) => void {
  const handler = (lowered as { events: Record<string, (e: Event) => void> }).events[event];
  expect(handler, `the lowered node listens for ${event}`).toBeDefined();
  return handler;
}

function scrollNode(overrides: Partial<ScrollViewNode>): ScrollViewNode {
  return {
    nodeKind: 'scrollView',
    child: { nodeKind: 'column', children: [] } as never,
    axis: 'vertical',
    ...overrides,
  } as ScrollViewNode;
}

function draggableNode(overrides: Partial<DraggableNode>): DraggableNode {
  return {
    nodeKind: 'draggable',
    child: { nodeKind: 'column', children: [] } as never,
    axis: 'vertical',
    ...overrides,
  } as DraggableNode;
}

describe('the runtime hands C# a single wherever C# says float', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
  });

  it('ScrollView.OnScrolled', () => {
    const seen: number[] = [];
    const lowered = lowerVisualNode(scrollNode({ onScrolled: (offset) => seen.push(offset) }), context());
    const view = document.createElement('div');
    Object.defineProperty(view, 'scrollTop', { value: 240 + RAW });

    handlerOf(lowered, 'scroll')({ target: view } as unknown as Event);

    expect(seen).toEqual([Math.fround(240 + RAW)]);
    expect(seen[0]).not.toBe(240 + RAW);
  });

  it('Draggable.OnMoved', () => {
    const seen: number[] = [];
    const lowered = lowerVisualNode(draggableNode({ onMoved: (offset) => seen.push(offset) }), context());

    handlerOf(lowered, 'eq-drag-moved')(new CustomEvent('eq-drag-moved', { detail: RAW }));

    expect(seen).toEqual([SINGLE]);
  });

  it('Draggable.OnReleased', () => {
    const seen: number[] = [];
    const lowered = lowerVisualNode(draggableNode({ onReleased: (offset) => seen.push(offset) }), context());

    handlerOf(lowered, 'eq-drag-released')(new CustomEvent('eq-drag-released', { detail: RAW }));

    expect(seen).toEqual([SINGLE]);
  });

  // Where a person asked for a menu (#1531): the context controller builds the point from the pointer's
  // coordinates, and the twin rounds it as the C# `Point` holds it.
  it('Point', () => {
    const point = new Point(10 + RAW, 6 + RAW);

    expect(point.x).toBe(Math.fround(10 + RAW));
    expect(point.y).toBe(Math.fround(6 + RAW));
    expect(point.x).not.toBe(10 + RAW);
  });

  // The zones a key takes a carried block to (#2117): the controller builds each zone's box from what the browser
  // measured, and the twin rounds it as the C# `Rect` holds it before `ZonePlacement.Neighbour` reads it.
  it('Rect', () => {
    const box = new Rect(RAW, 1 + RAW, 100 + RAW, 480 + RAW);

    expect(box.x).toBe(SINGLE);
    expect(box.y).toBe(Math.fround(1 + RAW));
    expect(box.width).toBe(Math.fround(100 + RAW));
    expect(box.height).toBe(Math.fround(480 + RAW));
    expect(box.x).not.toBe(RAW);
  });

  // A carried block and the zone it is over (#2117): the controller builds both sizes from what the browser measured,
  // and the twin rounds them as the C# `Size` holds them before `ZonePlacement.Place` keeps the block inside the zone.
  // And a scroll view's viewport (#2066): `ScrollView.OnViewportChanged` takes a `Size`, which the after-pass sweep
  // builds from the client extents, so the seam is this twin's rounding, reached the way the browser reaches it.
  it('Size', () => {
    const size = new Size(100 + RAW, 48 + RAW);

    expect(size.width).toBe(Math.fround(100 + RAW));
    expect(size.height).toBe(Math.fround(48 + RAW));
    expect(size.width).not.toBe(100 + RAW);

    const seen: Size[] = [];
    const lowered = lowerVisualNode(scrollNode({ onViewportChanged: (viewport) => seen.push(viewport as Size) }), context());
    const view = document.createElement('div');
    view.setAttribute('data-eq-scroll', (lowered as { attributes: Record<string, string> }).attributes['data-eq-scroll']);
    // A browser reports integers here; the seam rounds whatever it is given all the same.
    Object.defineProperty(view, 'clientWidth', { value: 630 + RAW });
    Object.defineProperty(view, 'clientHeight', { value: 300 + RAW });
    document.body.appendChild(view);

    commitScrollViewports();

    expect(seen).toHaveLength(1);
    expect(seen[0]).toBeInstanceOf(Size);
    expect([seen[0].width, seen[0].height]).toEqual([Math.fround(630 + RAW), Math.fround(300 + RAW)]);

    // And the size `Measured.OnChanged` takes, which its commit builds from the computed style, fractions and all.
    const measured: Size[] = [];
    const box = lowerVisualNode(
      { nodeKind: 'measured', child: { nodeKind: 'column', children: [] }, onChanged: (s: Size) => measured.push(s) } as never,
      context(),
    );
    const host = document.createElement('div');
    host.setAttribute('data-eq-measured', box.attributes['data-eq-measured']!);
    host.style.width = `${200 + RAW}px`;
    host.style.height = `${40 + RAW}px`;
    document.body.appendChild(host);

    commitMeasured();

    expect(measured).toHaveLength(1);
    expect(measured[0]).toBeInstanceOf(Size);
    expect([measured[0].width, measured[0].height]).toEqual([Math.fround(200 + RAW), Math.fround(40 + RAW)]);
  });

  // A list's own look of a carried item (#1602): the controller builds it from the numbers the list's element says,
  // and the twin holds each float member as the C# record does.
  it('SortableTheme', () => {
    const look = new SortableTheme({ liftedOpacity: RAW, copyOpacity: 0.5 + RAW, maxLean: 6 + RAW, copyElevation: 5 });

    expect(look.liftedOpacity).toBe(SINGLE);
    expect(look.copyOpacity).toBe(Math.fround(0.5 + RAW));
    expect(look.maxLean).toBe(Math.fround(6 + RAW));
    expect(look.liftedOpacity).not.toBe(RAW);
    expect(look.copyElevation).toBe(5);
    expect(new SortableTheme().liftedOpacity).toBeNull();
  });

  // The pointer twin is written by hand, so its members answer what the C# record's do, measured
  // in .NET: `new CanvasPointer(0.1f, 0.2f, false, 0)`, centre (0.3f, 0.7f).
  it('CanvasPointer', () => {
    const pointer = new CanvasPointer(0.1, 0.2, false);

    expect(pointer.x).toBe(0.10000000149011612);
    expect(pointer.y).toBe(Math.fround(0.2));
    expect(pointer.angleFrom(Math.fround(0.3), Math.fround(0.7))).toBe(-1.9513027667999268);
    expect(pointer.distanceFrom(Math.fround(0.3), Math.fround(0.7))).toBe(0.5385165214538574);
  });
});
