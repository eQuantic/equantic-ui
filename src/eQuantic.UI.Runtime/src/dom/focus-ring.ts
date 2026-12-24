/**
 * Where a control's focus ring is drawn (#2807). The theme draws a pressable's outside it, two lines of two units, and the
 * browser draws its own around a link, a row of tabs, a table or a list. A box that clips cuts what stands outside its
 * content: a control that fills the box, a header's picture, a card's row, a table in a card, showed no ring at all.
 *
 * CSS cannot ask what clips an element, so the ring's room is measured here, when the focus reaches the control: with none,
 * the control is marked, and the theme's stylesheet draws the ring inside it, over what it holds. The rule is Photon's
 * `ClipRoom`: a control has no room when what clips it cuts it on two opposite sides. Cut at one side, or at two that meet
 * in a corner, the ring still goes around it on the rest, and a ring inside a text would be drawn over its first letter.
 *
 * Whether the ring shows at all is `:focus-visible`'s, which the stylesheet asks: a pressable or a link focused by a click
 * is measured too, since the next key can make its focus one that shows.
 */

const PRESSABLE = 'eq-pressable';
const LINK = 'eq-link';
/** On a control whose ring is drawn inside it: `over` what it holds, or, of a control that scrolls what it holds, as an
 * outline of its own (`edge`), since what is placed in it would scroll away. */
export const RING_INSIDE = 'data-eq-ring-inside';
/** How far outside a control the ring reaches. */
const REACH = 4;
/** Layout rounds, so a side short by less than half a unit has the room. */
const TOLERANCE = 0.5;

type Four = [top: number, right: number, bottom: number, left: number];

/** What a clip leaves: how far each side of the control stands from the clip's, and the clip's corners. */
interface Clip {
  readonly box: { top: number; right: number; bottom: number; left: number };
  readonly across: boolean;
  readonly down: boolean;
  /** Top left, top right, bottom right, bottom left. */
  readonly corners: Four;
}

let installed = false;

/** Installs the page's one listener, called from the commit path. */
export function installFocusRing(): void {
  if (installed || typeof document === 'undefined') return;
  installed = true;
  document.addEventListener('focusin', onFocusIn, true);
}

/** Test seam: uninstall and forget, for a spec that counts what else reads the page. */
export function resetFocusRing(): void {
  if (installed) document.removeEventListener('focusin', onFocusIn, true);
  installed = false;
}

function onFocusIn(event: FocusEvent): void {
  const control = event.target;
  if (!(control instanceof HTMLElement)) return;
  // Before anything is asked: the mark takes the browser's own ring away.
  control.removeAttribute(RING_INSIDE);
  const pressable = control.classList.contains(PRESSABLE);
  const style = getComputedStyle(control);
  if (!pressable && !control.classList.contains(LINK) && !isRungByTheBrowser(control, style)) return;
  const inside = insideFor((pressable && control.firstElementChild) || control, clipsAround(control));
  if (!inside) return;
  const scroller = scrolls(style.overflowX, control.scrollWidth, control.clientWidth)
    || scrolls(style.overflowY, control.scrollHeight, control.clientHeight);
  control.setAttribute(RING_INSIDE, scroller ? 'edge' : 'over');
  const own = control.getBoundingClientRect();
  const { box, corners } = inside;
  control.style.setProperty('--eq-ring-inset',
    px([box.top - own.top, own.right - box.right, own.bottom - box.bottom, box.left - own.left]));
  control.style.setProperty('--eq-ring-radius', px(corners));
}

/**
 * Whether the browser draws its own ring around `control`, a box that is a stop: a row of tabs, a table, a list. One whose
 * styles say how its focus looks, or that it shows none, keeps what they say, and so does a field. A layer that takes the
 * focus when it opens (`tabindex="-1"`) is no stop, and fills the window.
 */
const isRungByTheBrowser = (control: HTMLElement, style: CSSStyleDeclaration): boolean =>
  control.tagName === 'DIV' && control.tabIndex >= 0 && style.outlineStyle === 'auto';

const px = (values: Four): string => values.map((value) => `${Math.round(value * 100) / 100}px`).join(' ');

/** The part of `ringed` the clips leave and the corners of a ring inside it, or null when a ring outside has room. */
function insideFor(ringed: Element, clips: Clip[]): Pick<Clip, 'box' | 'corners'> | null {
  const box = ringed.getBoundingClientRect();
  if (box.width === 0 || box.height === 0) return null;
  let [top, right, bottom, left]: Four = [Infinity, Infinity, Infinity, Infinity];
  for (const clip of clips) {
    if (clip.across) {
      left = Math.min(left, box.left - clip.box.left);
      right = Math.min(right, clip.box.right - box.right);
    }
    if (clip.down) {
      top = Math.min(top, box.top - clip.box.top);
      bottom = Math.min(bottom, clip.box.bottom - box.bottom);
    }
  }
  const needed = REACH - TOLERANCE;
  if (!(left < needed && right < needed) && !(top < needed && bottom < needed)) return null;

  const shown = {
    top: box.top - Math.min(0, top),
    right: box.right + Math.min(0, right),
    bottom: box.bottom + Math.min(0, bottom),
    left: box.left - Math.min(0, left),
  };
  let corners = cornersOf(getComputedStyle(ringed), box);
  for (const clip of clips) {
    const [t, r, b, l] = [shown.top - clip.box.top, clip.box.right - shown.right, clip.box.bottom - shown.bottom,
      shown.left - clip.box.left];
    // A corner that a clip of radius R rounds stands this far from the clip's, and follows it at that distance.
    corners = [
      Math.max(corners[0], clip.corners[0] - Math.max(l, t)),
      Math.max(corners[1], clip.corners[1] - Math.max(r, t)),
      Math.max(corners[2], clip.corners[2] - Math.max(r, b)),
      Math.max(corners[3], clip.corners[3] - Math.max(l, b)),
    ];
  }
  return { box: shown, corners };
}

/** What clips `control`: the boxes around it whose overflow is not visible, and the window. */
function clipsAround(control: Element): Clip[] {
  const clips: Clip[] = [];
  const page = document.documentElement;
  let position = getComputedStyle(control).position;
  for (let at = control.parentElement; at && at !== page && at !== document.body; at = at.parentElement) {
    const style = getComputedStyle(at);
    // An absolute box is held, and clipped, by the nearest positioned one around it, and by what holds that. A fixed one is
    // the window's. One that is transformed holds both.
    const holds = position === 'fixed' ? false : position !== 'absolute' || style.position !== 'static';
    if (!holds && style.transform === 'none') continue;
    position = style.position;
    if (style.overflowX === 'visible' && style.overflowY === 'visible') continue;
    const outer = at.getBoundingClientRect();
    const [top, left] = [outer.top + at.clientTop, outer.left + at.clientLeft];
    clips.push({
      box: { top, left, right: left + at.clientWidth, bottom: top + at.clientHeight },
      // An edge the content scrolls under is no edge of the content: a row half scrolled out keeps the ring it had.
      across: style.overflowX !== 'visible' && !scrolls(style.overflowX, at.scrollWidth, at.clientWidth),
      down: style.overflowY !== 'visible' && !scrolls(style.overflowY, at.scrollHeight, at.clientHeight),
      corners: cornersOf(style, outer),
    });
  }
  const fixed = position === 'fixed';
  clips.push({
    box: { top: 0, left: 0, right: page.clientWidth, bottom: page.clientHeight },
    across: fixed || page.scrollWidth <= page.clientWidth,
    down: fixed || page.scrollHeight <= page.clientHeight,
    corners: [0, 0, 0, 0],
  });
  return clips;
}

const scrolls = (overflow: string, content: number, shown: number): boolean =>
  (overflow === 'auto' || overflow === 'scroll') && content > shown;

/** An element's corners in pixels, where a percentage is of its width, the first of the two a corner can have. */
function cornersOf(style: CSSStyleDeclaration, box: { width: number }): Four {
  const corner = (value: string): number =>
    value.includes('%') ? (parseFloat(value) * box.width) / 100 : parseFloat(value) || 0;
  return [corner(style.borderTopLeftRadius), corner(style.borderTopRightRadius), corner(style.borderBottomRightRadius),
    corner(style.borderBottomLeftRadius)];
}
