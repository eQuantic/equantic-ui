/**
 * What a carry is, written once: an item picked up by a pointer or a key, and put down somewhere (#1535, #2117). The
 * sortable list (`sortable.ts`) and the drop zone (`drop-zone.ts`) are two meanings of it, a place among an order and a
 * place on an area, and they supply only that: where the item would land, what the app is told of it, and the words.
 *
 * Everything else is this module's: the controller's install and reset ({@link CarryController}), the pointer carry
 * ({@link carryByPointer}: the copy that follows the pointer, the item dimmed in place, the lean, the edge scroll, Escape),
 * the keyboard carry ({@link KeyboardCarry}: Space picks up, Enter or Space drops, Escape, Tab or a press puts back), the
 * live region the steps are said through and the description a focused item reads its keys from ({@link Instructions}).
 */
import { SortPlacement$copyElevation } from '../shared/components/SortPlacement$copyElevation';
import { SortPlacement$copyOpacity } from '../shared/components/SortPlacement$copyOpacity';
import { SortPlacement$edgeScroll } from '../shared/components/SortPlacement$edgeScroll';
import { SortPlacement$holdMs } from '../shared/components/SortPlacement$holdMs';
import { SortPlacement$liftedOpacity } from '../shared/components/SortPlacement$liftedOpacity';
import { SortPlacement$pickUpTravel } from '../shared/components/SortPlacement$pickUpTravel';
import { SortPlacement$tilt } from '../shared/components/SortPlacement$tilt';
import { SortPlacement$tiltMax } from '../shared/components/SortPlacement$tiltMax';
import { SortPlacement$tiltRestMs } from '../shared/components/SortPlacement$tiltRestMs';
import { renderPending, scheduleRenderFlush } from '../core/render-scheduler';
import { afterWrite, cancelAfterWrite } from '../shared/after-write';
import { speak } from './spoken';
import { num, tokenValue } from '../shared/css-values';
import { getPhotonTheme } from '../shared/photon-context';
import type { SortableTheme } from '../shared/theme-slots';
import { hangCopied } from './anchor-panels';
import type { ClickGuards } from './click-guard';
import { FIELD } from './field';
import { followPointer, pointerDownDelegate } from './pointer-gesture';
import { holdShortcuts } from './shortcuts';
import { keepSectionValues } from './section-values';
import { isSolid } from './solid';
import { keepOnTop } from './top-layer';
import { reducedMotion } from '../utils/reduced-motion';

/** The copy's shadow: the theme's for the look's elevation level, in the C# `TokenCss.Shadow` spelling. */
function shadowOf(level: number): string {
  const spec = getPhotonTheme().elevation(level);
  return spec.blur === 0 && spec.offsetY === 0 && spec.spread === 0
    ? 'none'
    : `0 ${num(spec.offsetY)}px ${num(spec.blur)}px ${num(spec.spread)}px ${tokenValue(spec.color)}`;
}

/** The copy that follows the pointer, laid over the item where it stands, as the look says ({@link keepDimmed} dims
 * the item under it). The copy keeps none of the `marks` that make an item or its container findable: a zone's item
 * (#2117) is lifted with its own. */
export function lift(item: HTMLElement, look: SortableTheme, marks: readonly string[]): HTMLElement {
  const box = item.getBoundingClientRect();
  const copy = item.cloneNode(true) as HTMLElement;
  // A copy is a picture: no id answers twice, and nothing in it is a list or an item of its own.
  for (const element of [copy, ...Array.from(copy.querySelectorAll<HTMLElement>('*'))]) {
    element.removeAttribute('id');
    for (const mark of marks) element.removeAttribute(mark);
  }
  hangCopied(item, copy);
  copy.setAttribute('aria-hidden', 'true');
  // Nothing in it is under the pointer, its words and the boxes that paint included, which say they are (the theme's
  // sheet): what is behind the copy is what a wheel turns and what the item is let go over (#2834).
  copy.setAttribute('inert', '');
  // Laid over the page outside the app's root, so what the item inherits from its ancestors comes with it.
  keepSectionValues(item, copy);
  Object.assign(copy.style, {
    position: 'fixed',
    left: `${box.left}px`,
    top: `${box.top}px`,
    width: `${box.width}px`,
    height: `${box.height}px`,
    margin: '0',
    zIndex: '2147483000',
    opacity: num(look.copyOpacity ?? SortPlacement$copyOpacity),
    boxShadow: shadowOf(look.copyElevation ?? SortPlacement$copyElevation),
    cursor: 'grabbing',
    // The lean is the individual `rotate`, apart from the `transform` that places the copy, so easing it
    // never makes the copy trail the pointer.
    transition: 'rotate 0.1s ease-out',
  });
  item.ownerDocument.body.appendChild(copy);
  // Over the panel it is carried from too, which the browser draws over every z-index (#2806).
  keepOnTop(copy);
  return copy;
}

/**
 * Dims a carried item in its place, as the look says, and keeps it dimmed until the returned function puts it back.
 * Kept, because the app builds again while the item is carried, at each place it is told of, and the build writes the
 * item's element as the app's tree says, which holds no opacity and no mark of the carry: the dimming went with the
 * first report (#2117, and the sortable list's since #1535). The item is the element marked `mark` with the item's id,
 * found again when the build put another element in its place, and it carries the `lifted` mark while it is dimmed.
 */
export function keepDimmed(item: HTMLElement, mark: string, lifted: string, look: SortableTheme): () => void {
  const id = item.getAttribute(mark) ?? '';
  const host = item.ownerDocument;
  const opacity = num(look.liftedOpacity ?? SortPlacement$liftedOpacity);
  let current: HTMLElement | null = null;
  const find = (): HTMLElement | null =>
    current?.isConnected && current.getAttribute(mark) === id
      ? current
      : (Array.from(host.querySelectorAll<HTMLElement>(`[${mark}]`)).find((at) => at.getAttribute(mark) === id) ??
        null);
  const apply = (): void => {
    const at = find();
    if (!at) return;
    current = at;
    if (at.style.opacity !== opacity) at.style.opacity = opacity;
    if (!at.hasAttribute(lifted)) at.setAttribute(lifted, '');
  };
  current = item;
  apply();
  // Each write of the build is watched for, and the dimming put back where it went: an equal value writes nothing, so
  // putting it back is never itself a change to answer.
  const observer = typeof MutationObserver === 'function' ? new MutationObserver(apply) : null;
  observer?.observe(host.body, { subtree: true, childList: true, attributes: true, attributeFilter: ['style', lifted] });
  return () => {
    observer?.disconnect();
    for (const at of [current, item]) {
      at?.style.removeProperty('opacity');
      at?.removeAttribute(lifted);
    }
  };
}

/**
 * Holds off the press a keyboard carry's Space would make on its release, since a button takes Space's release as its
 * click: the release of the Space that picked the item up, and of the one that dropped it. `pressed` says the carry
 * took another Space, and `end` that the carry is over: the watch goes with the last held Space's release, or at once
 * when none is held, so the next Space after a carry dropped by Enter presses its button again.
 */
export function holdSpaceRelease(host: Document): { pressed(): void; end(): void } {
  let held = true;
  let ended = false;
  const keyup = (ev: KeyboardEvent): void => {
    if (ev.key !== ' ' || !held) return;
    ev.preventDefault();
    held = false;
    if (ended) host.removeEventListener('keyup', keyup, true);
  };
  host.addEventListener('keyup', keyup, true);
  return {
    pressed: () => {
      held = true;
    },
    end: () => {
      ended = true;
      if (!held) host.removeEventListener('keyup', keyup, true);
    },
  };
}

/** The nearest element at or above a list that scrolls. */
export function scrollerOf(list: HTMLElement): HTMLElement | null {
  for (let at: HTMLElement | null = list; at; at = at.parentElement) if (scrolls(at)) return at;
  return null;
}

function scrolls(element: Element): boolean {
  const style = getComputedStyle(element);
  return (
    (/(auto|scroll)/.test(style.overflowY) && element.scrollHeight > element.clientHeight) ||
    (/(auto|scroll)/.test(style.overflowX) && element.scrollWidth > element.clientWidth)
  );
}

/** The mark of the live region a carry speaks through. */
const ANNOUNCER = 'data-eq-sort-announcer';

/**
 * The one live region of the page `within` is read in, visually hidden (`eq-announcement`, as a spreadsheet's), made on
 * the first use: a sortable list's and a zone's carry (#2117) speak through the same one. A modal dialog is a page of its
 * own to a reader, and VoiceOver says nothing that stands outside it, so the region of what is in one is in it (#2841).
 */
function regionFor(within: Element): HTMLElement {
  const page = within.closest('[aria-modal="true"]') ?? document.body;
  const there = Array.from(page.children).find((child) => child.hasAttribute(ANNOUNCER));
  if (there) return there as HTMLElement;
  const region = document.createElement('div');
  region.className = 'eq-announcement';
  region.setAttribute('role', 'status');
  region.setAttribute('aria-live', 'polite');
  region.setAttribute('aria-atomic', 'true');
  region.setAttribute(ANNOUNCER, '');
  page.appendChild(region);
  return region;
}

/**
 * How a carry of `item` speaks: each step is said through the region of the page the item was picked up in, which holds
 * the words only while they are said (`speak`). Words left empty say nothing.
 */
export function voiceOf(item: Element): (text: string) => void {
  const region = regionFor(item);
  return (text) => {
    if (text !== '') speak(region.isConnected ? region : regionFor(document.body), text);
  };
}

/** Puts the live regions away: the next focus on an item makes its own. */
export function resetVoices(): void {
  for (const region of document.querySelectorAll(`[${ANNOUNCER}]`)) region.remove();
}

// ---- The controller ----------------------------------------------------------------------------------------------------

/** What a carry's controller asks of the module that gives the carry its meaning. */
export interface CarryControllerRules {
  /** A press that may pick an item up. */
  onPointerDown(down: PointerEvent): void;
  /** A key that may pick the focused item up. */
  onKeyDown(ev: KeyboardEvent): void;
  /** The focus is on `focused`: an item says, through its description, how to carry it. */
  describe(focused: HTMLElement | null): void;
  /** What a reset puts away beyond the listeners: the descriptions, the live region. */
  release(): void;
}

/**
 * One document-level `pointerdown` delegate and one `keydown` and `focusin` pair, installed lazily by the lowering that
 * needs them however many ask, and a seam that puts them all away (a test's, and a hot reload's).
 */
export class CarryController {
  private readonly delegate: ReturnType<typeof pointerDownDelegate>;
  private keyboardInstalled = false;
  private readonly onFocus = (): void => this.rules.describe(document.activeElement as HTMLElement | null);

  /** The keyboard carry under way, which a reset puts back. */
  carrying: KeyboardCarry | null = null;

  constructor(private readonly rules: CarryControllerRules) {
    this.delegate = pointerDownDelegate(rules.onPointerDown);
  }

  /** The guards of the clicks a pointer carry swallows, which a reset lets go of. */
  get guards(): ClickGuards {
    return this.delegate.guards;
  }

  install(): void {
    this.delegate.install();
    if (this.keyboardInstalled || typeof document === 'undefined') return;
    this.keyboardInstalled = true;
    document.addEventListener('keydown', this.rules.onKeyDown);
    document.addEventListener('focusin', this.onFocus);
    // A person can stand on an item the server drew before the page's code runs: that focus came before the listener.
    afterWrite(this.onFocus);
  }

  reset(): void {
    this.delegate.reset();
    if (typeof document === 'undefined') return;
    this.keyboardInstalled = false;
    document.removeEventListener('keydown', this.rules.onKeyDown);
    document.removeEventListener('focusin', this.onFocus);
    cancelAfterWrite(this.onFocus);
    this.carrying?.cancel();
    this.rules.release();
  }

  /** Whether a keydown cannot start a keyboard carry: one is under way, it is not a bare Space, or it came to a field. */
  refuses(ev: KeyboardEvent): boolean {
    if (this.carrying || ev.key !== ' ' || ev.ctrlKey || ev.metaKey || ev.altKey || ev.shiftKey) return true;
    return Boolean((ev.target as Element | null)?.closest?.(FIELD));
  }
}

/**
 * The description a focused item reads its keys from: one hidden element, made on the first use, which the control's
 * `aria-describedby` names once.
 */
export class Instructions {
  private element: HTMLElement | null = null;

  constructor(private readonly id: string) {}

  /**
   * The focused control is described by `said`, in its holder's words, and the region its steps are said through is in
   * the page: a reader follows only a region it already knows, so one that came with its first words said none (#2841).
   */
  describe(focused: HTMLElement, said: string): void {
    regionFor(focused);
    if (said === '') return;
    if (!this.element || !this.element.isConnected) {
      this.element = document.createElement('div');
      this.element.id = this.id;
      this.element.hidden = true;
      document.body.appendChild(this.element);
    }
    this.element.textContent = said;
    const described = (focused.getAttribute('aria-describedby') ?? '').split(' ').filter(Boolean);
    if (!described.includes(this.id)) focused.setAttribute('aria-describedby', [...described, this.id].join(' '));
  }

  remove(): void {
    this.element?.remove();
    this.element = null;
  }
}

// ---- The pointer's carry -----------------------------------------------------------------------------------------------

/** A point on the screen. */
export interface Pointer {
  x: number;
  y: number;
}

/** Where a carried item would land: the element that holds the place, and what the drop there means. */
export interface Landing<Drop> {
  holder: HTMLElement;
  drop: Drop;
}

/** What may take a carried item: a list's or a zone's element, found by `mark`, whose value is its group. It is one of the
 * source's group, or with no group the source alone, and never one marked `<mark>-off`. */
export interface Takers {
  readonly mark: string;
  readonly source: HTMLElement;
  readonly group: string;
}

/** What may take an item picked up from `source`, read once, as it is pressed: an app that moves the item while it is
 * carried may draw something else where its list stood, and in the same element. */
export function takersOf(source: HTMLElement, mark: string): Takers {
  return { mark, source, group: source.getAttribute(mark) ?? '' };
}

/**
 * The holder under the pointer that takes the item `carried`, or null.
 *
 * What takes a drop is what a press there would reach (#2834), as Flutter finds a `DragTarget` on the path of its hit
 * test. Going down from the topmost element, the holders around it are asked, the innermost first; and once an element
 * that draws or answers is met, nothing behind it is asked. So what stands over a holder keeps the drop from it, what
 * the holder itself holds does not, and a layout's box that paints nothing lets the drop through, and is no part of the
 * holder it lies in either: the empty end of a fixed header is what lies behind it. A layer over the page,
 * an open anchored panel, a dialog or a toast, stands over what it is declared in, though its element lies inside it
 * (#2321). The scrim that closes a panel is there to hear a press outside it, and the item was picked up already: one that
 * paints nothing lets the drop through, so what a panel lists is carried out of it onto the page. Photon asks the same of a
 * frame's paint (`PhotonHost.HolderUnder`).
 */
export function holderUnder(
  pointer: Pointer,
  takers: Takers,
  carried: HTMLElement,
): HTMLElement | null {
  if (typeof document.elementsFromPoint !== 'function') return null;
  for (const element of document.elementsFromPoint(pointer.x, pointer.y)) {
    // Dimmed where it stood, the item stands over nothing; and a holder inside it would put it inside itself.
    if (carried.contains(element) || !isThere(element)) continue;
    const taker = takerAround(element, takers);
    if (taker) return taker;
    if (covers(element) || element.getAttribute('data-eq-listener') === 'opaque') return null;
  }
  return null;
}

/** Whether `holder` may take the item. */
function takes(holder: Element, { mark, source, group }: Takers): boolean {
  return !holder.hasAttribute(`${mark}-off`) && (group === '' ? holder === source : holder.getAttribute(mark) === group);
}

/** The innermost holder around `element`, in the layer it is drawn in, that may take the item. */
function takerAround(element: Element, takers: Takers): HTMLElement | null {
  const holder = `[${takers.mark}]`;
  const layer = element.closest(LAYERS);
  for (let at = element.closest(holder); at; at = at.parentElement?.closest(holder) ?? null) {
    if (layer && !layer.contains(at)) return null;
    if (takes(at, takers)) return at as HTMLElement;
  }
  return null;
}

/** On the document while a pointer carries an item. A column or a box that paints nothing disclaims the pointer, so the page
 * behind it is pressed, and a zone written on one was found nowhere but over what it holds: the theme's stylesheet gives the
 * holders the pointer while this is there (`ThemeStylesheet`), which the carry has captured, and puts every tooltip away. */
const CARRYING = 'data-eq-carrying';

/** What stands over the page from inside the element it is declared in: an anchored panel, its scrim, an overlay. */
const LAYERS = '.eq-anchor-panel, .eq-anchor-scrim, .eq-overlay';

/** What hears the pointer, and what takes an item or files, whatever it paints. */
const HEARS = '[data-eq-listener], [data-eq-zone], [data-eq-sort], [data-eq-drop]';

/** Whether `element` is anything where the pointer is. A browser finds a box that paints nothing and holds something too,
 * wherever it holds nothing (#3004), and Photon has no such box under a point (`PhotonHost.TargetsAt`). */
function isThere(element: Element): boolean {
  return element.matches(HEARS) || isSolid(element);
}

/** What lies under the pointer in the layer the person sees there, from the topmost: behind a header drawn over it included,
 * and behind a dialog not. What the carried item holds is aside. */
function seenUnder(pointer: Pointer, carried: HTMLElement): Element[] {
  const under = (document.elementsFromPoint?.(pointer.x, pointer.y) ?? []).filter(
    (element) => !carried.contains(element) && isThere(element),
  );
  const layer = under.find(covers)?.closest(LAYERS) ?? null;
  return under.filter((element) => element.closest(LAYERS) === layer);
}

/** The holder that may take the item where `seen` lies, whatever covers it there: a header drawn over a week, or a button
 * over a board's column. A drop does not reach it, and its scroller is the one the item is held at the edge of. */
function takerBehind(seen: Element[], takers: Takers): HTMLElement | null {
  for (const element of seen) {
    const taker = takerAround(element, takers);
    if (taker) return taker;
  }
  return null;
}

/** The topmost scroller of `seen` that is or holds what may take the item, where none lies at the pointer: one of notes beside
 * a board does not. None where the item's `own` scroller is inside the one found, since the page around a list is near its
 * edge wherever the list is. */
function scrollerUnder(
  seen: Element[],
  takers: Takers,
  own: HTMLElement | null,
): HTMLElement | null {
  const holds = (element: Element): boolean =>
    [element, ...Array.from(element.querySelectorAll(`[${takers.mark}]`))].some((at) => takes(at, takers));
  const found = seen.find((element) => scrolls(element) && holds(element));
  return found && !(own && own !== found && found.contains(own)) ? (found as HTMLElement) : null;
}

/** Whether a carried item is stopped by `element` itself: it draws or answers, and is not only there to close a panel. */
function covers(element: Element): boolean {
  return !element.matches('.eq-anchor-scrim') && isSolid(element);
}

/** Captures the pointer on `copy`. One that ended already, whose release is on its way, is not there to be held. */
function hold(copy: HTMLElement, pointerId: number): void {
  try {
    copy.setPointerCapture?.(pointerId);
  } catch {
    // The release puts the item down.
  }
}

/** What a pointer carry asks of the module that gives it its meaning. */
export interface PointerCarryRules<Drop> {
  /** What may take the item, and the element it was picked up from. */
  takers: Takers;
  /** The mark every item carries, its id as the value, and the one it carries while it is dimmed. */
  itemMark: string;
  liftedMark: string;
  /** The marks a copy of the item drops, so nothing in it is a holder or an item of its own. */
  marks: readonly string[];
  /** One carry, one look. */
  look: SortableTheme;
  /** Where the item would land with the pointer there, offered to the holder's guard; null where it lands nowhere. */
  place(pointer: Pointer): Landing<Drop> | null;
  same(a: Drop, b: Drop): boolean;
  /** Tells the holder the item hovers it at `drop`, or hovers it no longer (null). */
  hover(holder: HTMLElement, drop: Drop | null): void;
  /** Tells the holder the item was dropped on it. */
  dropped(holder: HTMLElement, drop: Drop): void;
}

/**
 * An item carried by a pointer, from the press that picked it up: a copy follows the pointer and the item is dimmed in
 * place, the place under the pointer is asked for and reported while it changes, the scroller under it scrolls near
 * its edge, and on release the holder it lands in is told. Escape puts the item back. The pointer's lifecycle is the
 * gesture core's (`pointer-gesture.ts`).
 */
export function carryByPointer<Drop>(
  down: PointerEvent,
  item: HTMLElement,
  rules: PointerCarryRules<Drop>,
  guards: ClickGuards,
): void {
  const host = document;
  let copy: HTMLElement | null = null;
  let landing: Landing<Drop> | null = null;
  let pointer: Pointer = { x: down.clientX, y: down.clientY };
  let frame = 0;
  let movedAt = performance.now();
  // Nothing leans where the person asked for less motion: the frame's answer (#499).
  const leans = !reducedMotion();
  const scrollers = new Map<HTMLElement, HTMLElement | null>();

  /** Where the item would land under the pointer, and reported when it moves. */
  const place = (): void => {
    const next = rules.place(pointer);
    if (landing && (!next || next.holder !== landing.holder)) rules.hover(landing.holder, null);
    if (next && (!landing || landing.holder !== next.holder || !rules.same(landing.drop, next.drop)))
      rules.hover(next.holder, next.drop);
    landing = next;
  };

  // The scroller under the pointer scrolls near its edge, and the place follows what it brings in.
  const scroll = (): void => {
    frame = requestAnimationFrame(scroll);
    // A pointer that stopped lets the copy stand up again.
    if (copy && leans && performance.now() - movedAt > SortPlacement$tiltRestMs) copy.style.setProperty('rotate', '0deg');
    // It is the one around the list or the zone the pointer is over, under a header drawn at the edge included. Past the edge
    // of every one, it is one that holds such a list; and past the edge of the one the item came from, that list's own.
    const seen = landing ? [] : seenUnder(pointer, item);
    const over = landing?.holder ?? takerBehind(seen, rules.takers);
    const own = scrollerAround(rules.takers.source);
    const scrolled = over
      ? scrollNear(scrollerAround(over))
      : scrollNear(scrollerUnder(seen, rules.takers, own)) || scrollNear(own);
    if (scrolled) place();
  };

  const scrollerAround = (holder: HTMLElement): HTMLElement | null => {
    if (!scrollers.has(holder)) scrollers.set(holder, scrollerOf(holder));
    return scrollers.get(holder) ?? null;
  };

  /** Scrolls `scroller` where the pointer is near its edge, and answers whether it is. */
  const scrollNear = (scroller: HTMLElement | null): boolean => {
    if (!scroller) return false;
    const box = scroller.getBoundingClientRect();
    const downward = SortPlacement$edgeScroll(pointer.y, box.top, box.bottom);
    const across = SortPlacement$edgeScroll(pointer.x, box.left, box.right);
    if (downward === 0 && across === 0) return false;
    scroller.scrollBy(across, downward);
    return true;
  };

  const escape = (ev: KeyboardEvent): void => {
    if (ev.key !== 'Escape') return;
    // The carry's alone: a dialog's or a find bar's Escape around the holder must not answer it too.
    ev.preventDefault();
    ev.stopImmediatePropagation();
    gesture.cancel();
  };

  // The keys are the carry's while the item is carried: an app's chord sits them out.
  let releaseShortcuts = (): void => undefined;
  let undim = (): void => undefined;

  const end = (): void => {
    cancelAnimationFrame(frame);
    host.removeEventListener('keydown', escape, true);
    host.documentElement.removeAttribute(CARRYING);
    releaseShortcuts();
    copy?.remove();
    copy = null;
    undim();
    undim = () => undefined;
    if (landing) rules.hover(landing.holder, null);
  };

  const gesture = followPointer(
    down,
    {
      element: item,
      arms:
        down.pointerType === 'touch'
          ? undefined
          : (ev) => Math.hypot(ev.clientX - down.clientX, ev.clientY - down.clientY) > SortPlacement$pickUpTravel,
      holdMs: down.pointerType === 'touch' ? SortPlacement$holdMs : undefined,
      armed: () => {
        copy = lift(item, rules.look, rules.marks);
        // The copy holds the pointer while it is carried, though no pointer finds it: over a frame the page heard no move
        // and no release, and what the pointer passes over would take its hover, and the look of it. A finger's is the
        // browser's to hold, on what it pressed.
        if (down.pointerType !== 'touch') hold(copy, down.pointerId);
        undim = keepDimmed(item, rules.itemMark, rules.liftedMark, rules.look);
        releaseShortcuts = holdShortcuts();
        host.addEventListener('keydown', escape, true);
        host.documentElement.setAttribute(CARRYING, '');
        frame = requestAnimationFrame(scroll);
        place();
      },
      move: (ev) => {
        const now = performance.now();
        if (copy) {
          copy.style.transform = `translate(${ev.clientX - down.clientX}px, ${ev.clientY - down.clientY}px)`;
          if (leans) {
            const angle = SortPlacement$tilt(
              ev.clientX - pointer.x,
              now - movedAt,
              rules.look.maxLean ?? SortPlacement$tiltMax,
            );
            if (angle !== null) copy.style.setProperty('rotate', `${angle}deg`);
          }
        }
        pointer = { x: ev.clientX, y: ev.clientY };
        movedAt = now;
        place();
      },
      release: () => {
        const landed = landing;
        end();
        landing = null;
        if (landed) rules.dropped(landed.holder, landed.drop);
      },
      cancel: () => {
        end();
        landing = null;
      },
    },
    guards,
  );
}

// ---- The keyboard's carry ----------------------------------------------------------------------------------------------

/** What a keyboard carry asks of the module that gives it its meaning. */
export interface KeyboardCarryRules {
  /** Puts the item's dimming back, which ending the carry does. */
  undim(): void;
  /** Tells the holder the item hovers it no more. */
  leave(): void;
  /** A key that moves the item (the arrows, which swap where the holder reads right to left): whether it was one. */
  step(ev: KeyboardEvent): boolean;
  /** Space or Enter: the item lands where it stands. The carry ends first (`carry.end()`), then the app is told. */
  drop(carry: KeyboardCarry): void;
  /** Says that the item is put back. */
  putBack(): void;
}

/**
 * An item carried by the keyboard, picked up by a Space: the arrows move it (what that means is the rules'), Space or
 * Enter drops it, Escape, Tab or a press puts it back. The keys and the press are caught before the page's own, and the
 * carry holds an app's chords off while it lasts.
 */
export class KeyboardCarry {
  // The release of the Space that picked the item up, or dropped it, presses nothing.
  private readonly space = holdSpaceRelease(document);
  // The keys are the carry's while the item is carried: an app's chord sits them out.
  private readonly releaseShortcuts = holdShortcuts();

  private readonly onKey = (ev: KeyboardEvent): void => {
    switch (ev.key) {
      case ' ':
      case 'Enter':
        if (ev.key === ' ') this.space.pressed();
        this.rules.drop(this);
        break;
      case 'Escape':
        this.cancel();
        break;
      case 'Tab':
        // The focus is leaving: the item goes back, and Tab goes on.
        this.cancel();
        return;
      default:
        if (!this.rules.step(ev)) return;
    }
    ev.preventDefault();
    ev.stopImmediatePropagation();
  };

  private readonly onPress = (): void => this.cancel();

  constructor(
    private readonly controller: CarryController,
    private readonly rules: KeyboardCarryRules,
  ) {
    controller.carrying = this;
    document.addEventListener('keydown', this.onKey, true);
    document.addEventListener('pointerdown', this.onPress, true);
  }

  end(): void {
    this.releaseShortcuts();
    this.space.end();
    document.removeEventListener('keydown', this.onKey, true);
    document.removeEventListener('pointerdown', this.onPress, true);
    this.rules.undim();
    this.rules.leave();
    this.controller.carrying = null;
  }

  cancel(): void {
    this.end();
    this.rules.putBack();
  }
}

/**
 * The app builds the item where it went, perhaps as a new element: the keyboard follows it there. The item is the one
 * marked `mark` with its id, and the first control inside it, or itself, takes the focus. It does so after the write
 * the move asked for, as a focus node's request is applied after the write that follows it (#1829, #2392): read
 * before it, the document still held the element the write replaces.
 *
 * `kept` is a carry the app builds again while the item is carried, or after it is put back (#2123): at every place
 * a zone reports, an app may build the item anew, as a week that draws where the item would land does, and the
 * focus fell to the page with the element that held it. Kept, the item takes the focus back only when the focus is
 * on nothing, and the view stays where it is: a key that ends the carry and moves on (Tab) moves from the item, and
 * a press that ends it keeps what it pressed.
 */
export function followItem(mark: string, id: string, kept = false): void {
  const follow = (): void => {
    // A render asked for and not yet written: the item is followed once it is.
    if (renderPending()) {
      scheduleRenderFlush(follow);
      return;
    }
    afterWrite(() => {
      const active = document.activeElement;
      if (kept && active !== null && active !== document.body && active !== document.documentElement) return;
      const moved = Array.from(document.querySelectorAll<HTMLElement>(`[${mark}]`)).find(
        (element) => element.getAttribute(mark) === id,
      );
      const focusable = moved?.matches('[tabindex], button, a, input, select, textarea')
        ? moved
        : moved?.querySelector<HTMLElement>('[tabindex], button, a, input, select, textarea');
      focusable?.focus({ preventScroll: kept });
    });
  };
  queueMicrotask(follow);
}
