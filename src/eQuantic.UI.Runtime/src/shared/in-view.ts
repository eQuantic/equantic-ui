/**
 * The client half of the C# `InView`: tells a component when its child is on screen.
 *
 * An `IntersectionObserver`, not a scroll listener. A scroll listener runs on every frame the page
 * moves and then has to measure to decide whether anything changed; the observer runs only when
 * something actually crosses, and does the measuring off the main thread. For a table of contents
 * watching thirty headings that is the difference between a page that scrolls and one that stutters.
 *
 * The declaration is collected during the pass, on the state the InView's POSITION keeps, and
 * committed after it mounts — the same shape the scroll viewports use, because an element cannot be
 * observed before it exists.
 *
 * The observer and the last visibility it reported belong to the position, as on Photon. They lived on
 * the DOM element, which the reconciler hands to whatever node is lowered at its place, so an InView
 * that took another's place inherited its observer and its last report, and was never told it was on
 * screen if the one before it already had been (#1454). A position starts from "not on screen", which is
 * what a component takes its child for until it hears otherwise, and its last report outlives the element
 * it was made of: a child that becomes another element is told gone if it went (#3353).
 *
 * What is observed is the box the child draws. An element that draws none (`display: contents`, as another
 * InView's wrapper is) has a rectangle of 0 by 0 at the window's corner, which no scroll ever moves (#3353).
 *
 * The observer compares with a part of the element, and a child larger than what it scrolls in never shows that part. How
 * much of it counts is the vocabulary's rule (`InViewThreshold`, #3351), asked again whenever the child, a box that scrolls
 * it or the window has another size.
 */

import { firstBoxIn } from '../dom/first-box';
import { scrollersOf } from '../dom/scrollers';
import type { Element as Position } from './components/Element';
import { InViewThreshold$needed } from './components/InViewThreshold$needed';
import { DISPOSABLE, nodeStateFor, type NodeState } from './node-states';

interface InViewDeclaration {
  threshold: number;
  onChanged: (visible: boolean) => void;
}

/** The part of a child that has to show where any sliver counts: more than none of it. Asked for none, a browser counts a child
 * that only touches the window, as a section under one that fills it does, and says nothing when it comes in (#3353). */
const ANY_SLIVER = 1e-30;

/** The element an InView's position watches, and which position that is. */
interface ObservedElement extends HTMLElement {
  __eqInView?: InViewState;
}

/**
 * What an InView's position keeps between passes: the latest declaration, the element it watches and the
 * box drawn of it, the observer, and the visibility last reported, which another element leaves as it is.
 */
export class InViewState implements NodeState {
  /** Disposed when its position leaves the tree (`node-states.ts`). */
  static readonly $interfaces = DISPOSABLE;

  /** What the latest pass declared: the callback is a new closure over new state every pass. */
  declaration: InViewDeclaration | null = null;
  /** The position's id, which the lowering stamps on the element. */
  id = '';
  view: ObservedElement | null = null;
  observer: IntersectionObserver | undefined = undefined;
  visible = false;
  /** The box observed: the view, or the first one drawn inside a view that draws none. */
  private box: HTMLElement | null = null;
  /** The threshold watched, a single as it is in C#, and the part of the view it asks for where it stands. */
  private threshold = 0;
  private needed = 0;
  /** Hears the sizes the answer is read from, and whose they are. */
  private sizes: ResizeObserver | undefined = undefined;
  private followed: readonly HTMLElement[] = [];

  /** Watches `view`, letting go of whatever watched it before, this position or another. The view it watches already is
   * looked at again when the threshold or the box drawn of it is another. */
  watch(view: ObservedElement, threshold: number): void {
    const single = Math.fround(threshold);
    if (this.view !== view) {
      const before = view.__eqInView;
      if (before && before !== this && before.view === view) before.letGo();
      this.letGo();
      this.view = view;
      view.__eqInView = this;
      watched.add(this);
    } else if (this.observer && this.threshold === single && this.box === drawnOf(view)) return;
    this.threshold = single;
    this.look();
  }

  /** Looks at the view again: something it is measured by may have another size, or another box may be drawn of it. */
  look(): void {
    const { view } = this;
    if (!view) return;
    const box = drawnOf(view);
    const scrollers = this.threshold > 0 ? [...scrollersOf(box)] : [];
    const needed = this.neededOf(box, scrollers);
    if (!this.observer || this.box !== box || this.needed !== needed) this.observe(box, needed);
    // Any sliver of a view that draws itself counts with no threshold, whatever its size is. A box inside one that does not is
    // followed even so: it has no size once another is drawn in its place.
    this.follow(this.threshold > 0 || drawsNone(view) ? [box, ...scrollers] : []);
  }

  /** Looks for the element again where a write took it out: a component inside the InView drew itself alone, and the pass that
   * would declare the InView never ran (#3353). One another position watches is its own: two pages mounted apart may count
   * their positions alike. */
  replaced(): void {
    if (this.view?.isConnected && this.box?.isConnected) return;
    const view = this.view?.isConnected
      ? this.view
      : document.querySelector<ObservedElement>(`[data-eq-inview="${this.id}"]`);
    if (view && (view === this.view || view.__eqInView?.view !== view))
      this.watch(view, this.threshold);
  }

  /** Observes `box` at `needed` of itself. A new observer reports at once, so nothing between the two is missed. */
  private observe(box: HTMLElement, needed: number): void {
    this.observer?.disconnect();
    this.box = box;
    this.needed = needed;
    const observer = new IntersectionObserver(
      (entries) => {
        for (const entry of entries) {
          // One let go of may still hand over what it had seen.
          if (this.observer !== observer) return;
          // TRANSITIONS only — the observer reports on every crossing, and a caller that wanted a
          // stream would have written one.
          if (this.visible === entry.isIntersecting) continue;
          this.visible = entry.isIntersecting;
          this.declaration?.onChanged(this.visible);
        }
      },
      { threshold: needed },
    );
    this.observer = observer;
    observer.observe(box);
  }

  /** How much of `box` has to show, by the rule Photon runs: of the window, and of every box that scrolls it. Each is taken
   * at the size it is laid out at, as Photon takes it: an entrance that scales them is over with nothing said of it. */
  private neededOf(box: HTMLElement, scrollers: readonly HTMLElement[]): number {
    if (this.threshold <= 0) return ANY_SLIVER;
    const page = document.documentElement;
    let [across, down] = [page.clientWidth, page.clientHeight];
    for (const scroller of scrollers) {
      across = Math.min(across, scroller.clientWidth);
      down = Math.min(down, scroller.clientHeight);
    }
    const drawn = box.getBoundingClientRect();
    return InViewThreshold$needed(
      this.threshold,
      Math.fround(laidOut(box.offsetWidth, drawn.width)),
      Math.fround(laidOut(box.offsetHeight, drawn.height)),
      Math.fround(across),
      Math.fround(down),
    );
  }

  /**
   * Looks again whenever one of `boxes` has another size: a picture that loaded, a list given less room, an adaptive arm
   * another took the place of. A box followed anew is observed from the next frame on: first observed inside the callback, it
   * is one the browser reports as undelivered, to the page's error handler.
   */
  private follow(boxes: readonly HTMLElement[]): void {
    const { followed, sizes } = this;
    if (boxes.length === followed.length && boxes.every((box, i) => box === followed[i])) return;
    this.followed = boxes;
    if (boxes.length === 0 || typeof ResizeObserver !== 'function') {
      this.unfollow();
      return;
    }
    followWindow();
    const observe = (): void => {
      if (this.followed !== boxes) return;
      this.sizes?.disconnect();
      this.sizes = new ResizeObserver(() => this.look());
      for (const box of boxes) this.sizes.observe(box, { box: 'border-box' });
    };
    if (sizes) requestAnimationFrame(observe);
    else observe();
  }

  private unfollow(): void {
    this.sizes?.disconnect();
    this.sizes = undefined;
    this.followed = [];
  }

  /** Stops watching the element. What was last reported of it stands: it is the position's. */
  letGo(): void {
    this.observer?.disconnect();
    this.observer = undefined;
    this.unfollow();
    this.view = null;
    this.box = null;
    watched.delete(this);
  }

  dispose(): void {
    this.letGo();
    this.declaration = null;
  }
}

/** Whether an element lays its children out and draws no box of its own. */
function drawsNone(view: HTMLElement): boolean {
  return getComputedStyle(view).display === 'contents';
}

/** The box drawn of `view`: itself, or the first one inside it where it draws none. Where nothing is drawn it is the view
 * still, which is never on screen. */
function drawnOf(view: HTMLElement): HTMLElement {
  return (drawsNone(view) && firstBoxIn(view)) || view;
}

/** A length as it is laid out. The drawn one is it, with its fraction, unless a transform around the element made it another:
 * a scale of nothing, or a turn, has no way back from the rectangle. An element that is no box of HTML has only that. */
function laidOut(length: number | undefined, drawn: number): number {
  return length !== undefined && Math.abs(drawn - length) >= 1 ? length : drawn;
}

let followsWindow = false;

/** Looks at every InView of the document again when the window has another size. One listener, which holds no InView: one
 * that left the page is found by nobody. */
function followWindow(): void {
  if (followsWindow) return;
  followsWindow = true;
  window.addEventListener('resize', () => {
    for (const element of document.querySelectorAll<ObservedElement>('[data-eq-inview]'))
      element.__eqInView?.look();
  });
}

/** The InViews the latest passes declared, by their position's id, until the commit reads them. */
const declared = new Map<string, InViewState>();

/** The positions that watch an element, asked after each write whether it is still there. */
const watched = new Set<InViewState>();

/**
 * Declares the InView at `position` as observed, on the state the position keeps, and answers the id
 * the lowering stamps on the observed element as `data-eq-inview`. Called once per pass.
 */
export function declareInView(position: Position, declaration: InViewDeclaration): string {
  const state = nodeStateFor(position, InViewState);
  state.declaration = declaration;
  const id = (state.id = String(position.id));
  declared.set(id, state);
  return id;
}

/**
 * Commits AFTER the pass's DOM has been written.
 *
 * The pass ends while the tree it produced is still a value — the render manager writes it once
 * `render()` has returned. Committing inside the pass therefore looked for elements that did not
 * exist yet, found none, and cleared the declarations: a freshly hydrated page carried every
 * `data-eq-inview` node with no observer on it, and only a LATER re-render (opening a menu,
 * anything) attached them. On a page where nothing else ever changes, that is never.
 *
 * A microtask is the first moment after the write, and it keeps the commit itself synchronous for
 * tests that drive it directly.
 */
export function scheduleInViewCommit(): void {
  if (declared.size === 0 && watched.size === 0) return;
  // After the write on every engine: committing on the spot where there is no queueMicrotask
  // looked for the elements before they existed, which is the defect this deferral removes.
  if (typeof queueMicrotask === 'function') queueMicrotask(commitInViewObservers);
  else void Promise.resolve().then(commitInViewObservers);
}

/**
 * Attaches what the pass declared. Re-running is cheap and idempotent: an element that already has
 * its observer keeps it and only its callback is refreshed, because a rebuilt tree hands over a new
 * closure over new state every pass.
 */
export function commitInViewObservers(): void {
  if (declared.size === 0 && watched.size === 0) return;
  if (typeof document === 'undefined' || typeof IntersectionObserver === 'undefined') {
    declared.clear();
    return;
  }

  const declares =
    declared.size > 0 ? document.querySelectorAll<ObservedElement>('[data-eq-inview]') : [];
  for (const element of declares) {
    const state = declared.get(element.getAttribute('data-eq-inview') ?? '');
    const declaration = state?.declaration;
    if (!state || !declaration) continue;

    // The callback is replaced every pass (the state reads the latest); the OBSERVER is not.
    // Re-observing would fire an initial callback on every render, which for a table of contents
    // means the highlight jumping back to whatever is on screen each time any state changes.
    state.watch(element, declaration.threshold);
  }

  declared.clear();
  for (const state of watched) state.replaced();
}

/** Drops every observer — a surface closing, or a test starting from a clean sheet. */
export function resetInViewForTests(): void {
  declared.clear();
  for (const state of watched) {
    if (state.view) state.view.__eqInView = undefined;
    state.letGo();
  }
}
