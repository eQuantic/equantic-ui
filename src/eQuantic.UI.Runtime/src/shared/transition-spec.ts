/**
 * The twin of the C# `TransitionSpec`, in a module of its own: the design system builds the transitions of the recipes it ships
 * while it loads, before the vocabulary, which imports it, is evaluated.
 */
import { hashesByValue } from '../utils/hash';
import type { HydrationSpec } from '../utils/hydrate';
import type { CurveValue } from './nodes';
import type { MotionSpec } from './primitive-values';
import { Curve, Motion } from './motion.generated';
import { StyleChannels, motionOf } from './value-types';

/** Mirror of the C# `TransitionSpec` record struct (spec S6): which channels glide, for how long,
 * along which bezier. `easing` is the curve's own data, as the generated `Curve` exports a preset. */
export class TransitionSpec {
  /** What a value from the server rebuilds: its singles, and each further entry a twin of its own. */
  static get $hydration(): Readonly<Record<string, HydrationSpec>> {
    return { durationMs: 'single', delayMs: 'single', others: [TransitionSpec] };
  }

  channels: number;
  durationMs: number;
  delayMs: number;
  easing: CurveValue = Curve.standard;
  /** The entries after this one, none holding a list of its own (C# `TransitionSpec.Others`, #2728). */
  others: readonly TransitionSpec[] | null = null;

  constructor(
    channels: number,
    durationMs: number = Motion.baseMs,
    delayMs = 0,
  ) {
    this.channels = channels;
    this.durationMs = durationMs;
    this.delayMs = delayMs;
  }

  /** C# twin: `TransitionSpec.Of(channels, Motion.Press)` — a NAMED role, duration AND curve. */
  static of(channels: number, motion: MotionSpec): TransitionSpec {
    return Object.assign(new TransitionSpec(channels, motion.durationMs, 0), { easing: motion.curve });
  }

  /** C# twin: `TransitionSpec.Colors()` — the ubiquitous hover-tint glide (fast feedback). */
  static colors(durationMs: number = Motion.fastMs): TransitionSpec {
    return new TransitionSpec(StyleChannels.colors, durationMs);
  }

  /** C# twin: `TransitionSpec.All(200)`. */
  static all(durationMs: number = Motion.baseMs): TransitionSpec {
    return new TransitionSpec(StyleChannels.all, durationMs);
  }

  /** C# twin: `TransitionSpec.Snap()`, an entry of no time. */
  static snap(channels: number = StyleChannels.all): TransitionSpec {
    return new TransitionSpec(channels, 0);
  }

  /** C# twin: `TransitionSpec.Merge`, `over`'s entries after `under`'s, or null when both are. */
  static merge(under: TransitionSpec | null | undefined, over: TransitionSpec | null | undefined): TransitionSpec | null {
    if (under == null) return over ?? null;
    return over == null ? under : under.and(over);
  }

  /** C# twin: `first.And(next)`, these entries followed by `next`'s. */
  and(next: TransitionSpec): TransitionSpec {
    const entries = [...(this.others ?? []), next, ...(next.others ?? [])];
    return Object.assign(this.entry(), { others: entries.map((entry) => entry.entry()) });
  }

  /** C# twin: `MotionOf`, the entry `channel` glides on, as a spec of that one entry, or null (`motionOf`). */
  motionOf(channel: number): TransitionSpec | null {
    const found = motionOf(this, channel) as TransitionSpec | null;
    return found === null ? null : found.entry();
  }

  /** This entry alone, without the ones after it. */
  private entry(): TransitionSpec {
    return Object.assign(new TransitionSpec(this.channels, this.durationMs, this.delayMs), { easing: this.easing });
  }
}

hashesByValue(TransitionSpec);
