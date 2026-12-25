/**
 * The node class of canvas, and the owner of their lowering: importing this module loads the lowering
 * that registers under the kind, so a page whose code never builds such a node never loads it, and one that
 * does has it registered before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 * The classes are moved unchanged from `vocabulary.ts`, which imports none of them.
 */
import type { ICanvasPainter } from './nodes';
import { CanvasPointer } from './canvas-pointer';
import { SizeValue } from './value-types';
import { type EqConfig, VisualNode } from './vocabulary';
import './lowering/canvas';

// What a canvas hands the app's handlers, which a page names only beside one.
export { CanvasPointer } from './canvas-pointer';

/**
 * W3: a component draws its OWN pixels inside the box the layout gives it, once per frame.
 *
 * Everything else in the vocabulary is composed from nodes, which is right for a user interface
 * and wrong for a visualization: a sunburst of a million files, a physics-driven set of bubbles, a
 * chart recomputed from data that never stops. Those are ARITHMETIC over a box.
 *
 * Pointer events arrive in the canvas's OWN coordinates, which is what makes the hit test the
 * app's: polar for a sunburst, per-particle for a simulation. The engine hands over the point and
 * does not pretend to know what was drawn there.
 */
export class Canvas extends VisualNode {
  readonly nodeKind = 'canvas';
  draw: (painter: ICanvasPainter) => void;
  width: SizeValue;
  height: SizeValue;
  onPointerDown: ((pointer: CanvasPointer) => void) | null = null;
  onPointerMove: ((pointer: CanvasPointer) => void) | null = null;
  onPointerUp: ((pointer: CanvasPointer) => void) | null = null;
  onPointerLeave: (() => void) | null = null;
  /** A press the canvas took ending without its up (C# twin, #2491): once, in place of the up. */
  onPointerCancel: (() => void) | null = null;
  label: string | null = null;

  constructor(
    draw: (painter: ICanvasPainter) => void,
    width?: SizeValue | number,
    height?: SizeValue | number,
    config?: EqConfig,
  ) {
    super();
    this.draw = draw;
    // A number arrives raw: C#'s float to SizeValue conversion passes through to the twin, which
    // normalizes it as every node does (#2407). Held as the number, a canvas of 96 read as no size at
    // all, so the browser built it as one that fills, where the server had drawn it at 96.
    const across = SizeValue.from(width);
    const down = SizeValue.from(height);
    // Hug becomes Fill: a canvas with no stated size wants the room it is offered, which is what a
    // visualization almost always means (the C# constructor makes the same substitution).
    this.width = across && across.kind !== 'hug' ? across : SizeValue.fill;
    this.height = down && down.kind !== 'hug' ? down : SizeValue.fill;
    if (config) {
      Object.assign(this, config);
      // An initializer's size arrives as the number too (`{ Width = 96 }`), and is normalized the same way. C# sets it
      // after its constructor, so a hug an initializer names stays a hug.
      this.width = SizeValue.from(this.width as SizeValue | number) ?? SizeValue.fill;
      this.height = SizeValue.from(this.height as SizeValue | number) ?? SizeValue.fill;
    }
  }
}
