import { describe, it, expect } from 'vitest';
import { lowerVisualNode, tokenValue } from './lowering';
import { atomicClass, hashState } from './style-atomizer';
import { photonTheme } from './design-system.generated';
import { StyleChannels } from './value-types';
import { Brush, GradientLine, GradientStop } from './vocabulary';
import type { LoweringContext } from './lowering';
import type { AnchoredNode, ColorTokenValue, VisualNodeValue } from './nodes';

const ctx: LoweringContext = { textPrimary: photonTheme.textPrimary };

/** The atomic class the C# sink would hash for a `transition:<value>` declaration. */
function transitionClass(value: string): string {
  return atomicClass(hashState(`transition:${value}`), 0);
}

function classesOf(node: { attributes: Record<string, string | undefined> }): string[] {
  return (node.attributes['class'] ?? '').split(' ');
}

const text = { nodeKind: 'text', content: 't', role: 'label' };

function anchored(extra: Partial<AnchoredNode> = {}): AnchoredNode {
  return {
    nodeKind: 'anchored',
    anchor: text,
    panel: { nodeKind: 'text', content: 'p', role: 'label' },
    ...extra,
  } as AnchoredNode;
}

/**
 * Spec S6 style transitions — the emitted string is the C# TokenCss.Transition twin (the
 * S6TransitionRealizerTests pin the same literals on the .NET side).
 */
describe('S6 transitions (C# cross-pin)', () => {
  it('colors covers every color property, gradient layer included', () => {
    const node = lowerVisualNode(
      {
        nodeKind: 'box',
        style: { transition: { channels: StyleChannels.colors, durationMs: 150 } },
      } as unknown as VisualNodeValue,
      ctx,
    );

    const expected =
      'background-color calc(150ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), ' +
      'background-image calc(150ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), ' +
      'border-color calc(150ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), ' +
      'color calc(150ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), ' +
      'fill calc(150ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), ' +
      'stroke calc(150ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1)';
    expect(classesOf(node)).toContain(transitionClass(expected));
  });

  it('combined channels emit in the declared order', () => {
    const node = lowerVisualNode(
      {
        nodeKind: 'box',
        style: {
          transition: {
            channels: StyleChannels.opacity | StyleChannels.transform,
            durationMs: 200,
          },
        },
      } as unknown as VisualNodeValue,
      ctx,
    );

    expect(classesOf(node)).toContain(
      transitionClass(
        'opacity calc(200ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), transform calc(200ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1)',
      ),
    );
  });

  it('delay rides the third slot only when set', () => {
    const node = lowerVisualNode(
      {
        nodeKind: 'box',
        style: {
          transition: {
            channels: StyleChannels.opacity,
            durationMs: 100,
            delayMs: 40,
            easing: { x1: 0, y1: 0, x2: 0, y2: 1 },
          },
        },
      } as unknown as VisualNodeValue,
      ctx,
    );

    expect(classesOf(node)).toContain(
      transitionClass(
        'opacity calc(100ms * var(--eq-motion, 1)) cubic-bezier(0, 0, 0, 1) calc(40ms * var(--eq-motion, 1))',
      ),
    );
  });

  // The curve is the record's data, as a component makes it (#518): `new Curve(0.2f, 0.9f, 0.3f,
  // 1.25f)` arrives holding each point's single, and CSS reads it in C#'s four places. The C# twin
  // pins the same literal (S6TransitionRealizerTests).
  it('a curve made in code writes its own control points', () => {
    const node = lowerVisualNode(
      {
        nodeKind: 'box',
        style: {
          transition: {
            channels: StyleChannels.opacity,
            durationMs: 150,
            easing: { x1: Math.fround(0.2), y1: Math.fround(0.9), x2: Math.fround(0.3), y2: 1.25 },
          },
        },
      } as unknown as VisualNodeValue,
      ctx,
    );

    expect(classesOf(node)).toContain(
      transitionClass(
        'opacity calc(150ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0.9, 0.3, 1.25)',
      ),
    );
  });

  it('a gradient via midpoint lands as the third stop at its position', () => {
    const node = lowerVisualNode(
      {
        nodeKind: 'box',
        style: {
          background: Brush.linear(
            new GradientLine({ direction: 'toBottomRight' }),
            new GradientStop(photonTheme.surface),
            new GradientStop(photonTheme.surfaceSubtle, 0.4),
            new GradientStop(photonTheme.background),
          ),
        },
      } as unknown as VisualNodeValue,
      ctx,
    );

    // The declaration rides an atomic class, so assert through the same hash the C# sink computes
    // (theme colors are var-rewritten with their literal fallback, exactly like ThemeVarMap does).
    const v = (name: string, token: ColorTokenValue) =>
      `var(--eq-color-${name}, ${tokenValue(token)})`;
    const value =
      `linear-gradient(to bottom right, ${v('surface', photonTheme.surface)},` +
      ` ${v('surface-subtle', photonTheme.surfaceSubtle)} 40%,` +
      ` ${v('background', photonTheme.background)})`;
    expect(classesOf(node)).toContain(atomicClass(hashState(`background-image:${value}`), 0));
  });

  // A change to or from a fill that is not one colour applies at once (#2528): CSS takes the transition from the style
  // arrived at, so the box leaves `background-color` out whether the other fill is at rest or in a state. The C#
  // `AFillThatIsNotOneColour_LeavesTheColourOutOfTheTransition` pins the same list.
  const gradient = Brush.linear(
    new GradientLine(),
    new GradientStop(photonTheme.surface),
    new GradientStop(photonTheme.background),
  );
  const boxClasses = (style: Record<string, unknown>): string[] =>
    classesOf(lowerVisualNode({ nodeKind: 'box', style } as unknown as VisualNodeValue, ctx));
  const colors = { channels: StyleChannels.colors, durationMs: 150 };
  const rest = ['background-image', 'border-color', 'color', 'fill', 'stroke']
    .map((property) => `${property} calc(150ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1)`)
    .join(', ');

  it.each([
    ['at rest', { background: gradient, hover: { background: photonTheme.surface } }],
    ['in a state', { background: photonTheme.surface, hover: { background: gradient } }],
  ])('a fill that is not one colour %s leaves the colour out of the transition', (_, style) => {
    expect(boxClasses({ ...style, transition: colors })).toContain(transitionClass(rest));
  });

  it('a state that swaps the fill of a box with no transition says the colour does not glide', () => {
    expect(boxClasses({ background: photonTheme.surface, pressed: { background: gradient } })).toContain(
      transitionClass('background-color 0s'),
    );
    expect(
      boxClasses({ background: photonTheme.surface, pressed: { background: photonTheme.background } }),
    ).not.toContain(transitionClass('background-color 0s'));
  });
});

/** Anchored open/close motion — panel and scrim stay MOUNTED and glide (C# LowerAnchored twin). */
describe('anchored motion (C# cross-pin)', () => {
  it('keeps the panel mounted while closed, hidden and lifted toward the anchor', () => {
    const host = lowerVisualNode(
      anchored({ motion: { channels: StyleChannels.opacity, durationMs: 300 } }),
      ctx,
    );

    expect(host.children).toHaveLength(2);
    const panel = host.children[host.children.length - 1] as {
      attributes: Record<string, string | undefined>;
    };
    const classes = classesOf(panel);
    expect(classes).toContain(atomicClass(hashState('opacity:0'), 0));
    expect(classes).toContain(atomicClass(hashState('visibility:hidden'), 0));
    expect(classes).toContain(atomicClass(hashState('pointer-events:none'), 0));
    expect(classes).toContain(atomicClass(hashState('transform:translateY(-8px)'), 0));
    expect(classes).toContain(
      transitionClass(
        'opacity calc(300ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), transform calc(300ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), ' +
          'visibility calc(300ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1)',
      ),
    );
  });

  it('open clears the closed state but keeps the glide', () => {
    const host = lowerVisualNode(
      anchored({ open: true, motion: { channels: StyleChannels.opacity, durationMs: 200 } }),
      ctx,
    );

    const panel = host.children[host.children.length - 1] as {
      attributes: Record<string, string | undefined>;
    };
    const classes = classesOf(panel);
    expect(classes).not.toContain(atomicClass(hashState('opacity:0'), 0));
    expect(classes).not.toContain(atomicClass(hashState('visibility:hidden'), 0));
    expect(classes).toContain(
      transitionClass(
        // Visible at once: a panel still hidden in the frame it opens in refuses the focus (#2913).
        'opacity calc(200ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), transform calc(200ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1)',
      ),
    );
  });

  it('cross-fades the scrim and keeps the anchor lifted while closed', () => {
    const host = lowerVisualNode(
      anchored({
        onDismiss: () => {},
        scrimStyle: { background: photonTheme.scrim },
        motion: { channels: StyleChannels.opacity, durationMs: 300 },
      }),
      ctx,
    );

    expect(host.children).toHaveLength(3);
    const anchor = host.children[0] as { attributes: Record<string, string | undefined> };
    expect(classesOf(anchor)).toContain('eq-anchor-above');
    const scrim = host.children[1] as { attributes: Record<string, string | undefined> };
    const classes = classesOf(scrim);
    expect(classes).toContain(atomicClass(hashState('opacity:0'), 0));
    expect(classes).toContain(atomicClass(hashState('visibility:hidden'), 0));
    expect(classes).toContain(
      transitionClass(
        'opacity calc(300ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1), visibility calc(300ms * var(--eq-motion, 1)) cubic-bezier(0.2, 0, 0, 1)',
      ),
    );
  });
});
