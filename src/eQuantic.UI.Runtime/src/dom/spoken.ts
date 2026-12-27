/**
 * What a page SAYS once, through a live region a reader never finds.
 *
 * A move of a spreadsheet and a step of a keyboard's carry are events: a reader speaks them where it stands, and there is
 * nothing to come back to. A region that kept its words was a line of the page as well, met by whoever read it through
 * (#1444). So the words are written into a region that is already in the page and taken out again a moment later, which
 * is how Flutter's web announcer speaks.
 */

/**
 * How long a region holds what it says. A reader takes the words when they are written, not while they stand: NVDA said
 * every move of a spreadsheet the same way with the words kept and with the words gone after this long, in Chrome and in
 * Firefox (#1444).
 */
export const SPOKEN_MS = 500;

const emptying = new WeakMap<HTMLElement, ReturnType<typeof setTimeout>>();

/**
 * Has `region`, a live region of the page, say `words` and hold nothing after. No words empty it at once. It writes one
 * text node over and over, so a held arrow of a spreadsheet adds no node to the page.
 */
export function speak(region: HTMLElement, words: string): void {
  clearTimeout(emptying.get(region));
  const said = region.firstChild ?? region.appendChild(document.createTextNode(''));
  said.nodeValue = words;
  if (words === '') return;
  emptying.set(
    region,
    setTimeout(() => {
      said.nodeValue = '';
    }, SPOKEN_MS),
  );
}
