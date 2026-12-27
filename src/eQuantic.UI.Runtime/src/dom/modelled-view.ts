/**
 * A view whose content a model of its own moves, under an overflow the browser does not scroll: a table's window onto its
 * grid. It answers in the shape an element has for the browser's own scrolling, so what brings a node into view
 * (`reveal.ts`) asks both the same, and neither module loads the other.
 */

/** What scrolls: an element, or a model in its shape. */
export type ScrollSurface = Pick<
  Element,
  'scrollLeft' | 'scrollTop' | 'scrollWidth' | 'scrollHeight' | 'clientWidth' | 'clientHeight'
> & { scrollTo(to: Required<ScrollToOptions>): void };

/** How a model moves a node its view holds. */
export interface ModelledSurface extends ScrollSurface {
  /** Whether it moves the node down, and along: what stands in a pinned band stays on that axis. */
  down: boolean;
  along: boolean;
  /** What the pinned bands take of the view, in its own points. */
  pinned: { left: number; top: number };
}

export interface ModelledView extends HTMLElement {
  /** How the view moves `element`, or null where it is in none of its cells. */
  __eqSurfaceOf?: (element: Element) => ModelledSurface | null;
}
