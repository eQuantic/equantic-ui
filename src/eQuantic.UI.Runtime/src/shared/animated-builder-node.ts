/**
 * The node class of animatedBuilder, and the owner of its lowering: importing this module loads the lowering
 * that registers under the kind, so a page whose code never builds such a node never loads it, and one that
 * does has it registered before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 */
import { ValueAnimation } from './components/ValueAnimation';
import { Motion } from './design-system.generated';
import type { AnimationRepeatValue } from './enums.generated';
import type { MotionSpec } from './primitive-values';
import { type EqConfig, VisualNode } from './vocabulary';
import './lowering/animated-builder';
import { invalidArgument, throwIfNull } from '../utils/guards';

/**
 * Mirror of the C# `AnimatedBuilder` (#1559): a child built from a value that moves. The node holds the target and
 * the motion, and `ValueAnimation`, the transpiled C# both targets follow, keeps the run: the browser asks it
 * for the value on every frame (animated-builders.ts), and a build that hands the node another target retargets it
 * from where the value is.
 */
export class AnimatedBuilder extends VisualNode {
  readonly nodeKind = 'animatedBuilder';
  readonly motion: MotionSpec;

  constructor(
    readonly value: number,
    readonly builder: (value: number) => VisualNode,
    motion: MotionSpec | null = null,
    readonly from: number | null = null,
    readonly repeat: AnimationRepeatValue = 'none',
    readonly onEnd: (() => void) | null = null,
    config?: EqConfig,
  ) {
    super();
    throwIfNull(builder, 'builder');
    // C# twin: a repeat runs from `from` to `value`, and with no `from` it has nowhere to start.
    if (repeat !== 'none' && from === null)
      throw invalidArgument('A repeating AnimatedBuilder needs a from: each run goes from it to the value.', 'from');
    this.motion = motion ?? Motion.state;
    if (config) Object.assign(this, config);
  }

  /** The value the node appears at: what the server draws and the first frame hands the builder. */
  get arrivalValue(): number {
    return this.from ?? this.value;
  }

  /** The run of a node that has just appeared, at `nowMs` on the host's clock. */
  start(reduced: boolean, nowMs: number): ValueAnimation {
    return new ValueAnimation(this.value, this.from, this.motion, this.repeat, reduced, nowMs);
  }

  /** Hands the run a build of this node, at `nowMs` on the host's clock. */
  update(animation: ValueAnimation, reduced: boolean, nowMs: number): void {
    throwIfNull(animation, 'animation');
    animation.retarget(this.value, this.from, this.motion, this.repeat, reduced, nowMs);
  }
}
