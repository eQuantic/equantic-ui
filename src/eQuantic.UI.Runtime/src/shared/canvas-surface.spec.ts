/**
 * A FILLING canvas is drawn twice on the web: once at lowering, where the box is not yet decided
 * and honestly reports zero, and again once the element has been measured. Photon has no such
 * problem — it lays out and then paints, every frame — so this is the module that keeps a
 * visualization written once looking the same on both.
 */

import { ColorToken, Point, Rect } from './value-types';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { commitCanvasSurfaces, declareCanvas } from './canvas-surface';
import type { ICanvasPainter } from './nodes';
import { modifiersOf } from './css-values';
import type { Element as Position } from './components/Element';
import { positionsOf } from './test-positions';
import { Text } from './vocabulary';

const INK = new ColorToken({ r: 1, g: 2, b: 3, a: 255 }, { r: 1, g: 2, b: 3, a: 255 });

describe('canvas surfaces measure before they draw', () => {
  let svg: SVGElement;
  let observed: Element[];
  let position: Position;

  beforeEach(() => {
    document.body.innerHTML = '';
    svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
    [position] = positionsOf(new Text('canvas', 'bodyM'));
    svg.setAttribute('data-eq-canvas-fill', String(position.id));
    document.body.appendChild(svg);

    observed = [];
    vi.stubGlobal('ResizeObserver', class {
      observe(element: Element): void {
        observed.push(element);
      }
      disconnect(): void {}
    });
  });

  afterEach(() => vi.unstubAllGlobals());

  /** The box the browser would report; jsdom measures nothing on its own. */
  const size = (width: number, height: number): void => {
    svg.getBoundingClientRect = () => ({ width, height, top: 0, left: 0, right: width, bottom: height, x: 0, y: 0, toJSON: () => ({}) });
  };

  it('draws at the MEASURED size, not at zero', () => {
    size(200, 100);
    declareCanvas(position, {
      draw: (p: ICanvasPainter) => p.fillCircle(new Point(p.size.width / 2, p.size.height / 2), 10, INK),
    });

    commitCanvasSurfaces();

    const circle = svg.querySelector('circle');
    expect(circle?.getAttribute('cx')).toBe('100');
    expect(circle?.getAttribute('cy')).toBe('50');
    expect(svg.getAttribute('viewBox')).toBe('0 0 200 100');
  });

  it('does not draw into a box with no size', () => {
    size(0, 0);
    declareCanvas(position, { draw: (p) => p.fillCircle(new Point(1, 1), 1, INK) });

    commitCanvasSurfaces();

    expect(svg.querySelector('circle')).toBeNull();
  });

  it('observes the element so a resize redraws it', () => {
    size(120, 60);
    declareCanvas(position, { draw: (p) => p.fillCircle(new Point(p.size.width, 0), 1, INK) });

    commitCanvasSurfaces();

    expect(observed).toEqual([svg]);
  });

  it('replaces what it drew before rather than appending', () => {
    size(100, 100);
    declareCanvas(position, { draw: (p) => p.fillCircle(new Point(1, 1), 1, INK) });
    commitCanvasSurfaces();

    declareCanvas(position, { draw: (p) => p.fillRect(new Rect(0, 0, 2, 2), INK) });
    commitCanvasSurfaces();

    expect(svg.querySelector('circle')).toBeNull();
    expect(svg.querySelectorAll('rect')).toHaveLength(1);
  });
});

describe('canvas pointer modifiers', () => {
  it('maps each DOM flag to the bit C# names, through the ONE shared expression', () => {
    expect(modifiersOf({ shiftKey: true })).toBe(1);
    expect(modifiersOf({ altKey: true })).toBe(2);
    expect(modifiersOf({ metaKey: true })).toBe(4);
    // Ctrl IS the command key off Apple, which is what `command` means — and the key path in the
    // lowering has always resolved it this way, so the canvas must not invent a second rule.
    expect(modifiersOf({ ctrlKey: true })).toBe(4);
    expect(modifiersOf({ shiftKey: true, altKey: true, metaKey: true })).toBe(1 | 2 | 4);
    expect(modifiersOf({})).toBe(0);
  });
});

describe('a measured box is rounded before it is used', () => {
  let svg: SVGElement;
  let draws: number;
  let position: Position;

  beforeEach(() => {
    document.body.innerHTML = '';
    svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
    [position] = positionsOf(new Text('canvas', 'bodyM'));
    svg.setAttribute('data-eq-canvas-fill', String(position.id));
    document.body.appendChild(svg);
    draws = 0;
    vi.stubGlobal('ResizeObserver', class {
      observe(): void {}
      disconnect(): void {}
    });
  });

  afterEach(() => vi.unstubAllGlobals());

  const size = (width: number, height: number): void => {
    svg.getBoundingClientRect = () => ({ width, height, top: 0, left: 0, right: width, bottom: height, x: 0, y: 0, toJSON: () => ({}) });
  };

  it('writes a viewBox in the same convention the shapes use', () => {
    size(200.00004, 99.999996);
    declareCanvas(position, { draw: () => { draws++; } });
    commitCanvasSurfaces();

    // Four decimals, like every other number this target writes — a viewBox carrying a raw float
    // disagrees with the shapes inside it by a sub-pixel, which shows as a hairline.
    expect(svg.getAttribute('viewBox')).toBe('0 0 200 100');
  });
});

describe('a canvas sized in numbers, as eqc writes it', () => {
  it('holds a fixed size and draws at once, its viewBox the server\'s (#2407)', async () => {
    const { lowerVisualNode } = await import('./lowering');
    const { Canvas } = await import('./canvas-node');
    const { SizeValue } = await import('./value-types');

    // C#'s `Canvas(draw, width: 96, height: 96)` crosses with its float to SizeValue conversion
    // passed through, so the twin is handed the numbers themselves.
    let draws = 0;
    const canvas = new Canvas(() => { draws++; }, 96, 96);

    expect(canvas.width).toEqual(SizeValue.fixed(96));
    expect(canvas.height).toEqual(SizeValue.fixed(96));
    const node = lowerVisualNode(canvas as never, {} as never);
    expect(node?.attributes?.['viewBox']).toBe('0 0 96 96');
    expect(node?.attributes?.['data-eq-canvas-fill']).toBeUndefined();
    expect(draws).toBe(1);
  });

  it('holds a fixed size its initializer names in numbers, as C# holds it (#2407)', async () => {
    const { Canvas } = await import('./canvas-node');
    const { SizeValue } = await import('./value-types');

    // `new Canvas(draw) { Width = 96, Height = 48 }` crosses with the sizes in its config, numbers as well.
    const canvas = new Canvas(() => {}, undefined, undefined, { width: 96, height: 48 });

    expect(canvas.width).toEqual(SizeValue.fixed(96));
    expect(canvas.height).toEqual(SizeValue.fixed(48));
  });
});

describe('a listening canvas captures the press', () => {
  it('installs pointerdown even when only move and up are handled', async () => {
    // Photon's PressDown sets the pressed canvas unconditionally, so a canvas with only
    // OnPointerMove/OnPointerUp owns a drag that leaves its box — the native tests pin exactly
    // that case. Without a pointerdown listener the browser never captures, the events stop at the
    // edge, and the same code behaves differently on the two targets.
    const { lowerVisualNode } = await import('./lowering');
    const { Canvas } = await import('./canvas-node');

    const canvas = new Canvas(() => {});
    canvas.onPointerMove = () => {};
    canvas.onPointerUp = () => {};

    const node = lowerVisualNode(canvas as never, {} as never);
    expect(Object.keys(node?.events ?? {})).toContain('pointerdown');
  });
});
