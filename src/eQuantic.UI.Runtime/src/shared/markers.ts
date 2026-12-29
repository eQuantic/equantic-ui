/**
 * DOM markers the two halves of the runtime use to find each other.
 *
 * A marker is written by one half — the lowering, or the C# realizer during SSR — and read by
 * another, usually a browser-side reader that has to measure something the lowering could not know.
 * Nothing type-checks that pairing: an emitter writing `data-eq-pinned` and a reader querying
 * `[data-eq-sticky]` is a program that compiles, passes its tests and silently does nothing.
 *
 * That happened. The `Sticky` → `Pinned` rename moved both emitters and missed the reader, and the
 * anchor offset published `0px` on a real site for a whole release — every fragment link landing
 * behind the header, which is the exact bug the offset exists to prevent. The suite stayed green
 * because the reader's spec built its own fixture with the old attribute, so it tested the reader
 * against markup nothing emits.
 *
 * Names live here so a rename cannot reach one side and not the other. This module imports nothing:
 * `core/*` must never pull in `shared/lowering`, and a leaf constant is safe for anyone to read.
 * The C# side cannot import it, so `MarkerParityTests` pins these strings against the realizer.
 */

/** Marks scroll-anchored chrome (the `Pinned` node) so the anchor offset can measure it. */
export const PINNED_MARKER = 'data-eq-pinned';

/**
 * Set by the runtime on a pinned header while the surface it pins to has scrolled past the
 * threshold; the header's scrolled rules select on it (C# `StyleSink.ScrolledMarker`, #506).
 */
export const SCROLLED_MARKER = 'data-eq-scrolled';

/**
 * Written on a pinned header that collapses, with how far it may collapse in dp (C# `StyleSink.CollapseMarker`,
 * #1558). The runtime reads it to publish `--eq-collapse` on the header, and the collapsed rules of the boxes
 * inside select on it.
 */
export const COLLAPSE_MARKER = 'data-eq-collapse';

/**
 * Set by the runtime on a pinned header that stands under others, with how many (C# `StyleSink.UnderMarker`, #2337).
 * The theme's sheet puts the header that much lower.
 */
export const UNDER_MARKER = 'data-eq-under';

/**
 * The SESSION cookie the runtime leaves for the server with the density the browser's pointer asks
 * for, so a later request renders at it from its first byte (C# `DensityCookie.Name`, #623).
 */
export const DENSITY_COOKIE = 'eq-density';

/** The class of the element a section's colours are declared on (C# `WebLoweringVisitor.ColorScope`, #2310, #2311): written
 * by the lowering, and read where a copy leaves the section (`dom/section-values.ts`). */
export const COLOR_SCOPE = 'eq-color-scope';

/** The custom property a STATE's foreground sets beside its `color`, on a box with none at rest, for a section below to
 * read (C# `WebLoweringVisitor.InkVariable`): no walk knows whether the box is hovered, and the cascade does. */
export const INK_VARIABLE = '--eq-ink';

/** Its value (C# `InheritedInk`): `color: currentcolor` is `color: inherit`, the box's colour as it is, mid transition too. */
export const INHERITED_INK = 'currentcolor';
