/**
 * `Space` and `SpaceScale`, the twins of the C# vocabulary's distance and the scale a theme states (#2448): the answers
 * `SpaceTests`, `SpaceScaleTests` and `SpaceTokenCssTests` hold the C# side to, case by case, and the default scale held
 * to the constants the C# design system generated.
 */

import { describe, expect, it } from 'vitest';
import { Space as Constants, photonTheme } from './design-system.generated';
import { spaceScaleOf } from './photon-context';
import { SPACE_STEPS, spaceVariable } from './space-steps';
import { IAppTheme } from './interface-defaults';
import { spaceValue } from './lowering/styles';
import { LayoutMetrics, ResolvedInsets, Space, SpaceScale } from './value-types';
import { AppThemeExtensions } from './theme-slots';
import { materializeTheme, type ThemeData } from './theme-bridge';
import type { AppTheme } from './value-types';
import photonData from './theme-bridge.photon.json';

/** `theme.With(spacing: scale)`: the nineteen slots left null, the scale the twentieth argument. */
const withSpacing = (theme: AppTheme, scale: SpaceScale): AppTheme =>
  (AppThemeExtensions.with as (...args: unknown[]) => AppTheme)(
    theme,
    ...Array<null>(19).fill(null),
    scale,
  );

const step = (rung: Parameters<SpaceScale['of']>[0], factor = 1) => new Space(rung, factor);

describe('a Space is a step of the scale or a literal number', () => {
  it('converts a number to a literal, and nothing to the zero distance', () => {
    expect(Space.from(12)).toEqual(new Space('none', 12));
    expect(Space.from(12.5)).toEqual(new Space('none', 12.5));
    expect(Space.from(undefined)).toEqual(new Space('none', 0));
    expect(Space.from(null)).toEqual(new Space());
    const s4 = step('s4');
    expect(Space.from(s4)).toBe(s4);
  });

  it('keeps the rung under a factor and a negation', () => {
    expect(step('s2').times(2)).toEqual(step('s2', 2));
    expect(step('s2').negate()).toEqual(step('s2', -1));
    expect(Space.from(12).times(2)).toEqual(new Space('none', 24));
  });

  it('knows a literal from a step, and keeps what it has through a factor', () => {
    expect(Space.from(12).isLiteral).toBe(true);
    expect(step('s4').isLiteral).toBe(false);
    expect(step('s2').times(2).isLiteral).toBe(false);
    expect(step('s2').times(2)).toBeInstanceOf(Space);
    const later = Object.assign(new Space('s2', 1), { follows: 'window' });
    expect(later.times(2)).toMatchObject({ step: 's2', value: 2, follows: 'window' });
    expect(later.negate()).toMatchObject({ value: -1, follows: 'window' });
  });

  it('holds a float, as the C# field does', () => {
    expect(new Space('none', 0.1).value).toBe(Math.fround(0.1));
  });
});

describe('a SpaceScale resolves a step to its rung and a literal to itself', () => {
  it('is the 4dp grid by default, and every rung is the constant the C# design system generated', () => {
    for (const rung of SPACE_STEPS) {
      expect(SpaceScale.default.of(rung), rung).toBe((Constants as Record<string, number>)[rung]);
    }
    expect(SpaceScale.default.resolve(step('s4'))).toBe(Constants.s4);
  });

  it('resolves on a grid of six as C# does', () => {
    const six = SpaceScale.onGrid(6);
    expect(six.resolve(step('s4'))).toBe(24);
    expect(six.resolve(step('s16'))).toBe(96);
    expect(six.resolve(step('s2', 2))).toBe(24);
    expect(six.resolve(step('s2').negate())).toBe(-12);
    expect(six.resolve(Space.from(12))).toBe(12);
  });

  it('takes where it resolves, and ignores it for the two cases there are', () => {
    const six = SpaceScale.onGrid(6);
    for (const at of [
      undefined,
      new LayoutMetrics(),
      new LayoutMetrics({ windowWidth: 320 }),
      new LayoutMetrics({ windowWidth: null }),
    ]) {
      expect(six.resolve(step('s4'), at)).toBe(24);
      expect(six.resolve(Space.from(12), at)).toBe(12);
      expect(six.of('s2', at)).toBe(12);
    }
  });

  it('compares two scales by their ten numbers: a grid of four is the default', () => {
    expect(SpaceScale.onGrid(4).equals(SpaceScale.default)).toBe(true);
    expect(SpaceScale.onGrid(6).equals(SpaceScale.default)).toBe(false);
  });

  it('refuses no rung', () => {
    expect(() => SpaceScale.default.of('none')).toThrow(
      "A spacing scale has a value for each rung of the scale. (Parameter 'step')\nActual value was None.",
    );
  });

  it('names its rungs in the order of the scale, one variable each', () => {
    expect(SPACE_STEPS.map(spaceVariable)).toEqual([
      '--eq-space-s1',
      '--eq-space-s2',
      '--eq-space-s3',
      '--eq-space-s4',
      '--eq-space-s5',
      '--eq-space-s6',
      '--eq-space-s8',
      '--eq-space-s10',
      '--eq-space-s12',
      '--eq-space-s16',
    ]);
  });
});

describe('spaceValue writes the C# TokenCss.Space text', () => {
  it('writes a step as the variable of its rung', () => {
    expect(spaceValue(step('s4'))).toBe('var(--eq-space-s4)');
    expect(spaceValue(step('s10'))).toBe('var(--eq-space-s10)');
  });

  it('writes a repeated or a negated step as a calc of it', () => {
    expect(spaceValue(step('s2').times(2))).toBe('calc(var(--eq-space-s2) * 2)');
    expect(spaceValue(step('s3', 1.5))).toBe('calc(var(--eq-space-s3) * 1.5)');
    expect(spaceValue(step('s2').negate())).toBe('calc(var(--eq-space-s2) * -1)');
  });

  it('writes a literal as its px, and no distance as 0', () => {
    expect(spaceValue(Space.from(12))).toBe('12px');
    expect(spaceValue(Space.from(12.5))).toBe('12.5px');
    expect(spaceValue(Space.from(0))).toBe('0');
    expect(spaceValue(new Space())).toBe('0');
    expect(spaceValue(step('s4', 0))).toBe('0');
  });
});

describe('the metrics and the resolved insets', () => {
  it('knows no window where it is told none, and sums the sides a measure reads', () => {
    expect(new LayoutMetrics().windowWidth).toBeNull();
    expect(new LayoutMetrics({ windowWidth: 320 }).windowWidth).toBe(320);
    const insets = new ResolvedInsets(1, 2, 4, 8);
    expect([insets.horizontal, insets.vertical]).toEqual([5, 10]);
  });
});

describe('a theme states its scale', () => {
  it('answers the 4dp grid where it carries none, as the interface default does', () => {
    expect(photonTheme.spacing, 'transpiled `context.Theme.Spacing` reads this member').toBe(
      SpaceScale.default,
    );
    expect(spaceScaleOf(photonTheme)).toBe(SpaceScale.default);
    expect(IAppTheme.spacing(photonTheme)).toBe(SpaceScale.default);
  });

  it('lays the scale it is given over the theme, as C# With does, and forwards the rest', () => {
    const themed = withSpacing(photonTheme, SpaceScale.onGrid(6));

    expect(themed.spacing?.s4).toBe(24);
    expect(spaceScaleOf(themed).resolve(step('s4'))).toBe(24);
    expect(themed.background).toBe(photonTheme.background);
    expect(
      AppThemeExtensions.with(photonTheme).spacing,
      'a theme laid over states the default too',
    ).toBe(SpaceScale.default);
  });

  it('crosses the bridge only where it is not the default, rung by rung', () => {
    const wire = photonData as unknown as ThemeData;
    expect(wire.spacing, 'the common payload is byte-identical').toBeUndefined();
    expect(
      materializeTheme(wire).spacing,
      'the theme the browser holds carries the default the wire omits',
    ).toBe(SpaceScale.default);

    // The shape the C# ThemeBridge writes for `OnGrid(6)` (ThemeSpacingTests holds its names, order and numbers).
    const six = {
      ...wire,
      spacing: { s1: 6, s2: 12, s3: 18, s4: 24, s5: 30, s6: 36, s8: 48, s10: 60, s12: 72, s16: 96 },
    } as ThemeData;
    const theme = materializeTheme(six);
    expect(theme.spacing?.equals(SpaceScale.onGrid(6))).toBe(true);
    expect(spaceScaleOf(theme).resolve(step('s16'))).toBe(96);
  });
});

describe('what the client reads of a Space the C# side holds as a number', () => {
  it('resolves and writes a literal that crossed as the number it is', () => {
    expect(SpaceScale.default.resolve(12)).toBe(12);
    expect(SpaceScale.onGrid(6).resolve(16)).toBe(16);
    expect(spaceValue(12)).toBe('12px');
    expect(spaceValue(0)).toBe('0');
  });

  it('compares a held distance with a number as the literal it is: default(Space) == 0', async () => {
    const { equals } = await import('../utils/equals');
    expect(equals(new Space(), 0)).toBe(true);
    expect(equals(12, Space.from(12))).toBe(true);
    expect(equals(step('s4'), 16)).toBe(false);
    expect(equals(new Space(), 1)).toBe(false);
  });

  it('calls the static the operators of the C# type become', () => {
    expect(Space.opMultiply(2, step('s2'))).toEqual(step('s2', 2));
    expect(Space.opMultiply(step('s2'), 3)).toEqual(step('s2', 3));
    expect(Space.opMultiply(2, 12)).toEqual(new Space('none', 24));
    expect(Space.opNegate(step('s2'))).toEqual(step('s2', -1));
    expect(Space.opNegate(12)).toEqual(new Space('none', -12));
  });
});

describe('a SpaceScale is built from the config bag a C# initializer lowers to', () => {
  it('takes the rungs it is given and the default for the rest', () => {
    const scale = new SpaceScale({ s4: 20 });
    expect([scale.s1, scale.s4, scale.s16]).toEqual([4, 20, 64]);
    expect(new SpaceScale().equals(SpaceScale.default)).toBe(true);
  });

  it('takes a `with`: the receiver spread into a bag, one rung changed', () => {
    const scale = new SpaceScale({ ...SpaceScale.onGrid(6), s4: 20 });
    expect([scale.s1, scale.s2, scale.s4]).toEqual([6, 12, 20]);
    expect(Object.values(scale).every((rung) => Number.isFinite(rung))).toBe(true);
  });

  it('holds each rung as a float, so two scales compare as C# floats do', () => {
    expect(new SpaceScale({ s1: 0.1 }).s1).toBe(Math.fround(0.1));
    expect(new SpaceScale({ s1: 0.1 }).equals(new SpaceScale({ s1: Math.fround(0.1) }))).toBe(true);
  });
});

describe('the default of an app theme reads nothing of the theme', () => {
  it('answers the 4dp grid for a twin that relies on it, as eqc writes `get spacing()`', () => {
    class AppThemeTwin {
      get spacing() {
        return IAppTheme.spacing(this as never);
      }
    }
    expect(new AppThemeTwin().spacing).toBe(SpaceScale.default);
  });
});

describe('a rung is declared in px even at zero', () => {
  it('writes 0px for a rung, which a calc() needs', async () => {
    const { rungValue } = await import('./lowering/styles');
    expect(rungValue(0)).toBe('0px');
    expect(rungValue(24)).toBe('24px');
  });
});
