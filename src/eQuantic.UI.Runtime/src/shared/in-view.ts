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
 * The observer and the last visibility it reported belong to the position and to the element it
 * watches, together. They lived on the DOM element, which the reconciler hands to whatever node is
 * lowered at its place, so an InView that took another's place inherited its observer and its last
 * report, and was never told it was on screen if the one before it already had been (#1454).
 *
 * The observer compares with a part of the element, and a child larger than what it scrolls in never shows that part. How
 * much of it counts is the vocabulary's rule (`InViewThreshold`, #3351), asked again whenever the child, a box that scrolls
 * it or the window has another size.
 */

import { scrollersOf } from '../dom/scrollers';
import type { Element as Position } from './components/Element';
import { InViewThreshold$needed } from './components/InViewThreshold$needed';
import { nodeStateFor, type NodeState } from './node-states';
import { DISPOSABLE } from '../utils/protocols';

interface InViewDeclaration {
  threshold: number;
  onChanged: (visible: boolean) => void;
}

/** The element an InView's position watches, and which position that is. */
interface ObservedElement extends HTMLElement {
  __eqInView?: InViewState;
}

/**
 * What an InView's position keeps between passes: the latest declaration, the element it watches,
 * the observer, and the visibility last reported. Watching another element starts all of it again.
 */
export class InViewState implements NodeState {
  /** Disposed when its position leaves the tree (`node-states.ts`). */
  static readonly $interfaces = DISPOSABLE;

  /** What the latest pass declared: the callback is a new closure over new state every pass. */
  declaration: InViewDeclaration | null = null;
  view: ObservedElement | null = null;
  observer: IntersectionObserver | undefined = undefined;
  visible: boolean | undefined = undefined;
  /** The threshold watched, a single as it is in C#, and the part of the view it asks for where it stands. */
  private threshold = 0;
  private needed = 0;
  /** Hears the size of the view, and of every box that scrolls it. */
  private sizes: ResizeObserver | undefined = undefined;

  /** Watches `view`, letting go of whatever watched it before, this position or another. The view it watches already is
   * looked at again when the threshold is another, and what was reported of it stands. */
  watch(view: ObservedElement, threshold: number): void {
    const single = Math.fround(threshold);
    if (this.view === view && this.observer) {
      if (this.threshold === single) return;
    } else {
      const before = view.__eqInView;
      if (before && before !== this && before.view === view) before.letGo();
      this.letGo();
      this.view = view;
      view.__eqInView = this;
    }
    this.threshold = single;
    this.observe(view, this.neededOf(view));
    // Any sliver counts with no threshold, whatever the sizes are.
    if (single > 0) this.followSizes(view);
    else this.unfollowSizes();
  }

  /** Looks at the view again: something it is measured by may have another size. */
  look(): void {
    if (!this.view) return;
    const needed = this.neededOf(this.view);
    if (needed !== this.needed) this.observe(this.view, needed);
  }

  /** Observes `view` at `needed` of itself. A new observer reports at once, so nothing between the two is missed. */
  private observe(view: ObservedElement, needed: number): void {
    this.observer?.disconnect();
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
    observer.observe(view);
  }

  /** How much of `view` has to show, by the rule Photon runs: of the window, and of every box that scrolls it. Each is taken
   * at the size it is laid out at, as Photon takes it: an entrance that scales them is over with nothing said of it. */
  private neededOf(view: ObservedElement): number {
    if (this.threshold <= 0) return this.threshold;
    const page = document.documentElement;
    let [across, down] = [page.clientWidth, page.clientHeight];
    for (const box of scrollersOf(view)) {
      across = Math.min(across, box.clientWidth);
      down = Math.min(down, box.clientHeight);
    }
    const drawn = view.getBoundingClientRect();
    return InViewThreshold$needed(
      this.threshold,
      Math.fround(laidOut(view.offsetWidth, drawn.width)),
      Math.fround(laidOut(view.offsetHeight, drawn.height)),
      Math.fround(across),
      Math.fround(down),
    );
  }

  /** Looks again whenever the view or a box that scrolls it has another size: a picture that loaded, a list given less
   * room. Followed from here and not from the callback, where a box around the view would be observed too late. */
  private followSizes(view: ObservedElement): void {
    if (this.sizes || typeof ResizeObserver !== 'function') return;
    followWindow();
    this.sizes = new ResizeObserver(() => this.look());
    for (const box of [view, ...scrollersOf(view)]) this.sizes.observe(box, { box: 'border-box' });
  }

  private unfollowSizes(): void {
    this.sizes?.disconnect();
    this.sizes = undefined;
  }

  /** Stops watching the element. */
  letGo(): void {
    this.observer?.disconnect();
    this.observer = undefined;
    this.unfollowSizes();
    this.visible = undefined;
    this.view = null;
  }

  dispose(): void {
    this.letGo();
    this.declaration = null;
  }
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

/**
 * Declares the InView at `position` as observed, on the state the position keeps, and answers the id
 * the lowering stamps on the observed element as `data-eq-inview`. Called once per pass.
 */
export function declareInView(position: Position, declaration: InViewDeclaration): string {
  const state = nodeStateFor(position, InViewState);
  state.declaration = declaration;
  const id = String(position.id);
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
  if (declared.size === 0) return;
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
  if (declared.size === 0) return;
  if (typeof document === 'undefined' || typeof IntersectionObserver === 'undefined') {
    declared.clear();
    return;
  }

  for (const element of document.querySelectorAll<ObservedElement>('[data-eq-inview]')) {
    const state = declared.get(element.getAttribute('data-eq-inview') ?? '');
    const declaration = state?.declaration;
    if (!state || !declaration) continue;

    // The callback is replaced every pass (the state reads the latest); the OBSERVER is not.
    // Re-observing would fire an initial callback on every render, which for a table of contents
    // means the highlight jumping back to whatever is on screen each time any state changes.
    state.watch(element, declaration.threshold);
  }

  declared.clear();
}

/** Drops every observer — a surface closing, or a test starting from a clean sheet. */
export function resetInViewForTests(): void {
  declared.clear();
  if (typeof document === 'undefined') return;
  for (const element of document.querySelectorAll<ObservedElement>('[data-eq-inview]')) {
    element.__eqInView?.letGo();
    element.__eqInView = undefined;
  }
}
