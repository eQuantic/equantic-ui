import { TypeScale } from './value-types';
/**
 * The animation system's client half (spec §06, slice 1) — byte-for-byte cross-pins with the C#
 * LoopMotionRealizerTests: LoopMotion lowers to the eq-loop div driving the GENERATED eq-slide-x
 * keyframes (endpoints as custom properties at the style tail, duration on the animation shorthand),
 * a clipping Box lowers to overflow:hidden after border-radius, and the transpiled indeterminate
 * ProgressBar (REAL eqc output) sweeps its flex segment inside the clipped track.
 */

import { effectiveStyle } from './style-atomizer';
import { describe, expect, it } from 'vitest';
import { photonTheme } from './design-system.generated';
import { lowerVisualNode, tokenValue } from './lowering';
import { setPhotonTheme } from './photon-context';
import { Box, BoxStyle, CornerRadii, Hoverable, LinearOpacityGradient, LoopMotion, OpacityMask, OpacityStop, Pressable, Row, SizeValue, StatelessComponent, Text } from '../index';
import { Curve } from './design-system.generated';
import { ProgressBar } from './components/ProgressBar';

setPhotonTheme(photonTheme);

const lower = (node: unknown) =>
  lowerVisualNode(node as never, {
    textPrimary: photonTheme.textPrimary,
    componentContext: { theme: photonTheme, typeScale: TypeScale.none },
  });

describe('loop motion lowering (C# LoopMotionRealizerTests cross-pin)', () => {
  it('LoopMotion lowers to the generated keyframe animation', () => {
    const node = lower(
      new LoopMotion(new Box(new BoxStyle({ width: 60, height: 4 })), 'slideX', -0.35, 1.05, 1200),
    );

    expect(node.tag).toBe('div');
    expect(node.attributes['class']).toMatch(/^eq-loop(?: |$)/);
    expect(effectiveStyle(node)).toBe(
      'animation: eq-slide-x 1200ms linear infinite; width: fit-content; --eq-loop-from: -35%; --eq-loop-to: 105%',
    );
    expect(node.children).toHaveLength(1);
  });

  it('a dot that pulses animates the scale keyframes in its own unit', () => {
    const node = lower(new LoopMotion(new Box(new BoxStyle({ width: 20, height: 20 })), 'scale', 1, 2, 1000));

    expect(effectiveStyle(node)).toBe(
      'animation: eq-scale 1000ms linear infinite; width: fit-content; --eq-loop-from: 1; --eq-loop-to: 2',
    );
  });

  it('three dots fade in turn by a negative delay, back and forth', () => {
    // The phases as C# floats: the transpiler rounds a float constant to a single.
    const row = new Row(4);
    for (const phase of [0, 1 / 3, 2 / 3])
      row.add(new LoopMotion(new Box(new BoxStyle({ width: 8, height: 8 })), 'fade', Math.fround(0.3), 1, 900, null,
        'reverse', Math.fround(phase)));

    expect(lower(row).children.map((dot) => effectiveStyle(dot))).toEqual([
      'animation: eq-fade 900ms linear infinite alternate; width: fit-content; --eq-loop-from: 0.3; --eq-loop-to: 1',
      'animation: eq-fade 900ms linear -300ms infinite alternate; width: fit-content; --eq-loop-from: 0.3; --eq-loop-to: 1',
      'animation: eq-fade 900ms linear -600ms infinite alternate; width: fit-content; --eq-loop-from: 0.3; --eq-loop-to: 1',
    ]);
  });

  it('a loop on a curve writes its control points', () => {
    const node = lower(new LoopMotion(new Box(new BoxStyle({ width: 8, height: 8 })), 'fade', 0, 1, 400, Curve.standard,
      'reverse', 0.25, true));

    expect(node.attributes['class']).toMatch(/^eq-loop eq-loop-rest-hidden(?: |$)/);
    expect(effectiveStyle(node)).toBe(
      'animation: eq-fade 400ms cubic-bezier(0.2, 0, 0, 1) -100ms infinite alternate; width: fit-content; --eq-loop-from: 0; --eq-loop-to: 1',
    );
  });

  // The wrapper's box is the child's: a dot in a column pulses about its own centre, not the column's.
  it('a loop takes its child bounds', () => {
    const styleOf = (child: Partial<BoxStyle>) =>
      effectiveStyle(lower(new LoopMotion(new Box(new BoxStyle(child)), 'scale', 1, 2, 1000)));

    expect(styleOf({ width: 20, height: 20 } as never)).toContain('; width: fit-content;');
    const filling = styleOf({ width: SizeValue.fill, maxWidth: 200, height: SizeValue.fill } as never);
    for (const declared of ['; width: 100%;', '; height: 100%;', '; max-width: 200px;'])
      expect(filling).toContain(declared);
  });

  // C# twin: AChildThatTakesTheWidthItIsGiven_IsGivenItThroughALoopAndAMask.
  it('a child that takes the width it is given takes it through a loop', () => {
    const styleOf = (child: unknown) => effectiveStyle(lower(new LoopMotion(child as never, 'fade', 0, 1, 900)));
    const row = new Row(4);
    row.add(new Text('Live'));

    for (const given of [new Text('Live'), row, new Box(new BoxStyle({}), new Text('Live'))])
      expect(styleOf(given)).toBe('animation: eq-fade 900ms linear infinite; --eq-loop-from: 0; --eq-loop-to: 1');
    const dot = new Box(new BoxStyle({ width: 8, height: 8 }));
    for (const own of [dot, new Hoverable(dot, () => {}), new Pressable(dot, () => {})])
      expect(styleOf(own)).toContain('; width: fit-content;');
  });

  // C# twin: the same test. Read off the node, a component's height was lost and an empty panel was 0 px tall.
  it('a component that fills its parent fills it through a loop and a mask', () => {
    class Panel extends StatelessComponent {
      build() {
        return new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill } as never)) as never;
      }
    }
    const mask = new OpacityMask(new LinearOpacityGradient(90, [new OpacityStop(0, 1), new OpacityStop(1, 0)]), new Panel() as never);

    for (const wrapper of [new LoopMotion(new Panel() as never, 'fade', 0, 1, 900), mask]) {
      const declared = effectiveStyle(lower(wrapper as never)).split('; ');
      expect(declared).toEqual(expect.arrayContaining(['width: 100%', 'height: 100%']));
    }
  });

  it('refuses a loop that does not repeat, and a phase outside its period', () => {
    const dot = new Box(new BoxStyle({ width: 8, height: 8 }));
    expect(() => new LoopMotion(dot, 'fade', 0, 1, 900, null, 'none')).toThrow(/Parameter 'repeat'/);
    for (const phase of [-0.01, 1, Number.NaN])
      expect(() => new LoopMotion(dot, 'fade', 0, 1, 900, null, 'restart', phase)).toThrow(/Parameter 'phase'/);
  });

  it('a clipping Box lowers to overflow hidden after border-radius', () => {
    const node = lower(
      new Box(
        new BoxStyle({
          width: 200,
          height: 4,
          background: photonTheme.surfaceSubtle,
          cornerRadius: new CornerRadii(999),
          clip: true,
        }),
      ),
    );

    expect(effectiveStyle(node)).toContain('border-radius: 999px');
    expect(effectiveStyle(node)).toContain('overflow: hidden');
  });

  it('the transpiled indeterminate ProgressBar sweeps a flex segment inside the clipped track', () => {
    // One level in: spec B14's role=progressbar host wraps the track (C# twin does the same).
    const track = lower(new ProgressBar()).children[0];

    expect(effectiveStyle(track)).toContain(
      `background-color: ${tokenValue(photonTheme.surfaceSubtle)}`,
    );
    expect(effectiveStyle(track)).toContain('overflow: hidden');

    const layer = track.children[0];
    expect(layer.attributes['class']).toMatch(/^eq-loop(?: |$)/);
    expect(effectiveStyle(layer)).toContain('animation: eq-slide-x 1200ms linear infinite');
    expect(effectiveStyle(layer)).toMatch(/--eq-loop-from: -35%; --eq-loop-to: 105%$/);
    expect(effectiveStyle(layer)).toContain('; width: 100%;');

    const row = layer.children[0];
    expect(effectiveStyle(row.children[0])).toContain('flex: 300 1 0%');
    expect(effectiveStyle(row.children[1])).toContain('flex: 700 1 0%');
  });

  it('the transpiled determinate ProgressBar keeps the flex-weight split', () => {
    // One level in: spec B14's role=progressbar host wraps the track (C# twin does the same).
    const node = lower(new ProgressBar(0.64)).children[0];

    expect(effectiveStyle(node.children[0])).toContain('flex: 640 1 0%');
    expect(effectiveStyle(node.children[1])).toContain('flex: 360 1 0%');
    expect(effectiveStyle(node)).not.toContain('overflow');
  });
});
