/**
 * A PICTURE of an element: a copy of it drawn apart from the page, which nothing takes for the element itself. A carried
 * item's copy follows the pointer (`carry.ts`), and a Hero's flies between two screens (`shared/heroes.ts`).
 */

import { hangCopied } from './anchor-panels';
import { LOOKS } from './section-values';

/** How far the original of each copied scroller was. */
const scrolled = new WeakMap<Element, readonly [left: number, top: number]>();

/** The elements a copy of which would start something of its own: a page loaded again, a sound played twice. */
const RUNS_ON_ITS_OWN = 'iframe, video, audio, object, embed';

/**
 * A copy of `element` as it is drawn now: no id answers twice, no mark of the runtime's finds it but those its look is
 * written by, no choice of a group is taken from the page's own, and what would run on its own, the element itself
 * included, is the empty room it takes. An open panel hangs from its anchor in the copy, as its component made it. What a
 * canvas shows is copied too, and how far a scroller is once the copy is shown ({@link settle}), since a clone keeps
 * neither.
 */
export function pictureOf(element: HTMLElement): HTMLElement {
  const copy = element.cloneNode(true) as HTMLElement;
  // While the two are alike, element by element: a panel is found in the copy by where it stands in the original.
  hangCopied(element, copy);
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
