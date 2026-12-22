/**
 * Where an open anchored panel stands in the browser's window (#1933, #2696): on the side of its anchor that has room for
 * it, cut to that room when neither side has enough, and inside the window's start and end edges. The rule is the
 * vocabulary's own (`PanelPlacement`), which Photon's realizer runs too, once its layer is laid out. The page's CSS places
 * the panel at the side its placement names, an absolute box in its anchor's host, and CSS cannot know where that box
 * lands in the window, so what it cannot know is measured here: after each pass is written, for the panels the page holds
 * open, when something they stand in scrolls, when the pointer or the focus reaches a hover-revealed one, and for all of
 * them when the window changes size.
 *
 * The move is the panel's `translate`, a property of its own beside the `transform` a centred placement and an open/close
 * glide already write, so neither is undone by it. The height is the box's that draws the panel, which scrolls what it
 * holds and keeps its border, its corners and its shadow. Everything written is put back before the panel is measured
 * again: a panel is placed from where its placement puts it and never from where it was moved to.
 *
 * A box that cuts what it holds (`BoxStyle.Clip`) cuts an absolute panel opened inside it as well, and on Photon a panel
 * is a layer of its own that no box cuts: a menu in a table's cell showed the cell's width of itself (#2681). So a panel
 * such a box would cut leaves it, FIXED at the place it was given, and is placed again when a scroll moves its anchor. A
 * scroller is another matter: it cuts and scrolls its panels as it does the rest of its content.
 */
import { PanelPlacement$across } from '../shared/components/PanelPlacement$across';
import { PanelPlacement$down } from '../shared/components/PanelPlacement$down';
import { PanelPlacement$edges } from '../shared/components/PanelPlacement$edges';

const PANEL = '.eq-anchor-panel';
const HOVER_HOST = '.eq-hoverreveal';

/** The class that hangs a panel from an edge of its anchor, over it (`t`) or under it (`b`). One at a point has none. */
const EDGE = /(?:^|\s)eq-anchor-([bt])-/;

/** One property written on a panel or on its box: what stood there, and what the browser made of the value. */
interface Written {
  readonly element: HTMLElement;
  readonly property: string;
  readonly before: string;
  readonly now: string;
}

/** What the last placing of a panel wrote. */
const written = new WeakMap<HTMLElement, Written[]>();

/** The box a panel was cut at, which scrolls what it holds. */
const cut = new WeakMap<HTMLElement, HTMLElement>();

/** The panels a box around them would cut, which stand out of it for as long as their anchor shows. */
const boxed = new Set<HTMLElement>();

/** The option each open list last showed, by its id. */
const shown = new WeakMap<HTMLElement, string>();

function write(panel: HTMLElement, element: HTMLElement, property: string, value: string): void {
  const before = element.style.getPropertyValue(property);
  element.style.setProperty(property, value);
  const all = written.get(panel) ?? [];
  all.push({ element, property, before, now: element.style.getPropertyValue(property) });
  written.set(panel, all);
}

/** Puts back what the last placing wrote, the last write first, since one property may be written twice. A property a
 * render has written since is the app's, and it stays. */
function putBack(panel: HTMLElement): void {
  for (const { element, property, before, now } of (written.get(panel) ?? []).reverse())
    if (element.style.getPropertyValue(property) === now)
      element.style.setProperty(property, before);
  written.delete(panel);
  cut.delete(panel);
}

const pixels = (length: string): number => Number.parseFloat(length) || 0;

/** Whether an element shows a box of its own: a fill, a border or a shadow. */
function draws(look: CSSStyleDeclaration): boolean {
  const fill = look.backgroundColor;
  return (
    (fill !== '' && fill !== 'transparent' && fill !== 'rgba(0, 0, 0, 0)') ||
    (look.backgroundImage !== '' && look.backgroundImage !== 'none') ||
    (look.boxShadow !== '' && look.boxShadow !== 'none') ||
    pixels(look.borderTopWidth) + pixels(look.borderBottomWidth) > 0
  );
}

/**
 * The box that draws a panel: what it holds, alone and its own height, as Photon's realizer finds it. Cut at another
 * element, the panel would scroll its border and its corners away with its content. With no such box the panel is cut
 * itself.
 */
function boxOf(panel: HTMLElement, content: number): HTMLElement {
  let at: Element = panel;
  while (at.childNodes.length === 1 && at.firstElementChild instanceof HTMLElement) {
    at = at.firstElementChild;
    const look = getComputedStyle(at);
    if (look.display === 'contents') continue;
    if (Math.abs(at.getBoundingClientRect().height - content) > 0.5) break;
    if (draws(look)) return at as HTMLElement;
  }
  return panel;
}

/** Cuts a panel `extent` tall to `height`, at the box that draws it, which scrolls from there. */
function cutTo(
  panel: HTMLElement,
  look: CSSStyleDeclaration,
  extent: number,
  height: number,
): HTMLElement {
  const around = pixels(look.paddingTop) + pixels(look.paddingBottom);
  const box = boxOf(panel, extent - around);
  const own = box === panel ? look : getComputedStyle(box);
  const frame =
    own.boxSizing === 'border-box'
      ? 0
      : pixels(own.paddingTop) +
        pixels(own.paddingBottom) +
        pixels(own.borderTopWidth) +
        pixels(own.borderBottomWidth);
  const room = Math.max(0, height - (box === panel ? 0 : around) - frame);
  write(panel, box, 'max-height', `${room}px`);
  write(panel, box, 'min-height', '0px');
  // Hidden across, as a scroll view's cross axis is: left to itself it would scroll as well.
  write(panel, box, 'overflow-x', 'hidden');
  write(panel, box, 'overflow-y', 'auto');
  cut.set(panel, box);
  return box;
}

/** How much of a box's width its scrollbar takes: nothing where the platform lays it over the content. */
function barOf(box: HTMLElement): number {
  const look = getComputedStyle(box);
  const borders = pixels(look.borderLeftWidth) + pixels(look.borderRightWidth);
  return box.offsetWidth - box.clientWidth - borders;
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

/** Whether a box that only cuts, inside the nearest scroller, cuts a part of a panel that stands at `at`. */
function isCut(panel: HTMLElement, at: DOMRect): boolean {
  for (const { edge, scrolls } of cuttersOf(panel)) {
    if (scrolls) return false;
    if (at.left < edge.left || at.right > edge.right) return true;
    if (at.top < edge.top || at.bottom > edge.bottom) return true;
  }
  return false;
}

/** Whether every scroller around a panel shows a part of its host. */
function hostShows(panel: HTMLElement, host: DOMRect): boolean {
  for (const { edge, scrolls } of cuttersOf(panel)) {
    if (!scrolls) continue;
    if (host.right <= edge.left || host.left >= edge.right) return false;
    if (host.bottom <= edge.top || host.top >= edge.bottom) return false;
  }
  return true;
}

/** Takes a panel out of the boxes that cut it, to where it stands. */
function lift(panel: HTMLElement, host: HTMLElement, at: DOMRect): void {
  // A panel as wide as its anchor says so in per cent of its host, which a fixed box would read of the window.
  if (panel.classList.contains('eq-anchor-match')) {
    const width = Math.max(host.offsetWidth, pixels(panel.style.minWidth));
    write(panel, panel, 'min-width', `${width}px`);
  }
  write(panel, panel, 'position', 'fixed');
  for (const edge of ['top', 'left']) write(panel, panel, edge, '0px');
  for (const edge of ['right', 'bottom']) write(panel, panel, edge, 'auto');
  // Measured rather than assumed: a margin, a move, a centred placement or a glide takes it from there, and a transformed
  // ancestor is what a fixed box is placed against.
  const from = panel.getBoundingClientRect();
  write(panel, panel, 'left', `${at.left - from.left}px`);
  write(panel, panel, 'top', `${at.top - from.top}px`);
}

/** Puts one panel where it has room, measured from where its placement puts it. */
export function placePanel(panel: HTMLElement): void {
  boxed.delete(panel);
  const host = panel.parentElement;
  if (!host) return;
  const scrolled = cut.get(panel);
  const offset = scrolled?.scrollTop ?? 0;
  putBack(panel);

  // The stylesheet's own bound, the window's height, holds a panel until it is placed. It is lifted from one it cuts, so
  // the box inside is found, and cut, by the height the panel has.
  if (panel.scrollHeight > panel.clientHeight) write(panel, panel, 'max-height', 'none');
  let box = panel.getBoundingClientRect();
  // A panel that lays out nothing (not shown, or measured off-browser) has nothing to place.
  if (box.width === 0 && box.height === 0) return;
  const look = getComputedStyle(panel);
  const page = document.documentElement;
  const anchor = host.getBoundingClientRect();

  const edge = EDGE.exec(panel.className)?.[1];
  const above = edge === 't';
  // A hover-revealed panel holds its gap as padding, the bridge the pointer crosses, so it stands against its anchor.
  const gap = Math.fround(pixels(above ? look.marginBottom : look.marginTop));
  const [over, under] = edge
    ? [0, anchor.height]
    : PanelPlacement$edges(Math.fround(anchor.height), Math.fround(pixels(look.top)));
  const extent = Math.fround(box.height);
  const [top, height] = PanelPlacement$down(
    Math.fround(anchor.top + over),
    Math.fround(anchor.top + under),
    above,
    gap,
    extent,
    page.clientHeight || window.innerHeight,
  );
  if (extent - height > 0.5) {
    const holds = cutTo(panel, look, extent, height);
    if (holds === scrolled) holds.scrollTop = offset;
    // The panel measured its content with no scrollbar: it makes room for one, or its longest row would lose its end.
    const bar = barOf(holds);
    if (bar > 0) {
      write(panel, panel, 'min-width', `${box.width + bar}px`);
      box = panel.getBoundingClientRect();
    }
  }
  const start = Math.fround(box.left);
  const across =
    PanelPlacement$across(start, Math.fround(box.width), page.clientWidth || window.innerWidth) -
    start;
  // Where its placement puts a panel of that height: over its anchor it ends at the anchor, and under it, it starts there.
  const named = above ? anchor.top + over - gap - height : anchor.top + under + gap;
  const down = top - named;
  const turned = above ? top >= anchor.top + under : top + height <= anchor.top + over;
  if (turned && host.matches(HOVER_HOST)) {
    // The bridge stays between the panel and its anchor.
    const { paddingTop, paddingBottom } = look;
    write(panel, panel, 'padding-top', paddingBottom);
    write(panel, panel, 'padding-bottom', paddingTop);
  }
  if (Math.abs(across) > 0.5 || Math.abs(down) > 0.5) {
    const x = Math.abs(across) > 0.5 ? across : 0;
    const y = Math.abs(down) > 0.5 ? down : 0;
    write(panel, panel, 'translate', `${x}px ${y}px`);
  }
  const at = panel.getBoundingClientRect();
  if (!isCut(panel, at)) return;
  boxed.add(panel);
  // Lifted while a scroller hides its host, it would stand over whatever is around that scroller.
  if (hostShows(panel, anchor)) lift(panel, host, at);
}

/** Whether a panel is hidden and staying so: one that glides is hidden still in the pass that opens it. */
function isClosed(panel: HTMLElement): boolean {
  return getComputedStyle(panel).visibility === 'hidden' && !panel.getAnimations?.().length;
}

/** Places the panels that show, and takes back what it wrote on one that has closed or left the page. */
function place(panels: Iterable<HTMLElement>): void {
  for (const panel of panels) {
    if (panel.isConnected && !isClosed(panel)) placePanel(panel);
    else {
      putBack(panel);
      boxed.delete(panel);
    }
  }
}

/**
 * Brings the option the keyboard is on into view, when it is another one than the list last showed, so a list longer than
 * its room follows the arrows and opens on the option that is picked. The keyboard stays in the anchor, which names the
 * option, so no browser does it. It scrolls what is inside the panel and never the page.
 */
function showActiveOption(panel: HTMLElement): void {
  const active =
    panel.id === ''
      ? null
      : panel.parentElement
          ?.querySelector(`[aria-activedescendant][aria-controls="${panel.id}"]`)
          ?.getAttribute('aria-activedescendant');
  if (!active) {
    shown.delete(panel);
    return;
  }
  if (shown.get(panel) === active) return;
  shown.set(panel, active);
  const option = document.getElementById(active);
  if (!option || !panel.contains(option)) return;
  for (let at = option.parentElement; at; at = at.parentElement) {
    if (at.scrollHeight > at.clientHeight) {
      const top = at.getBoundingClientRect().top + at.clientTop;
      const row = option.getBoundingClientRect();
      if (row.top < top) at.scrollTop -= top - row.top;
      else if (row.bottom > top + at.clientHeight)
        at.scrollTop += row.bottom - top - at.clientHeight;
    }
    if (at === panel) return;
  }
}

/** The panels the page holds open: every anchored panel but a hover-revealed one, which is placed when it is reached. A
 * panel's own host says which it is, never an ancestor: a menu opened inside a tooltip's panel is open all the same
 * (found by the review). */
function openPanels(): HTMLElement[] {
  return [...document.querySelectorAll<HTMLElement>(PANEL)].filter(
    (panel) => !panel.parentElement?.matches(HOVER_HOST),
  );
}

/** The panels a pass or a scroll may leave behind: the open ones, and the ones out of their box, a hover-revealed one
 * included, which no longer move with their host. */
function followers(): HTMLElement[] {
  return [...new Set([...openPanels(), ...boxed])];
}

function placeReachedPanel(event: Event): void {
  const host = (event.target as Element | null)?.closest?.(HOVER_HOST);
  const panel = host?.querySelector<HTMLElement>(`:scope > ${PANEL}`);
  if (panel) placePanel(panel);
}

/** What scrolled moved the anchors inside it, so their panels are placed again. A panel's own scroll moves none. */
function placeScrolledPanels(event: Event): void {
  const scrolled = event.target as Node | null;
  place(followers().filter((panel) => scrolled?.contains(panel.parentElement)));
}

let installed = false;

/** Called from the commit path once a pass is written: the open panels are placed, an open list shows the option the
 * keyboard is on, and the page-wide listeners (the window's size, a scroll, a hover-revealed panel reached) are installed
 * once. */
export function commitAnchoredPanels(): void {
  if (typeof document === 'undefined') return;
  place(followers());
  for (const panel of openPanels()) showActiveOption(panel);
  if (installed) return;
  installed = true;
  window.addEventListener('resize', () => place(document.querySelectorAll<HTMLElement>(PANEL)));
  document.addEventListener('scroll', placeScrolledPanels, { capture: true, passive: true });
  document.addEventListener('pointerover', placeReachedPanel, true);
  document.addEventListener('focusin', placeReachedPanel, true);
}
