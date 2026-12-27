import { describe, expect, it } from 'vitest';
import { PhotonTheme } from './design-system.generated';
import { PartDiff, PartStyle } from './theme-slots';
import { hydrate } from '../utils/hydrate';
import { StyleChannels } from './value-types';
import { BoxStyle, StyleDiff } from './vocabulary';
import { TransitionSpec } from './transition-spec';

/** The twin of `TransitionSpecTests`: the same entries, the same answers (#2728, #3012). */
describe('TransitionSpec entries', () => {
  const three = TransitionSpec.all(400)
    .and(TransitionSpec.colors(15))
    .and(new TransitionSpec(StyleChannels.corners, 100));

  it('glides a channel on the last entry that covers it, and answers one entry', () => {
    const answers = (['colors', 'opacity', 'transform', 'shadow', 'filters', 'size', 'corners'] as const).map(
      (channel) => three.motionOf(StyleChannels[channel])!.durationMs,
    );
    expect(answers).toEqual([15, 400, 400, 400, 400, 400, 100]);
    expect(three.motionOf(StyleChannels.colors)!.others).toBeNull();
  });

  it('covers the corners with size and with all, and nothing else with the corners', () => {
    expect(TransitionSpec.all().motionOf(StyleChannels.corners)).not.toBeNull();
    expect(new TransitionSpec(StyleChannels.size).motionOf(StyleChannels.corners)).not.toBeNull();
    expect(new TransitionSpec(StyleChannels.corners).motionOf(StyleChannels.size)).toBeNull();
    expect(TransitionSpec.colors().motionOf(StyleChannels.opacity)).toBeNull();
    expect(TransitionSpec.colors(100).and(TransitionSpec.all(400)).motionOf(StyleChannels.colors)!.durationMs).toBe(400);
    const several = TransitionSpec.colors(1).and(TransitionSpec.colors(100)).and(TransitionSpec.all(400));
    expect(several.motionOf(StyleChannels.colors)!.durationMs).toBe(400);
  });

  it('flattens what follows, merges the upper after the lower, and snaps with no time', () => {
    const both = TransitionSpec.colors(1).and(TransitionSpec.colors(2)).and(TransitionSpec.colors(3).and(TransitionSpec.colors(4)));
    expect(both.others!.map((entry) => entry.durationMs)).toEqual([2, 3, 4]);
    expect(both.others!.every((entry) => entry.others === null)).toBe(true);
    expect(TransitionSpec.merge(null, null)).toBeNull();
    expect(TransitionSpec.merge(both, null)).toBe(both);
    expect(TransitionSpec.snap(StyleChannels.colors).durationMs).toBe(0);
  });

  it('merges a part look and its diffs by channel, and lays a disabled one over the look', () => {
    const under = new PartStyle({
      transition: new TransitionSpec(StyleChannels.corners, 200),
      focus: new PartDiff({ transition: new TransitionSpec(StyleChannels.corners, 200) }),
    });
    const over = new PartStyle({
      transition: TransitionSpec.colors(15),
      focus: new PartDiff({ transition: TransitionSpec.colors(45) }),
      disabled: new PartDiff({ opacity: 0.38, transition: TransitionSpec.snap() }),
    });
    const merged = PartStyle.merge(under, over)!;
    expect(merged.transition!.motionOf(StyleChannels.colors)!.durationMs).toBe(15);
    expect(merged.transition!.motionOf(StyleChannels.corners)!.durationMs).toBe(200);
    expect(merged.focus!.transition!.motionOf(StyleChannels.corners)!.durationMs).toBe(200);
    expect(merged.focus!.transition!.motionOf(StyleChannels.colors)!.durationMs).toBe(45);

    const box = merged.applyTo(new BoxStyle(), PhotonTheme.instance);
    expect(box.focus!.transition).toBe(merged.focus!.transition);
    const disabled = merged.applyTo(new BoxStyle(), PhotonTheme.instance, 'primary', true);
    expect((disabled.transition as TransitionSpec).motionOf(StyleChannels.colors)!.durationMs).toBe(0);
  });

  it('keeps what the box state changes where the look states only its motion', () => {
    const own = new StyleDiff({ opacity: 0.5, transition: new TransitionSpec(StyleChannels.opacity, 200) });
    const look = new PartStyle({ focus: new PartDiff({ transition: TransitionSpec.colors(45) }) });
    const focus = look.applyTo(new BoxStyle({ focus: own }), PhotonTheme.instance).focus!;
    expect(focus.opacity).toBe(0.5);
    const motion = focus.transition as TransitionSpec;
    expect(motion.motionOf(StyleChannels.colors)!.durationMs).toBe(45);
    expect(motion.motionOf(StyleChannels.opacity)!.durationMs).toBe(200);
  });

  it('refuses a collapsed look with a motion, and a state that states only one is not empty', () => {
    expect(new StyleDiff({ transition: TransitionSpec.colors() }).isEmpty).toBe(false);
    expect(() => new BoxStyle({ collapsed: new StyleDiff({ opacity: 0, transition: TransitionSpec.colors() }) })).toThrow(
      'Transition',
    );
  });

  it('answers for one read from the wire as for one written here, its further entries included', () => {
    const entry = (channels: number, durationMs: number) => ({ channels, durationMs, delayMs: 0, easing: { x1: 0, y1: 0, x2: 1, y2: 1 } });
    const sent = { ...entry(StyleChannels.all, 400), others: [entry(StyleChannels.colors, 15)] };
    const read = hydrate(sent, TransitionSpec) as TransitionSpec;
    expect(read.motionOf(StyleChannels.colors)!.durationMs).toBe(15);
    expect(read.motionOf(StyleChannels.opacity)!.durationMs).toBe(400);
  });
});
