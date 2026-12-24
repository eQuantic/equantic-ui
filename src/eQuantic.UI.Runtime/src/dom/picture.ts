/**
 * A PICTURE of an element: a copy of it drawn apart from the page, which nothing takes for the element itself. A carried
 * item's copy follows the pointer (`carry.ts`), and a Hero's flies between two screens (`shared/heroes.ts`).
 */

import { COLLAPSE_MARKER, SCROLLED_MARKER } from '../shared/markers';
import { COLLAPSE_VARIABLE } from '../shared/scrolled-pinned';
import { THEME_SCOPE_VARIABLES } from '../shared/style-atomizer';

/** The marks of the runtime's that the page's rules read: a scrolled header, and one that collapses. */
const LOOKS: readonly string[] = [SCROLLED_MARKER, COLLAPSE_MARKER];

/**
 * What an element inherits from where it stands, and a copy laid elsewhere has to be given: its text, its direction, the
 * mode its colours resolve in, how far the header around it has collapsed, and the variables a themed section declares for
 * what stands in it (#2300, #2448).
 */
const INHERITED: readonly string[] = [
  'font',
  'letter-spacing',
  'text-align',
  'white-space',
  'color',
  'direction',
  'color-scheme',
  COLLAPSE_VARIABLE,
  ...THEME_SCOPE_VARIABLES,
];

/** What `element` inherits where it stands, as a copy of it is given it (`wear`): the styles, and the mark of a header
 * around it that the rules of what stands in one read. */
export function inheritedBy(element: Element): readonly (readonly [string, string])[] {
  return look(element, element);
}

/** What stands beside `element` inherits there: what is around it hands down, before any style of its own. */
export function inheritedBeside(element: Element): readonly (readonly [string, string])[] {
  return look(element.parentElement ?? element, element);
}

function look(from: Element, element: Element): readonly (readonly [string, string])[] {
  const computed = getComputedStyle(from);
  const styles = INHERITED.map(
    (name) => [name, computed.getPropertyValue(name).trim()] as const,
  ).filter(([, value]) => value !== '');
  const looks = LOOKS.filter((look) => element.parentElement?.closest(`[${look}]`));
  return [...styles, ...looks.map((look) => [look, ''] as const)];
}

/** Gives `copy` what {@link inheritedBy} read. */
export function wear(copy: HTMLElement, inherited: readonly (readonly [string, string])[]): void {
  for (const [name, value] of inherited) {
    if (LOOKS.includes(name)) copy.setAttribute(name, value);
    else copy.style.setProperty(name, value);
  }
}

/** How far the original of each copied scroller was. */
const scrolled = new WeakMap<Element, readonly [left: number, top: number]>();

/** The elements a copy of which would start something of its own: a page loaded again, a sound played twice. */
const RUNS_ON_ITS_OWN = 'iframe, video, audio, object, embed';

/**
 * A copy of `element` as it is drawn now: no id answers twice, no mark of the runtime's finds it but those its look is
 * written by, no choice of a group is taken from the page's own, and what would run on its own, the element itself
 * included, is the empty room it takes. What a canvas shows is copied
 * too, and how far a scroller is once the copy is shown ({@link settle}), since a clone keeps neither.
 */
export function pictureOf(element: HTMLElement): HTMLElement {
  const copy = element.cloneNode(true) as HTMLElement;
  const originals = [element, ...Array.from(element.querySelectorAll<HTMLElement>('*'))];
  const copies = [copy, ...Array.from(copy.querySelectorAll<HTMLElement>('*'))];
  let picture = copy;
  copies.forEach((drawn, index) => {
    const original = originals[index];
    const [left, top] = scrolled.get(original) ?? [original.scrollLeft, original.scrollTop];
    if (left !== 0 || top !== 0) scrolled.set(drawn, [left, top]);
    for (const name of drawn.getAttributeNames()) {
      if (
        name === 'id' ||
        name === 'name' ||
        (name.startsWith('data-eq-') && !LOOKS.includes(name))
      )
        drawn.removeAttribute(name);
    }
    if (drawn instanceof HTMLCanvasElement) {
      if (drawn.width > 0 && drawn.height > 0)
        drawn.getContext('2d')?.drawImage(original as HTMLCanvasElement, 0, 0);
    } else if (drawn.matches(RUNS_ON_ITS_OWN)) {
      const room = drawn.ownerDocument.createElement('div');
      room.className = drawn.className;
      room.style.cssText = drawn.style.cssText;
      if (drawn === copy) picture = room;
      else drawn.replaceWith(room);
    }
  });
  picture.setAttribute('aria-hidden', 'true');
  return picture;
}

/** Puts each scroller of a copy where its original was, once the copy is on the page: one with no box is nowhere. */
export function settle(copy: HTMLElement): void {
  for (const drawn of [copy, ...Array.from(copy.querySelectorAll('*'))]) {
    const at = scrolled.get(drawn);
    if (at) [drawn.scrollLeft, drawn.scrollTop] = at;
  }
}
