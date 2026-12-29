/**
 * The client half of the C# `Measured`: tells a component the size its child was laid out at, once it is laid out and
 * again whenever its width or its height changes.
 *
 * The declaration is collected during the pass, on the state the node's POSITION keeps, and committed after the write,
 * since an element has no size before it exists. The commit reads the size there, and a `ResizeObserver` of its own
 * hears the changes no pass makes: an image that loads, a font that arrives, a window made narrower.
 *
 * The size is a COMPUTED width and height: the laid-out numbers, fractions included, where `offsetHeight` rounds them and
 * `getBoundingClientRect` scales them by a transform around the element. It is the child's own box that is read, and not
 * the `div` the node lowers to, which a column stretches to its width whatever the child inside it states. The `div` is
 * read where the child has no box to read, a run of words, and says when none of it is displayed: it computes to `auto`
 * then, or to the percentage it states where the child fills, and neither is a size, so nothing is reported.
 */

import { afterWrite, reportUncaught } from './after-write';
import type { Element as Position } from './components/Element';
import { nodeStateFor, type NodeState } from './node-states';
import { registerSurface } from './surfaces';
import { Size } from './value-types';
import { DISPOSABLE } from '../utils/protocols';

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
  /** The child's own box, when it has one: the element the size is read from. */
  box: HTMLElement | null = null;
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

  /** Reports the size the child is laid out at, when there is one and it is not the one last reported. */
  report(): void {
    const view = this.view;
    if (!view?.isConnected) {
      this.letGo();
      return;
    }
    const around = sizeOf(view);
    // Not displayed. Asked of the `div` first, since a length the child states computes to itself, laid out or not.
    if (!around) return;
    const box = boxIn(view);
    this.follow(box);
    const size = (box && sizeOf(box)) ?? around;
    if (this.reported?.width === size.width && this.reported.height === size.height) return;
    this.reported = size;
    this.onChanged?.(size);
  }

  /**
   * Hears `box` beside the `div`, whose width says nothing of a narrower child's. From the next frame on: an element first
   * observed inside an observer's own callback is one the browser reports as undelivered, to the page's error handler.
   * Nothing is missed by it, since a frame lays out after its callbacks and the first answer comes with that layout.
   */
  private follow(box: HTMLElement | null): void {
    if (this.box === box) return;
    if (this.box) this.observer?.unobserve(this.box);
    this.box = box;
    if (!box || !this.observer) return;
    requestAnimationFrame(() => {
      if (this.box === box) this.observer?.observe(box, { box: 'border-box' });
    });
  }

  /** Stops watching the element. */
  letGo(): void {
    this.observer?.disconnect();
    this.observer = undefined;
    this.box = null;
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

/**
 * The first element inside `parent` that is displayed and has a box of its own, read through what draws none (an InView's
 * wrapper, the arm of an adaptive node that is shown), or null when there is none, as for a run of words.
 */
function boxIn(parent: Element): HTMLElement | null {
  for (const child of parent.children) {
    const { display, width } = getComputedStyle(child);
    if (display === 'none') continue;
    if (display !== 'contents') return pixels(width) === null ? null : (child as HTMLElement);
    const inner = boxIn(child);
    if (inner) return inner;
  }
  return null;
}

/** The size an element computes to, its padding and its border counted, or null when it computes to none. As a `Size`,
 * which holds singles, so two are compared as C# would compare them. */
function sizeOf(element: HTMLElement): Size | null {
  const style = getComputedStyle(element);
  const width = pixels(style.width);
  const height = pixels(style.height);
  if (width === null || height === null) return null;
  if (style.boxSizing !== 'content-box') return new Size(width, height);
  return new Size(
    outer(width, [style.paddingLeft, style.paddingRight, style.borderLeftWidth, style.borderRightWidth], element.offsetWidth),
    outer(height, [style.paddingTop, style.paddingBottom, style.borderTopWidth, style.borderBottomWidth], element.offsetHeight),
  );
}

/** A content box's length with its edges, and with the scrollbar chromium leaves out of it and firefox does not: what
 * the element's rounded length has beyond them, which rounding alone never makes two pixels. */
function outer(content: number, edges: string[], rounded: number): number {
  const length = edges.reduce((sum, edge) => sum + (pixels(edge) ?? 0), content);
  return rounded - length > 2 ? length + Math.round(rounded - length) : length;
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

/** Attaches what the pass declared, once it is written, and reads the size of each element it newly watches. A callback
 * that throws costs its own report alone. */
export function commitMeasured(): void {
  releaseDetachedMeasured();
  if (declared.size === 0) return;
  if (typeof document !== 'undefined') {
    for (const element of document.querySelectorAll<MeasuredElement>('[data-eq-measured]')) {
      const state = declared.get(element.getAttribute('data-eq-measured') ?? '');
      if (!state) continue;
      if (state.view !== element) state.watch(element);
      try {
        state.report();
      } catch (error) {
        reportUncaught(error);
      }
    }
  }
  declared.clear();
}

/** Lets go of every watched element that has left the document: a root unmounts without a pass. */
export function releaseDetachedMeasured(): void {
  for (const state of [...watched]) if (!state.view?.isConnected) state.letGo();
}

// The size a child was laid out at is read once the pass is written.
registerSurface('measured', { settle: () => afterWrite(commitMeasured), release: releaseDetachedMeasured });
