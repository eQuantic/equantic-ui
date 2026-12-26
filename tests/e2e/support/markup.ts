import { expect } from '@playwright/test';

const TEXT_SCALE = '<meta name="text-scale" content="scale">';

/**
 * A served page as a script may parse it (`DOMParser`), without the one line that brings this suite's browser down.
 *
 * Chromium 145, the build Playwright 1.58 names, crashes the page's renderer when `<meta name="text-scale">` is parsed into a
 * document with no window, which is what `DOMParser`, `createHTMLDocument` and an XHR's document are, so `page.evaluate` never
 * answers and the case runs out its 30 seconds. The same page loads there by a navigation, and Chrome 159 and Firefox 146 parse it
 * either way. The line leaves with this file once the suite's Chromium parses it.
 */
export function parsable(html: string): string {
  expect(html, 'the shell states that its text follows the person\'s size').toContain(TEXT_SCALE);
  return html.replace(TEXT_SCALE, '');
}
