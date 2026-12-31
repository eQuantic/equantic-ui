/**
 * The canvas, styled ONE way. These class names are CROSS-PINNED with the C# suite
 * (`CanvasUnderALayerTests.TheAtomizedCanvas_CarriesTheSameClassesTheTwinProduces`), which asserts
 * the same for the same canvas, the one it fills its width by (#2938) and four of its style: an element
 * that carries shared classes when the server drew it and an inline style when the browser drew it is
 * the same element described twice.
 *
 * The pointer declaration is the load-bearing one. `pointer-events` inherits, and a layout node
 * that paints nothing disclaims it, so an interactive canvas inside almost any layout inherited the
 * disclaimer and went mute — the handlers were never called while the arithmetic behind them stayed
 * right, which is how a green suite kept saying nothing was wrong.
 */
import { describe, expect, it } from 'vitest';
import { lowerVisualNode } from './lowering';
// The lowering of a canvas arrives with the module of its class (#2196): a page that builds one imports it.
import './canvas-node';
import type { CanvasNodeValue } from './nodes';

/** The WIRE shape, typed — `SizeValueValue` carries a value beside its kind, and a helper that
 * cast its way past that could not fail when the shape moved under it. */
const fill = { kind: 'fill', value: 0 } as const;

const canvas = (interactive: boolean, pressed = false): CanvasNodeValue => ({
  nodeKind: 'canvas',
  draw: () => {},
  width: fill,
  height: fill,
  label: interactive ? 'Sunburst' : null,
  onPointerMove: interactive ? () => {} : null,
  onPointerDown: pressed ? () => {} : null,
});

/** The lowering only reads the theme for tokens a canvas never carries. */
const context = {} as Parameters<typeof lowerVisualNode>[1];

describe('canvas parity (C# CanvasUnderALayerTests cross-pin)', () => {
  it('an interactive canvas carries the classes the C# atomizer produces', () => {
    const lowered = lowerVisualNode(canvas(true), context);
    expect(lowered.attributes['class']).toBe('eq-fill-w eq-16x7aca eq-1jjc6f6 eq-akjizx eq-g7fowl');
    expect(lowered.attributes['style']).toBeUndefined();
    expect(lowered.attributes['data-eq-canvas']).toBe('1');
  });

  it('a decorative canvas differs in exactly one class, the pointer one', () => {
    const listening = lowerVisualNode(canvas(true), context).attributes['class'] ?? '';
    const mute = lowerVisualNode(canvas(false), context).attributes['class'] ?? '';

    const only = (a: string, b: string) => a.split(' ').filter((c) => !b.split(' ').includes(c));
    expect(only(listening, mute)).toHaveLength(1);
    expect(only(mute, listening)).toHaveLength(1);
    expect(lowerVisualNode(canvas(false), context).attributes['data-eq-canvas']).toBeUndefined();
  });

  // A canvas whose handlers follow a drag, a press and a move, claims the finger (#1786), so a phone
  // does not scroll the page under the frame editor's drag. Cross-pinned with the C#
  // `ACanvasThatFollowsADrag_ClaimsTheFinger_AsTheTwinDoes`. One that only hovers (a chart's tooltip)
  // or only takes a press leaves the finger to the page.
  it('a canvas that follows a drag claims the finger, and one that hovers or takes a press does not', () => {
    // eq-182ppyb is `touch-action: none`, the one class the dragging canvas adds.
    const dragging = lowerVisualNode(canvas(true, true), context).attributes['class'];
    expect(dragging).toBe('eq-fill-w eq-16x7aca eq-182ppyb eq-1jjc6f6 eq-akjizx eq-g7fowl');
    expect(lowerVisualNode(canvas(true), context).attributes['class']).not.toContain('eq-182ppyb');
    expect(lowerVisualNode(canvas(false, true), context).attributes['class']).not.toContain('eq-182ppyb');
  });
});
