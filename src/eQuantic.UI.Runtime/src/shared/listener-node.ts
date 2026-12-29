/**
 * The node class of listener, and the owner of their lowering: importing this module loads the lowering
 * that registers under the kind, so a page whose code never builds such a node never loads it, and one that
 * does has it registered before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 * The classes are moved unchanged from `vocabulary.ts`, which imports none of them.
 */
import type { HitTestBehaviorValue } from './enums.generated';
import type { PointerEvent } from './value-types';
import { type EqConfig, type VisualChild, VisualNode } from './vocabulary';
import './lowering/listener';

/**
 * Mirror of the C# `Listener` (#1562): any subtree hears the raw pointer, in its own coordinates, where its
 * `behavior` says it is hit.
 */
export class Listener extends VisualNode {
  readonly nodeKind = 'listener';
  child: VisualChild;
  onPointerDown: ((event: PointerEvent) => void) | null = null;
  onPointerMove: ((event: PointerEvent) => void) | null = null;
  onPointerUp: ((event: PointerEvent) => void) | null = null;
  onPointerCancel: ((event: PointerEvent) => void) | null = null;
  onPointerHover: ((event: PointerEvent) => void) | null = null;
  onPointerScroll: ((event: PointerEvent) => void) | null = null;
  onPointerPanZoomStart: ((event: PointerEvent) => void) | null = null;
  onPointerPanZoomUpdate: ((event: PointerEvent) => void) | null = null;
  onPointerPanZoomEnd: ((event: PointerEvent) => void) | null = null;
  behavior: HitTestBehaviorValue = 'deferToChild';
  holdsPointer = false;

  constructor(child: VisualChild, config?: EqConfig) {
    super();
    this.child = child;
    if (config) Object.assign(this, config);
  }

  /** Whether it hears a trackpad's gesture as one, so its movement is not told as a scroll too. */
  get hearsPanZoom(): boolean {
    return !!(this.onPointerPanZoomStart || this.onPointerPanZoomUpdate || this.onPointerPanZoomEnd);
  }
}
