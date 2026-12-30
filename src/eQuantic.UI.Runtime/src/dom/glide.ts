/**
 * The glide of a scroll view the runtime sent somewhere, as one a node is brought into view in (`reveal.ts`, #676).
 *
 * It is the browser's own, which ends as soon as something else moves the view. A box above the offset that changes its size
 * does (`correctOffset`, #2067), so the glide is sent on from there to the same content, as Photon's goes on
 * (`ScrollState.Correct`). Once the view arrived, or a person or the app took it somewhere else, nothing is sent on.
 */

import { readsRightToLeft } from './reading-direction';

export interface Glide {
  /** Goes on over content that grew by `grown` before the view's offset. */
  goOn(grown: number, horizontal: boolean): void;
  /** The view goes elsewhere, or nowhere any more. */
  end(): void;
}

export interface GlidingView extends HTMLElement {
  /** The glide the view is on, from the runtime's own hand: a wheel's is the browser's alone. */
  __eqGlide?: Glide;
}

/** What a person takes a view from its glide with. */
const TAKEN = ['wheel', 'touchstart', 'pointerdown', 'keydown'];

/** Glides `view` to `to`, in the offsets the browser counts. */
export function glide(view: GlidingView, to: { left: number; top: number }): void {
  view.__eqGlide?.end();
  // A glide to where the view stands moves nothing, and no event says that it ended.
  if (arrived(view, to)) return view.scrollTo({ ...to, behavior: 'instant' });
  const listening = new AbortController();
  const listen = (name: string, heard: () => void) =>
    view.addEventListener(name, heard, { signal: listening.signal, capture: true, passive: true });
  const end = () => {
    listening.abort();
    delete view.__eqGlide;
  };
  const goOn = (grown: number, horizontal: boolean) => {
    if (horizontal) {
      const along = readsRightToLeft(view) ? -1 : 1;
      to.left = along * Math.max(0, along * to.left + grown);
    } else to.top = Math.max(0, to.top + grown);
    if (arrived(view, to)) end();
    else view.scrollTo({ ...to, behavior: 'smooth' });
  };
  view.__eqGlide = { goOn, end };
  // It is said of the correction's own move too, on the way.
  listen('scrollend', () => {
    if (arrived(view, to)) end();
  });
  for (const name of TAKEN) listen(name, end);
  view.scrollTo({ ...to, behavior: 'smooth' });
}

/** Whether `view` stands at `to`, or at the end of what it holds where that comes first, to the pixel a scroller rounds to. */
function arrived(view: HTMLElement, to: { left: number; top: number }): boolean {
  const down = Math.min(to.top, view.scrollHeight - view.clientHeight);
  const along = Math.min(Math.abs(to.left), view.scrollWidth - view.clientWidth);
  return Math.abs(view.scrollTop - down) <= 1 && Math.abs(Math.abs(view.scrollLeft) - along) <= 1;
}
