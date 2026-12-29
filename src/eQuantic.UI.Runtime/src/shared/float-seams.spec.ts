/**
 * WHERE C# SAYS FLOAT, THE RUNTIME HANDS C# A SINGLE.
 *
 * eqc rounds a float where C# code PRODUCES one (SinglePrecision). A value the BROWSER produces, a
 * scroll offset, a drag's travel, a pointer's position, enters C# code through one of the seams
 * below, and a raw double there is a value .NET could not hold: stored in float state, it survives
 * until the next operation rounds it, and a comparison or a print on the way sees the double.
 *
 * `FloatSeamsTests` (eQuantic.UI.Web.Tests) derives them from the vocabulary by reflection, the callbacks that
 * take a float, what an interface hands a subscriber and what a model of the library's is told, and requires each
 * to name a test in this file, so a new one fails there until it is proven here.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { lowerVisualNode, type LoweringContext } from './lowering';
import { CodeSurface } from './code-surface-node';
import { SheetSurface } from './sheet-surface-node';
import { TableViewCell, TableViewport } from './table-nodes';
import { CodeEditorController } from './components/CodeEditorController';
import { SheetController } from './components/SheetController';
import { TableScroll } from './components/TableScroll';
import { UniformTableSpans } from './components/UniformTableSpans';
import { commitTableViewports, releaseDetachedTableViewports } from './table-viewports';
import { WebFrameTicker, type FrameTick } from './devices/frame-ticker';
import { WebMotionSensor } from './devices/motion-sensor';
import type { MotionReading } from './primitive-values';
import type { DraggableNode, ScrollViewNode } from './nodes';
import { commitScrollViewports } from './scroll-viewports';
import { commitMeasured } from './measured';
import './measured-node';
import { photonTheme } from './design-system.generated';
import { CanvasPointer } from './canvas-pointer';
import { filled, listener, placeAt, under, wheelEvent, type Heard } from '../dom/listener-stage';
import { stylusOf } from '../dom/stylus';
import { installWheelListener, resetWheelListener } from '../dom/wheel-listener';
import { BorderSide, BoxConstraints, ResolvedInsets, Point, Rect, Size } from './value-types';
import { SortableTheme } from './theme-slots';
import { Text } from './vocabulary';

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

/** A point of the window no single holds. */
const AT = { clientX: RAW, clientY: RAW };

/** A mouse that rests on `surface` and then presses it, at `AT`, over an element standing at the window's corner. */
function restAndPress(surface: unknown): void {
  const target = document.body.appendChild(document.createElement('div'));
  for (const [type, buttons] of [
    ['pointermove', 0],
    ['pointerdown', 1],
    ['mousedown', 1],
  ] as const) {
    const event = new PointerEvent(type, {
      ...AT,
      buttons,
      pointerId: 1,
      pointerType: 'mouse',
      cancelable: true,
    });
    Object.defineProperty(event, 'currentTarget', { value: target });
    handlerOf(surface, type)(event);
  }
}

/** A table standing at the window's corner, `SIDE` wide and high, once the page has told its model the window. */
const SIDE = 300.1;
function table(scroll: TableScroll): HTMLElement {
  const node = new TableViewport(
    new UniformTableSpans(100, 28),
    new UniformTableSpans(100, 96),
    scroll,
  );
  node.add(new TableViewCell(0, 0, new Text('a cell')));
  const lowered = lowerVisualNode(node as never, context());
  const view = document.createElement('div');
  for (const [name, value] of Object.entries(lowered.attributes))
    view.setAttribute(name, String(value));
  for (let band = 0; band < 4; band++)
    view.appendChild(document.createElement('div')).appendChild(document.createElement('div'));
  Object.defineProperty(view, 'clientWidth', { value: SIDE });
  Object.defineProperty(view, 'clientHeight', { value: SIDE });
  document.body.appendChild(view);
  commitTableViewports();
  return view;
}

describe('the runtime hands C# a single wherever C# says float', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    document.body.innerHTML = '';
    releaseDetachedTableViewports();
  });

  it('IFrameTicker.OnFrame', () => {
    let next: ((now: number) => void) | undefined;
    vi.stubGlobal('requestAnimationFrame', (step: (now: number) => void) => {
      next = step;
      return 1;
    });
    vi.stubGlobal('performance', { now: () => 0 });
    const ticks: FrameTick[] = [];
    new WebFrameTicker().onFrame((tick) => ticks.push(tick));

    next!(0);
    next!(RAW);

    expect(ticks[1]).toEqual({ timeMs: RAW, deltaMs: SINGLE });
  });

  it('IMotionSensor.Subscribe', () => {
    const readings: MotionReading[] = [];
    const listening = new WebMotionSensor().subscribe((reading) => readings.push(reading));
    const moved = { x: RAW, y: RAW, z: RAW };
    window.dispatchEvent(
      Object.assign(new Event('devicemotion'), {
        acceleration: moved,
        accelerationIncludingGravity: { x: 1, y: 1, z: 1 },
        rotationRate: { alpha: RAW, beta: RAW, gamma: RAW },
      }),
    );
    listening.dispose();

    const [{ acceleration, gravity, rotationRate }] = readings;
    for (const [vector, raw] of [
      [acceleration, RAW / 9.80665],
      [gravity, (1 - RAW) / 9.80665],
      [rotationRate, (RAW * Math.PI) / 180],
    ] as const) {
      expect(Math.fround(raw), 'the raw value is one no single holds').not.toBe(raw);
      expect([vector.x, vector.y, vector.z]).toEqual([raw, raw, raw].map(Math.fround));
    }
  });

  it('ICodeSurfaceModel.HandlePointer', () => {
    const editor = new CodeEditorController('x');
    const told = vi.spyOn(editor, 'handlePointer');
    restAndPress(lowerVisualNode(new CodeSurface(new Text('x'), editor) as never, context()));

    expect(told.mock.calls.map(([phase, at]) => [phase, at])).toEqual([
      ['hover', new Point(SINGLE, SINGLE)],
      ['down', new Point(SINGLE, SINGLE)],
    ]);
  });

  it('ICodeSurfaceModel.CursorAt', () => {
    const editor = new CodeEditorController('x');
    const asked = vi.spyOn(editor, 'cursorAt');
    restAndPress(lowerVisualNode(new CodeSurface(new Text('x'), editor) as never, context()));

    expect(asked.mock.calls).toEqual([[new Point(SINGLE, SINGLE)]]);
  });

  it('ISheetSurfaceModel.HandlePointer', () => {
    const sheet = new SheetController(4, 4);
    const told = vi.spyOn(sheet, 'handlePointer');
    restAndPress(lowerVisualNode(new SheetSurface(new Text('x'), sheet) as never, context()));

    expect(told.mock.calls.map(([phase, at]) => [phase, at])).toEqual([
      ['down', new Point(SINGLE, SINGLE)],
    ]);
  });

  it('ISheetSurfaceModel.CursorAt', () => {
    const sheet = new SheetController(4, 4);
    const asked = vi.spyOn(sheet, 'cursorAt');
    restAndPress(lowerVisualNode(new SheetSurface(new Text('x'), sheet) as never, context()));

    expect(asked.mock.calls).toEqual([[new Point(SINGLE, SINGLE)]]);
  });

  it('ITableScrollModel.Arrange', () => {
    const scroll = new TableScroll();
    const told = vi.spyOn(scroll, 'arrange');
    table(scroll);

    expect(told.mock.calls[0][0]).toEqual(new Size(SIDE, SIDE));
    expect((told.mock.calls[0][0] as Size).width).toBe(Math.fround(SIDE));
  });

  it('ITableScrollModel.Pointer', () => {
    const scroll = new TableScroll();
    const view = table(scroll);
    const told = vi.spyOn(scroll, 'pointer');
    for (const [type, by] of [
      ['pointerdown', 0],
      ['pointermove', 50],
      ['pointerup', 60],
    ] as const) {
      const at = { clientX: RAW + by, clientY: RAW + by };
      view.dispatchEvent(
        new PointerEvent(type, { ...at, bubbles: true, pointerId: 1, pointerType: 'touch' }),
      );
    }

    const travelled = (by: number) =>
      new Point(SINGLE + (RAW + by) - RAW, SINGLE + (RAW + by) - RAW);
    expect(told.mock.calls.map(([phase, at]) => [phase, at])).toEqual([
      ['down', new Point(SINGLE, SINGLE)],
      ['move', travelled(50)],
      ['up', travelled(60)],
    ]);
  });

  it('ITableScrollModel.Reveal', () => {
    const scroll = new TableScroll();
    const view = table(scroll);
    const told = vi.spyOn(scroll, 'reveal');
    const control = view.children[0].firstElementChild as HTMLElement;
    control.getBoundingClientRect = () =>
      ({ left: RAW, top: RAW, width: RAW, height: RAW }) as DOMRect;
    control.dispatchEvent(new FocusEvent('focusin', { bubbles: true }));

    expect(told.mock.calls[0][0]).toEqual(new Rect(SINGLE, SINGLE, SINGLE, SINGLE));
  });

  it('BoxConstraints', () => {
    const room = new BoxConstraints(RAW, RAW, RAW, RAW);

    expect([room.minWidth, room.maxWidth, room.minHeight, room.maxHeight]).toEqual([
      SINGLE,
      SINGLE,
      SINGLE,
      SINGLE,
    ]);
  });

  it('ScrollView.OnScrolled', () => {
    const seen: number[] = [];
    const lowered = lowerVisualNode(
      scrollNode({ onScrolled: (offset) => seen.push(offset) }),
      context(),
    );
    const view = document.createElement('div');
    Object.defineProperty(view, 'scrollTop', { value: 240 + RAW });

    handlerOf(lowered, 'scroll')({ target: view } as unknown as Event);

    expect(seen).toEqual([Math.fround(240 + RAW)]);
    expect(seen[0]).not.toBe(240 + RAW);
  });

  it('Draggable.OnMoved', () => {
    const seen: number[] = [];
    const lowered = lowerVisualNode(
      draggableNode({ onMoved: (offset) => seen.push(offset) }),
      context(),
    );

    handlerOf(lowered, 'eq-drag-moved')(new CustomEvent('eq-drag-moved', { detail: RAW }));

    expect(seen).toEqual([SINGLE]);
  });

  it('Draggable.OnReleased', () => {
    const seen: number[] = [];
    const lowered = lowerVisualNode(
      draggableNode({ onReleased: (offset) => seen.push(offset) }),
      context(),
    );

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

  // A side the lowering builds again, to widen a state's border to what the padding holds (#712): the twin holds its
  // width as the C# `BorderSide` does.
  it('BorderSide', () => {
    const side = new BorderSide(1 + RAW);

    expect(side.width).toBe(Math.fround(1 + RAW));
    expect(side.width).not.toBe(1 + RAW);
  });

  // The padding the lowering leaves under a state's wider border (#712), and the widths CSS's border takes of it: the
  // twin holds each side as the C# `ResolvedInsets` does.
  it('ResolvedInsets', () => {
    const insets = new ResolvedInsets(RAW, 1 + RAW, 2 + RAW, 3 + RAW);

    expect([insets.start, insets.top, insets.end, insets.bottom]).toEqual(
      [RAW, 1 + RAW, 2 + RAW, 3 + RAW].map(Math.fround),
    );
    expect(insets.start).not.toBe(RAW);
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
    const lowered = lowerVisualNode(
      scrollNode({ onViewportChanged: (viewport) => seen.push(viewport as Size) }),
      context(),
    );
    const view = document.createElement('div');
    view.setAttribute(
      'data-eq-scroll',
      (lowered as { attributes: Record<string, string> }).attributes['data-eq-scroll'],
    );
    // A browser reports integers here; the seam rounds whatever it is given all the same.
    Object.defineProperty(view, 'clientWidth', { value: 630 + RAW });
    Object.defineProperty(view, 'clientHeight', { value: 300 + RAW });
    document.body.appendChild(view);

    commitScrollViewports();

    expect(seen).toHaveLength(1);
    expect(seen[0]).toBeInstanceOf(Size);
    expect([seen[0].width, seen[0].height]).toEqual([
      Math.fround(630 + RAW),
      Math.fround(300 + RAW),
    ]);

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
    const look = new SortableTheme({
      liftedOpacity: RAW,
      copyOpacity: 0.5 + RAW,
      maxLean: 6 + RAW,
      copyElevation: 5,
    });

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

  // What a pen reads (#1669): the browser gives its pressure as a double and its lean along two axes, and C# holds
  // all four parts in singles. The angles are .NET's `StylusReading.FromAxes(0.1f, 30, 0, 90)`.
  it('StylusReading', () => {
    const reading = stylusOf({ pointerType: 'pen', pressure: 0.1, tiltX: 30, tiltY: 0, twist: 90 });

    expect(reading.pressure).toBe(0.10000000149011612);
    expect(reading.tilt).toBe(Math.fround(Math.PI / 6));
    expect(reading.azimuth).toBe(0);
    expect(reading.twist).toBe(Math.fround(Math.PI / 2));
    expect(reading.twist).not.toBe(Math.PI / 2);
  });

  // What two fingers on a trackpad did (#1662): the browser says a swipe's travel, a pinch's exponent and Safari's
  // scale and degrees as doubles, and C# holds the pan, the scale and the turn in singles.
  it('PanZoomReading', () => {
    const heard: Heard[] = [];
    const child = filled();
    const element = listener('L', 'defer', heard, child);
    element.setAttribute('data-eq-pan-zoom', 'true');
    document.body.appendChild(element);
    placeAt(element, 0, 0);
    under(child, element);
    const last = () => heard[heard.length - 1].event.panZoom;
    installWheelListener();
    try {
      child.dispatchEvent(wheelEvent({ dx: RAW, dy: RAW, wx: -RAW, wy: -RAW }));
      expect([last().pan.x, last().pan.y, last().panDelta.y]).toEqual([-SINGLE, -SINGLE, -SINGLE]);
      // .NET's `0.1f + 0.6f`. Adding the double 0.6 to the single answers the single below it.
      child.dispatchEvent(wheelEvent({ dy: 0.6, wy: -0.6 }));
      expect(last().pan.y).toBe(-0.7000000476837158);

      child.dispatchEvent(wheelEvent({ dy: -100 * Math.log(1.1), wy: 120, ctrl: true }));
      expect(last().scale).toBe(Math.fround(Math.exp(Math.log(1.1))));
      expect(last().scale).not.toBe(1.1);

      resetWheelListener();
      installWheelListener();
      for (const [type, rotation] of [['gesturestart', 0], ['gesturechange', 30]] as const) {
        const event = new MouseEvent(type, { bubbles: true, clientX: 50, clientY: 20 });
        child.dispatchEvent(Object.assign(event, { scale: 1, rotation }));
      }
      expect(last().rotation).toBe(Math.fround(Math.PI / 6));
      expect(last().rotation).not.toBe(Math.PI / 6);
    } finally {
      resetWheelListener();
      element.remove();
    }
  });
});
