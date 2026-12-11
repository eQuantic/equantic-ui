/**
 * The web half of the C# `DropZone` and `DragItem` (#2117): an item carried over an area and dropped wherever in it
 * the person lets go, a scheduler's event moved to another time and another day.
 *
 * The pointer's lifecycle is the gesture core's (`pointer-gesture.ts`), and the copy, its look, the edge scroll and the
 * one live region are the sortable controller's (`sortable.ts`): this module only says what a carry over a zone MEANS.
 * A mouse picks an item up past a few pixels, so a press that does not travel still presses it; a finger after holding
 * it still, so a swipe still scrolls. A copy of the item follows the pointer and the item is dimmed in place. Over a
 * zone of the same group the place is the item's top-start corner where the pointer carries it, measured from the
 * zone's top and reading start and snapped to its steps (`ZonePlacement.place`), offered to the zone's guard, and
 * reported while it changes; on release the zone it lands in reports the drop. Escape puts it back.
 *
 * The keyboard carries an item too: Space picks it up, the arrows move it by its zone's steps and, on an axis without
 * one or past the zone's edge, to the nearest zone of its group that way (`ZonePlacement.neighbour`); Enter or Space
 * drops it, Escape, Tab or a press puts it back. Every step is said in the words of the zone the item was picked up
 * from, the place in the app's words (the zone's `Describes`) or by the zone's label.
 *
 * A place is measured in the zone's own box, which moves with any scroller around it: the scroller goes around the
 * zone, never inside it. What is horizontal reads in the READING order where the zone sits, read when the pointer or the
 * key arrives: the place's x is measured from the zone's right edge under `rtl`, and the arrows across swap. The copy's
 * position, its lean and the edge scroll stay physical: they follow the finger on the screen.
 *
 * The zones and the items are found by the marks the lowering writes (`data-eq-zone*`), and every report is a custom
 * event on the zone's element, which the lowering turns into the C# callback. The controller never applies a drop: the
 * place is the app's, and the next build shows where the item went.
 */
import { SortPlacement$edgeScroll } from '../shared/components/SortPlacement$edgeScroll';
import { SortPlacement$holdMs } from '../shared/components/SortPlacement$holdMs';
import { SortPlacement$pickUpTravel } from '../shared/components/SortPlacement$pickUpTravel';
import { SortPlacement$tilt } from '../shared/components/SortPlacement$tilt';
import { SortPlacement$tiltMax } from '../shared/components/SortPlacement$tiltMax';
import { SortPlacement$tiltRestMs } from '../shared/components/SortPlacement$tiltRestMs';
import { SortWords$fill } from '../shared/components/SortWords$fill';
import { ZonePlacement$keyStep } from '../shared/components/ZonePlacement$keyStep';
import { ZonePlacement$neighbour } from '../shared/components/ZonePlacement$neighbour';
import { ZonePlacement$place } from '../shared/components/ZonePlacement$place';
import { Point, Rect, Size, ZoneAnnouncements, ZoneDrop } from '../shared/value-types';
import { followPointer, pointerDownDelegate } from './pointer-gesture';
import { readsRightToLeft } from './reading-direction';
import { holdShortcuts } from './shortcuts';
import {
  announce,
  FIELD,
  holdSpaceRelease,
  keepDimmed,
  lift,
  lookOf,
  prefersReducedMotion,
  scrollerOf,
} from './sortable';

const delegate = pointerDownDelegate(onPointerDown);
let keyboardInstalled = false;

/** The marks a copy of an item drops, so nothing in it is a zone or an item of its own. */
const MARKS = ['data-eq-zone', 'data-eq-zone-item'] as const;
const LIFTED = 'data-eq-zone-lifted';

export function installDropZoneController(): void {
  delegate.install();
  if (keyboardInstalled || typeof document === 'undefined') return;
  keyboardInstalled = true;
  document.addEventListener('keydown', onKeyDown);
  document.addEventListener('focusin', describe);
}

export function resetDropZoneController(): void {
  delegate.reset();
  if (typeof document === 'undefined') return;
  keyboardInstalled = false;
  document.removeEventListener('keydown', onKeyDown);
  document.removeEventListener('focusin', describe);
  carrying?.cancel();
  instructions?.remove();
  instructions = null;
}

/** The zone an item belongs to: the nearest one ABOVE it. */
function zoneOf(element: Element): HTMLElement | null {
  return (element.parentElement?.closest('[data-eq-zone]') as HTMLElement | null) ?? null;
}

/** A zone's steps, across and down; 0 on an axis without one. */
function stepOf(zone: HTMLElement): Size {
  const read = (name: string): number => {
    const value = Number(zone.getAttribute(name) ?? '0');
    return Number.isFinite(value) && value > 0 ? value : 0;
  };
  return new Size(read('data-eq-zone-step-x'), read('data-eq-zone-step-y'));
}

/** The drop an item's top-start corner at (`left`, `top`) on the screen means in a zone, the pointer at (`x`, `y`):
 * each measured from the zone's top and reading start, the corner snapped to the zone's steps and kept inside it. */
function dropIn(
  zone: HTMLElement,
  id: string,
  from: string,
  size: Size,
  left: number,
  top: number,
  x: number,
  y: number,
): ZoneDrop {
  const box = zone.getBoundingClientRect();
  const rtl = readsRightToLeft(zone);
  // Under rtl the reading start is the zone's right edge, and an item's start is its own right edge.
  const start = rtl ? box.right - (left + size.width) : left - box.left;
  const position = ZonePlacement$place(
    start,
    top - box.top,
    size,
    new Size(box.width, box.height),
    stepOf(zone),
  );
  const pointer = new Point(rtl ? box.right - x : x - box.left, y - box.top);
  return new ZoneDrop(id, from, zone.getAttribute('data-eq-zone-id') ?? '', position, { pointer });
}

/** The zone's guard, asked through its element: the lowering answers in the event's detail. */
function accepts(zone: HTMLElement, drop: ZoneDrop): boolean {
  const question = { drop, accepted: true };
  zone.dispatchEvent(new CustomEvent('eq-zone-accepts', { detail: question }));
  return question.accepted;
}

function report(zone: HTMLElement, drop: ZoneDrop | null): void {
  zone.dispatchEvent(new CustomEvent('eq-zone-hovered', { detail: drop }));
}

function same(a: ZoneDrop, b: ZoneDrop): boolean {
  return a.to === b.to && a.position.x === b.position.x && a.position.y === b.position.y;
}

/**
 * The zone under a point that takes the item: one of its group, or, with no group, its own zone alone, as
 * `DropZone.Group` promises; never a zone inside the carried item, which would put it inside itself.
 */
function zoneUnder(
  x: number,
  y: number,
  group: string,
  source: HTMLElement,
  carried: HTMLElement,
): HTMLElement | null {
  if (typeof document.elementsFromPoint !== 'function') return null;
  for (const element of document.elementsFromPoint(x, y)) {
    const zone = element.closest('[data-eq-zone]') as HTMLElement | null;
    if (!zone || zone.hasAttribute('data-eq-zone-off') || carried.contains(zone)) continue;
    if (group === '' ? zone === source : zone.getAttribute('data-eq-zone') === group) return zone;
  }
  return null;
}

function onPointerDown(down: PointerEvent): void {
  if (down.pointerType === 'mouse' && down.button !== 0) return;
  const target = down.target as Element | null;
  const item = target?.closest?.('[data-eq-zone-item]') as HTMLElement | null;
  if (!item || item.hasAttribute('data-eq-zone-item-off') || target?.closest(FIELD)) return;
  const source = zoneOf(item);
  if (!source || source.hasAttribute('data-eq-zone-off')) return;

  const group = source.getAttribute('data-eq-zone') ?? '';
  const id = item.getAttribute('data-eq-zone-item') ?? '';
  const from = source.getAttribute('data-eq-zone-id') ?? '';
  const host = document;
  // Where the press took hold of the item, which its corner keeps from the pointer however far it is carried.
  const box = item.getBoundingClientRect();
  const size = new Size(box.width, box.height);
  const grab = { x: down.clientX - box.left, y: down.clientY - box.top };
  let copy: HTMLElement | null = null;
  let landing: { zone: HTMLElement; drop: ZoneDrop } | null = null;
  let pointer = { x: down.clientX, y: down.clientY };
  let frame = 0;
  let movedAt = performance.now();
  const leans = !prefersReducedMotion();
  // One carry, one look: the theme's, the look a sortable's carried item has.
  const look = lookOf(source);

  // The guard is asked once per place, not once per move: a place is its zone and its snapped corner.
  let asked: { zone: HTMLElement; drop: ZoneDrop; accepted: boolean } | null = null;
  const scrollers = new Map<HTMLElement, HTMLElement | null>();

  /** Where the item would land under the pointer, offered to the zone's guard, and reported when it moves. */
  const place = (): void => {
    const zone = zoneUnder(pointer.x, pointer.y, group, source, item);
    let next: { zone: HTMLElement; drop: ZoneDrop } | null = null;
    if (zone) {
      const drop = dropIn(
        zone,
        id,
        from,
        size,
        pointer.x - grab.x,
        pointer.y - grab.y,
        pointer.x,
        pointer.y,
      );
      if (!(asked && asked.zone === zone && same(asked.drop, drop)))
        asked = { zone, drop, accepted: accepts(zone, drop) };
      // The pointer moves within a place without asking again, and the place carries where it is now.
      next = asked.accepted ? { zone, drop } : null;
    }
    if (landing && (!next || next.zone !== landing.zone)) report(landing.zone, null);
    if (next && (!landing || landing.zone !== next.zone || !same(landing.drop, next.drop)))
      report(next.zone, next.drop);
    landing = next;
  };

  // The scroller under the pointer scrolls near its edge, and the place follows what it brings in.
  const scroll = (): void => {
    frame = requestAnimationFrame(scroll);
    // A pointer that stopped lets the copy stand up again.
    if (copy && leans && performance.now() - movedAt > SortPlacement$tiltRestMs)
      copy.style.setProperty('rotate', '0deg');
    const over = landing ? landing.zone : source;
    if (!scrollers.has(over)) scrollers.set(over, scrollerOf(over));
    const scroller = scrollers.get(over) ?? null;
    if (!scroller) return;
    const edges = scroller.getBoundingClientRect();
    const downward = SortPlacement$edgeScroll(pointer.y, edges.top, edges.bottom);
    const across = SortPlacement$edgeScroll(pointer.x, edges.left, edges.right);
    if (downward === 0 && across === 0) return;
    scroller.scrollBy(across, downward);
    place();
  };

  const escape = (ev: KeyboardEvent): void => {
    if (ev.key !== 'Escape') return;
    // The carry's alone: a dialog's Escape around the zone must not answer it too.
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
    releaseShortcuts();
    copy?.remove();
    copy = null;
    undim();
    undim = () => undefined;
    if (landing) report(landing.zone, null);
  };

  const gesture = followPointer(
    down,
    {
      element: item,
      arms:
        down.pointerType === 'touch'
          ? undefined
          : (ev) =>
              Math.hypot(ev.clientX - down.clientX, ev.clientY - down.clientY) >
              SortPlacement$pickUpTravel,
      holdMs: down.pointerType === 'touch' ? SortPlacement$holdMs : undefined,
      armed: () => {
        copy = lift(item, look, MARKS);
        undim = keepDimmed(item, 'data-eq-zone-item', LIFTED, look);
        releaseShortcuts = holdShortcuts();
        host.addEventListener('keydown', escape, true);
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
              look.maxLean ?? SortPlacement$tiltMax,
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
        if (landed)
          landed.zone.dispatchEvent(new CustomEvent('eq-zone-dropped', { detail: landed.drop }));
      },
      cancel: () => {
        end();
        landing = null;
      },
    },
    delegate.guards,
  );
}

// ---- The keyboard -------------------------------------------------------------------------------------------------

/** The words a zone was given, built back from its element, or null for a zone given none. */
function wordsOf(zone: HTMLElement | null): ZoneAnnouncements | null {
  const say = (step: string): string | null =>
    zone?.getAttribute(`data-eq-zone-say-${step}`) ?? null;
  const pickedUp = say('picked-up');
  if (pickedUp === null) return null;
  return new ZoneAnnouncements(
    say('instructions') ?? '',
    pickedUp,
    say('moved') ?? '',
    say('refused') ?? '',
    say('dropped') ?? '',
    say('put-back') ?? '',
  );
}

let instructions: HTMLElement | null = null;

/** The focused item says how to carry it: its description names the keys, in its zone's words. */
function describe(ev: FocusEvent): void {
  const focused = ev.target as HTMLElement | null;
  const item = focused?.closest?.('[data-eq-zone-item]');
  if (!focused || !item || item.hasAttribute('data-eq-zone-item-off') || focused.closest(FIELD)) return;
  // An item of a zone that is off takes no carry, so it names no keys.
  const source = zoneOf(item);
  if (!source || source.hasAttribute('data-eq-zone-off')) return;
  const said = wordsOf(source)?.instructions ?? '';
  if (said === '') return;
  if (!instructions || !instructions.isConnected) {
    instructions = document.createElement('div');
    instructions.id = 'eq-zone-instructions';
    instructions.hidden = true;
    document.body.appendChild(instructions);
  }
  instructions.textContent = said;
  const described = (focused.getAttribute('aria-describedby') ?? '').split(' ').filter(Boolean);
  if (!described.includes(instructions.id))
    focused.setAttribute('aria-describedby', [...described, instructions.id].join(' '));
}

/** What a reader hears an item called: the name it was given for the steps, its own accessible name, or its words. */
function nameOf(item: HTMLElement): string {
  const named =
    item.getAttribute('data-eq-zone-name') ??
    item.getAttribute('aria-label') ??
    item.querySelector('[aria-label]')?.getAttribute('aria-label');
  return (named ?? item.textContent ?? '').replace(/\s+/g, ' ').trim();
}

/** A place in the app's words, asked through the zone's element, or the zone's label when it describes none. */
function placeWords(zone: HTMLElement, drop: ZoneDrop): string {
  const question = { drop, said: '' };
  zone.dispatchEvent(new CustomEvent('eq-zone-describes', { detail: question }));
  if (question.said) return question.said;
  return zone.getAttribute('data-eq-zone-label') ?? zone.getAttribute('data-eq-zone-id') ?? '';
}

/** The zones an item may be carried to: its group's, in document order, or its own zone alone. */
function zonesFor(group: string, source: HTMLElement, carried: HTMLElement): HTMLElement[] {
  if (group === '') return [source];
  return Array.from(document.querySelectorAll<HTMLElement>('[data-eq-zone]')).filter(
    (zone) =>
      zone.getAttribute('data-eq-zone') === group &&
      !zone.hasAttribute('data-eq-zone-off') &&
      !carried.contains(zone),
  );
}

/** An item carried by the keyboard, and the way to put it back. */
let carrying: { cancel(): void } | null = null;

function onKeyDown(ev: KeyboardEvent): void {
  if (carrying || ev.key !== ' ' || ev.ctrlKey || ev.metaKey || ev.altKey || ev.shiftKey) return;
  const target = ev.target as Element | null;
  if (target?.closest?.(FIELD)) return;
  const item = target?.closest?.('[data-eq-zone-item]') as HTMLElement | null;
  if (!item || item.hasAttribute('data-eq-zone-item-off')) return;
  const source = zoneOf(item);
  if (!source || source.hasAttribute('data-eq-zone-off')) return;
  // Space is the carry's here, not the button's: the press it would make on its release is held off too.
  ev.preventDefault();
  ev.stopImmediatePropagation();
  carryByKeyboard(item, source);
}

/** The most places a key passes over looking for one the zones accept, so a zone that refuses all ends the search. */
const MOST_REFUSED = 500;

function carryByKeyboard(item: HTMLElement, source: HTMLElement): void {
  const host = document;
  const id = item.getAttribute('data-eq-zone-item') ?? '';
  const from = source.getAttribute('data-eq-zone-id') ?? '';
  const group = source.getAttribute('data-eq-zone') ?? '';
  const name = nameOf(item);
  // One carry, one voice: every step is said in the words of the zone the item was picked up from.
  const words = wordsOf(source);
  const say = (text: string | undefined, place: string): string =>
    words && text ? SortWords$fill(text, [name, place]) : '';
  const box = item.getBoundingClientRect();
  const size = new Size(box.width, box.height);

  /** The drop the item's corner at (`x`, `y`) in a zone's coordinates means, snapped and kept inside, the pointer at
   * its centre. */
  const dropAt = (zone: HTMLElement, x: number, y: number): ZoneDrop => {
    const edges = zone.getBoundingClientRect();
    const position = ZonePlacement$place(
      x,
      y,
      size,
      new Size(edges.width, edges.height),
      stepOf(zone),
    );
    const pointer = new Point(position.x + size.width / 2, position.y + size.height / 2);
    return new ZoneDrop(id, from, zone.getAttribute('data-eq-zone-id') ?? '', position, {
      pointer,
    });
  };

  // Where the item stands now, in its zone's coordinates: its own place, which no guard is asked about.
  const edges = source.getBoundingClientRect();
  let zone = source;
  let drop = dropAt(
    source,
    readsRightToLeft(source) ? edges.right - box.right : box.left - edges.left,
    box.top - edges.top,
  );

  // The keyboard's carry dims the item as a carried one looks, and draws no copy.
  const undim = keepDimmed(item, 'data-eq-zone-item', LIFTED, lookOf(source));
  report(zone, drop);
  announce(say(words?.pickedUp, placeWords(zone, drop)));

  /** The next place one key takes the item to from `at` in `within`: a step along the axis inside the zone, or the
   * nearest zone of the group that way, the corner kept where it stands and snapped there. Null when there is none. */
  const next = (
    within: HTMLElement,
    at: ZoneDrop,
    across: number,
    down: number,
  ): [HTMLElement, ZoneDrop] | null => {
    const bounds = within.getBoundingClientRect();
    const step = stepOf(within);
    const moved =
      across !== 0
        ? ZonePlacement$keyStep(at.position.x, across, bounds.width, size.width, step.width)
        : ZonePlacement$keyStep(at.position.y, down, bounds.height, size.height, step.height);
    if (moved !== null)
      return [
        within,
        across !== 0 ? dropAt(within, moved, at.position.y) : dropAt(within, at.position.x, moved),
      ];
    const zones = zonesFor(group, source, item);
    // Each box measured from the reading start, so that across is toward the reading end where the zones read.
    const rtl = readsRightToLeft(within);
    const boxes = zones.map((each) => {
      const b = each.getBoundingClientRect();
      return new Rect(rtl ? -b.right : b.left, b.top, b.width, b.height);
    });
    const index = ZonePlacement$neighbour(boxes, zones.indexOf(within), across, down);
    if (index < 0) return null;
    return [zones[index], dropAt(zones[index], at.position.x, at.position.y)];
  };

  /** One key's move: the first place that way the zones accept, passing over the ones they refuse, as a pointer passes
   * over a closed day. With none accepted, the item stays and the first refused place is said. */
  const move = (across: number, down: number): void => {
    let refused: [HTMLElement, ZoneDrop] | null = null;
    let at: [HTMLElement, ZoneDrop] = [zone, drop];
    for (let tries = 0; tries < MOST_REFUSED; tries++) {
      const found = next(at[0], at[1], across, down);
      if (!found) break;
      if (accepts(found[0], found[1])) {
        if (found[0] !== zone) report(zone, null);
        zone = found[0];
        drop = found[1];
        report(zone, drop);
        announce(say(words?.moved, placeWords(zone, drop)));
        return;
      }
      refused ??= found;
      at = found;
    }
    if (refused) announce(say(words?.refused, placeWords(refused[0], refused[1])));
    // At an edge with nowhere to go, the reader hears where the item still stands.
    else announce(say(words?.moved, placeWords(zone, drop)));
  };

  // The release of the Space that picked the item up, or dropped it, presses nothing.
  const space = holdSpaceRelease(host);

  // The keys are the carry's while the item is carried: an app's chord sits them out.
  const releaseShortcuts = holdShortcuts();

  const end = (): void => {
    releaseShortcuts();
    space.end();
    host.removeEventListener('keydown', key, true);
    host.removeEventListener('pointerdown', cancel, true);
    undim();
    report(zone, null);
    carrying = null;
  };

  function cancel(): void {
    end();
    announce(say(words?.putBack, ''));
  }

  const land = (): void => {
    const landed = drop;
    const at = zone;
    const said = say(words?.dropped, placeWords(at, landed));
    end();
    at.dispatchEvent(new CustomEvent('eq-zone-dropped', { detail: landed }));
    announce(said);
    // The app builds the item where it went, perhaps as a new element: the keyboard follows it there.
    requestAnimationFrame(() =>
      requestAnimationFrame(() => {
        const moved = Array.from(
          document.querySelectorAll<HTMLElement>('[data-eq-zone-item]'),
        ).find((element) => element.getAttribute('data-eq-zone-item') === id);
        const focusable = moved?.matches('[tabindex], button, a, input, select, textarea')
          ? moved
          : moved?.querySelector<HTMLElement>('[tabindex], button, a, input, select, textarea');
        focusable?.focus({ preventScroll: false });
      }),
    );
  };

  function key(ev: KeyboardEvent): void {
    // The horizontal arrows are toward the reading end and toward its start, so they swap where the zone reads right
    // to left.
    const [toEnd, toStart] = readsRightToLeft(zone)
      ? ['ArrowLeft', 'ArrowRight']
      : ['ArrowRight', 'ArrowLeft'];
    switch (ev.key) {
      case 'ArrowDown':
        move(0, 1);
        break;
      case 'ArrowUp':
        move(0, -1);
        break;
      case toEnd:
        move(1, 0);
        break;
      case toStart:
        move(-1, 0);
        break;
      case ' ':
      case 'Enter':
        if (ev.key === ' ') space.pressed();
        land();
        break;
      case 'Escape':
        cancel();
        break;
      case 'Tab':
        // The focus is leaving: the item goes back, and Tab goes on.
        cancel();
        return;
      default:
        return;
    }
    ev.preventDefault();
    ev.stopImmediatePropagation();
  }

  carrying = { cancel };
  host.addEventListener('keydown', key, true);
  host.addEventListener('pointerdown', cancel, true);
}
