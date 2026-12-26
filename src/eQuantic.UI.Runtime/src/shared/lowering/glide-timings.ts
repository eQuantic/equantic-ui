/**
 * The C# `GlideTimings`: what each channel of one element glides on, as its `transition` list reads it (#2728), and the
 * custom properties a state's motion is written as (#3012). Its strings are the server's, byte for byte.
 */

import { bezier, motionTime } from '../css-values';
import { Motion } from '../design-system.generated';
import { StyleChannels, motionOf } from '../value-types';
import type { StyleDiffValue, TransitionSpecValue } from '../nodes';

/** Every channel a list reads on its own, each with the custom property a state's motion is written as. */
export const GLIDE_CHANNELS: readonly (readonly [channel: number, variable: string])[] = [
  [StyleChannels.colors, '--eq-glide-colors'],
  [StyleChannels.opacity, '--eq-glide-opacity'],
  [StyleChannels.transform, '--eq-glide-transform'],
  [StyleChannels.shadow, '--eq-glide-shadow'],
  [StyleChannels.filters, '--eq-glide-filters'],
  [StyleChannels.size, '--eq-glide-size'],
  [StyleChannels.corners, '--eq-glide-corners'],
];

/** One entry's duration, curve and delay (C# `TokenCss.Timing(entry)`). */
export function timingOf(entry: TransitionSpecValue): string {
  return (
    `${motionTime(entry.durationMs ?? Motion.baseMs)} ${bezier(entry.easing)}` +
    (entry.delayMs && entry.delayMs > 0 ? ` ${motionTime(entry.delayMs)}` : '')
  );
}

/** C# `TokenCss.Timing(spec, channel)`: the timing the channel takes, or undefined where it does not glide. */
export function channelTiming(spec: TransitionSpecValue | null | undefined, channel: number): string | undefined {
  const entry = spec ? motionOf(spec, channel) : null;
  if (!entry) return undefined;
  if (spec!.others && (entry.durationMs ?? Motion.baseMs) <= 0 && (entry.delayMs ?? 0) <= 0) return undefined;
  return timingOf(entry);
}

export class GlideTimings {
  constructor(
    readonly rest: TransitionSpecValue | null | undefined,
    readonly states: number = StyleChannels.none,
  ) {}

  /** The channels `states` state a motion for. */
  static namedBy(...states: (StyleDiffValue | null | undefined)[]): number {
    let named: number = StyleChannels.none;
    for (const state of states) {
      if (!state?.transition) continue;
      for (const [channel] of GLIDE_CHANNELS) if (motionOf(state.transition, channel)) named |= channel;
    }
    return named;
  }

  /** The custom properties a state's rule declares, for the channels its motion names. */
  static stateDeclarations(motion: TransitionSpecValue): Record<string, string> {
    const entries: Record<string, string> = {};
    for (const [channel, variable] of GLIDE_CHANNELS)
      if (motionOf(motion, channel)) entries[variable] = channelTiming(motion, channel) ?? '0s';
    return entries;
  }

  /** Whether anything of the element glides, at rest or into a state. */
  get moves(): boolean {
    return !!this.rest || this.states !== StyleChannels.none;
  }

  /** What the list writes after a property of `channel`, or undefined where it leaves the property out. */
  of(channel: number): string | undefined {
    if ((this.states & channel) === 0) return channelTiming(this.rest, channel);
    const named = GLIDE_CHANNELS.find(([candidate]) => candidate === channel);
    return named ? `var(${named[1]})` : undefined;
  }

  /** The custom properties the element declares at rest: the resting timing, and no time where it does not glide. */
  declarations(): Record<string, string> {
    const entries: Record<string, string> = {};
    for (const [channel, variable] of GLIDE_CHANNELS)
      if ((this.states & channel) !== 0) entries[variable] = channelTiming(this.rest, channel) ?? '0s';
    return entries;
  }
}
