/**
 * An anchored panel its placement would put past the viewport's start or end edge is moved back inside, a fixed inset
 * from the edge (#1933), as Photon's realizer moves it once its layer is laid out. The web places the panel with CSS
 * alone, an absolute box in its anchor's host, and CSS cannot know where that box lands in the viewport, so the move is
 * measured here: after each pass is written for the panels the page holds open, when the pointer or the focus reaches
 * a hover-revealed one, and for all of them when the viewport changes width. A date picker's calendar, hung under a
 * field that spans its column, left the viewport at every width and the page scrolled sideways.
 *
 * The move is the panel's `translate`, a property of its own beside the `transform` a centred placement and an
 * open/close glide already write, so neither is undone by it.
 *
 * A box that cuts what it holds (`BoxStyle.Clip`) cuts an absolute panel opened inside it as well, and on Photon a panel
 * is a layer of its own that no box cuts: a menu in a table's cell showed the cell's width of itself (#2681). So a panel
 * such a box would cut leaves it, FIXED at the place its placement put it, and is placed again in the frame its anchor
 * moves, by a scroll or by anything else. A scroller is another matter: it cuts and scrolls its panels as it does the rest
 * of its content.
 */

/** The C# `Anchored.ViewportInset` twin: the distance a panel keeps from the viewport's start and end edges. */
export const ANCHOR_VIEWPORT_INSET = 8;

const PANEL = '.eq-anchor-panel';
const HOVER_HOST = '.eq-hoverreveal';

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

/** The boxes around an element that do not show what overflows them, from the nearest out, and whether each scrolls. */
function* cuttersOf(element: HTMLElement): Generator<{ edge: DOMRect; scrolls: boolean }> {
  for (let box = element.parentElement; box && box !== document.body; box = box.parentElement) {
    const { overflowX, overflowY } = getComputedStyle(box);
    const scrolls = /auto|scroll/.test(overflowX + overflowY);
    if (scrolls || /hidden|clip/.test(overflowX + overflowY))
      yield { edge: box.getBoundingClientRect(), scrolls };
  }
}

/** Whether a box that only cuts, inside the nearest scroller, cuts a part of the panel moved by `shift`. */
function isCut(panel: HTMLElement, rect: DOMRect, shift: number): boolean {
  for (const { edge, scrolls } of cuttersOf(panel)) {
    if (scrolls) return false;
    if (rect.left + shift < edge.left || rect.right + shift > edge.right) return true;
    if (rect.top < edge.top || rect.bottom > edge.bottom) return true;
  }
  return false;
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

/** Takes a panel out of the boxes that cut it, to where it stands. */
function lift(panel: HTMLElement, rect: DOMRect): void {
  const style = panel.style;
  // A panel as wide as its anchor says so in per cent of its host, which a fixed box would read of the viewport.
  if (panel.classList.contains('eq-anchor-match'))
    style.minWidth = `${panel.parentElement!.offsetWidth}px`;
  Object.assign(style, {
    position: 'fixed',
    top: '0px',
    left: '0px',
    right: 'auto',
    bottom: 'auto',
  });
  // Measured rather than assumed: a margin, a centred placement or a glide moves it from there, and a transformed
  // ancestor is what a fixed box is placed against.
  const at = panel.getBoundingClientRect();
  style.left = `${rect.left - at.left}px`;
  style.top = `${rect.top - at.top}px`;
}

/** Puts a panel back where its placement puts it, in its host. */
function settle(panel: HTMLElement): void {
  for (const property of ['translate', 'position', 'top', 'left', 'right', 'bottom', 'min-width'])
    panel.style.removeProperty(property);
}

/** The panels a box would cut, lifted out of it for as long as their host shows, each with where its host stood. */
const cut = new Map<HTMLElement, DOMRect>();

/** Moves one panel back inside the viewport and, an open one, out of a box that cuts it, measured from where its placement
 * put it. A closed one that stays mounted counts in what the page scrolls to, so it moves inside the viewport all the same. */
export function keepInside(panel: HTMLElement, open = true): void {
  settle(panel);
  cut.delete(panel);
  const rect = panel.getBoundingClientRect();
  // A panel that lays out nothing (not shown, or measured off-browser) has nothing to move.
  if (rect.width === 0 && rect.height === 0) return;
  const viewport = document.documentElement.clientWidth || window.innerWidth;
  const shift = insetShift(rect.left, rect.right, viewport);
  if (open && isCut(panel, rect, shift)) {
    cut.set(panel, panel.parentElement!.getBoundingClientRect());
    watchHosts();
    // Lifted while a scroller hides its host, it would stand over whatever is around that scroller.
    if (hostShows(panel)) lift(panel, rect);
  }
  if (Math.abs(shift) > 0.5) panel.style.translate = `${shift}px 0`;
}

/** Whether a panel is hidden and staying so: one that glides is hidden still in the pass that opens it. */
function isClosed(panel: HTMLElement): boolean {
  return getComputedStyle(panel).visibility === 'hidden' && !panel.getAnimations?.().length;
}

function place(panels: Iterable<HTMLElement>): void {
  for (const panel of panels) {
    if (panel.isConnected) keepInside(panel, !isClosed(panel));
    else cut.delete(panel);
  }
}

/** The panels a pass places: every anchored panel but a hover-revealed one, which moves when it is reached, and after that
 * for as long as it is lifted.
 * A panel's own host says which it is, never an ancestor: a menu opened inside a tooltip's panel is open all the same
 * (found by the review). */
function keepOpenPanelsInside(): void {
  const open = [...document.querySelectorAll<HTMLElement>(PANEL)].filter(
    (panel) => !panel.parentElement?.matches(HOVER_HOST),
  );
  place(new Set([...open, ...cut.keys()]));
}

function keepReachedPanelInside(event: Event): void {
  const host = (event.target as Element | null)?.closest?.(HOVER_HOST);
  const panel = host?.querySelector<HTMLElement>(`:scope > ${PANEL}`);
  if (panel) keepInside(panel);
}

let frame = 0;

/** A lifted panel does not move with its host, so the host is looked at in every frame for as long as one is lifted: a
 * scroll moves it, and so do an image that arrives above it and a font, with no pass and no scroll. */
function watchHosts(): void {
  if (frame === 0 && typeof requestAnimationFrame === 'function')
    frame = requestAnimationFrame(followHosts);
}

function followHosts(): void {
  frame = 0;
  place(
    [...cut]
      .filter(([panel, stood]) => {
        if (!panel.isConnected || isClosed(panel)) return true;
        const { left, top, width, height } = panel.parentElement!.getBoundingClientRect();
        return (
          left !== stood.left ||
          top !== stood.top ||
          width !== stood.width ||
          height !== stood.height
        );
      })
      .map(([panel]) => panel),
  );
  if (cut.size > 0) watchHosts();
}

let installed = false;

/** Called from the commit path once a pass is written: the open panels move inside, and the page-wide listeners
 * (the viewport's width, a hover-revealed panel reached) are installed once. */
export function commitAnchoredPanels(): void {
  if (typeof document === 'undefined') return;
  keepOpenPanelsInside();
  if (installed) return;
  installed = true;
  window.addEventListener('resize', () => place(document.querySelectorAll<HTMLElement>(PANEL)));
  document.addEventListener('pointerover', keepReachedPanelInside, true);
  document.addEventListener('focusin', keepReachedPanelInside, true);
}
