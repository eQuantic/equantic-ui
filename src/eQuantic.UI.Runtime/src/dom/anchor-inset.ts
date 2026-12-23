/**
 * An anchored panel its placement would put past the viewport's start or end edge is moved back inside, a fixed inset
 * from the edge (#1933), as Photon's realizer moves it once its layer is laid out. The web places the panel with CSS
 * alone, an absolute box in its anchor's host, and CSS cannot know where that box lands in the viewport, so the move is
 * measured here: after each pass is written for the panels the page holds open, when the styles reveal a hover-revealed
 * one, and for all of them when the viewport changes width. A date picker's calendar, hung under a
 * field that spans its column, left the viewport at every width and the page scrolled sideways.
 *
 * The move is the panel's `translate`, a property of its own beside the `transform` a centred placement and an
 * open/close glide already write, so neither is undone by it.
 *
 * A box that cuts what it holds (`BoxStyle.Clip`) cuts an absolute panel opened inside it as well, and on Photon a panel
 * is a layer of its own that no box cuts: a menu in a table's cell showed the cell's width of itself (#2681). So a panel
 * such a box would cut leaves it, FIXED at the place its placement put it, and is placed again in the frame its anchor
 * moves, by a scroll or by anything else. A fixed box adds nothing to what the page scrolls, so what would hang below the
 * window goes above its anchor, or up into the window where it fits on neither side. Two boxes still cut a panel (#2806). A
 * scroller cuts and scrolls its panels as it does the rest of its content. And a box with a transform, a blur or a
 * backdrop blur is what a fixed box inside it is placed against and cut with, so a panel in one leaves no box around that.
 */

/** The C# `Anchored.ViewportInset` twin: the distance a panel keeps from the viewport's start and end edges. */
export const ANCHOR_VIEWPORT_INSET = 8;

const PANEL = '.eq-anchor-panel';
const HOVER_HOST = '.eq-hoverreveal';
const REVEALED = `${HOVER_HOST} > ${PANEL}`;

/**
 * The horizontal move that brings a box spanning `left` to `right` inside `inset` of a viewport `viewport` wide: past
 * the end edge it comes back to end there, and past the start edge, or wider than the room between them, it starts at
 * the start edge's inset. The rule Photon's `PhotonRealizer.KeepInside` applies.
 */
export function insetShift(
  left: number,
  right: number,
  viewport: number,
  inset = ANCHOR_VIEWPORT_INSET,
): number {
  const width = right - left;
  let x = right > viewport - inset ? viewport - inset - width : left;
  if (x < inset) x = inset;
  return x - left;
}

/** A table viewport and its bands: they scroll their cells themselves (`table-viewports.ts`), under a hidden overflow. */
const TABLE_VIEW = '[data-eq-table], [data-eq-table] > *';

/** The boxes around an element that do not show what overflows them, from the nearest out, and whether each scrolls. The
 * last is a fixed one, a dialog's layer: what stands around it in the document neither cuts nor scrolls it. */
function* cuttersOf(element: HTMLElement): Generator<{ edge: DOMRect; scrolls: boolean }> {
  for (let box = element.parentElement; box && box !== document.body; box = box.parentElement) {
    const { overflowX, overflowY, position } = getComputedStyle(box);
    const scrolls = /auto|scroll/.test(overflowX + overflowY) || box.matches(TABLE_VIEW);
    if (scrolls || /hidden|clip/.test(overflowX + overflowY))
      yield { edge: box.getBoundingClientRect(), scrolls };
    if (position === 'fixed') return;
  }
}

/** A distance no one sees: a page zoomed to where edges fall between two pixels measures one that is not there. */
const UNSEEN = 0.5;

/** Whether a box that only cuts, inside the nearest scroller, cuts a part of the panel moved by `shift`, and null where
 * there is no such box. */
function isCut(panel: HTMLElement, rect: DOMRect, shift: number): boolean | null {
  let cuts: boolean | null = null;
  for (const { edge, scrolls } of cuttersOf(panel)) {
    if (scrolls) break;
    if (edge.left - rect.left - shift > UNSEEN || rect.right + shift - edge.right > UNSEEN)
      return true;
    if (edge.top - rect.top > UNSEEN || rect.bottom - edge.bottom > UNSEEN) return true;
    cuts = false;
  }
  return cuts;
}

/** The scale the boxes around a panel draw it at. */
function scaleOf(panel: HTMLElement, rect: DOMRect): number {
  const width = panel.offsetWidth;
  return width > 0 && Math.abs(rect.width - width) >= 1 ? rect.width / width : 1;
}

/** Where a panel stands once its glide is over (`Anchored.motion`), which is the place it is placed by: the pass that opens
 * one starts its glide, and nothing says when it ends. An open panel rests with no transform but the half of its own width
 * that centres it. */
function atRest(panel: HTMLElement): DOMRect {
  const rect = panel.getBoundingClientRect();
  if (!panel.getAnimations?.().length) return rect;
  const { e, f } = new DOMMatrixReadOnly(getComputedStyle(panel).transform);
  const scale = scaleOf(panel, rect);
  const centred = panel.matches('.eq-anchor-b-center, .eq-anchor-t-center') ? rect.width / 2 : 0;
  return new DOMRect(
    rect.left - centred - e * scale,
    rect.top - f * scale,
    rect.width,
    rect.height,
  );
}

/** Whether every scroller around a panel shows a part of its host. */
function hostShows(panel: HTMLElement): boolean {
  const host = panel.parentElement!.getBoundingClientRect();
  for (const { edge, scrolls } of cuttersOf(panel)) {
    if (!scrolls) continue;
    if (
      host.right <= edge.left ||
      host.left >= edge.right ||
      host.bottom <= edge.top ||
      host.top >= edge.bottom
    )
      return false;
  }
  return true;
}

/** Takes a panel its placement put at `rect` out of the boxes that cut it, moved by `shift` across. */
function lift(panel: HTMLElement, rect: DOMRect, shift: number, host: DOMRect): void {
  const style = panel.style;
  // A panel as wide as its anchor says so in per cent of its host, which a fixed box would read of the viewport.
  if (panel.classList.contains('eq-anchor-match'))
    style.minWidth = `${panel.parentElement!.offsetWidth}px`;
  const bottom =
    (document.documentElement.clientHeight || window.innerHeight) - ANCHOR_VIEWPORT_INSET;
  // Taller than the window's own room it scrolls inside, so that all of it can be reached.
  if (rect.height > bottom - ANCHOR_VIEWPORT_INSET) {
    style.maxHeight = `${bottom - ANCHOR_VIEWPORT_INSET}px`;
    rect = atRest(panel);
  }
  const left = rect.left + shift;
  const top = rect.top + (rect.bottom > bottom ? wayUp(panel, rect, host, bottom) : 0);
  Object.assign(style, {
    position: 'fixed',
    top: '0px',
    left: '0px',
    right: 'auto',
    bottom: 'auto',
  });
  // Measured rather than assumed: a margin, a centred placement or a glide moves it from there, and a transformed ancestor
  // is what a fixed box is placed against. One that scales draws the way it is given at that scale, so the way is given
  // again when the first fell short or went past.
  const at = atRest(panel);
  const [x, y] = [left - at.left, top - at.top];
  move(panel, x, y);
  const moved = atRest(panel);
  const [across, down] = [moved.left - at.left, moved.top - at.top];
  if (Math.abs(across - x) > UNSEEN || Math.abs(down - y) > UNSEEN)
    move(panel, across ? (x * x) / across : x, down ? (y * y) / down : y);
}

/** How far up a panel goes that would end below `bottom`: one under its host stands above it at the same distance, where it
 * hides nothing of the field it belongs to. With no room there it ends at `bottom`, or where its host does when that is
 * lower, so that with a host that leaves the window it leaves too. A hover-revealed panel carries its distance inside it, as
 * the padding over what it shows. */
function wayUp(panel: HTMLElement, rect: DOMRect, host: DOMRect, bottom: number): number {
  const inside =
    (Number.parseFloat(getComputedStyle(panel).paddingTop) || 0) * scaleOf(panel, rect);
  const gap = rect.top + inside - host.bottom;
  const above = host.top - gap - rect.height;
  if (gap > -UNSEEN && above + inside >= ANCHOR_VIEWPORT_INSET) return above - rect.top;
  return Math.min(0, Math.max(bottom, host.bottom) - rect.bottom);
}

function move(panel: HTMLElement, x: number, y: number): void {
  panel.style.left = `${x}px`;
  panel.style.top = `${y}px`;
}

/** What is written on a panel, all of it taken off before it is measured again. */
const WRITTEN = [
  'translate',
  'position',
  'top',
  'left',
  'right',
  'bottom',
  'min-width',
  'max-height',
];

/** Puts a panel back where its placement puts it, in its host. */
function settle(panel: HTMLElement): void {
  for (const property of WRITTEN) panel.style.removeProperty(property);
}

/** What a panel was placed by, its host's box and its own size, whether a box would cut it, null where none could, whether
 * the scrollers showed its host then, and what was written on it for that. */
interface Placed {
  host: DOMRect;
  width: number;
  height: number;
  cut: boolean | null;
  shown: boolean;
  written: string;
}

/** The panels something was written on, the open ones a box could cut, and the hover-revealed ones that show, which a pass
 * can change under the pointer. One a box would cut is lifted out of it for as long as its host shows, and one that is whole
 * is looked at too, since it can grow past the box. */
const placed = new Map<HTMLElement, Placed>();

/** Moves one panel back inside the viewport and, an open one, out of a box that cuts it, measured from where its placement
 * put it. A closed one that stays mounted counts in what the page scrolls to, so it moves inside the viewport all the same. */
export function keepInside(panel: HTMLElement, open = true): void {
  // Measured without the height it was given, a panel that scrolls has less to scroll to, and its end would go back.
  const { scrollTop } = panel;
  settle(panel);
  placed.delete(panel);
  const rect = atRest(panel);
  // A panel that lays out nothing (not shown, or measured off-browser) has nothing to move.
  if (rect.width === 0 && rect.height === 0) return;
  const viewport = document.documentElement.clientWidth || window.innerWidth;
  const shift = insetShift(rect.left, rect.right, viewport);
  const cut = open ? isCut(panel, rect, shift) : null;
  const host = panel.parentElement!.getBoundingClientRect();
  // Lifted while a scroller hides its host, it would stand over whatever is around that scroller.
  const shown = cut === true && hostShows(panel);
  if (shown) lift(panel, rect, shift, host);
  else if (Math.abs(shift) > UNSEEN) panel.style.translate = `${shift}px 0`;
  if (panel.scrollTop !== scrollTop) panel.scrollTop = scrollTop;
  const { offsetWidth: width, offsetHeight: height, style } = panel;
  if (cut === null && !style.translate && !(open && panel.matches(REVEALED))) return;
  placed.set(panel, { host, width, height, cut, shown, written: style.cssText });
  if (cut !== null) watchHosts();
}

/** Whether a panel is hidden and staying so: one that glides is hidden still in the pass that opens it. */
function isClosed(panel: HTMLElement): boolean {
  return getComputedStyle(panel).visibility === 'hidden' && !panel.getAnimations?.().length;
}

function place(panels: Iterable<HTMLElement>): void {
  for (const panel of panels) {
    if (panel.isConnected && panel.matches(PANEL)) keepInside(panel, !isClosed(panel));
    else forget(panel);
  }
}

/** A panel that left the page, or whose element a pass gave to other content: a keyless element is written again in place,
 * and what was written here stays on it. A style of that content's own is not this module's to take off. */
function forget(panel: HTMLElement): void {
  if (placed.get(panel)?.written === panel.style.cssText) settle(panel);
  placed.delete(panel);
}

/** The panels a pass places: every anchored panel but a hover-revealed one, which moves when it is revealed, and after that
 * for as long as it is.
 * A panel's own host says which it is, never an ancestor: a menu opened inside a tooltip's panel is open all the same
 * (found by the review). */
function keepOpenPanelsInside(): void {
  const open = [...document.querySelectorAll<HTMLElement>(PANEL)].filter(
    (panel) => !panel.parentElement?.matches(HOVER_HOST),
  );
  place(new Set([...open, ...placed.keys()]));
}

/** The animation the stylesheet runs on a hover-revealed panel as it shows it (`ThemeStylesheet`), and it moves nothing. */
const REVEALS = 'eq-revealed';

/** Places a hover-revealed panel as it shows. The styles alone reveal one, and for more than one event says: the pointer on
 * its host, the focus in it, a host inside it that has either, an Escape taken back. All of them start this animation, where
 * the fade starts nothing for a person who asked for less motion: a transition that takes no time says nothing. */
function keepRevealedInside(event: AnimationEvent): void {
  const panel = event.target as HTMLElement;
  if (event.animationName === REVEALS && panel.matches?.(REVEALED)) keepInside(panel);
}

let frame = 0;

/** A lifted panel does not move with its host, so both are looked at in every frame for as long as one is open that a box
 * could cut: a scroll moves the host, and so do an image that arrives above it and a font, with no pass and no scroll, and
 * one that arrives in the panel makes it taller, which above its host is a place further up, and under it is past the box. */
function watchHosts(): void {
  if (frame === 0 && typeof requestAnimationFrame === 'function')
    frame = requestAnimationFrame(followHosts);
}

function followHosts(): void {
  frame = 0;
  const held = [...placed].filter(([, stood]) => stood.cut !== null);
  place(
    held
      .filter(([panel, stood]) => {
        if (!panel.isConnected || isClosed(panel)) return true;
        // A scroller hides or shows the host with no move of its own too, where the page takes room from it or gives it some.
        if (stood.cut ? hostShows(panel) !== stood.shown : isCut(panel, atRest(panel), 0))
          return true;
        const { left, top, width, height } = panel.parentElement!.getBoundingClientRect();
        return (
          left !== stood.host.left ||
          top !== stood.host.top ||
          width !== stood.host.width ||
          height !== stood.host.height ||
          panel.offsetWidth !== stood.width ||
          panel.offsetHeight !== stood.height
        );
      })
      .map(([panel]) => panel),
  );
  if (held.some(([panel]) => placed.has(panel))) watchHosts();
}

/** Places the panels held in `box` again, whose content moved in this very frame, after `followHosts` had looked at it. */
export function placePanelsIn(box: Element): void {
  place([...placed.keys()].filter((panel) => box.contains(panel)));
}

let installed = false;

/** Called from the commit path once a pass is written: the open panels move inside, and the page-wide listeners
 * (the viewport's width, a hover-revealed panel that shows) are installed once. */
export function commitAnchoredPanels(): void {
  if (typeof document === 'undefined') return;
  keepOpenPanelsInside();
  if (installed) return;
  installed = true;
  window.addEventListener('resize', () => place(document.querySelectorAll<HTMLElement>(PANEL)));
  document.addEventListener('animationstart', keepRevealedInside, true);
  // A page the server wrote may show one before this listened.
  for (const panel of document.querySelectorAll<HTMLElement>(REVEALED))
    if (!isClosed(panel)) keepInside(panel);
}
