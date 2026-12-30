/**
 * What an element inherits from where it stands, for one that is drawn elsewhere: the copy of a carried item (`carry.ts`)
 * and a layer that plays its exit (`reconciler.ts`), both laid under the document's body, and what a Hero's flight draws
 * over the page (`shared/hero-drawing.ts`).
 */

import {
  COLLAPSE_MARKER,
  COLOR_SCOPE,
  INK_VARIABLE,
  PINNED_MARKER,
  SCROLLED_MARKER,
} from '../shared/markers';
import { COLLAPSE_VARIABLE } from '../shared/scrolled-pinned';
import { colorBlockOf, populatedAround, SUBTREE_VARIABLES } from '../shared/style-atomizer';
import { readsRightToLeft } from './reading-direction';

/** The marks of the runtime's that the page's rules read: a scrolled header, and one that collapses. */
export const LOOKS: readonly string[] = [SCROLLED_MARKER, COLLAPSE_MARKER];

/** A header that has not scrolled in one that has: what stands in it is at rest, as the page's rule says (`stateSelector`). */
const AT_REST = `[${SCROLLED_MARKER}] [${PINNED_MARKER}]:not([${SCROLLED_MARKER}])`;

/**
 * The styles: its text, its direction, the mode its colours resolve in, how far the header around it has collapsed, the
 * browser's scrollbars, and the variables a subtree declares on an element above and reads where it uses them: the faces
 * (#2300) and the rungs of its spacing (#2448), the length type grows with (#343), and the variable a state's foreground is
 * handed down by, which a section's text reads before its own ink (#2310).
 */
const INHERITED: readonly string[] = [
  'font',
  'letter-spacing',
  'text-align',
  'white-space',
  'color',
  'direction',
  'color-scheme',
  'scrollbar-color',
  COLLAPSE_VARIABLE,
  INK_VARIABLE,
  ...SUBTREE_VARIABLES,
];

/** What {@link wear} gives an element: styles, the attributes the page's rules read, and classes. */
export type Inherited = readonly (readonly [name: string, value: string])[];

/**
 * What `element` inherits where it stands, its own styles over what is around it, and the look of the control it stands
 * in while that one holds text (#3010), which is the control's alone: what is drawn beside `element` is in no control.
 */
export function inheritedBy(element: Element): Inherited {
  const populated = populatedAround(element).map((name) => ['class', name] as const);
  return [...inheritedFrom(element, element), ...populated];
}

/** What stands beside `element` inherits there: what is around it hands down, before any style of its own. */
export function inheritedBeside(element: Element): Inherited {
  return inheritedFrom(element.parentElement ?? element, element);
}

/**
 * The direction is told twice. The `dir` attribute is the one the token sheet's `--eq-inline` follows, so a glyph turned
 * by the direction and a shift across stay as they were, and it says what the SDK reads (`readsRightToLeft`). The style is
 * the browser's own answer, which is another one where markup an app wrote by hand says `dir="auto"`.
 *
 * A section's COLOURS go as the class that declares them (#2310, #2311), the nearest section's, with the marker the
 * selection's rule reads: sixty variables under one name, which follow the contrast by themselves, where computed values
 * would stay at the level they were read at. The browser's scrollbars inherit as a computed pair, as the ink does.
 */
function inheritedFrom(place: Element, element: Element): Inherited {
  const computed = getComputedStyle(place);
  const styles = INHERITED.map(
    (name) => [name, computed.getPropertyValue(name).trim()] as const,
  ).filter(([, value]) => value !== '');
  const under = (selector: string) => element.parentElement?.closest(selector);
  const looks = LOOKS.filter(
    (look) => under(`[${look}]`) && !(look === SCROLLED_MARKER && under(AT_REST)),
  );
  const scope = place.closest(`.${COLOR_SCOPE}`);
  const block = scope && colorBlockOf(scope);
  return [
    ...styles,
    ['dir', readsRightToLeft(place) ? 'rtl' : 'ltr'],
    ...looks.map((look) => [look, ''] as const),
    ...(block ? [COLOR_SCOPE, block] : []).map((name) => ['class', name] as const),
  ];
}

/** Gives `moved` what {@link inheritedBy} read. */
export function wear(moved: HTMLElement, inherited: Inherited): void {
  for (const [name, value] of inherited) {
    if (name === 'class') moved.classList.add(value);
    else if (name === 'dir' || LOOKS.includes(name)) moved.setAttribute(name, value);
    else moved.style.setProperty(name, value);
  }
}

/** Writes on `moved` what `place` inherits where it stands. `moved` is `place` itself or a copy of it, and is asked before
 * either leaves. */
export function keepSectionValues(place: HTMLElement, moved: HTMLElement): void {
  wear(moved, inheritedBy(place));
}
