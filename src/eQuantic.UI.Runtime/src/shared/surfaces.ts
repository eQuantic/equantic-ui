/**
 * The surfaces: the node kinds only some pages draw whose drawing is finished against the document, once it is written
 * (a table's window, the picture of a canvas that fills, a builder's room, what an editor offers past its edge). Each has an after-write half that its node's
 * own module brings, so what runs it cannot import it: a page with no table downloaded the table's whole viewport because
 * the end of a pass named the module (#2341). The half registers itself here when it loads, and whoever writes a tree or
 * takes one away asks this module, which asks the ones the page loaded.
 *
 * A LEAF: it imports nothing, and nothing in the core registers a surface (`ServedRuntimeCoreTests`).
 */

/**
 * Every surface, in the order a write settles them. A measured box is read once the scroll views have their offsets, and
 * before what is sized from it. A table fits itself to the scroller around it, which has its offset by
 * then, and a custom layout places boxes a table or a canvas inside it was measured in, whose observers draw them again.
 * An editor's room comes last: it is read where all of them left the editor.
 */
const SURFACES = [
  'camera',
  'frame',
  'measured',
  'table',
  'canvas',
  'layoutBuilder',
  'customLayout',
  'surfaceRoom',
] as const;

/** A surface, by the name its module registers it under. */
export type SurfaceName = (typeof SURFACES)[number];

/** What a surface does with the document around its nodes. */
export interface Surface {
  /** Asks for what its nodes declared as they lowered, in the microtask after the write. */
  settle(): void;
  /** Lets go of what left the document with no pass to notice it, as an unmount takes a tree away. */
  release?(): void;
  /** Whether one of its nodes inside `within` is written and still empty, or out of its size, until it is settled. */
  owes?(within: Element): boolean;
}

const registered = new Map<SurfaceName, Surface>();

/**
 * A surface's module calls this when it loads, before any of its nodes is lowered. The same surface twice is accepted and
 * another one under its name throws, as a second lowering for a kind does: two copies of the module are two of its state.
 */
export function registerSurface(name: SurfaceName, surface: Surface): void {
  const earlier = registered.get(name);
  if (earlier !== undefined && earlier !== surface) {
    throw new Error(`The surface '${name}' is already registered, and a second one was registered under its name.`);
  }
  registered.set(name, surface);
}

/** Settles every surface the page loaded, in the order above. */
export function settleSurfaces(): void {
  for (const name of SURFACES) registered.get(name)?.settle();
}

/** Lets every surface the page loaded go of what left the document. */
export function releaseSurfaces(): void {
  for (const name of SURFACES) registered.get(name)?.release?.();
}

/**
 * Whether what `within` holds is not all there yet: a surface inside it is still to be drawn, so how far `within` scrolls
 * is not known (#2854). A page that loaded no such surface asks nothing of the document.
 */
export function surfacesOwe(within: Element): boolean {
  for (const surface of registered.values()) if (surface.owes?.(within)) return true;
  return false;
}
