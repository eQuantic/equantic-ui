/**
 * Which pinned header is drawn over which: a header is above everything its siblings draw, the headers
 * pinned INSIDE them included (#2337).
 *
 * Every pinned header is lowered at one number, `z-index: 100`, and a section between two headers is no
 * stacking context. So an app bar and the header of a section after it met on one number in the scroll
 * view, document order decided, and a section header pushed off by the next one was drawn over the bar it
 * should slide under. Photon has no such tie: a node's other children are painted first and its pinned
 * ones after them (`EmitVisitor.EmitChildren`).
 *
 * The same order, said in numbers: a header is one step lower for every box above its own that holds a
 * pinned header beside the branch it stands in. That is a fact of the DOCUMENT, not of the header or of
 * the box that holds it (a component between them may build either), so it is read once the pass is
 * written, as the anchor offset and the scrolled state are, and not counted by the lowering.
 *
 * A section made a stacking context of its own would say it in one declaration, and would trap every
 * overlay written inside the section under the bar: an overlay is lowered where it stands.
 */

import { PINNED_MARKER } from './markers';

/** The layer a pinned header is lowered at (C# `PinnedLayer`): the top one, of a header nothing holds under another. */
export const PINNED_LAYER = 100;

/** The lowest layer a header is given, however deep it stands: still above what elevation lifts (1 to 5). */
export const LOWEST_PINNED_LAYER = 10;

/**
 * The headers this module wrote a layer on. An element the reconciler reuses for something else keeps
 * what is written on it by hand, so a header that needs no layer any more, or is no header any more, has
 * it taken away here.
 */
let layered = new Set<HTMLElement>();

/** After the pass's DOM is written: a header is in the document only then. */
export function schedulePinnedLayers(): void {
  if (typeof queueMicrotask !== 'function') {
    syncPinnedLayers();
    return;
  }
  queueMicrotask(syncPinnedLayers);
}

/** Sets the layer of every pinned header. Writes only when an answer changed, and reads all before it writes. */
export function syncPinnedLayers(): void {
  if (typeof document === 'undefined') return;
  const marked = Array.from(document.querySelectorAll<HTMLElement>(`[${PINNED_MARKER}]`));
  const next = new Map<HTMLElement, string>();
  // One header alone is under nothing, which is almost every page: no style is read for it.
  if (marked.length > 1) {
    // Floating chrome is on a band of its own, above every pinned header, and holds nothing under it.
    const headers = marked.filter((header) => getComputedStyle(header).position !== 'fixed');
    const holderOf = new Map(headers.map((header) => [header, holder(header)] as const));
    const holders = new Set(holderOf.values());
    for (const header of headers) {
      const under = headersOver(holderOf.get(header) ?? null, holders);
      if (under > 0) next.set(header, String(Math.max(LOWEST_PINNED_LAYER, PINNED_LAYER - under)));
    }
  }

  for (const element of layered) if (!next.has(element)) element.style.removeProperty('z-index');
  for (const [header, layer] of next)
    if (header.style.zIndex !== layer) header.style.zIndex = layer;
  layered = new Set(next.keys());
}

/** The box a header stands in: its parent, past the wrappers that draw none (`display: contents`, an adaptive gate). */
function holder(header: HTMLElement): HTMLElement | null {
  let box = header.parentElement;
  while (box && getComputedStyle(box).display === 'contents') box = box.parentElement;
  return box;
}

/**
 * How many headers a header that stands in `box` lies under: one for each box above that holds a pinned
 * header, which is beside the branch this one is in. Counted up to the nearest pinned header it is INSIDE of,
 * a stacking context: past it, that header's own layer is what counts.
 */
function headersOver(box: HTMLElement | null, holders: ReadonlySet<HTMLElement | null>): number {
  let count = 0;
  for (let at = box; at && !at.hasAttribute(PINNED_MARKER); ) {
    at = at.parentElement;
    if (at && holders.has(at)) count++;
  }
  return count;
}
