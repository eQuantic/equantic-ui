/**
 * A Hero's flights in the browser (#1561). WHICH Heroes fly and WHERE each one is at a frame's time is the transpiled C#
 * Photon follows too (`HeroFlights`, `HeroFlight`), and this module is what the browser alone knows: which Heroes a write
 * takes away and brings, their boxes, and how a flight is drawn over the page.
 *
 * A commit is read on both sides of its write. Before it (`before-write.ts`), the boxes of the Heroes the page still
 * shows, of the tags the pass brought alone, so a page that swaps no Hero reads no geometry. After it
 * (`after-write.ts`), the Heroes that left, the outgoing page of a navigation included, which is taken down once the next
 * one is written, and the boxes of those that arrived. Hydration adopts the server's page and starts nothing, since
 * nothing left.
 *
 * What flies is a picture in a layer of its own over everything the page has. The arriving element keeps its place, its
 * semantics and its input, and is held transparent by an animation of its own, which no render of the page writes over
 * and no transition of the element answers.
 */

import type { HeroNode } from './nodes';
import { inheritedBy, pictureOf, wear } from '../dom/picture';
import { reducedMotion } from '../utils/reduced-motion';
import { afterWrite } from './after-write';
import { beforeEachWrite } from './before-write';
import type { Element as Position } from './components/Element';
import type { HeroFlight } from './components/HeroFlight';
import { HeroFlights } from './components/HeroFlights';
import { HeroSide } from './components/HeroSide';
import type { FrameTick } from './devices/frame-ticker';
import type { Hero } from './hero-node';
import { DISPOSABLE, type NodeState } from './node-states';
import { frameTicker } from './page-ticker';
import type { MotionSpec } from './primitive-values';
import { type AppTheme, Rect } from './value-types';

/** The attribute the runtime finds a Hero's element by: the id of its position, or of each when one Hero holds another. */
export const HERO_MARK = 'data-eq-hero';

const NOWHERE = new Rect(0, 0, 0, 0);

/** The Heroes the page shows, as the last write left them. */
const shown = new Set<HeroState>();
/** The Heroes lowered since then, at a position the page did not show. */
const arriving = new Set<HeroState>();
/** The Heroes that left since then. */
const left = new Set<HeroState>();

/**
 * What the position of a Hero keeps between renders: the node, the motion a flight to it takes where it stands, and the
 * box it had before the last write that brought its tag. Disposed when its position leaves the tree (`node-states.ts`).
 */
export class HeroState implements NodeState {
  static readonly $interfaces = DISPOSABLE;

  node!: HeroNode;
  within: HeroState[] = [];
  private motion!: MotionSpec;
  private id = '';
  private box: Rect = NOWHERE;
  private drawn: HTMLElement | null = null;

  /** Takes a lowering of the node, and answers the mark its element is found by. */
  take(node: HeroNode, position: Position, theme: AppTheme): string {
    this.node = node;
    this.id = String(position.id);
    this.within = heroesAround(position);
    this.motion = (node.motion as MotionSpec | null) ?? theme.motionRoles.flight;
    left.delete(this);
    if (!shown.has(this)) arriving.add(this);
    return this.id;
  }

  /**
   * The element the Hero is drawn by, or null when the page shows none. Asked on every frame of a flight, so the one it
   * answered last is answered again while it still is the Hero's, and `page` spares a commit a search per Hero.
   */
  element(page?: ReadonlyMap<string, HTMLElement>): HTMLElement | null {
    if (page) this.drawn = page.get(this.id) ?? null;
    else if (!this.drawn?.isConnected || !marksOf(this.drawn).includes(this.id))
      this.drawn = document.querySelector<HTMLElement>(`[${HERO_MARK}~="${this.id}"]`);
    return this.drawn;
  }

  /** Keeps the box the Hero is drawn at, which the write about to come takes away. */
  measure(page: ReadonlyMap<string, HTMLElement>): void {
    this.box = boxOf(this.element(page));
  }

  side(box: Rect = this.box): HeroSide {
    return new HeroSide(this.node as unknown as Hero, this, box, this.motion, this.within);
  }

  dispose(): void {
    if (arriving.delete(this)) return;
    shown.delete(this);
    left.add(this);
    // The page a navigation leaves is taken down after the next one is written, when no pass is ending.
    afterWrite(commit);
  }
}

/** The ids of the Heroes `element` is drawn for: two, when a Hero's child is another. */
function marksOf(element: Element): string[] {
  return (element.getAttribute(HERO_MARK) ?? '').split(' ');
}

/** The element of each Hero on the page, by its id: one search for a commit, however many Heroes the page has. */
function heroesOnThePage(): ReadonlyMap<string, HTMLElement> {
  const found = new Map<string, HTMLElement>();
  for (const element of document.querySelectorAll<HTMLElement>(`[${HERO_MARK}]`))
    for (const id of marksOf(element)) found.set(id, element);
  return found;
}

/** The states of the Heroes `position` is inside, the nearest first. */
function heroesAround(position: Position): HeroState[] {
  const around: HeroState[] = [];
  for (let at = position.parent; at; at = at.parent) {
    const state = (at as { state?: unknown }).state;
    if (state instanceof HeroState) around.push(state);
  }
  return around;
}

/** The box `element` is drawn in, in the window: its own, or the one around what it holds when it draws none. */
function boxOf(element: Element | null): Rect {
  if (element === null) return NOWHERE;
  const own = element.getBoundingClientRect();
  if (own.width > 0 || own.height > 0) return new Rect(own.left, own.top, own.width, own.height);
  if (getComputedStyle(element).display !== 'contents') return NOWHERE;
  const inner = Array.from(element.children, boxOf).filter((box) => !box.isEmpty);
  if (inner.length === 0) return NOWHERE;
  return Rect.fromLTRB(
    Math.min(...inner.map((box) => box.left)),
    Math.min(...inner.map((box) => box.top)),
    Math.max(...inner.map((box) => box.right)),
    Math.max(...inner.map((box) => box.bottom)),
  );
}

// ---- the commit -----------------------------------------------------------------------------------

const flights = new HeroFlights();
const views = new Map<HeroFlight, FlightView>();
let subscription: { dispose(): void } | null = null;

/** Before a write: the boxes of the Heroes on the page whose tag the pass brought again. */
function readBefore(): void {
  if (arriving.size === 0) return;
  afterWrite(commit);
  const brought = new Set(Array.from(arriving, (state) => state.node.tag));
  const again = [...shown, ...left].filter((state) => brought.has(state.node.tag));
  if (again.length === 0) return;
  const page = heroesOnThePage();
  for (const state of again) state.measure(page);
}

/** After a write: what left and what arrived, and the flights between them. */
function commit(): void {
  if (arriving.size === 0 && left.size === 0) return;
  // A Hero of a page that was put away without being taken down left with its element.
  const page = heroesOnThePage();
  const departed = [...left, ...Array.from(shown).filter((state) => state.element(page) === null)];
  const gone = new Set(departed.map((state) => state.node.tag));
  const arrived = Array.from(arriving).filter((state) => state.element(page) !== null);
  const ticker = frameTicker();
  const now = ticker.now();
  const decided = flights.commit(
    departed.map((state) => state.side()),
    arrived
      .filter((state) => gone.has(state.node.tag))
      .map((state) => state.side(boxOf(state.element()))),
    reducedMotion(),
    now,
  );
  for (const state of departed) shown.delete(state);
  for (const state of arrived) shown.add(state);
  arriving.clear();
  left.clear();
  for (const flight of decided.ended) close(flight);
  for (const flight of decided.started) {
    const view = new FlightView(flight);
    views.set(flight, view);
    view.draw(now);
  }
  if (views.size > 0) subscription ??= ticker.onFrame(frame);
  else rest();
}

/** A frame of the flights: those that are over land, and the rest are drawn where they are. */
function frame(tick: FrameTick): void {
  for (const landed of flights.advance(reducedMotion(), tick.timeMs)) close(landed);
  for (const view of views.values()) view.draw(tick.timeMs);
  if (views.size === 0) rest();
}

function close(flight: HeroFlight): void {
  views.get(flight)?.close();
  views.delete(flight);
}

/** No flight is left: the frames stop and the layer leaves the page. */
function rest(): void {
  subscription?.dispose();
  subscription = null;
  layer?.remove();
  layer = null;
}

beforeEachWrite(readBefore);

// ---- what a flight draws --------------------------------------------------------------------------

/** One flight on the page: the arriving element held transparent, and its picture in flight over everything. */
class FlightView {
  private readonly to: HeroState;
  private shuttle: Shuttle | null;
  private held: { element: Element; animation: Animation } | null = null;
  /** The arriving Hero's box as it was last seen: one the page hides on the way is flown to where it was. */
  private destination: Rect;

  constructor(private readonly flight: HeroFlight) {
    this.to = flight.to.position as HeroState;
    this.destination = flight.to.box;
    const element = this.to.element();
    this.shuttle = flight.fades || element === null ? null : new Shuttle(element, flight.to.box);
  }

  draw(now: number): void {
    const element = this.to.element();
    const box = boxOf(element);
    if (!box.isEmpty) this.destination = box;
    this.hold(element, this.flight.opacityAt(now));
    if (this.flight.fades) this.land();
    this.shuttle?.place(this.flight.boxAt(this.destination, now));
  }

  /** The flight is over, or its Hero left: the element is drawn as the page draws it, and nothing else is. */
  close(): void {
    this.held?.animation.cancel();
    this.held = null;
    this.land();
  }

  private land(): void {
    this.shuttle?.remove();
    this.shuttle = null;
  }

  /**
   * Holds the arriving element at `opacity` of its own, as an animation stopped on its way to it. A style written on the
   * element would be lost to a render that writes the element's own, and a transition of its would answer it.
   */
  private hold(element: Element | null, opacity: number): void {
    if (element !== this.held?.element) {
      this.held?.animation.cancel();
      this.held =
        element === null || typeof element.animate !== 'function'
          ? null
          : { element, animation: heldAnimation(element) };
    }
    if (this.held) this.held.animation.currentTime = opacity * HOLD_MS;
  }
}

/** How long the holding animation says it lasts: only where it is stopped matters. */
const HOLD_MS = 1000;

/** An animation of `element` from transparent to its own opacity, which stands still until it is told where to be. */
function heldAnimation(element: Element): Animation {
  const animation = element.animate([{ opacity: 0, offset: 0 }], {
    duration: HOLD_MS,
    fill: 'both',
  });
  animation.pause();
  return animation;
}

/** The default shuttle: the arriving element's picture, scaled the same both ways to cover the box in flight, and
 * clipped to it. */
class Shuttle {
  private readonly root = document.createElement('div');
  private readonly picture = document.createElement('div');

  constructor(
    element: HTMLElement,
    private readonly natural: Rect,
  ) {
    Object.assign(this.root.style, {
      position: 'absolute',
      left: '0',
      top: '0',
      overflow: 'hidden',
      contain: 'strict',
    });
    Object.assign(this.picture.style, {
      position: 'absolute',
      left: '0',
      top: '0',
      width: `${natural.width}px`,
      height: `${natural.height}px`,
      transformOrigin: '0 0',
    });
    wear(this.picture, inheritedBy(element));
    const copy = pictureOf(element);
    // Its place gave the element its size, and the copy stands in another.
    Object.assign(copy.style, {
      boxSizing: 'border-box',
      width: '100%',
      height: '100%',
      margin: '0',
      position: 'static',
    });
    this.picture.appendChild(copy);
    this.root.appendChild(this.picture);
    layerOf(element.ownerDocument).appendChild(this.root);
  }

  place(box: Rect): void {
    const scale = Math.max(box.width / this.natural.width, box.height / this.natural.height);
    const x = (box.width - this.natural.width * scale) / 2;
    const y = (box.height - this.natural.height * scale) / 2;
    Object.assign(this.root.style, {
      width: `${box.width}px`,
      height: `${box.height}px`,
      transform: `translate(${box.x}px, ${box.y}px)`,
    });
    this.picture.style.transform = `translate(${x}px, ${y}px) scale(${scale})`;
  }

  remove(): void {
    this.root.remove();
  }
}

// ---- the layer ------------------------------------------------------------------------------------

let layer: HTMLElement | null = null;

/**
 * The layer flights are drawn in, over everything the page has: the last thing shown in the browser's top layer, where
 * there is one, so a dialog the browser itself raised is under it too. It takes no pointer and no focus, and a screen
 * reader hears none of it.
 */
function layerOf(host: Document): HTMLElement {
  if (layer?.isConnected) return layer;
  const made = host.createElement('div');
  made.setAttribute('aria-hidden', 'true');
  made.setAttribute('inert', '');
  made.setAttribute('popover', 'manual');
  Object.assign(made.style, {
    position: 'fixed',
    inset: '0',
    width: 'auto',
    height: 'auto',
    margin: '0',
    padding: '0',
    border: '0',
    background: 'none',
    overflow: 'hidden',
    pointerEvents: 'none',
    zIndex: '2147483000',
  });
  host.body.appendChild(made);
  if (typeof made.showPopover === 'function') made.showPopover();
  else made.removeAttribute('popover');
  layer = made;
  return made;
}
