/**
 * What a surface offers and explains, drawn over the page (#1024): each wrapper of its list and its notes stays where it is
 * in the document, inside the surface, so what the keyboard, a reader and a listener are told of it holds, and is drawn in
 * the browser's top layer (`top-layer.ts`), which no box around the surface cuts. Photon draws them in its overlay pass, at
 * the same place (C# twin: `EmitVisitor.Offers.cs`).
 */

import { isPinned, strengthOf } from './anchor-panels';
import { scaleOf } from './box-edges';
import { leaveTopLayer, raisePanel } from './top-layer';

/** The wrappers a surface's lowering writes (`lowering/offers.ts`): its notes, then its list. */
const WRAPPERS = ':scope > .eq-code-note, :scope > [role="listbox"]';

/** What raising a wrapper writes on it, and lowering it takes back. */
const WRITTEN = ['position', 'left', 'top', 'transform', 'transform-origin', 'filter'];

const raised = new Set<HTMLElement>();

/**
 * Raises what `surface` offers and explains, each at its own of `places`, in the surface's coordinates and the order of the
 * document, and answers what is raised. It is drawn at the size the surface is, whatever scales it.
 */
export function raiseNotes(
  surface: HTMLElement,
  places: readonly { x: number; y: number }[],
): HTMLElement[] {
  const wrappers = [...surface.querySelectorAll<HTMLElement>(WRAPPERS)];
  if (wrappers.length === 0) return wrappers;
  const box = surface.getBoundingClientRect();
  const scale = scaleOf(surface, box);
  // Nothing around it fades it there, as nothing fades an open panel (`anchor-panels.ts`).
  const strength = strengthOf(surface);
  // Laid out by the page where the surface scrolls with it, so it moves with the page by itself, in the same frame.
  const pinned = isPinned(surface);
  const [x, y] = pinned ? [0, 0] : [window.scrollX, window.scrollY];
  return wrappers.filter((wrapper, at) => {
    const place = places[at];
    if (!place || !raisePanel(wrapper, null)) return false;
    raised.add(wrapper);
    write(wrapper, 'position', pinned ? 'fixed' : 'absolute');
    write(wrapper, 'left', `${box.left + x + place.x * scale}px`);
    write(wrapper, 'top', `${box.top + y + place.y * scale}px`);
    write(wrapper, 'transform', scale === 1 ? '' : `scale(${scale})`);
    write(wrapper, 'transform-origin', scale === 1 ? '' : '0 0');
    write(wrapper, 'filter', strength === 1 ? '' : `opacity(${strength})`);
    return true;
  });
}

/** Puts back in the page every wrapper raised before that is none of `kept`: one whose surface stopped asking, and one whose
 * element a render gave to something else. */
export function lowerNotesBut(kept: ReadonlySet<HTMLElement>): void {
  for (const wrapper of raised) {
    if (kept.has(wrapper)) continue;
    raised.delete(wrapper);
    leaveTopLayer(wrapper);
    for (const property of WRITTEN) wrapper.style.removeProperty(property);
  }
}

/** Writes a property that is not `value` already: a frame that moved nothing writes nothing. */
function write(element: HTMLElement, property: string, value: string): void {
  if (element.style.getPropertyValue(property) !== value)
    element.style.setProperty(property, value);
}
