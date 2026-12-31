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
 * A screen can take more than one write to draw: what a `LayoutBuilder` answers comes in a write of its own, once the one
 * before gave it a room. Its commit is all of them, and is decided before the browser paints the first.
 *
 * What flies is a picture in a layer of its own over everything the page has. The arriving element keeps its place, its
 * semantics and its input, and is held transparent by an animation of its own, which no render of the page writes over
 * and no transition of the element answers.
 */

import type { HeroNode } from './nodes';
import { reducedMotion } from '../utils/reduced-motion';
import { afterWrite } from './after-write';
import { beforeEachWrite } from './before-write';
import { reportComponentFailure } from './component-boundary';
import type { BuildOwner } from './components/BuildOwner';
import type { Element as Position } from './components/Element';
import type { HeroFlight } from './components/HeroFlight';
import { HeroFlights } from './components/HeroFlights';
import { HeroSide } from './components/HeroSide';
import type { FrameTick } from './devices/frame-ticker';
import { Picture, Placeholder, type Shuttle, shuttleOf, takeLayerDown } from './hero-drawing';
import type { Hero } from './hero-node';
import { buildersWithNoRoom } from './layout-builders';
import type { LoweringContext } from './lowering/registry';
import type { LoweringPlace } from './lowering/walk';
import type { NodeState } from './node-states';
import { frameTicker } from './page-ticker';
import { sectionInEffect } from './photon-context';
import type { MotionSpec } from './primitive-values';
import { DISPOSABLE } from '../utils/protocols';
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
  /** Where the Hero was lowered, which what its builders answer is drawn in. */
  place!: LoweringPlace;
  within: HeroState[] = [];
  /** The owner of the tree it stands in. */
  owner!: BuildOwner;
  private motion!: MotionSpec;
  /** Whether it stands in a layer the page keeps closed, where it is on no screen though its element is on the page. */
  offstage = false;
  private id = '';
  private box: Rect = NOWHERE;
  private drawn: HTMLElement | null = null;

  /** Takes a lowering of the node, and answers the mark its element is found by. */
  take(node: HeroNode, position: Position, context: LoweringContext): string {
    this.node = node;
    this.place = { context: { ...context, frame: undefined }, section: sectionInEffect() };
    this.id = String(position.id);
    this.owner = position.owner;
    this.within = heroesAround(position);
    this.motion = (node.motion as MotionSpec | null) ?? this.place.section.theme.motionRoles.flight;
    this.offstage = context.offstage === true;
    if (this.offstage) this.leave();
    else {
      left.delete(this);
      if (!shown.has(this)) arriving.add(this);
    }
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
    return this.drawn === null || box.isEmpty ? null : new Picture(drawnIn(this.drawn), box);
  }

  side(box: Rect = this.box): HeroSide {
    return new HeroSide(this.node as unknown as Hero, this, box, this.motion, this.within);
  }

  dispose(): void {
    this.leave();
  }

  /** No screen shows the Hero any more. */
  private leave(): void {
    if (arriving.delete(this) || !shown.delete(this)) return;
    left.add(this);
    // The page a navigation leaves is taken down after the next one is written, when no pass is ending.
    afterWrite(written);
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

/** The elements `element` is drawn by: itself, or the ones it holds that draw a box when it draws none. */
function boxed(element: Element | null): HTMLElement[] {
  if (element === null) return [];
  const { width, height } = element.getBoundingClientRect();
  if (width > 0 || height > 0) return [element as HTMLElement];
  return getComputedStyle(element).display === 'contents'
    ? Array.from(element.children).flatMap(boxed)
    : [];
}

/** The one element `element` is drawn by, or itself when several draw it. */
function drawnIn(element: HTMLElement): HTMLElement {
  const drawn = boxed(element);
  return drawn.length === 1 ? drawn[0] : element;
}

/** The box `element` is drawn in, in the window: its own, or the one around what it holds when it draws none. */
function boxOf(element: Element | null): Rect {
  const inner = boxed(element)
    .map((drawn) => drawn.getBoundingClientRect())
    .map((box) => new Rect(box.left, box.top, box.width, box.height));
  if (inner.length < 2) return inner[0] ?? NOWHERE;
  return Rect.fromLTRB(
    Math.min(...inner.map((box) => box.left)),
    Math.min(...inner.map((box) => box.top)),
    Math.max(...inner.map((box) => box.right)),
    Math.max(...inner.map((box) => box.bottom)),
  );
}

// ---- the commit -----------------------------------------------------------------------------------

const flights = new HeroFlights(failed);
const views = new Map<HeroFlight, FlightView>();
/** The Heroes read for the commit to come. Its first write is the one that still finds the page the person sees. */
const read = new Set<HeroState>();
/** What the Heroes a builder may draw looked like before the write that takes them away. */
const pictures = new Map<HeroState, Picture | null>();
/** Whether the last write brought a layout builder that has still to draw. */
let unfinished = false;
/** The commit that waits for what such a builder draws. The next frame decides it as it stands, before it is painted. */
let waiting: { dispose(): void } | null = null;
let subscription: { dispose(): void } | null = null;

/** What an app writes for a flight threw: it costs that alone, as a component's throw costs its own subtree. */
function failed(error: unknown): void {
  reportComponentFailure('Hero', error);
}

/** Before a write: the boxes of the Heroes on the page whose tag the pass brought again. */
function readBefore(): void {
  for (const view of views.values()) {
    if (view.stepOut()) afterWrite(stepBack);
  }
  const builders = buildersWithNoRoom();
  unfinished = builders.length > 0;
  if (arriving.size === 0 && !unfinished && waiting === null) return;
  afterWrite(written);
  const brought = new Set(Array.from(arriving, (state) => state.node.tag));
  // Which tags a builder brings is not known yet, so every Hero this write may take away is read for it: the ones that
  // left the tree, and the ones of another page, which may be on its way out.
  const trees = new Set(builders.map((position) => position.owner));
  const mayMeetABuilders = (state: HeroState): boolean =>
    unfinished && (left.has(state) || !trees.has(state.owner));
  const again = [...shown, ...left].filter(
    (state) => !read.has(state) && (brought.has(state.node.tag) || mayMeetABuilders(state)),
  );
  if (again.length === 0) return;
  const page = heroesOnThePage();
  for (const state of again) {
    read.add(state);
    state.measure(page);
  }
  // Only a builder is handed the picture of the one that leaves.
  const drawnBy = new Set(
    Array.from(arriving)
      .filter((state) => state.node.shuttle)
      .map((state) => state.node.tag),
  );
  for (const state of again)
    if (state.node.shuttle || drawnBy.has(state.node.tag) || mayMeetABuilders(state))
      pictures.set(state, state.picture());
}

/** After a write: what stands at the place of a Hero in flight is back where the page has it now. */
function stepBack(): void {
  const now = frameTicker().now();
  for (const view of views.values()) view.draw(now);
}

/** After a write: its commit, unless a layout builder it brought has still to draw. */
function written(): void {
  if (!unfinished) commit();
  else if (arriving.size > 0 || left.size > 0) waiting ??= frameTicker().onFrame(commit);
}

/** What left and what arrived, and the flights between them. */
function commit(): void {
  waiting?.dispose();
  waiting = null;
  read.clear();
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
  for (const flight of decided.started) views.set(flight, new FlightView(flight));
  pictures.clear();
  if (views.size === 0) return rest();
  // The frames first: they are what lands a flight, and so what shows its Hero again.
  subscription ??= ticker.onFrame(frame);
  for (const flight of decided.started) views.get(flight)?.draw(now);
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
  private readonly arriving = new Held();
  /** The Hero that left, while a layer that closes still shows it: the page has it once, in flight. */
  private readonly leaving = new Held();
  /** The arriving Hero's box as it was last seen: one the page hides on the way is flown to where it was. */
  private destination: Rect;

  constructor(private readonly flight: HeroFlight) {
    this.to = flight.to.position as HeroState;
    this.destination = flight.to.box;
    const element = this.to.element();
    const picture = flight.fades ? null : this.to.picture(flight.to.box);
    if (picture === null || element === null) return;
    const from = flight.from.position as HeroState;
    // A layer that plays its exit shows the Hero it held until it is gone, and the page has it once, in flight.
    const leaving = from.element();
    if (leaving?.closest('[data-eq-exiting]')) hold(boxed(leaving));
    const builder = flight.shuttle as unknown as HeroNode['shuttle'];
    const { node, place } = this.to;
    this.shuttle = shuttleOf(builder, pictures.get(from) ?? picture, picture, element, place);
    this.placeholder = Placeholder.of(node, picture, element, place);
  }

  draw(now: number): void {
    const element = this.to.element();
    const box = boxOf(element);
    if (!box.isEmpty) this.destination = box;
    this.arriving.at(this.flight.opacityAt(now), boxed(element));
    const from = this.flight.from.position as HeroState;
    if (this.flight.fades) this.land();
    else if (from.offstage) this.leaving.at(0, boxed(from.element()));
    this.shuttle?.draw(this.flight.boxAt(this.destination, now), this.flight.progressAt(now));
    if (element === null || box.isEmpty) this.stepOut();
    else this.stand(element, box);
  }

  /** Draws what stands at the Hero's place. One that cannot be drawn is not there, and the flight goes on. */
  private stand(element: HTMLElement, box: Rect): void {
    try {
      this.placeholder?.draw(element, drawnIn(element), box);
    } catch (error) {
      failed(error);
      this.placeholder?.dispose();
      this.placeholder = null;
    }
  }

  /** Takes what stands at the Hero's place out of the page, where a write is about to come. False when nothing does. */
  stepOut(): boolean {
    this.placeholder?.stepOut();
    return this.placeholder !== null;
  }

  /** The flight is over, or its Hero left: the element is drawn as the page draws it, and nothing else is. */
  close(): void {
    this.arriving.release();
    this.land();
  }

  private land(): void {
    this.leaving.release();
    this.shuttle?.dispose();
    this.shuttle = null;
    this.placeholder?.dispose();
    this.placeholder = null;
  }
}

/**
 * Elements held at an opacity of their own, each by an animation stopped on its way to it. A style written on one would be
 * lost to a render that writes the element's own, and a transition of its would answer it. They are the ones that draw a
 * box: a wrapper that draws none has no opacity either.
 */
class Held {
  private elements: readonly Element[] = [];
  private animations: readonly Animation[] = [];

  at(opacity: number, elements: readonly Element[]): void {
    if (
      elements.length !== this.elements.length ||
      elements.some((held, index) => held !== this.elements[index])
    ) {
      this.release();
      this.elements = elements;
      this.animations = hold(elements);
    }
    for (const animation of this.animations) animation.currentTime = opacity * HOLD_MS;
  }

  release(): void {
    for (const animation of this.animations) animation.cancel();
    this.elements = this.animations = [];
  }
}

/** How long the holding animation says it lasts: only where it is stopped matters. */
const HOLD_MS = 1000;

/** Holds each element transparent, by an animation to its own opacity that stands still until it is told where to be. */
function hold(elements: readonly Element[]): readonly Animation[] {
  return elements
    .filter((element) => typeof element.animate === 'function')
    .map((element) => {
      const animation = element.animate([{ opacity: 0, offset: 0 }], {
        duration: HOLD_MS,
        fill: 'both',
      });
      animation.pause();
      return animation;
    });
}
