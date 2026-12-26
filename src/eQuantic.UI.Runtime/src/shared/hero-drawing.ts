/**
 * What a Hero's flight draws in the browser (#1561): a PICTURE of each Hero's element, the SHUTTLE that flies over the page
 * and the PLACEHOLDER that stands at the arriving Hero's place. `heroes.ts` says when each is drawn and in which box.
 *
 * None of it is the page's: what an app's builder answers is a tree apart (`tree-apart.ts`), which takes no pointer and no
 * focus, and which a screen reader hears none of.
 */

import {
  cutsOnlyInFlow,
  shapeAround,
  shapeOnScreen,
  sizeOf,
  transformOf,
  UNMOVED,
} from '../dom/laid-out';
import { pictureOf, settle } from '../dom/picture';
import { inheritedBeside, inheritedBy, wear, type Inherited } from '../dom/section-values';
import { keepOnTop, LAYER } from '../dom/top-layer';
import { reportComponentFailure } from './component-boundary';
import { HeroPlaceholder } from './components/HeroPlaceholder';
import { HeroShuttle } from './components/HeroShuttle';
import { HeroPicture } from './hero-node';
import type { LoweringContext } from './lowering/registry';
import type { HeroNode, VisualNodeValue } from './nodes';
import { TreeApart } from './tree-apart';
import { type Rect, Size } from './value-types';

/** The attribute the runtime finds a drawn `HeroPicture` by: the id of the picture it draws. */
export const PICTURE_MARK = 'data-eq-hero-picture';

/** What the page draws over itself from inside a Hero, a panel with its scrim or a dialog: no part of the Hero, as on Photon. */
const APART = `${LAYER}, .eq-anchor-panel, .eq-anchor-scrim`;

/** What a Hero's element looked like at one moment, for a flight to draw wherever it wants it. */
export class Picture {
  private static taken = 0;

  readonly id = String(++Picture.taken);
  /** What an app's builder is handed: a node that draws this. */
  readonly node: HeroPicture = new HeroPicture(this);
  readonly inherited: Inherited;
  /** The size it was laid out at, which is the box's where nothing scales or turns it. */
  readonly size: Size;
  private readonly drawn: HTMLElement;
  /** What it is scaled and turned by on the screen, its own transform included. */
  private readonly shape: DOMMatrixReadOnly | null;
  private readonly moved: boolean;
  /** Whether what is placed inside it is placed in its box, which clips it too. */
  private readonly holds: boolean;

  /** @param box Where `element` is on the screen. */
  constructor(
    element: HTMLElement,
    readonly box: Rect,
  ) {
    const laid = sizeOf(element);
    this.shape = laid.width > 0 && laid.height > 0 ? shapeOnScreen(element) : null;
    this.size = this.shape ? laid : new Size(box.width, box.height);
    this.moved = transformOf(element) !== null;
    this.holds = this.moved || getComputedStyle(element).position !== 'static';
    this.drawn = pictureOf(element);
    for (const apart of this.drawn.querySelectorAll(APART)) apart.remove();
    this.inherited = inheritedBy(element);
  }

  /**
   * A copy to stand in a room of the box's size: laid out at the size the element had, its transforms applied once and
   * about its middle, which is the box's. An animation of its own that moves it would move it from there again.
   */
  copy(): HTMLElement {
    const copy = pictureOf(this.drawn);
    const { box, size, shape } = this;
    // Its place gave the element its size, and the copy stands in another.
    Object.assign(copy.style, {
      boxSizing: 'border-box',
      width: '100%',
      height: '100%',
      margin: '0',
      position: this.holds ? 'relative' : 'static',
      inset: 'auto',
    });
    if (this.moved) Object.assign(copy.style, UNMOVED, { animation: 'none', transition: 'none' });
    if (shape)
      Object.assign(copy.style, {
        position: 'absolute',
        left: `${(box.width - size.width) / 2}px`,
        top: `${(box.height - size.height) / 2}px`,
        width: `${size.width}px`,
        height: `${size.height}px`,
        transform: `matrix(${shape.a}, ${shape.b}, ${shape.c}, ${shape.d}, 0, 0)`,
        transformOrigin: '50% 50%',
      });
    return copy;
  }
}

/** A picture in a room: scaled the same both ways to cover it, in its middle, and clipped to it. */
class Cover {
  readonly element = document.createElement('div');
  private readonly scaled = document.createElement('div');
  private readonly copy: HTMLElement;

  constructor(private readonly picture: Picture) {
    Object.assign(this.element.style, {
      position: 'relative',
      width: '100%',
      height: '100%',
      overflow: 'hidden',
      contain: 'strict',
    });
    Object.assign(this.scaled.style, {
      position: 'absolute',
      left: '0',
      top: '0',
      width: `${picture.box.width}px`,
      height: `${picture.box.height}px`,
      transformOrigin: '0 0',
    });
    wear(this.scaled, picture.inherited);
    this.copy = picture.copy();
    this.scaled.appendChild(this.copy);
    this.element.appendChild(this.scaled);
  }

  showIn(room: HTMLElement): void {
    room.appendChild(this.element);
    settle(this.copy);
  }

  fit(width: number, height: number): void {
    const { box } = this.picture;
    const scale = Math.max(width / box.width, height / box.height);
    const x = (width - box.width * scale) / 2;
    const y = (height - box.height * scale) / 2;
    this.scaled.style.transform = `translate(${x}px, ${y}px) scale(${scale})`;
  }
}

/** A room of the flight's own: what is in it is drawn, and is nothing else to anybody. */
function room(): HTMLElement {
  const made = document.createElement('div');
  made.setAttribute('aria-hidden', 'true');
  made.setAttribute('inert', '');
  Object.assign(made.style, {
    position: 'absolute',
    left: '0',
    top: '0',
    margin: '0',
    pointerEvents: 'none',
  });
  return made;
}

/** Puts what flies in the box it has now. False for a box with nothing in it, which a curve that overshoots passes
 * through on its way to a small one: nothing is drawn there. */
function flyIn(made: HTMLElement, box: Rect): boolean {
  made.style.opacity = box.isEmpty ? '0' : '';
  if (box.isEmpty) return false;
  putAt(made, box.x, box.y, box);
  return true;
}

function putAt(made: HTMLElement, x: number, y: number, size: Size | Rect): void {
  Object.assign(made.style, {
    width: `${size.width}px`,
    height: `${size.height}px`,
    transform: `translate(${x}px, ${y}px)`,
  });
}

/** What an app's builder answered, laid out in a room of its own, with each picture in it drawn where the answer puts it. */
class Answer {
  readonly room = room();
  private readonly tree: TreeApart;
  private readonly covers = new WeakMap<Element, Cover>();
  private gone = false;

  /** @param hero The arriving Hero's element, in whose place the answer is drawn: under what is around it, and under
   * nothing its child sets for itself. */
  constructor(
    private readonly pictures: readonly Picture[],
    hero: Element,
    context: LoweringContext,
  ) {
    wear(this.room, inheritedBeside(hero));
    // One cell, which what the builder answers fills as it would fill a parent that states both its sizes.
    Object.assign(this.room.style, {
      display: 'grid',
      gridTemplate: 'minmax(0, 1fr) / minmax(0, 1fr)',
    });
    this.tree = new TreeApart(this.room, context, 'hero');
  }

  get isStale(): boolean {
    return this.tree.isStale;
  }

  /** Draws `answered` with the pictures in it, before the browser paints. What was built for a room the drawing gave it,
   * a `LayoutBuilder`'s child, is in the same frame. A component that asks again after that waits for the next one. */
  draw(answered: VisualNodeValue): void {
    this.tree.draw(answered);
    queueMicrotask(() => {
      if (this.gone) return;
      if (this.isStale) this.tree.draw(answered);
      // The layouts of the app's own are placed in the microtasks that follow the write.
      queueMicrotask(() => this.fit());
    });
  }

  /** Draws each picture over the room the answer gave it: every room is read before any is written. */
  fit(): void {
    if (this.gone) return;
    const holders = Array.from(this.room.querySelectorAll<HTMLElement>(`[${PICTURE_MARK}]`));
    for (const holder of holders) {
      const picture = this.pictures.find((taken) => taken.id === holder.getAttribute(PICTURE_MARK));
      if (!picture || this.covers.get(holder)?.element.dataset.picture === picture.id) continue;
      const cover = new Cover(picture);
      cover.element.dataset.picture = picture.id;
      holder.replaceChildren();
      cover.showIn(holder);
      this.covers.set(holder, cover);
    }
    const sizes = holders.map((holder) => {
      // The room it was laid out at, which no transform the answer put around it changes.
      const { width, height } = getComputedStyle(holder);
      return [Number.parseFloat(width) || 0, Number.parseFloat(height) || 0] as const;
    });
    holders.forEach((holder, index) => this.covers.get(holder)?.fit(...sizes[index]));
  }

  dispose(): void {
    this.gone = true;
    this.tree.dispose();
    this.room.remove();
  }
}

// ---- what flies -----------------------------------------------------------------------------------

export interface Shuttle {
  /** Draws the frame: the box in flight, and how far the flight is. */
  draw(box: Rect, progress: number): void;
  dispose(): void;
}

/** What a flight with no builder draws: the arriving Hero's picture. */
class PictureShuttle implements Shuttle {
  private readonly room = room();
  private readonly cover: Cover;

  constructor(picture: Picture) {
    this.cover = new Cover(picture);
    layer().appendChild(this.room);
    this.cover.showIn(this.room);
  }

  draw(box: Rect): void {
    if (flyIn(this.room, box)) this.cover.fit(box.width, box.height);
  }

  dispose(): void {
    this.room.remove();
  }
}

/** What a builder answers for each frame, in the box in flight. */
class BuiltShuttle implements Shuttle {
  private readonly answer: Answer;
  private last: {
    progress: number;
    width: number;
    height: number;
    answered: VisualNodeValue;
  } | null = null;

  constructor(
    private readonly builder: (shuttle: HeroShuttle) => VisualNodeValue,
    private readonly from: Picture,
    private readonly to: Picture,
    hero: Element,
    context: LoweringContext,
  ) {
    this.answer = new Answer([from, to], hero, context);
    layer().appendChild(this.answer.room);
  }

  draw(box: Rect, progress: number): void {
    if (!flyIn(this.answer.room, box)) return;
    const { width, height } = box;
    // Asked once for one frame of the flight. What it answered is drawn again when a component in it asks for that.
    if (
      this.last?.progress !== progress ||
      this.last.width !== width ||
      this.last.height !== height
    ) {
      const shuttle = new HeroShuttle(
        progress,
        new Size(width, height),
        this.from.node,
        this.to.node,
      );
      this.last = { progress, width, height, answered: this.builder(shuttle) };
    } else if (!this.answer.isStale) return;
    this.answer.draw(this.last.answered);
  }

  dispose(): void {
    this.answer.dispose();
  }
}

/** What flies to `to`, the picture of `hero`: what that Hero's builder answers, else what the one that left's does, else
 * the picture. */
export function shuttleOf(
  builder: ((shuttle: HeroShuttle) => VisualNodeValue) | null,
  from: Picture,
  to: Picture,
  hero: Element,
  context: LoweringContext,
): Shuttle {
  return builder
    ? new Contained(new BuiltShuttle(builder, from, to, hero, context), to)
    : new PictureShuttle(to);
}

/** A builder that throws costs its own drawing, as a component that does costs its own subtree: the picture flies on. */
class Contained implements Shuttle {
  constructor(
    private flying: Shuttle,
    private readonly to: Picture,
  ) {}

  draw(box: Rect, progress: number): void {
    try {
      this.flying.draw(box, progress);
    } catch (error) {
      reportComponentFailure('Hero', error);
      this.flying.dispose();
      this.flying = new PictureShuttle(this.to);
      this.flying.draw(box, progress);
    }
  }

  dispose(): void {
    this.flying.dispose();
  }
}

// ---- what stands at the Hero's place --------------------------------------------------------------

/**
 * What the arriving Hero's `placeholder` answered, drawn over the Hero's element while the flight lasts. It stands beside
 * the element on the page, so what the page draws over the Hero is drawn over it too, and it is a drawing alone: the
 * element under it keeps its state, its semantics and its input.
 *
 * The page's writer knows its children by where they stand among their siblings, so the drawing steps out of the page
 * before a write and is back before the browser paints (`stepOut`, then the next `draw`).
 *
 * A scroller or a box that clips cuts it as it cuts the Hero: the one that would not is the one it is placed against for
 * as long as it stands there, and a write finds that one as the page left it.
 */
export class Placeholder {
  private readonly answer: Answer;
  private x = 0;
  private y = 0;
  private cuts: HTMLElement | null = null;

  private constructor(node: HeroNode, picture: Picture, hero: Element, context: LoweringContext) {
    this.answer = new Answer([picture], hero, context);
    this.answered = node.placeholder!(new HeroPlaceholder(picture.size, picture.node));
  }

  private readonly answered: VisualNodeValue;
  private built = false;

  /** The placeholder of `node`, which `hero` is the element of, or null for one that has none, or whose builder threw. */
  static of(
    node: HeroNode,
    picture: Picture,
    hero: Element,
    context: LoweringContext,
  ): Placeholder | null {
    if (!node.placeholder) return null;
    try {
      return new Placeholder(node, picture, hero, context);
    } catch (error) {
      reportComponentFailure('Hero', error);
      return null;
    }
  }

  /**
   * Draws it over `drawn`, which is at `box` in the window, beside `element`, the Hero's, on the page. It stands where the
   * element was laid out, at the size it was, in the boxes that scale and turn both: a transform of the element's own is
   * the element's.
   */
  draw(element: Element, drawn: Element, box: Rect): void {
    const { room: stands } = this.answer;
    if (element.nextSibling !== stands) {
      element.after(stands);
      stands.style.zIndex = getComputedStyle(drawn).zIndex;
    }
    const cuts = cutsOnlyInFlow(element);
    if (cuts) {
      this.release();
      cuts.style.position = 'relative';
      this.cuts = cuts;
    }
    const laid = sizeOf(drawn);
    const size = shapeOnScreen(drawn) && laid.width > 0 && laid.height > 0 ? laid : box;
    putAt(stands, this.x, this.y, size);
    // How far its middle is from the element's, in the space both are laid out in.
    const at = stands.getBoundingClientRect();
    const away = {
      x: box.x - at.x + (box.width - at.width) / 2,
      y: box.y - at.y + (box.height - at.height) / 2,
    };
    const { x, y } = shapeAround(drawn)?.inverse().transformPoint(away) ?? away;
    const own = transformOf(drawn);
    this.x += x - (own?.e ?? 0);
    this.y += y - (own?.f ?? 0);
    putAt(stands, this.x, this.y, size);
    if (this.built && !this.answer.isStale) this.answer.fit();
    else this.answer.draw(this.answered);
    this.built = true;
  }

  stepOut(): void {
    this.answer.room.remove();
    this.release();
  }

  dispose(): void {
    this.answer.dispose();
    this.release();
  }

  private release(): void {
    this.cuts?.style.removeProperty('position');
    this.cuts = null;
  }
}

// ---- the layer ------------------------------------------------------------------------------------

let shown: HTMLElement | null = null;

/**
 * The layer flights are drawn in, over everything the page has: it stays the last thing shown in the browser's top layer,
 * where there is one, so a panel or a dialog that opens while something flies is under it too. It takes no pointer and no
 * focus, and a screen reader hears none of it.
 */
function layer(): HTMLElement {
  if (shown?.isConnected) return shown;
  const made = document.createElement('div');
  made.setAttribute('aria-hidden', 'true');
  made.setAttribute('inert', '');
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
  document.body.appendChild(made);
  keepOnTop(made);
  shown = made;
  return made;
}

/** No flight is left: the layer leaves the page. */
export function takeLayerDown(): void {
  shown?.remove();
  shown = null;
}
