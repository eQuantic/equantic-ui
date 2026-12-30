import { isInTopLayer } from './top-layer';

/** A table viewport and its bands: they scroll their cells themselves (`table-viewports.ts`), under a hidden overflow. */
const TABLE_VIEW = '[data-eq-table], [data-eq-table] > *';

/** The boxes that scroll an element, from the nearest out, the page's own left out: up to a panel of the top layer, which
 * may scroll it itself, or a box fixed to the window, since nothing around either scrolls it. */
export function* scrollersOf(element: HTMLElement): Generator<HTMLElement> {
  for (let box = element.parentElement; box && box !== document.body; box = box.parentElement) {
    const look = getComputedStyle(box);
    if (/auto|scroll/.test(look.overflowX + look.overflowY) || box.matches(TABLE_VIEW)) yield box;
    if (look.position === 'fixed' || isInTopLayer(box)) return;
  }
}
