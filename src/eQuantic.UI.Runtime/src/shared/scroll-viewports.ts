/**
 * The after-pass half of the ScrollView's out-channels (the shortcut/camera pattern): lowering
 * DECLARES what each scroll view wants — its initial offset, its viewport callback — on the state its
 * POSITION keeps (`ScrollViewportState`), whose id is stamped on the element as `data-eq-scroll`;
 * `commitScrollViewports()` runs once the pass has been WRITTEN, finds the real elements, applies the
 * offset ONCE (the browser owns the position after adoption — re-applying every pass would fight the
 * user's own scrolling) and each request the app made since once per version, says where the view stands in an
 * element it adopts, and reports the measured viewport's size whenever its width or its height changed. A windowed list is (offset, viewport) and
 * neither is knowable before layout — this is where layout has happened.
 *
 * It also moves the view by each change of its CORRECTION (C# `ScrollView.OffsetCorrection`), before any request: a
 * box above the offset that resized is moved past in the task that wrote its new size.
 *
 * What a view holds is not always all there by then: a `LayoutBuilder` builds in the next pass, for the room the browser
 * gave it, and a custom layout has its size once its delegate ran. Asked past what is there, the browser stops the view
 * short, so where it was asked to stand is OWED, and asked for again until what it holds is all there (#2854).
 *
 * What it remembers between passes (where the view stands, the request honoured, the correction last acted on, the
 * viewport reported, the observer) belongs to the position. It lived on the DOM element, which the reconciler
 * hands to whatever node is lowered at its place: a scroll view that took another's place inherited
 * its offset, and a request of the same version as the one before it was never honoured. Now an element
 * handed from one position to another starts at the new one's offset, a position whose element is replaced
 * stands in the new one where it stood, and one that leaves the tree lets go of its observer
 * (docs/ELEMENT-TREE-PLAN.md 3.7, #1454, #2641). A page's positions are its own, so the scroll views of the page a
 * navigation brings start at their own offsets in the elements they take over, and a layout's stay where they stand. For that every scroll view's position adopts its element,
 * one that asks for nothing included: its element was known to nobody, and the view that took it next, or
 * the same view the day it asked for something, read it as new.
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

import { placePanelsIn } from '../dom/anchor-panels';
import { afterWrite } from './after-write';
import type { Element as Position } from './components/Element';
import { nodeStateFor, type NodeState } from './node-states';
import { DISPOSABLE } from '../utils/protocols';
import type { GlidingView } from '../dom/glide';
import { noteScrolled } from '../dom/kept-scroll';
import { readsRightToLeft } from '../dom/reading-direction';
import { surfacesOwe } from './surfaces';
import { Size } from './value-types';

export interface ScrollViewportDeclaration {
  horizontal: boolean;
  /** Where the view starts: read when it is first lowered, or when it turns to the other axis, and never again. */
  offset?: number;
  /** Where the app asks it to go after that: applied once per version (C# `ScrollRequest`). */
  request?: { readonly version: number; readonly offset: number };
  /** Told where the view stands as it adopts an element, and by the lowering's own listener as it scrolls (C#
   * `ScrollView.OnScrolled`). */
  onScrolled?: (offset: number) => void;
  /** The viewport's size, both extents of the room inside the scroller (C# `ScrollView.OnViewportChanged`). */
  onViewportChanged?: (viewport: Size) => void;
  /** The running total of what the content before the offset has grown by (C# `ScrollView.OffsetCorrection`), or
   * undefined for a view that takes none. */
  correction?: number;
}

/** The element a scroll view's position adopted, and which position that was. */
export interface AdoptedScrollElement extends GlidingView {
  __eqScroll?: ScrollViewportState;
}

/**
 * What a scroll view's position keeps between passes: the latest declaration, the axis it was opened on and where
 * it stands on it, the last request it honoured, the element it adopted with the last viewport it reported there,
 * and the observer watching that element's size. Another element it adopts shows the view where it stood, as Photon
 * does, which keeps no element at all; only its viewport is reported again.
 */
export class ScrollViewportState implements NodeState {
  /** Disposed when its position leaves the tree (`node-states.ts`). */
  static readonly $interfaces = DISPOSABLE;

  /** What the latest pass declared: a rebuilt tree hands over a new closure over new state every
   * pass, and the observer reads whichever is current when the size changes. */
  declaration: ScrollViewportDeclaration | null = null;
  /** The axis the view was opened on, or undefined before it was lowered (C# `ScrollState.Horizontal`). */
  horizontal: boolean | undefined = undefined;
  /** Where the view stands, counted from the reading start: the offset it was opened with, and from there wherever
   * its element was scrolled, by whoever scrolled it (C# `ScrollState.Offset`). A later pass never changes it (#2641).
   * The end of content that shrank pulls a scroller back at layout and its event comes a frame later, so until then this
   * is where it stood (`cutOf`). */
  standing = 0;
  /** Where the view was asked to stand while what it holds was not all there, or null once it stands there, at the end of
   * all it holds, or where a reader took it. */
  owed: number | null = null;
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
  /** Whether the view was drawn on this axis: where it stands is then a place a reader was at, not one it was asked to
   * open at. */
  drawn = false;
  /** Whether it said where it stands in the element it adopted. */
  private said = false;

  /** The element was scrolled: read there and then, since an element about to be replaced has nothing left to read.
   * One with no box, in an arm the window does not show, says 0 wherever it stood, and is not read. */
  private readonly follow = (): void => {
    const view = this.view;
    if (!view || !(view.clientWidth || view.clientHeight)) return;
    const at = scrollOffsetOf(view, this.horizontal === true);
    // Somewhere else than the runtime left it: a reader who scrolls what is there already is not taken away from it.
    if (at !== this.standing) this.owe(null);
    this.standing = at;
    this.drawn = true;
  };

  /** Keeps where the view is still to be scrolled to, or that it is nowhere else than here. */
  private owe(offset: number | null): void {
    this.owed = offset;
    if (offset === null) owing.delete(this);
    else owing.add(this);
  }

  /** The view shows a node it was asked to (`reveal.ts`): going on to where it was still to open would take the node away. */
  shows(): void {
    this.owe(null);
  }

  /** Adopts `view` and scrolls it to where this position stands. An element another position held before, or this one on
   * the other axis, is scrolled on both, and to a start of 0 too, so it never shows where it was left. One that holds
   * less than the element it replaces pulls the view back, as content that shrank does: its scroll event says so a frame
   * later, and until then the view stands where it stood. */
  adopt(view: AdoptedScrollElement): void {
    const before = view.__eqScroll;
    if (before && before !== this && before.view === view) before.letGo();
    this.letGo();
    this.view = view;
    this.said = false;
    view.__eqScroll = this;
    view.addEventListener('scroll', this.follow, { passive: true });
    if (before) scrollTo(view, this.horizontal !== true, 0);
    const [drawn, stood, found] = [this.drawn, this.standing, scrollOffsetOf(view, this.horizontal === true)];
    const offset = this.owed ?? stood;
    if (before || offset) this.moveTo(offset);
    // The server's own element, which a reader may have scrolled before the page's code arrived.
    else this.follow();
    // An element already at its end is not scrolled, so no event would come.
    if (drawn && this.standing < stood && this.standing !== found) this.standing = stood;
  }

  /** Scrolls the adopted element to `offset`, and stands where the browser put it: at the end of what it holds, for one
   * past it, where it stays unless what it holds is still to come. One with no box takes no scroll, and the next element
   * is scrolled there instead. */
  moveTo(offset: number): void {
    const view = this.view;
    if (!view) return;
    scrollTo(view, this.horizontal === true, offset);
    noteScrolled(view);
    this.standing = offset;
    this.follow();
    this.owe(this.standing < offset && surfacesOwe(view) ? offset : null);
  }

  /**
   * Says where the view stands, once in each element it adopts and as soon as that one has a box. Photon says it on every
   * frame, and here only a scroll did: a component moved to another place of its page kept the lines of where its old
   * view stood, in a new one at the top, and so did one whose reader had scrolled before the page's code came (#2808).
   */
  say(): void {
    const view = this.view;
    const onScrolled = this.declaration?.onScrolled;
    if (this.said || !onScrolled || !view || !(view.clientWidth || view.clientHeight)) return;
    this.said = true;
    onScrolled(Math.fround(scrollOffsetOf(view, this.horizontal === true)));
  }

  /** Stops watching the element's size: it left the document, or nothing asks for its viewport. What was reported is
   * forgotten with it, so whoever asks next is told. */
  stopWatching(): void {
    this.observer?.disconnect();
    this.observer = undefined;
    this.viewport = undefined;
    this.before = undefined;
    this.box = undefined;
    this.held = false;
    watched.delete(this);
  }

  /** Lets go of the element it adopted. */
  letGo(): void {
    this.stopWatching();
    this.view?.__eqGlide?.end();
    this.view?.removeEventListener('scroll', this.follow);
    this.view = null;
  }

  dispose(): void {
    this.letGo();
    this.owe(null);
    this.declaration = null;
  }

  /** Opens the view on another axis, or for the first time: nothing of where it stood on the one it leaves is kept. */
  open(horizontal: boolean, offset: number): void {
    this.letGo();
    this.horizontal = horizontal;
    this.standing = offset;
    this.correctionSeen = undefined;
    this.drawn = false;
    this.owe(null);
  }
}

/** The scroll views the latest passes declared, by their position's id, until the commit reads them. */
const declared = new Map<string, ScrollViewportState>();

/**
 * Declares what the scroll view at `position` wants, on the state the position keeps, and answers the id the lowering
 * stamps on its element as `data-eq-scroll`. Every scroll view declares, one that wants nothing too: a view drawn at 0
 * that wanted nothing was not known here, and the first offset it was built with later moved it (#2641). A view that
 * turns to the other axis is opened again, at the offset it is built with then.
 */
export function declareScrollViewport(
  position: Position,
  declaration: ScrollViewportDeclaration,
): string {
  const state = nodeStateFor(position, ScrollViewportState);
  if (state.horizontal !== declaration.horizontal) state.open(declaration.horizontal, declaration.offset ?? 0);
  state.declaration = declaration;
  // The first total a view states moves nothing: it is where the counting starts.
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

/** The scroll views that could not stand where they were asked to, what they hold not being all there. */
const owing = new Set<ScrollViewportState>();

/** Asks again for where each view is owed to stand. One that left the page is not scrolled, and goes with its position. The
 * panels open in one that moved were placed just before, by where their anchors stood, and are placed again. */
function payOwed(): void {
  for (const state of [...owing]) {
    const { view, owed, standing } = state;
    if (!view?.isConnected || owed === null) continue;
    state.moveTo(owed);
    if (state.standing !== standing) placePanelsIn(view);
  }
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
function correctOffset(state: ScrollViewportState, view: AdoptedScrollElement, declaration: ScrollViewportDeclaration): void {
  const total = declaration.correction;
  if (total === undefined || total === state.correctionSeen) return;
  const grown = total - (state.correctionSeen ?? total);
  state.correctionSeen = total;
  // One still on its way is moved from where it is going, and not from where it waits.
  const from =
    state.owed ?? scrollOffsetOf(view, declaration.horizontal) + cutOf(state, view, declaration.horizontal);
  const to = from + total - state.correctionTaken;
  state.moveTo(Math.max(0, to));
  // One still on its way is owed the fraction with the rest of where it goes.
  const rest = to - (state.owed ?? state.standing);
  // Under one pixel is the scroller's rounding. More is what an end refused.
  state.correctionTaken = Math.abs(rest) < 1 ? total - rest : total;
  // The move ended a glide the runtime had the view on, which goes on over what grew.
  view.__eqGlide?.goOn(grown, declaration.horizontal);
}

/** Whether a commit is already waiting for the write. */
let scheduled = false;

/**
 * Commits AFTER the pass's DOM has been written: a microtask is the first moment after the write,
 * and it keeps the commit itself synchronous for tests that drive it directly (see
 * `scheduleInViewCommit`, the same move for the same reason).
 */
export function scheduleScrollViewportCommit(): void {
  if (scheduled || (declared.size === 0 && watched.size === 0 && owing.size === 0)) return;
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
  if (declared.size === 0 && watched.size === 0 && owing.size === 0) return;
  if (typeof document === 'undefined') {
    declared.clear();
    return;
  }
  const mounted = document.querySelectorAll<AdoptedScrollElement>('[data-eq-scroll]');
  for (const view of mounted) {
    const state = declared.get(view.getAttribute('data-eq-scroll') ?? '');
    const declaration = state?.declaration;
    if (!state || !declaration) continue;

    if (state.view !== view) state.adopt(view);
    // Before a request, which is where the app asks to be and so has the last word.
    correctOffset(state, view, declaration);
    // A request the app made since: honoured once per version, after the write, so the content it
    // scrolls over is there. The browser clamps the position to what the content can scroll, and the
    // scroll event it raises reports where the view went, as a reader's scroll does.
    const request = declaration.request;
    if (request && request.version !== state.requested) {
      state.requested = request.version;
      view.__eqGlide?.end();
      state.moveTo(request.offset);
    }
    state.say();

    // A scroll view that stops asking for its viewport stops being watched, rather than being told of every
    // resize for nobody.
    if (!declaration.onViewportChanged) {
      state.stopWatching();
      continue;
    }
    reportViewport(state);
    // Watched from here on, once: its size can change with no pass to measure it. The observer
    // is the position's, and watches the element it adopted, so it goes when either does. Its first
    // answer, as it starts watching, is the size just reported, and stays silent.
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
  // Once the surfaces of this pass settled, in the same task: a custom layout has its size by then. The pass may be one that
  // lowered no scroll view, and built what one was waiting for.
  if (owing.size > 0) afterWrite(payOwed);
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
  // The element of a node that is no scroll view any more lost its marker: the old callback is not
  // called for a size nobody wants.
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
  state.say();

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
