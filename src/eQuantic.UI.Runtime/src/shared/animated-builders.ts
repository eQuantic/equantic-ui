/**
 * An `AnimatedBuilder`'s run in the browser (#1559): the position of the node keeps the node's `ValueAnimation`, the
 * transpiled C# that Photon follows too, and a frame of the ticker asks it for the value, builds the child for it,
 * lowers it and reconciles it under the node's own element. NO COMPONENT IS MARKED TO BUILD: the builder closes
 * over what the component above built, so a frame costs the builder's own subtree and nothing else, on the frame
 * that computed the value.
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
import { reportComponentFailure } from './component-boundary';
import type { Element as Position } from './components/Element';
import type { ValueAnimation } from './components/ValueAnimation';
import { WebFrameTicker, type FrameTick } from './devices/frame-ticker';
import { ElementFrame } from './element-frame';
import { DISPOSABLE, type NodeState } from './node-states';
import type { AnimatedBuilderValue, VisualNodeValue } from './nodes';
import type { VisualNode } from './vocabulary';

/** The attribute the runtime finds a node's wrapper by: the id of its position. */
export const ANIMATED_BUILDER_MARK = 'data-eq-animated-builder';

/** Lowers what the builder answered, in the frame that holds its position, where the node was lowered. */
type Lowering = (built: VisualNodeValue, frame: ElementFrame) => HtmlNode | null;

/** What the builder last answered: for which node, at which value. */
interface Built {
  readonly node: AnimatedBuilderValue;
  readonly value: number;
  readonly child: VisualNodeValue;
}

/**
 * What the position of an animated builder keeps between renders and frames: its run, the wrapper the page
 * holds for it and the child that wrapper shows, and its subscription to the frame ticker while there is
 * something to draw. Disposed when its position leaves the tree (`node-states.ts`).
 */
export class AnimatedBuilderState implements NodeState {
  static readonly $interfaces = DISPOSABLE;

  private position: Position | null = null;
  private node: AnimatedBuilderValue | null = null;
  private animation: ValueAnimation | null = null;
  private wrapper: HtmlNode | null = null;
  private child: HtmlNode | null = null;
  private lower: Lowering | null = null;
  private built: Built | null = null;
  private subscription: { dispose(): void } | null = null;
  /** The value the child on the page was built for. */
  private drawn = Number.NaN;
  /** A run that owes its end the frame that draws it, which no value on its way tells (Reduce Motion). */
  private owesAFrame = false;

  /**
   * Takes a build of the node at the clock's now: the first one starts the run, a later one hands it the node
   * (a new target starts from where the value is, the same one changes nothing). Answers the value to lower the
   * child at: the node's arrival value the first time, so the markup is the server's, and the run's value after.
   */
  take(node: AnimatedBuilderValue, position: Position): number {
    const now = frameTicker().now();
    const reduced = prefersReducedMotion();
    this.position = position;
    this.node = node;
    if (this.animation === null) {
      this.animation = node.start(reduced, now);
      this.owesAFrame = reduced;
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

  /** The lowering wrote `wrapper`, around `child`, drawn for `value`: the page holds them from here. */
  drew(wrapper: HtmlNode, child: HtmlNode | null, value: number, lower: Lowering): void {
    this.wrapper = wrapper;
    this.child = child;
    this.lower = lower;
    this.drawn = value;
    const owes = this.owesAFrame;
    this.owesAFrame = false;
    this.settle(frameTicker(), frameTicker().now(), owes);
  }

  /** Subscribes while there is a frame to draw, and lets go when there is none. */
  private settle(ticker: WebFrameTicker, now: number, force: boolean): void {
    const animation = this.animation;
    if (animation === null) return;
    const wanted = force || animation.isMoving(now) || animation.valueAt(now) !== this.drawn;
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
    const now = tick.timeMs;
    try {
      // The reader may ask for less motion while the value moves, with no build to hand the run the setting: the
      // frame hands it, so the value is at its target from this frame, as Photon's measure does on its own frame.
      if (prefersReducedMotion()) node.update(animation, true, now);
      const value = animation.valueAt(now);
      if (value !== this.drawn && this.redraw(node, value)) this.drawn = value;
      // After the frame that drew the resting value, so a SetState in the node's onEnd builds normally.
      if (animation.takeEnd(now)) node.onEnd?.();
      if (!animation.isMoving(now) && animation.valueAt(now) === this.drawn) this.letGo();
    } catch (error) {
      this.letGo();
      reportComponentFailure('AnimatedBuilder', error);
    }
  }

  /**
   * Builds the child for `value`, lowers it and reconciles it under the node's wrapper, in the DOM and in the
   * virtual tree the page holds. False when the wrapper is not on the page yet: the value is drawn on a later frame.
   */
  private redraw(node: AnimatedBuilderValue, value: number): boolean {
    const { position, wrapper, lower } = this;
    if (position === null || wrapper === null || lower === null || typeof document === 'undefined')
      return false;
    const host = document.querySelector(`[${ANIMATED_BUILDER_MARK}="${String(position.id)}"]`);
    if (host === null) {
      // A pass writes its DOM before the frame that follows it, so a wrapper that is not on the page is on none:
      // lowered for a tree nothing wrote, or taken off it without a word for this position. Drawing for nobody
      // would go on until the run ended, and a repeating run never does. The next lowering that reaches the
      // page subscribes again.
      this.letGo();
      return false;
    }
    const built = this.builtFor(node, value);
    const frame = new ElementFrame(position);
    frame.show(node, built as unknown as VisualNode);
    const next = lower(built, frame);
    getReconciler().reconcile(host, this.child, next, 0);
    wrapper.children.splice(0, wrapper.children.length, ...(next ? [next] : []));
    this.child = next;
    return true;
  }

  private letGo(): void {
    this.subscription?.dispose();
    this.subscription = null;
  }

  dispose(): void {
    this.letGo();
    this.position = null;
    this.node = null;
    this.animation = null;
    this.wrapper = null;
    this.child = null;
    this.lower = null;
    this.built = null;
  }
}

/** The page's frame ticker: the one the device registry made, or one made now and registered for everyone. */
function frameTicker(): WebFrameTicker {
  const services = getRootServiceProvider();
  const registered = services.getService<WebFrameTicker>('IFrameTicker');
  if (registered) return registered;
  const made = new WebFrameTicker();
  services.registerInstance('IFrameTicker', made);
  return made;
}

/** Whether the reader asked for less motion: the browser's own setting, read as it is now. */
function prefersReducedMotion(): boolean {
  return typeof matchMedia === 'function' && matchMedia('(prefers-reduced-motion: reduce)').matches;
}
