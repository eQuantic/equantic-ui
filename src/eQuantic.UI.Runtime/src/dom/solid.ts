/**
 * What stops a pointer on its way down to the page (#1562): the question the listeners' hit test (`pointer-listener.ts`)
 * and a carry's (`carry.ts`, #2834) ask of each element under a point.
 */

/**
 * What answers the pointer whatever it paints: a control, a field, an editable, an element Tab reaches. An element
 * taken out of the Tab order (`tabindex="-1"`, a modal layer, a roving item) answers only as what it is: the
 * pressable among them carries `eq-pressable`, and a layer that holds nothing answers nothing, as on Photon. An open
 * anchored panel answers it over its whole box, its padding included, so the listeners and detectors of the page under
 * it hear nothing there, as on Photon (#2321).
 */
const ANSWERS =
  'button, a[href], input, textarea, select, [contenteditable=""], [contenteditable="true"], ' +
  '[tabindex]:not([tabindex="-1"]), .eq-pressable, .eq-anchor-panel';
/** What draws by being what it is: an image, a vector (and what it holds), a canvas, a video, a frame. */
const DRAWS = 'img, picture, svg, svg *, canvas, video, iframe';

/**
 * Whether `element` is hit, as Flutter counts a hit: it draws (a fill, a background image, a visible border, a
 * shadow, a blur of what is behind it, its own text, an image, a vector, a canvas) or it answers (a control, a field, a
 * scroll container). A layout's box that paints nothing, a column's gap or a padding, is not. A fill that paints nothing
 * draws nothing: an explicit transparent fill cannot be told from none, which is why `opaque` exists.
 */
export function isSolid(element: Element): boolean {
  if (element.matches(ANSWERS) || element.matches(DRAWS)) return true;
  for (const node of Array.from(element.childNodes)) {
    if (node.nodeType === 3 && (node.textContent ?? '').trim() !== '') return true;
  }
  const style = getComputedStyle(element);
  if (scrolls(style.overflowX) || scrolls(style.overflowY)) return true;
  if (visible(style.backgroundColor) || (style.backgroundImage && style.backgroundImage !== 'none')) return true;
  if (style.boxShadow && style.boxShadow !== 'none') return true;
  // A blur of what is behind is drawn, with no fill over it too.
  const blur = style.getPropertyValue('backdrop-filter') || style.getPropertyValue('-webkit-backdrop-filter');
  if (blur !== '' && blur !== 'none') return true;
  return borders(style);
}

function scrolls(overflow: string): boolean {
  return overflow === 'auto' || overflow === 'scroll';
}

function borders(style: CSSStyleDeclaration): boolean {
  for (const side of ['Top', 'Right', 'Bottom', 'Left'] as const) {
    const width = parseFloat(style.getPropertyValue(`border-${side.toLowerCase()}-width`));
    const kind = style.getPropertyValue(`border-${side.toLowerCase()}-style`);
    const color = style.getPropertyValue(`border-${side.toLowerCase()}-color`);
    if (width > 0 && kind !== '' && kind !== 'none' && kind !== 'hidden' && visible(color)) return true;
  }
  return false;
}

/** Whether a computed colour paints anything: not empty, not `transparent`, and not at zero alpha. */
function visible(color: string | null | undefined): boolean {
  if (!color || color === 'transparent') return false;
  const channels = /^rgba?\(([^)]*)\)$/.exec(color.trim());
  if (!channels) return true;
  // `rgb(r, g, b)` has no alpha; `rgba(r, g, b, a)` and `rgb(r g b / a)` carry it last.
  const parts = channels[1].split(/[\s,/]+/).filter((part) => part !== '');
  if (parts.length < 4) return true;
  const alpha = parts[3];
  return (alpha.endsWith('%') ? parseFloat(alpha) / 100 : parseFloat(alpha)) > 0;
}
