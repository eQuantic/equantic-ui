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
import { reducedMotion } from '../utils/reduced-motion';
import { afterWrite } from './after-write';
import { beforeEachWrite } from './before-write';
import type { Element as Position } from './components/Element';
import type { HeroFlight } from './components/HeroFlight';
import { HeroFlights } from './components/HeroFlights';
import { HeroSide } from './components/HeroSide';
import type { FrameTick } from './devices/frame-ticker';
import { Picture, Placeholder, type Shuttle, shuttleOf, takeLayerDown } from './hero-drawing';
import type { Hero } from './hero-node';
import type { LoweringContext } from './lowering/registry';
import { DISPOSABLE, type NodeState } from './node-states';
import { frameTicker } from './page-ticker';
import { getPhotonTheme } from './photon-context';
import type { MotionSpec } from './primitive-values';
import { Rect } from './value-types';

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
  /** What the Hero was lowered with, which what its builders answer is drawn under. */
  context!: LoweringContext;
  within: HeroState[] = [];
  private motion!: MotionSpec;
  private id = '';
  private box: Rect = NOWHERE;
  private drawn: HTMLElement | null = null;

  /** Takes a lowering of the node, and answers the mark its element is found by. */
  take(node: HeroNode, position: Position, context: LoweringContext): string {
    this.node = node;
    this.context = { ...context, frame: undefined };
    this.id = String(position.id);
    this.within = heroesAround(position);
    this.motion = (node.motion as MotionSpec | null) ?? (context.faces ?? getPhotonTheme()).motionRoles.flight;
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

  /** What the Hero looks like now, or null when the page shows none. */
  picture(box: Rect = this.box): Picture | null {
    return this.drawn === null || box.isEmpty ? null : new Picture(this.drawn, box);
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
/** What the Heroes a builder may draw looked like before the write that takes them away. */
const pictures = new Map<HeroState, Picture | null>();
let subscription: { dispose(): void } | null = null;

/** Before a write: the boxes of the Heroes on the page whose tag the pass brought again. */
function readBefore(): void {
  for (const view of views.values()) {
    if (view.stepOut()) afterWrite(stepBack);
  }
  if (arriving.size === 0) return;
  afterWrite(commit);
  const brought = new Set(Array.from(arriving, (state) => state.node.tag));
  const again = [...shown, ...left].filter((state) => brought.has(state.node.tag));
  if (again.length === 0) return;
  const page = heroesOnThePage();
  for (const state of again) state.measure(page);
  // Only a builder is handed the picture of the one that leaves.
  const drawnBy = new Set(Array.from(arriving).filter((state) => state.node.shuttle).map((state) => state.node.tag));
  for (const state of again)
    if (state.node.shuttle || drawnBy.has(state.node.tag)) pictures.set(state, state.picture());
}

/** After a write: what stands at the place of a Hero in flight is back where the page has it now. */
function stepBack(): void {
  const now = frameTicker().now();
  for (const view of views.values()) view.draw(now);
}

/** After a write: what left and what arrived, and the flights between them. */
function commit(): void {
  if (arriving.size === 0 && left.size === 0) return;
  // A Hero that is still in the tree and draws nothing any more left with its element.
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
  pictures.clear();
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
  takeLayerDown();
}

beforeEachWrite(readBefore);

// ---- what a flight draws --------------------------------------------------------------------------

/** One flight on the page: the arriving element held transparent, what flies over everything, and what stands at its place. */
class FlightView {
  private readonly to: HeroState;
  private shuttle: Shuttle | null = null;
  private placeholder: Placeholder | null = null;
  private held: { element: Element; animation: Animation } | null = null;
  /** The arriving Hero's box as it was last seen: one the page hides on the way is flown to where it was. */
  private destination: Rect;

  constructor(private readonly flight: HeroFlight) {
    this.to = flight.to.position as HeroState;
    this.destination = flight.to.box;
    const picture = flight.fades ? null : this.to.picture(flight.to.box);
    if (picture === null) return;
    const left = pictures.get(flight.from.position as HeroState) ?? picture;
    const builder = flight.shuttle as unknown as HeroNode['shuttle'];
    this.shuttle = shuttleOf(builder, left, picture, this.to.context);
    this.placeholder = Placeholder.of(this.to.node, picture, this.to.context);
  }

  draw(now: number): void {
    const element = this.to.element();
    const box = boxOf(element);
    if (!box.isEmpty) this.destination = box;
    this.hold(element, this.flight.opacityAt(now));
    if (this.flight.fades) this.land();
    this.shuttle?.draw(this.flight.boxAt(this.destination, now), this.flight.progressAt(now));
    if (element === null || box.isEmpty) this.stepOut();
    else this.placeholder?.draw(element, box);
  }

  /** Takes what stands at the Hero's place out of the page, where a write is about to come. False when nothing does. */
  stepOut(): boolean {
    this.placeholder?.stepOut();
    return this.placeholder !== null;
  }

  /** The flight is over, or its Hero left: the element is drawn as the page draws it, and nothing else is. */
  close(): void {
    this.held?.animation.cancel();
    this.held = null;
    this.land();
  }

  private land(): void {
    this.shuttle?.dispose();
    this.shuttle = null;
    this.placeholder?.dispose();
    this.placeholder = null;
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
