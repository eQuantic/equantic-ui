/**
 * The client half of the C# `Measured`: tells a component the size its child was laid out at, once it is laid out and
 * again whenever its width or its height changes.
 *
 * The declaration is collected during the pass, on the state the node's POSITION keeps, and committed after the write,
 * since an element has no size before it exists. The commit reads the size there, and a `ResizeObserver` of its own
 * hears the changes no pass makes: an image that loads, a font that arrives, a window made narrower.
 *
 * The size is the element's COMPUTED width and height: the laid-out numbers, fractions included, where `offsetHeight`
 * rounds them and `getBoundingClientRect` scales them by a transform around the element. A box that is not displayed
 * computes to `auto`, or to the percentage it states where it fills, and neither is a size, so nothing is reported.
 */

import type { Element as Position } from './components/Element';
import { DISPOSABLE, nodeStateFor, type NodeState } from './node-states';
import { Size } from './value-types';

/** The element a measured position watches, and which position that is. */
interface MeasuredElement extends HTMLElement {
  __eqMeasured?: MeasuredState;
}

/**
 * What a `Measured` position keeps between passes: the latest callback, the element it watches, the observer, and the
 * size last reported. The size is the position's, as Photon keeps it, so another element under the same position says
 * nothing of a size already told, and a `Measured` at another's place reports its own first size.
 */
export class MeasuredState implements NodeState {
  /** Disposed when its position leaves the tree (`node-states.ts`). */
  static readonly $interfaces = DISPOSABLE;

  /** What the latest pass handed: a new closure over new state every pass. */
  onChanged: ((size: Size) => void) | null = null;
  view: MeasuredElement | null = null;
  observer: ResizeObserver | undefined = undefined;
  reported: Size | undefined = undefined;

  /** Watches `view`, letting go of whatever watched it before, this position or another. */
  watch(view: MeasuredElement): void {
    const before = view.__eqMeasured;
    if (before && before !== this && before.view === view) before.letGo();
    this.letGo();
    this.view = view;
    view.__eqMeasured = this;
    watched.add(this);
    if (typeof ResizeObserver !== 'function') return;
    this.observer = new ResizeObserver(() => this.report());
    this.observer.observe(view);
  }

  /** Reports the size the element computes to, when there is one and it is not the one last reported. */
  report(): void {
    const view = this.view;
    if (!view?.isConnected) {
      this.letGo();
      return;
    }
    const style = getComputedStyle(view);
    const width = pixels(style.width);
    const height = pixels(style.height);
    if (width === null || height === null) return;
    // A `Size` holds singles, as the C# twin does: compared as C# would compare them.
    const size = new Size(width, height);
    if (this.reported?.width === size.width && this.reported.height === size.height) return;
    this.reported = size;
    this.onChanged?.(size);
  }

  /** Stops watching the element. */
  letGo(): void {
    this.observer?.disconnect();
    this.observer = undefined;
    this.view = null;
    watched.delete(this);
  }

  dispose(): void {
    this.letGo();
    this.onChanged = null;
  }
}

/** A computed length as a number of pixels, or null for what is no length (`auto`, a percentage, nothing). */
function pixels(length: string): number | null {
  return length.endsWith('px') ? Number(length.slice(0, -2)) : null;
}

/** The positions the latest passes declared, by their position's id, until the commit reads them. */
const declared = new Map<string, MeasuredState>();

/** The positions watching an element, so one that leaves the document is let go with no resize to say so. */
const watched = new Set<MeasuredState>();

/**
 * Declares the `Measured` at `position`, on the state the position keeps, and answers the id the lowering stamps on its
 * element as `data-eq-measured`. Called once per pass.
 */
export function declareMeasured(position: Position, onChanged: ((size: Size) => void) | null): string {
  const state = nodeStateFor(position, MeasuredState);
  state.onChanged = onChanged;
  const id = String(position.id);
  declared.set(id, state);
  return id;
}

/** Attaches what the pass declared, once it is written, and reads the size of each element it newly watches. */
export function commitMeasured(): void {
  releaseDetachedMeasured();
  if (declared.size === 0) return;
  if (typeof document !== 'undefined') {
    for (const element of document.querySelectorAll<MeasuredElement>('[data-eq-measured]')) {
      const state = declared.get(element.getAttribute('data-eq-measured') ?? '');
      if (!state) continue;
      if (state.view !== element) state.watch(element);
      state.report();
    }
  }
  declared.clear();
}

/** Lets go of every watched element that has left the document: a root unmounts without a pass. */
export function releaseDetachedMeasured(): void {
  for (const state of [...watched]) if (!state.view?.isConnected) state.letGo();
}
