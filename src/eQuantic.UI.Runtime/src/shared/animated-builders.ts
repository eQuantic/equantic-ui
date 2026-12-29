/**
 * An `AnimatedBuilder`'s run in the browser (#1559): the position of the node keeps the node's `ValueAnimation`, the
 * transpiled C# that Photon follows too, and a frame of the ticker asks it for the value, builds the child for it,
 * lowers it and reconciles it under the node's own element. NO COMPONENT IS MARKED TO BUILD: the builder closes
 * over what the component above built, so a frame costs the builder's own subtree and nothing else, on the frame
 * that computed the value.
 *
 * A FRAME OWES THE PAGE WHAT A RENDER OF IT DOES (#2751), as a frame in Flutter goes through every phase whoever asked
 * for it. What stands around the builder keeps what it did to the subtree (`drawn-subtree.ts`), what the subtree
 * declares is settled once it is written (`settle-after-write.ts`), its chords replace the ones it had, and its
 * components mount and leave. When what stands around has to decide again, a field that appears beside its label, a
 * chord with no place in the list yet, a size that comes or goes in a `Flexible`'s share, the frame hands itself to the
 * page, which lowers what is above with the builder and builds nothing.
 *
 * The frames come only while there is something to draw: a run that moves, a value the page has not drawn yet,
 * or a run that owes its end. The ticker's loop stops with its last subscriber, and a page with no moving value
 * asks for no frame at all.
 *
 * The page's virtual tree is kept in step with the DOM this module writes: the wrapper the lowering made is the
 * node the page holds, and its child is replaced in place, so a render of the page after a frame diffs against
 * what is on screen.
 */

import type { HtmlNode } from '../core/types';
import { getRootServiceProvider } from '../core/service-provider';
import { getReconciler } from '../dom/reconciler';
import { commitShortcuts, partialCommitIsExact, type ShortcutDeclarer } from '../dom/shortcuts';
import { reportComponentFailure } from './component-boundary';
import type { Element as Position } from './components/Element';
import type { ValueAnimation } from './components/ValueAnimation';
import { WebFrameTicker, type FrameTick } from './devices/frame-ticker';
import { DrawnSubtree } from './drawn-subtree';
import { ElementFrame } from './element-frame';
import { declarerAmong, type LoweredRecord } from './lowered-records';
import type { LoweredAgain } from './lowering/walk';
import type { NodeState } from './node-states';
import { DISPOSABLE } from '../utils/protocols';
import type { AnimatedBuilderValue, VisualNodeValue } from './nodes';
import type { VisualNode } from './vocabulary';
import { settleAfterWrite } from './settle-after-write';
import { reducedMotion } from '../utils/reduced-motion';

/** The attribute the runtime finds a node's wrapper by: the id of its position. */
export const ANIMATED_BUILDER_MARK = 'data-eq-animated-builder';

/** Where the node was lowered, for its frames. */
export interface BuilderStand {
  /** What the walk keeps for the position. */
  readonly record: LoweredRecord;
  /** Lowers what the builder answered there, in the frame that holds its position. */
  readonly lower: (built: VisualNodeValue, frame: ElementFrame) => LoweredAgain;
  /** Has the page lower the builder with what stands above it, in this same frame. False when no page would. */
  readonly fromAbove: () => boolean;
  /** Whether the page was asked so, for this builder or one it stands in, and has not drawn since. */
  readonly awaitsPage: () => boolean;
}

/** What came of drawing a value: the builder drew it, the page is about to, or the builder is on no page. */
type Redraw = 'drawn' | 'handed' | 'nowhere';

/** What the builder last answered: for which node, at which value. */
interface Built {
  readonly node: AnimatedBuilderValue;
  readonly value: number;
  readonly child: VisualNodeValue;
}

/**
 * What the position of an animated builder keeps between renders and frames: its run, the wrapper the page
 * holds for it and what the page's render drew in it, and its subscription to the frame ticker while there is
 * something to draw. Disposed when its position leaves the tree (`node-states.ts`).
 */
export class AnimatedBuilderState implements NodeState {
  static readonly $interfaces = DISPOSABLE;

  private position: Position | null = null;
  private node: AnimatedBuilderValue | null = null;
  private animation: ValueAnimation | null = null;
  private wrapper: HtmlNode | null = null;
  private subtree: DrawnSubtree | null = null;
  private stand: BuilderStand | null = null;
  private built: Built | null = null;
  private subscription: { dispose(): void } | null = null;
  /** The value the child on the page was built for. */
  private drawn = Number.NaN;
  /** The run came to rest in what a render drew, and the next frame tells its end. */
  private tellsItsEnd = false;

  /**
   * Takes a build of the node at the clock's now: the first one starts the run, a later one hands it the node
   * (a new target starts from where the value is, the same one changes nothing). Answers the value to lower the
   * child at: the node's arrival value the first time, so the markup is the server's, and the run's value after.
   */
  take(node: AnimatedBuilderValue, position: Position): number {
    const now = frameTicker().now();
    const reduced = reducedMotion();
    this.position = position;
    this.node = node;
    if (this.animation === null) {
      this.animation = node.start(reduced, now);
      return node.arrivalValue;
    }
    node.update(this.animation, reduced, now);
    return this.animation.valueAt(now);
  }

  /** What the builder answers for `value`: the child it answered before when the node and the value are the same. */
  builtFor(node: AnimatedBuilderValue, value: number): VisualNodeValue {
    const last = this.built;
    if (last && last.node === node && last.value === value) return last.child;
    const child = node.builder(value);
    this.built = { node, value, child };
    return child;
  }

  /** The lowering wrote `wrapper` around the child drawn for `value`: the page holds it from here. */
  drew(wrapper: HtmlNode, value: number, stand: BuilderStand): void {
    this.wrapper = wrapper;
    this.stand = stand;
    this.drawn = value;
    this.settle(frameTicker(), frameTicker().now());
    // Kept only for a frame to come, and taken now: what stands around acts on it as the walk goes back up.
    this.subtree =
      this.subscription === null ? null : new DrawnSubtree(wrapper.children[0] ?? null);
  }

  /** Subscribes while there is a frame to draw, and lets go when there is none. */
  private settle(ticker: WebFrameTicker, now: number): void {
    const animation = this.animation;
    if (animation === null) return;
    // A render can draw the resting value itself, and a run at rest asks for no frame: it is still owed the one that
    // tells its end, after what the render drew. A run that started again since has an end of its own.
    const moving = animation.isMoving(now);
    this.tellsItsEnd = !moving && (animation.takeEnd(now) || this.tellsItsEnd);
    const wanted = moving || this.tellsItsEnd || animation.valueAt(now) !== this.drawn;
    if (wanted && this.subscription === null) {
      this.subscription = ticker.onFrame((tick) => this.frame(tick));
    } else if (!wanted) {
      this.letGo();
    }
  }

  /** A frame: draws the value the run has at the frame's time, then tells the end the run owes. */
  private frame(tick: FrameTick): void {
    const animation = this.animation;
    const node = this.node;
    if (animation === null || node === null) return;
    // A builder this one stands in handed this frame to the page, and lowered this one on the way: what is held here was
    // never written, so the page draws both, and an end is told once its value is on screen.
    if (this.stand?.awaitsPage()) return;
    const now = tick.timeMs;
    try {
      // The reader may ask for less motion while the value moves, with no build to hand the run the setting: the
      // frame hands it, so the value is at its target from this frame, as Photon's measure does on its own frame.
      if (reducedMotion()) node.update(animation, true, now);
      const value = animation.valueAt(now);
      if (value !== this.drawn) {
        const came = this.redraw(node, value);
        // The page draws it before the browser paints this frame, and the frames after go on from there.
        if (came === 'handed') return;
        if (came === 'drawn') this.drawn = value;
      }
      // After the frame that drew the resting value, so a SetState in the node's onEnd builds normally.
      const ended = animation.takeEnd(now) || this.tellsItsEnd;
      this.tellsItsEnd = false;
      if (ended) node.onEnd?.();
      if (!animation.isMoving(now) && animation.valueAt(now) === this.drawn) this.letGo();
    } catch (error) {
      this.letGo();
      reportComponentFailure('AnimatedBuilder', error);
    }
  }

  /**
   * Builds the child for `value`, lowers it and reconciles it under the node's wrapper, in the DOM and in the
   * virtual tree the page holds, or hands the frame to the page when what stands around the builder has to act anew.
   */
  private redraw(node: AnimatedBuilderValue, value: number): Redraw {
    const { position, wrapper, stand } = this;
    if (position === null || wrapper === null || stand === null || typeof document === 'undefined')
      return 'nowhere';
    const host = document.querySelector(`[${ANIMATED_BUILDER_MARK}="${String(position.id)}"]`);
    if (host === null) {
      // A pass writes its DOM before the frame that follows it, so a wrapper that is not on the page is on none:
      // lowered for a tree nothing wrote, or taken off it without a word for this position. Drawing for nobody
      // would go on until the run ended, and a repeating run never does. The next lowering that reaches the
      // page subscribes again.
      this.letGo();
      return 'nowhere';
    }
    const built = this.builtFor(node, value);
    const frame = new ElementFrame(position);
    frame.show(node, built as unknown as VisualNode);
    const next = stand.lower(built, frame);
    const declaredBy: ShortcutDeclarer = (binding) => declarerAmong([stand.record], binding.within);
    if (!this.standsAlone(next, stand.record, declaredBy)) {
      // What stands around has to be lowered too, so the page starts above it. What this frame declared is declared again.
      stand.record.reachedInto = true;
      if (stand.fromAbove()) {
        commitShortcuts(() => undefined);
        return 'handed';
      }
    }
    // In the order a render ends in: what left and what arrived are told, then the tree is written, then settled.
    position.owner.drewOnly([position]);
    position.owner.endFrame();
    commitShortcuts(declaredBy);
    settleAfterWrite('frame');
    getReconciler().reconcile(host, wrapper.children[0] ?? null, next.node, 0);
    wrapper.children.splice(0, wrapper.children.length, ...(next.node ? [next.node] : []));
    return 'drawn';
  }

  /** Whether `next`, lowered alone, is what a render of the page would draw here, with what stands around done to it. */
  private standsAlone(
    next: LoweredAgain,
    record: LoweredRecord,
    declaredBy: ShortcutDeclarer,
  ): boolean {
    return (
      next.leaves === record.leaves &&
      !next.outgrew &&
      partialCommitIsExact(declaredBy) &&
      (this.subtree?.carryTo(next.node) ?? false)
    );
  }

  private letGo(): void {
    this.subscription?.dispose();
    this.subscription = null;
    this.subtree = null;
  }

  dispose(): void {
    this.letGo();
    this.position = null;
    this.node = null;
    this.animation = null;
    this.wrapper = null;
    this.stand = null;
    this.built = null;
  }
}

/** The page's frame ticker: the one a page asked for already, or one made now and registered for everyone. */
function frameTicker(): WebFrameTicker {
  const services = getRootServiceProvider();
  const registered = services.getService<WebFrameTicker>('IFrameTicker');
  if (registered) return registered;
  const made = new WebFrameTicker();
  services.registerInstance('IFrameTicker', made);
  return made;
}
