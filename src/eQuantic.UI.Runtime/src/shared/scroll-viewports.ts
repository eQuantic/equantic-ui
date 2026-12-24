/**
 * The after-pass half of the ScrollView's out-channels (the shortcut/camera pattern): lowering
 * DECLARES what each scroll view wants — its initial offset, its viewport callback — on the state its
 * POSITION keeps (`ScrollViewportState`), whose id is stamped on the element as `data-eq-scroll`;
 * `commitScrollViewports()` runs once the pass has been WRITTEN, finds the real elements, applies the
 * offset ONCE (the browser owns the position after adoption — re-applying every pass would fight the
 * user's own scrolling) and each request the app made since once per version, and
 * reports the measured viewport's size whenever its width or its height changed. A windowed list is (offset, viewport) and
 * neither is knowable before layout — this is where layout has happened.
 *
 * It also moves the view by each change of its CORRECTION (C# `ScrollView.OffsetCorrection`), before any request: a
 * box above the offset that resized is moved past in the task that wrote its new size.
 *
 * What it remembers between passes (that the offset was applied, the request honoured, the viewport
 * reported, the observer) belongs to the position and to the element it adopted, together. It lived
 * on the DOM element, which the reconciler hands to whatever node is lowered at its place: a scroll
 * view that took another's place inherited its offset, and a request of the same version as the one
 * before it was never honoured. Now an element handed from one position to another starts at the new
 * one's offset, and a position that leaves the tree lets go of its observer (docs/ELEMENT-TREE-PLAN.md
 * 3.7, #1454).
 *
 * Two things measured the wrong viewport, or none. The commit ran as the pass ENDED, while its tree
 * was still a value the render manager had yet to write, so it measured the tree before: a scroll
 * view seen for the first time was measured only by the next pass, and a pass that changed a
 * viewport's size reported the old one. And a viewport that changes with no pass at all (the window
 * resized, a splitter dragged, a panel opened beside it) was never measured again: a code editor
 * that fills an IDE's pane kept building the rows it built for the old height, and the rest of the
 * pane stayed blank until something scrolled. So the commit waits for the write, the way the in-view
 * commit does, and each scroll view that reports its viewport is watched by a `ResizeObserver` of
 * its own. Photon measures every frame and needed neither.
 */

import type { Element as Position } from './components/Element';
import { DISPOSABLE, nodeStateFor, type NodeState } from './node-states';
import { readsRightToLeft } from '../dom/reading-direction';
import { Size } from './value-types';

export interface ScrollViewportDeclaration {
  horizontal: boolean;
  /** Programmatic position to apply on ADOPTION only. */
  offset?: number;
  /** Where the app asks it to go after that: applied once per version (C# `ScrollRequest`). */
  request?: { readonly version: number; readonly offset: number };
  /** The viewport's size, both extents of the room inside the scroller (C# `ScrollView.OnViewportChanged`). */
  onViewportChanged?: (viewport: Size) => void;
  /** The running total of what the content before the offset has grown by (C# `ScrollView.OffsetCorrection`), or
   * undefined for a view that takes none. */
  correction?: number;
}

/** The element a scroll view's position adopted, and which position that was. */
interface AdoptedScrollElement extends HTMLElement {
  __eqScroll?: ScrollViewportState;
}

/**
 * What a scroll view's position keeps between passes: the latest declaration, the element it adopted
 * and what it did there once (the offset, the last request, the last viewport), and the observer
 * watching that element's size. Adopting another element starts all of it again, and so does a
 * position the element is handed to.
 */
export class ScrollViewportState implements NodeState {
  /** Disposed when its position leaves the tree (`node-states.ts`). */
  static readonly $interfaces = DISPOSABLE;

  /** What the latest pass declared: a rebuilt tree hands over a new closure over new state every
   * pass, and the observer reads whichever is current when the size changes. */
  declaration: ScrollViewportDeclaration | null = null;
  /** The element this position adopted, or null before the first commit and after it let go. */
  view: AdoptedScrollElement | null = null;
  /** The version of the last request honoured: the same request built again moves nothing. */
  requested: number | undefined = undefined;
  /** The size last reported, both extents: a change of either reports again. */
  viewport: Size | undefined = undefined;
  /** The size reported before that one, while the view's own box stayed as it was. */
  before: Size | undefined = undefined;
  /** The view's own box at the last report, a scrollbar that takes space included. */
  box: Size | undefined = undefined;
  /** Whether the room across the axis is held at the narrower of two it kept going between (`reportViewport`). */
  held = false;
  observer: ResizeObserver | undefined = undefined;
  /** The total of the correction last acted on: none before the position states one. */
  correctionSeen: number | undefined = undefined;
  /** The total less what whole pixels left of its last step: a browser's scroller holds no fraction of one, so that
   * rest is owed and goes with the next change. */
  correctionTaken = 0;
  /** Where the view was last heard to stand, by its scroll event or moved from here. The end of content that shrank
   * pulls a scroller back at layout and its event comes a frame later, so until then this is where it stood. */
  standing = 0;
  /** Whether it has adopted an element before, whose next one starts at the total as it stands. */
  private adopted = false;

  /** Adopts `view`: a new element is scrolled to the declared offset, and one another position held
   * before is scrolled there even when none is declared, so it never shows where it was left. */
  adopt(view: AdoptedScrollElement, declaration: ScrollViewportDeclaration): void {
    const before = view.__eqScroll;
    const handedOver = before !== undefined && before !== this;
    if (handedOver && before.view === view) before.letGo();
    this.letGo();
    this.view = view;
    view.__eqScroll = this;
    this.requested = undefined;
    this.viewport = undefined;
    this.before = undefined;
    this.box = undefined;
    this.held = false;
    const offset = declaration.offset ?? 0;
    if (offset || handedOver) scrollTo(view, declaration.horizontal, offset);
    this.startCorrection(declaration);
    this.hear();
    view.addEventListener('scroll', this.hear, { passive: true });
  }

  /** Keeps where the view stands. */
  readonly hear = (): void => {
    if (this.view) this.standing = scrollOffsetOf(this.view, this.declaration?.horizontal ?? false);
  };

  /** A position that goes to another element takes the total as its start and moves nothing. Its first one does not
   * reset it, whoever held that element: a view built twice before its first commit still owes the change between the
   * two, and the total is the position's own, as it is on Photon. */
  private startCorrection(declaration: ScrollViewportDeclaration): void {
    if (this.adopted) {
      this.correctionSeen = declaration.correction;
      this.correctionTaken = declaration.correction ?? 0;
    }
    this.adopted = true;
  }

  /** Stops watching the element's size: it left the document, or nothing asks for its viewport. */
  stopWatching(): void {
    this.observer?.disconnect();
    this.observer = undefined;
    watched.delete(this);
  }

  /** Lets go of the element it adopted. */
  letGo(): void {
    this.stopWatching();
    this.view?.removeEventListener('scroll', this.hear);
    this.view = null;
  }

  dispose(): void {
    this.letGo();
    this.declaration = null;
  }
}

/** The scroll views the latest passes declared, by their position's id, until the commit reads them. */
const declared = new Map<string, ScrollViewportState>();

/**
 * Declares what the scroll view at `position` wants, on the state the position keeps, and answers
 * the id the lowering stamps on its element as `data-eq-scroll`.
 */
export function declareScrollViewport(position: Position, declaration: ScrollViewportDeclaration): string {
  const state = nodeStateFor(position, ScrollViewportState);
  state.declaration = declaration;
  // The first total a position states moves nothing: it is where the counting starts.
  if (state.correctionSeen === undefined && declaration.correction !== undefined) {
    state.correctionSeen = state.correctionTaken = declaration.correction;
  }
  const id = String(position.id);
  declared.set(id, state);
  return id;
}

/**
 * The scroll views watched for their size. One is let go when it leaves the document or stops
 * asking, at once rather than on the next resize, which an element that was simply unmounted never
 * has, and when its position leaves the tree. Never because a pass did not lower it: a page has a
 * root per page and per bridge, each with passes of its own, and one root's pass says nothing about
 * another root's scroll views.
 */
const watched = new Set<ScrollViewportState>();

/**
 * Lets go of every watched scroll view that has left the document. A root unmounts without a pass
 * (`RenderManager.unmount`), so no commit follows to notice, and the observer would hold the element
 * and its component's callback for as long as the page lived.
 */
export function releaseDetachedScrollViewports(): void {
  for (const state of [...watched]) if (!state.view?.isConnected) state.stopWatching();
}

/**
 * Where a scroll view is on its axis, counted from the READING START (#1569): the distance toward the end, in
 * both directions, as Flutter's `ScrollPosition.pixels` is. A horizontal view that reads right to left has its
 * `scrollLeft` at 0 at the start and negative toward the end (CSSOM View), so the offset is its negation.
 * Read where the view sits, at the read: the nearest `[dir]` is the page's to rewrite, never a lowering's.
 */
export function scrollOffsetOf(view: HTMLElement, horizontal: boolean): number {
  if (!horizontal) return view.scrollTop;
  // `0 -` rather than a unary minus: the start is 0, not -0, which a caller comparing with Object.is would see.
  return readsRightToLeft(view) ? 0 - view.scrollLeft : view.scrollLeft;
}

/** Scrolls a view to an offset counted from the reading start, the inverse of `scrollOffsetOf`. */
function scrollTo(view: HTMLElement, horizontal: boolean, offset: number): void {
  if (!horizontal) view.scrollTop = offset;
  else view.scrollLeft = readsRightToLeft(view) ? 0 - offset : offset;
}

/**
 * How far the end of content that shrank has pulled the view back since it was last heard. A box that shrank above the
 * view did both, bringing the end nearer and asking for the correction, and Flutter corrects an offset before it clamps
 * it: counted from where the end left the view, one shrink would move it twice.
 */
function cutOf(state: ScrollViewportState, view: HTMLElement, horizontal: boolean): number {
  const now = scrollOffsetOf(view, horizontal);
  const end = horizontal ? view.scrollWidth - view.clientWidth : view.scrollHeight - view.clientHeight;
  // Whole pixels: the end of a content of 100.5 points reads one short of it, or past it.
  return state.standing > now && now >= end - 1 ? state.standing - now : 0;
}

/**
 * Moves the view by the change of its total, and by what whole pixels left of the changes before. The scroller answers
 * with a scroll event, which reports where the view went, as a reader's scroll does.
 *
 * What an end of the content refuses is let go, as Flutter corrects an offset, then clamps it, and owes nothing: by the
 * next change the content has moved and the reader may have scrolled, and what was refused then would be a jump.
 */
function correctOffset(state: ScrollViewportState, view: HTMLElement, declaration: ScrollViewportDeclaration): void {
  const total = declaration.correction;
  if (total === undefined || total === state.correctionSeen) return;
  state.correctionSeen = total;
  const from = scrollOffsetOf(view, declaration.horizontal) + cutOf(state, view, declaration.horizontal);
  const to = from + total - state.correctionTaken;
  scrollTo(view, declaration.horizontal, to);
  state.hear();
  const rest = to - state.standing;
  // Under one pixel is the scroller's rounding. More is what an end refused.
  state.correctionTaken = Math.abs(rest) < 1 ? total - rest : total;
}

/** Whether a commit is already waiting for the write. */
let scheduled = false;

/**
 * Commits AFTER the pass's DOM has been written: a microtask is the first moment after the write,
 * and it keeps the commit itself synchronous for tests that drive it directly (see
 * `scheduleInViewCommit`, the same move for the same reason).
 */
export function scheduleScrollViewportCommit(): void {
  if (scheduled || (declared.size === 0 && watched.size === 0)) return;
  scheduled = true;
  // ONE commit for however many passes end before it runs: two roots mounted in one task scheduled
  // two, the first consumed every declaration, and the second read an empty tree and let go of
  // every scroll view on the page.
  const commit = () => {
    scheduled = false;
    commitScrollViewports();
  };
  // After the write on every engine: committing on the spot where there is no queueMicrotask
  // measured the tree before, which is the defect this deferral exists to remove.
  if (typeof queueMicrotask === 'function') queueMicrotask(commit);
  else void Promise.resolve().then(commit);
}

export function commitScrollViewports(): void {
  if (declared.size === 0 && watched.size === 0) return;
  if (typeof document === 'undefined') {
    declared.clear();
    return;
  }
  const mounted = document.querySelectorAll<AdoptedScrollElement>('[data-eq-scroll]');
  for (const view of mounted) {
    const state = declared.get(view.getAttribute('data-eq-scroll') ?? '');
    const declaration = state?.declaration;
    if (!state || !declaration) continue;

    if (state.view !== view) state.adopt(view, declaration);
    // Before a request, which is where the app asks to be and so has the last word.
    correctOffset(state, view, declaration);
    // A request the app made since: honoured once per version, after the write, so the content it
    // scrolls over is there. The browser clamps the position to what the content can scroll, and the
    // scroll event it raises reports where the view went, as a reader's scroll does.
    const request = declaration.request;
    if (request && request.version !== state.requested) {
      state.requested = request.version;
      scrollTo(view, declaration.horizontal, request.offset);
      state.hear();
    }

    reportViewport(state);
    // Watched from here on, once: its size can change with no pass to measure it. The observer
    // is the position's, and watches the element it adopted, so it goes when either does. Its first
    // answer, as it starts watching, is the size just reported, and stays silent. A scroll view that
    // keeps its offset and stops asking for its viewport stops being watched, rather than being told
    // of every resize for nobody.
    if (!declaration.onViewportChanged) {
      state.stopWatching();
      continue;
    }
    if (typeof ResizeObserver !== 'function') continue;
    if (!state.observer) {
      const observer = new ResizeObserver(() => reportViewport(state));
      observer.observe(view);
      state.observer = observer;
      watched.add(state);
    }
  }
  for (const state of [...watched]) {
    const view = state.view;
    if (!view?.isConnected || view.getAttribute('data-eq-scroll') === null) state.stopWatching();
  }
  declared.clear();
}

/** Whether both extents are the same, `other` being none before anything was read. */
const sameSize = (size: Size, other: Size | undefined): boolean =>
  other !== undefined && size.width === other.width && size.height === other.height;

/**
 * Reports the viewport's size when its width or its height changed since it was last reported: a sliver that lays
 * tiles across a vertical view needs the width as much as a window of rows needs the height. Reported once the
 * view has an extent along its axis, which a view the browser has not laid out has not.
 *
 * A scrollbar that takes space can leave no width that is true: content laid out in the whole width overflows, the bar
 * comes, and laid out in what the bar leaves it fits, so the bar goes. Reported each time, a grid built again for as long
 * as the page stood open. So when the room goes back to what it was with the view's own box unchanged, the narrower of the
 * two stands, as a browser keeps the bar for content of its own, until the box changes. What it costs is a list that
 * goes short, long and short again in one box: it is laid out in the width beside the bar, and drawn across the whole.
 */
function reportViewport(state: ScrollViewportState): void {
  // A scroll view that stopped asking lost its marker with its declaration: its old callback is
  // not called for a size nobody wants any more.
  const view = state.view;
  if (!view?.isConnected || !view.hasAttribute('data-eq-scroll')) {
    state.stopWatching();
    return;
  }
  const declaration = state.declaration;
  // A client extent is an integer, exact as a single, but the seam rounds like every other
  // float-typed one rather than lean on that fact about the DOM: the `Size` twin holds each as one.
  const viewport = new Size(view.clientWidth, view.clientHeight);
  const extent = declaration?.horizontal ? viewport.width : viewport.height;
  const last = state.viewport;
  if (extent <= 0 || sameSize(viewport, last)) return;

  const box = new Size(view.offsetWidth, view.offsetHeight);
  const resized = !sameSize(box, state.box);
  if (resized) {
    state.box = box;
    state.before = undefined;
    state.held = false;
  }
  const across = declaration?.horizontal ? 'height' : 'width';
  if (last !== undefined) {
    if (state.held && viewport[across] > last[across]) return;
    if (viewport[across] < last[across] && sameSize(viewport, state.before)) state.held = true;
  }

  // What was reported in another box says nothing of a scrollbar in this one.
  state.before = resized ? undefined : last;
  state.viewport = viewport;
  declaration?.onViewportChanged?.(viewport);
}
