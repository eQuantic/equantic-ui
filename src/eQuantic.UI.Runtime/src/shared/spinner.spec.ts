import { TypeScale } from './value-types';
/**
 * Spinner (spec B15) + the B14 value transition on the client — byte-for-byte cross-pins with the
 * C# SpinnerRealizerTests, plus the transpiled stateful ProgressBar end to end: forward changes
 * carry the flex-grow transition, a regression build snaps (adoptConfig direction check), and the
 * next forward change animates again.
 */

import { effectiveStyle } from './style-atomizer';
import { describe, expect, it } from 'vitest';
import { photonTheme } from './design-system.generated';
import { lowerVisualNode } from './lowering';
// A theme colour is read through its variable, whose fallback is its Standard pair (#1951).
import { standardTokenValue } from './css-values';
import { setPhotonTheme } from './photon-context';
import { Box, BoxStyle, Flexible, Row, Spacer, Spinner } from '../index';
import { ProgressBar } from './components/ProgressBar';

setPhotonTheme(photonTheme);

const lower = (node: unknown) =>
  lowerVisualNode(node as never, {
    textPrimary: photonTheme.textPrimary,
    componentContext: { theme: photonTheme, typeScale: TypeScale.none },
  });

/**
 * The REPRESENTATION, beside the declaration the test below asserts. These eight class names are
 * cross-pinned with the C# suite (`SpinnerRealizerTests.TheAtomizedBars_CarryTheSameClassesTheTwinProduces`),
 * which asserts the same eight for the same spinner: a bar that carries a shared class when the
 * server draws it and an inline style when the browser does is one element described twice, and
 * asserting the declaration alone — which both suites already did — cannot see the difference.
 */
describe('spinner parity (C# SpinnerRealizerTests cross-pin)', () => {
  it('the eight bars carry the eight classes the C# atomizer produces', () => {
    const svg = lowerVisualNode(new Spinner(24), { textPrimary: photonTheme.textPrimary });

    expect(svg.children.map((bar) => bar.attributes['class'])).toEqual([
      'eq-153eepm',
      'eq-1x7lrpl',
      'eq-1uka0o0',
      'eq-1rys0p3',
      'eq-1lc4svq',
      'eq-1e3tu7p',
      'eq-bzqht8',
      'eq-fh9n7',
    ]);
    expect(svg.children.every((bar) => bar.attributes['style'] === undefined)).toBe(true);
  });
});

describe('spinner lowering (C# cross-pin)', () => {
  it('lowers to the eight-bar SVG with stagger delays', () => {
    const node = lower(new Spinner(24, photonTheme.colors('primary').base));

    expect(node.tag).toBe('svg');
    expect(node.attributes['class']).toMatch(/^eq-ink eq-spinner(?: |$)/);
    expect(node.attributes['viewBox']).toBe('0 0 16 16');
    expect(node.attributes['fill']).toBe('currentColor');
    expect(node.attributes['aria-hidden']).toBe('true');
    expect(effectiveStyle(node)).toBe(
      `color: ${standardTokenValue(photonTheme.colors('primary').base)}; height: 24px; width: 24px`,
    );

    expect(node.children).toHaveLength(8);
    node.children.forEach((bar, i) => {
      expect(bar.tag).toBe('rect');
      expect(bar.attributes['transform']).toBe(`rotate(${i * 45} 8 8)`);
      expect(effectiveStyle(bar)).toBe(`animation-delay: -${i * 100}ms`);
    });
  });
});

describe('B14 value transition (transpiled stateful ProgressBar)', () => {
  it('an animated Flexible carries the token transition', () => {
    const row = new Row(0);
    row.add(
      new Flexible(new Box(new BoxStyle({ height: 4 })), 640, 0, 1, false, { animateChanges: true }),
    );
    row.add(new Spacer(360));

    const node = lower(row);
    expect(effectiveStyle(node.children[0])).toContain(
      'transition: flex-grow var(--eq-motion-base) var(--eq-curve-standard)',
    );
  });

  it('forward changes animate; regressions snap for exactly one build', () => {
    const bar = new ProgressBar(0.3);
    // The animated FILL is the track's first child, and the track is the progressbar host's.
    const fillStyle = () => effectiveStyle(lower(bar).children[0].children[0])!;

    expect(fillStyle()).toContain('transition: flex-grow');

    bar.adoptConfig(new ProgressBar(0.6));
    expect(fillStyle()).toContain('transition: flex-grow');

    bar.adoptConfig(new ProgressBar(0.2));
    expect(fillStyle()).not.toContain('transition:');

    bar.adoptConfig(new ProgressBar(0.8));
    expect(fillStyle()).toContain('transition: flex-grow');
  });
});
