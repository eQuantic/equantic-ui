/**
 * Where an open anchored panel stands in the browser's window (#1933, #2696): on the side of its anchor that has room for
 * it, cut to that room when neither side has enough, and inside the window's start and end edges. The rule is the
 * vocabulary's own (`PanelPlacement`), which Photon's realizer runs too, once its layer is laid out. The page's CSS hangs
 * the panel from the edge its placement names, and cannot know where that is in the window, so what it cannot know is
 * measured here: after each pass is written for the panels the page holds open, as the styles reveal a hover-revealed one,
 * in the frame an anchor moves, and for all of them when the window changes size.
 *
 * A box around an anchor cuts, scales and moves what it holds, and on Photon a panel is a layer of its own that no box
 * reaches: a menu in a table's cell showed the cell's width of itself (#2681), and one in a scroller the part the scroller
 * had room for (#2806). So a panel is drawn in the browser's top layer (`top-layer.ts`), at a place of the window. It
 * leaves with its anchor: while a scroller shows no part of that, the panel is in the page, where the scroller has it.
 *
 * The height is the box's that draws the panel, which scrolls what it holds and keeps its border, its corners and its
 * shadow, and the panel around it cuts nothing then (#2738). Everything written is put back before the panel is measured
 * again: a panel is measured as its component made it, never as it was cut.
 */
import { PanelPlacement$across } from '../shared/components/PanelPlacement$across';
import { PanelPlacement$down } from '../shared/components/PanelPlacement$down';
import { PanelPlacement$edges } from '../shared/components/PanelPlacement$edges';
import { cutEdgeOf, scaleOf } from './box-edges';
import {
  LAYER,
  RAISED,
  isInTopLayer,
  isOverEveryPanel,
  leaveTopLayer,
  raiseLayers,
  stepDown,
  toTopLayer,
} from './top-layer';

const PANEL = '.eq-anchor-panel';
const HOVER_HOST = '.eq-hoverreveal';
const REVEALED = `${HOVER_HOST} > ${PANEL}`;
const SCRIM = ':scope > .eq-anchor-scrim';

/** The anchor of a panel whose scrim is painted, which stands over that scrim. */
const OVER_SCRIM = ':scope > .eq-anchor-above';

/** A table viewport and its bands: they scroll their cells themselves (`table-viewports.ts`), under a hidden overflow. */
const TABLE_VIEW = '[data-eq-table], [data-eq-table] > *';

/** The class that hangs a panel from an edge of its anchor, over it (`t`) or under it (`b`), and by which of its own ends.
 * One at a point has none. */
const EDGE = /(?:^|\s)eq-anchor-([bt])-(start|end|center)/;

/** One property written on a panel or on its box: what stood there, and what the browser made of the value. */
interface Written {
  readonly element: HTMLElement;
  readonly property: string;
  readonly before: string;
  readonly now: string;
}

/** What the last placing of each panel wrote. */
const written = new Map<HTMLElement, Written[]>();

/** The box a panel was cut at, which scrolls what it holds. */
const cut = new WeakMap<HTMLElement, HTMLElement>();

/** The scrim raised under a panel. */
const scrims = new WeakMap<HTMLElement, HTMLElement>();

/** The panels that are open, or revealed, each with what it was placed by (`standing`). */
const placed = new Map<HTMLElement, string>();

/** The option each open list last showed, by its id. */
const shown = new WeakMap<HTMLElement, string>();

function write(panel: HTMLElement, element: HTMLElement, property: string, value: string): void {
  const before = element.style.getPropertyValue(property);
  element.style.setProperty(property, value);
  const all = written.get(panel) ?? [];
  all.push({ element, property, before, now: element.style.getPropertyValue(property) });
  written.set(panel, all);
}

/** Puts back what the last placing of a panel wrote, on the elements `at` gives for the ones it wrote on, the last write
 * first, since one property may be written twice. A property a render has written since is the app's, and it stays. */
function putBackOn(panel: HTMLElement, at: (element: HTMLElement) => HTMLElement): void {
  for (const { element, property, before, now } of [...(written.get(panel) ?? [])].reverse()) {
    const { style } = at(element);
    if (style.getPropertyValue(property) === now) style.setProperty(property, before);
  }
}

function putBack(panel: HTMLElement): void {
  putBackOn(panel, (element) => element);
  written.delete(panel);
  cut.delete(panel);
}

/** Makes `copy`, a clone of `item`, hold its panels as their components made them, each hung from its own anchor: what placed
 * the open ones of `item` in the window would place these against the copy. */
export function hangCopied(item: HTMLElement, copy: HTMLElement): void {
  const [from, to] = [item, copy].map((of) => [of, ...of.querySelectorAll<HTMLElement>('*')]);
  for (const panel of written.keys())
    if (item.contains(panel)) putBackOn(panel, (element) => to[from.indexOf(element)]);
  to.filter((element) => element.hasAttribute(RAISED)).forEach(stepDown);
}

/** Puts a panel back in the page, and the scrim under it: for good, or `forNow`, while its anchor is out of sight. */
function lower(panel: HTMLElement, forNow = false): void {
  const back = forNow ? stepDown : leaveTopLayer;
  back(panel);
  const scrim = scrims.get(panel);
  if (scrim) back(scrim);
  if (!forNow) scrims.delete(panel);
}

/** The scrim that goes up with a panel: one that paints nothing. */
const scrimOf = (host: HTMLElement): HTMLElement | null =>
  host.querySelector(OVER_SCRIM) ? null : host.querySelector<HTMLElement>(SCRIM);

/** Draws a panel in the top layer, over a scrim that paints nothing: no box cuts what takes the press outside either. A
 * painted scrim stays in the page, under its anchor, which it must not dim. */
function raise(panel: HTMLElement, host: HTMLElement): boolean {
  const scrim = scrimOf(host);
  // A scrim goes under its panel, so a panel that had none, or another, is raised again after it.
  if (scrim !== (scrims.get(panel) ?? null)) lower(panel);
  if (scrim && toTopLayer(scrim)) scrims.set(panel, scrim);
  return toTopLayer(panel);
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

/** Where the boxes that scroll an element show it, from the nearest out: up to a panel of the top layer, which may scroll it
 * itself, or a box fixed to the window, since nothing around either scrolls it. */
function* scrollersOf(element: HTMLElement): Generator<DOMRect> {
  for (let box = element.parentElement; box && box !== document.body; box = box.parentElement) {
    const look = getComputedStyle(box);
    if (/auto|scroll/.test(look.overflowX + look.overflowY) || box.matches(TABLE_VIEW))
      yield cutEdgeOf(box, look);
    if (look.position === 'fixed' || isInTopLayer(box)) return;
  }
}

/** Whether every scroller around a panel's host shows a part of it, or the edge a host of no size stands at. */
function hostShows(host: HTMLElement, at: DOMRect): boolean {
  const past = (end: number, start: number, size: number) => (size > 0 ? end <= start : end < start);
  for (const edge of scrollersOf(host)) {
    if (past(at.right, edge.left, at.width) || past(edge.right, at.left, at.width)) return false;
    if (past(at.bottom, edge.top, at.height) || past(edge.bottom, at.top, at.height)) return false;
  }
  return true;
}

/** Whether an element stands still in the window while the page scrolls. */
function isPinned(element: HTMLElement): boolean {
  for (let at: HTMLElement | null = element; at && at !== document.body; at = at.parentElement)
    if (/fixed|sticky/.test(getComputedStyle(at).position)) return true;
  return false;
}

const windowWidth = (): number => document.documentElement.clientWidth || window.innerWidth;
const windowHeight = (): number => document.documentElement.clientHeight || window.innerHeight;

/** Moves an open panel that stays in the page inside the window's start and end edges, where the page would scroll sideways
 * to it. */
function keepAcross(panel: HTMLElement): void {
  const { left, width } = panel.getBoundingClientRect();
  if (width === 0) return;
  const start = Math.fround(left);
  const across = PanelPlacement$across(start, Math.fround(width), windowWidth()) - start;
  // A property of its own beside the `transform` a centred placement and an open/close glide already write.
  if (Math.abs(across) > 0.5) write(panel, panel, 'translate', `${across}px 0px`);
}

/** Puts one panel of the top layer where the window has room for it. The anchor is measured from here on, with the panel out
 * of the page: in it, a panel under the foot of a short page gives the window a scrollbar, and the anchor less room. */
function stand(panel: HTMLElement, host: HTMLElement): void {
  const look = getComputedStyle(panel);
  const anchor = host.getBoundingClientRect();
  const [, side, end] = EDGE.exec(panel.className) ?? [];
  const above = side === 't';
  // Drawn at its own size whatever scales its anchor, so what it takes of the anchor is the anchor's as it is drawn.
  const scale = scaleOf(host, anchor);
  const [over, under] = side
    ? [0, anchor.height]
    : PanelPlacement$edges(Math.fround(anchor.height), Math.fround(pixels(look.top) * scale));
  const from = side ? 0 : pixels(look.left) * scale;
  // A hover-revealed panel holds its gap as padding, the bridge the pointer crosses, so it stands against its anchor.
  const [gapTop, gapStart] = [pixels(look.marginTop), pixels(look.marginLeft)];
  const gap = Math.fround(above ? pixels(look.marginBottom) : gapTop);

  const matches = panel.classList.contains('eq-anchor-match');
  if (matches)
    write(panel, panel, 'min-width', `${Math.max(anchor.width, pixels(panel.style.minWidth))}px`);
  // The stylesheet's own bound, the window's height, holds a panel until it is placed. It is lifted from one it cuts, so
  // the box inside is found, and cut, by the height the panel has.
  if (panel.scrollHeight > panel.clientHeight) write(panel, panel, 'max-height', 'none');
  let { width } = panel.getBoundingClientRect();
  const extent = Math.fround(panel.getBoundingClientRect().height);
  const [top, height] = PanelPlacement$down(
    Math.fround(anchor.top + over),
    Math.fround(anchor.top + under),
    above,
    gap,
    extent,
    windowHeight(),
  );
  // The panel's own overflow is for one nothing has placed: the box inside scrolls from here, and draws a shadow around it.
  let shows = panel.scrollWidth <= panel.clientWidth;
  if (extent - height > 0.5) {
    const holds = cutTo(panel, look, extent, height);
    if (holds === panel) shows = false;
    // The panel measured its content with no scrollbar: it makes room for one, or its longest row would lose its end. One as
    // wide as its anchor stays so.
    const bar = barOf(holds);
    if (bar > 0 && !(matches && width - anchor.width < 0.5)) {
      write(panel, panel, 'min-width', `${width + bar}px`);
      ({ width } = panel.getBoundingClientRect());
    }
  }
  if (shows) write(panel, panel, 'overflow', 'visible');
  const turned = above ? top >= anchor.top + under : top + height <= anchor.top + over;
  if (turned && host.matches(HOVER_HOST)) {
    // The bridge stays between the panel and its anchor.
    const { paddingTop, paddingBottom } = look;
    write(panel, panel, 'padding-top', paddingBottom);
    write(panel, panel, 'padding-bottom', paddingTop);
  }

  let start = anchor.left + from + gapStart;
  if (end === 'center') start = anchor.left + (anchor.width - width) / 2;
  else if (end && (end === 'end') !== (getComputedStyle(host).direction === 'rtl'))
    start = anchor.right - width;
  const across = PanelPlacement$across(Math.fround(start), Math.fround(width), windowWidth());
  // Laid out by the page where its anchor scrolls with it, so it moves with the page by itself, in the same frame.
  const pinned = isPinned(host);
  const [x, y] = pinned ? [0, 0] : [window.scrollX, window.scrollY];
  write(panel, panel, 'position', pinned ? 'fixed' : 'absolute');
  // The class of a centred placement takes half of the panel's width back from where it stands.
  write(panel, panel, 'left', `${across + x - gapStart + (end === 'center' ? width / 2 : 0)}px`);
  write(panel, panel, 'top', `${top + y - gapTop}px`);
  for (const edge of ['right', 'bottom']) write(panel, panel, edge, 'auto');
}

/** Whether a panel holds nothing: one that is always open, as a field's message is, until there is something to say. */
const isEmpty = (panel: HTMLElement): boolean =>
  panel.offsetWidth === 0 || panel.offsetHeight === 0;

/** Whether an animation of an element is the one that shows it, and none that runs whether it is shown or not. */
const showsIt = (animation: Animation): boolean =>
  (animation as CSSTransition).transitionProperty === 'visibility';

/** Whether a panel shows nothing and is staying so. In the pass that opens it, one that glides is hidden still, and so is one
 * that is always open, as a field's message is, in a layer or a panel that glides: it takes the `hidden` of what holds it. */
function isClosed(panel: HTMLElement): boolean {
  if (isEmpty(panel)) return true;
  if (getComputedStyle(panel).visibility !== 'hidden') return false;
  for (let at: Element | null = panel; at; at = at.parentElement) {
    if (at !== panel && getComputedStyle(at).visibility !== 'hidden') return true;
    if (at.getAnimations?.().some(showsIt)) return false;
  }
  return true;
}

/** The empty panels, which are looked at in no frame: each is placed as it gets something, with a pass or with none, as an
 * image that arrives gives it. */
const empties = new WeakSet<HTMLElement>();
let fills: ResizeObserver | undefined;

function placeOnceFilled(panel: HTMLElement): void {
  if (empties.has(panel) || typeof ResizeObserver !== 'function') return;
  fills ??= new ResizeObserver((all) =>
    all.forEach(({ target }) => placePanel(target as HTMLElement)),
  );
  empties.add(panel);
  fills.observe(panel);
}

function isFilled(panel: HTMLElement): void {
  if (empties.delete(panel)) fills?.unobserve(panel);
}

/** What fades a panel with it in the page: the layer it is in, another panel, and what comes in and goes out in one
 * (`Presence`). */
const FADES = `${LAYER}, ${PANEL}, [data-eq-exit]`;

/** How strongly what holds a panel is drawn now, 0 to 1. */
function strengthOf(host: HTMLElement): number {
  let strength = 1;
  for (let at = host.closest(FADES); at; at = at.parentElement?.closest(FADES) ?? null)
    strength *= Number(getComputedStyle(at).opacity || 1);
  return strength;
}

/** Whether an element is still a panel in the page: a keyless one is written again in place, for whatever stands there. */
const isPanel = (element: HTMLElement): boolean => element.isConnected && element.matches(PANEL);

/** Lets go of an element that is a panel no more, as it was before it was placed. */
function release(element: HTMLElement): void {
  putBack(element);
  lower(element);
  placed.delete(element);
  isFilled(element);
}

/** Places one panel, measured as its component made it: over the page while it is open and its anchor in sight, and in the
 * page otherwise. */
export function placePanel(panel: HTMLElement): void {
  if (!isPanel(panel)) return release(panel);
  const host = panel.parentElement!;
  const scrolled = cut.get(panel) ?? panel;
  const offset = scrolled.scrollTop;
  putBack(panel);
  const open = !isClosed(panel);
  const anchor = host.getBoundingClientRect();
  // Where the page lays the anchor out at all.
  const laid = anchor.width > 0 || anchor.height > 0;
  const shows = open && laid && hostShows(host, anchor);
  if (shows && raise(panel, host)) {
    stand(panel, host);
    // Nothing around it fades it there, so it is drawn as strongly as what holds it is, in each frame of a fade. A property
    // of its own beside the `opacity` a panel that glides, and a hint, move by themselves.
    const strength = strengthOf(host);
    if (strength < 1) write(panel, panel, 'filter', `opacity(${strength})`);
  } else {
    lower(panel, open);
    if (open) keepAcross(panel);
    // A closed one that stays mounted, to glide, counts in what a scroller around it scrolls to, and would leave it as it is
    // raised, with its anchor moving under the press: it takes no room. The styles say so for a hover-revealed one.
    else if (!panel.matches(REVEALED)) write(panel, panel, 'scale', '0');
  }
  if (scrolled.scrollTop !== offset) scrolled.scrollTop = offset;
  if (isEmpty(panel)) placeOnceFilled(panel);
  else isFilled(panel);
  if (!open) {
    placed.delete(panel);
    return;
  }
  placed.set(panel, standing(panel, host));
  watch();
}

/** Everything a panel is placed by, as it is now: its anchor's box and whether the scrollers show it, the panel's own size and
 * that of what it scrolls, what the app says of it, where it and its scrim are drawn, how strongly, and the window. */
function standing(panel: HTMLElement, host: HTMLElement): string {
  const anchor = host.getBoundingClientRect();
  const { scrollWidth, scrollHeight } = cut.get(panel) ?? panel;
  const scrim = scrimOf(host);
  return [
    ...[anchor.left, anchor.top, anchor.width, anchor.height, hostShows(host, anchor)],
    ...[panel.offsetWidth, panel.offsetHeight, scrollWidth, scrollHeight],
    ...[panel.className, panel.style.cssText, getComputedStyle(host).direction],
    ...[isInTopLayer(panel), scrim && isInTopLayer(scrim), strengthOf(host)],
    ...[windowWidth(), windowHeight()],
  ].join();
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

/** The panels a pass places: every anchored panel but a hover-revealed one, which is placed as it is revealed, and after
 * that for as long as it is. A panel's own host says which it is, never an ancestor: a menu opened inside a tooltip's panel
 * is open all the same (found by the review). The panels of a carried copy are a picture, and move with it. */
function openPanels(): Set<HTMLElement> {
  const open = [...document.querySelectorAll<HTMLElement>(PANEL)].filter(
    (panel) => !panel.parentElement?.matches(HOVER_HOST) && !isOverEveryPanel(panel),
  );
  return new Set([...open, ...placed.keys()]);
}

const placeOpenPanels = (): void => openPanels().forEach(placePanel);

/** Places the panels a pass opened, closed or moved, and no other. To place one again is to measure it uncut, and a list
 * that is uncut for a moment loses the wheel that is moving it, in Firefox. */
const placeMovedPanels = (): void =>
  openPanels().forEach((panel) => {
    if (hasMoved(panel)) placePanel(panel);
  });

/** The animation the stylesheet runs on a hover-revealed panel as it shows it (`ThemeStylesheet`), and it moves nothing. */
const REVEALS = 'eq-revealed';

/** Places a hover-revealed panel as it shows. The styles alone reveal one, and for more than one event says: the pointer on
 * its host, the focus in it, a host inside it that has either, an Escape taken back. All of them start this animation, where
 * the fade starts nothing for a person who asked for less motion: a transition that takes no time says nothing. */
function placeRevealedPanel(event: AnimationEvent): void {
  const panel = event.target as HTMLElement;
  if (event.animationName === REVEALS && panel.matches?.(REVEALED)) placePanel(panel);
}

let frame = 0;

/** A panel of the top layer does not move with its anchor, so both are looked at in every frame for as long as one is open: a
 * scroll moves the anchor, and so do an image that arrives above it and a font, with no pass and no scroll, and one that
 * arrives in the panel makes it taller, which over its anchor is a place further up. */
function watch(): void {
  if (frame === 0 && typeof requestAnimationFrame === 'function')
    frame = requestAnimationFrame(follow);
}

function follow(): void {
  frame = 0;
  [...placed.keys()].filter(hasMoved).forEach(placePanel);
  if (placed.size > 0) watch();
}

/** Whether anything a panel was placed by is another now. A closed one takes no room, and has not moved while it does so. */
function hasMoved(panel: HTMLElement): boolean {
  if (!isPanel(panel)) return true;
  if (isClosed(panel)) return placed.has(panel) || panel.style.getPropertyValue('scale') !== '0';
  return standing(panel, panel.parentElement!) !== placed.get(panel);
}

/** Places the panels held in `box` again, whose content moved in this very frame, after `follow` had looked at it. */
export function placePanelsIn(box: Element): void {
  [...placed.keys()].filter((panel) => box.contains(panel)).forEach(placePanel);
}

let installed = false;

/** Called from the commit path once a pass is written: the open panels are placed, an open list shows the option the
 * keyboard is on, and the page-wide listeners (the window's size, a hover-revealed panel that shows) are installed once. */
export function commitAnchoredPanels(): void {
  if (typeof document === 'undefined') return;
  // First of all: what took a panel's element may be a dialog, or a box of the page.
  for (const panel of new Set([...placed.keys(), ...written.keys()]))
    if (!isPanel(panel)) release(panel);
  raiseLayers();
  placeMovedPanels();
  openPanels().forEach(showActiveOption);
  if (installed) return;
  installed = true;
  window.addEventListener('resize', placeOpenPanels);
  document.addEventListener('animationstart', placeRevealedPanel, true);
  // A page the server wrote may show one before this listened.
  for (const panel of document.querySelectorAll<HTMLElement>(REVEALED))
    if (!isClosed(panel)) placePanel(panel);
}
