/**
 * TypeStyle's scaling, as its C# original computes it (#343): `TypeScaling` in its three forms, the one resolution
 * (`scaledSize`, `scaledLineHeight`, `scaledTracking`) in single precision and with no step, and what each refuses,
 * in the words .NET uses. Every expected value was measured on .NET (`TypeStyle.ScaledSize` and `ScaledLineHeight`
 * written with the digits a single prints), and a transpiled twin that asks either one (the code editor's completion
 * list sizes its documentation by the line box) gets the number the native host draws with.
 */

import { describe, expect, it } from 'vitest';
import { withPatch } from '../utils/with-patch';
import { hydrate, type HydrationSpec } from '../utils/hydrate';
import { typeStyle, type TypeTuple } from './theme-slots';
import { TypeScale, TypeScaling, TypeStop, TypeStyle } from './value-types';
import { enumRestorer, singleRestorer } from '../utils/hydrate-scalars';

/** A .NET single as the browser holds it. */
const f = Math.fround;
const at = (factor: number) => TypeScale.proportional(factor);

/** The handoff's ten roles, as `PhotonTheme` states them. */
const roles: Record<string, TypeStyle> = {
  display: new TypeStyle(34, 40, 'extraBold', -0.4, TypeScaling.linear(0.3, 1.15)),
  heading: new TypeStyle(28, 34, 'bold', -0.3, TypeScaling.linear(0.5, 1.4)),
  title: new TypeStyle(20, 26, 'semiBold', -0.2, TypeScaling.linear(0.8, 1.6)),
  bodyL: new TypeStyle(17, 24, 'regular', 0, TypeScaling.linear(1, 2)),
  bodyM: new TypeStyle(15, 20, 'regular', 0, TypeScaling.linear(1, 2)),
  label: new TypeStyle(13, 16, 'semiBold', 0.1, TypeScaling.linear(1, 2)),
  caption: new TypeStyle(12, 16, 'medium', 0.2, TypeScaling.linear(1, 2)),
  titleSmall: new TypeStyle(15, 20, 'bold', -0.1, TypeScaling.linear(0.8, 1.6)),
  labelSmall: new TypeStyle(11, 15, 'medium', 0.1, TypeScaling.linear(1, 2)),
  overline: new TypeStyle(10, 14, 'extraBold', 1, TypeScaling.linear(0.6, 1.4)),
};

const handoff: [string, number, number, number][] = [
    ['display', 1, f(34), f(40)],
    ['display', 1.3, f(37.06), f(43.600002)],
    ['display', 2, f(39.1), f(46)],
    ['display', 3, f(39.1), f(46)],
    ['heading', 1, f(28), f(34)],
    ['heading', 1.3, f(32.2), f(39.1)],
    ['heading', 2, f(39.2), f(47.6)],
    ['heading', 3, f(39.2), f(47.6)],
    ['title', 1, f(20), f(26)],
    ['title', 1.3, f(24.8), f(32.24)],
    ['title', 2, f(32), f(41.600002)],
    ['title', 3, f(32), f(41.600002)],
    ['bodyL', 1, f(17), f(24)],
    ['bodyL', 1.3, f(22.099998), f(31.199999)],
    ['bodyL', 2, f(34), f(48)],
    ['bodyL', 3, f(34), f(48)],
    ['bodyM', 1, f(15), f(20)],
    ['bodyM', 1.3, f(19.5), f(26)],
    ['bodyM', 2, f(30), f(40)],
    ['bodyM', 3, f(30), f(40)],
    ['label', 1, f(13), f(16)],
    ['label', 1.3, f(16.9), f(20.8)],
    ['label', 2, f(26), f(32)],
    ['label', 3, f(26), f(32)],
    ['caption', 1, f(12), f(16)],
    ['caption', 1.3, f(15.599999), f(20.8)],
    ['caption', 2, f(24), f(32)],
    ['caption', 3, f(24), f(32)],
    ['titleSmall', 1, f(15), f(20)],
    ['titleSmall', 1.3, f(18.6), f(24.8)],
    ['titleSmall', 2, f(24), f(32)],
    ['titleSmall', 3, f(24), f(32)],
    ['labelSmall', 1, f(11), f(15)],
    ['labelSmall', 1.3, f(14.299999), f(19.5)],
    ['labelSmall', 2, f(22), f(30)],
    ['labelSmall', 3, f(22), f(30)],
    ['overline', 1, f(10), f(14)],
    ['overline', 1.3, f(11.799999), f(16.519999)],
    ['overline', 2, f(14), f(19.6)],
    ['overline', 3, f(14), f(19.6)],
];

/** The twelve text sizes of Apple's scale as factors, each computed in single precision as the iOS shell reports it. */
const appleFactors = [14, 15, 16, 17, 19, 21, 23, 28, 33, 40, 47, 53].map((size) => f(size / 17));

function apple(size: number, lineHeight: number, sizes: number[], lines: number[]): TypeStyle {
  return new TypeStyle(
    size,
    lineHeight,
    'regular',
    0,
    TypeScaling.stops(appleFactors.map((factor, i) => new TypeStop(factor, sizes[i], lines[i]))),
  );
}

const body = apple(17, 22, [14, 15, 16, 17, 19, 21, 23, 28, 33, 40, 47, 53], [19, 20, 21, 22, 24, 26, 29, 34, 40, 48, 56, 62]);
const largeTitle = apple(34, 41, [31, 32, 33, 34, 36, 38, 40, 44, 48, 52, 56, 60], [38, 39, 40, 41, 43, 46, 48, 52, 57, 61, 66, 70]);
const caption2 = apple(11, 13, [11, 11, 11, 11, 13, 15, 17, 20, 24, 29, 34, 40], [13, 13, 13, 13, 18, 20, 22, 25, 30, 35, 41, 48]);

describe('TypeStyle under the person\'s text size', () => {
  it.each(handoff)('sets the handoff\'s %s at a factor of %s as .NET does', (role, factor, size, lineHeight) => {
    expect(roles[role].scaledSize(at(factor))).toBe(size);
    expect(roles[role].scaledLineHeight(at(factor))).toBe(lineHeight);
  });

  const thirteen = new TypeStyle(13, 16.5, 'regular', 0, TypeScaling.linear(1, 1.3));
  it.each([
    [0.2, 6.5, 8.25],
    [1.15, 14.95, 18.975],
    [1.237, 16.081, 20.4105],
    [3, 16.9, 21.449999],
  ])('scales a 13 on 16.5 at a factor of %s as .NET does', (factor, size, lineHeight) => {
    expect(thirteen.scaledSize(at(factor))).toBe(f(size));
    expect(thirteen.scaledLineHeight(at(factor))).toBe(f(lineHeight));
  });

  it('rounds a size to no step', () => {
    // A half-dp step wrote 36.5 here, and the browser computes 36.55.
    expect(new TypeStyle(34, 40, 'bold', 0, TypeScaling.linear(0.3, 1.15)).scaledSize(at(1.25))).toBe(f(36.550003));
  });

  it('leaves a linear growth\'s tracking as it is, and a platform style\'s at its ratio to the size', () => {
    expect(roles.display.scaledTracking(at(2))).toBe(f(-0.4));
    expect(new TypeStyle(16, 20, 'regular', 0.5, TypeScaling.platform).scaledTracking(at(1.5))).toBe(f(0.75));
  });

  it('grows a style that states nothing by the platform\'s curve', () => {
    const style = TypeStyle.ofSize(16, 'regular', 0, TypeScaling.platform);
    expect(style.scaling).toBe(TypeScaling.platform);
    expect(style.scaledSize(at(1.5))).toBe(24);
    expect(style.scaledLineHeight(at(1.5))).toBe(30);
    expect(style.scaledSize(at(3))).toBe(48);
  });

  it('sets a fixed style at its own size at every text size', () => {
    const style = new TypeStyle(12, 16, 'regular', 0.2, TypeScaling.fixed);
    expect(style.scaledSize(at(2))).toBe(12);
    expect(style.scaledLineHeight(at(2))).toBe(16);
    expect(TypeScaling.fixed.equals(TypeScaling.linear(0, 1))).toBe(true);
  });
});

describe('TypeStyle under a platform that sizes type by a function of its own', () => {
  // Android's converter at a font scale of 1.3, as far as these two sizes go.
  const android13 = TypeScale.ofPlatform(1.3, (size) => (size === 14 ? 18.8 : size === 45 ? 45 : size * 1.3));

  it('sets a platform style at the function\'s answer and its line box at its ratio', () => {
    const small = new TypeStyle(14, 20, 'regular', 0.25, TypeScaling.platform);
    const display = new TypeStyle(45, 52, 'regular', 0, TypeScaling.platform);
    expect(small.scaledSize(android13)).toBe(f(18.8));
    expect(small.scaledLineHeight(android13)).toBe(f(26.857143));
    expect(small.scaledTracking(android13)).toBe(f(0.33571428));
    expect(display.scaledSize(android13)).toBe(45);
    expect(display.scaledLineHeight(android13)).toBe(52);
  });

  it('is ignored by a linear style', () => {
    expect(new TypeStyle(14, 20, 'regular', 0, TypeScaling.linear(1, 2)).scaledSize(android13)).toBe(f(18.199999));
  });
});

describe('TypeStyle by stops', () => {
  it('is set at its table at all twelve text sizes', () => {
    const sets: [TypeStyle, number[], number[]][] = [
      [body, [14, 15, 16, 17, 19, 21, 23, 28, 33, 40, 47, 53], [19, 20, 21, 22, 24, 26, 29, 34, 40, 48, 56, 62]],
      [largeTitle, [31, 32, 33, 34, 36, 38, 40, 44, 48, 52, 56, 60], [38, 39, 40, 41, 43, 46, 48, 52, 57, 61, 66, 70]],
      [caption2, [11, 11, 11, 11, 13, 15, 17, 20, 24, 29, 34, 40], [13, 13, 13, 13, 18, 20, 22, 25, 30, 35, 41, 48]],
    ];
    for (const [style, sizes, lines] of sets) {
      appleFactors.forEach((factor, i) => {
        expect(style.scaledSize(at(factor))).toBe(sizes[i]);
        expect(style.scaledLineHeight(at(factor))).toBe(lines[i]);
      });
    }
  });

  it('is set on the line between two stops, and at the ends past them', () => {
    expect(body.scaledSize(at(1.25))).toBe(21.25);
    expect(body.scaledLineHeight(at(1.25))).toBe(26.375);
    expect([body.scaledSize(at(0.5)), body.scaledLineHeight(at(0.5))]).toEqual([14, 19]);
    expect([body.scaledSize(at(4)), body.scaledLineHeight(at(4))]).toEqual([53, 62]);
  });

  it('sets a three-stop table as .NET does', () => {
    const style = new TypeStyle(
      16, 20, 'regular', 0, TypeScaling.stops([new TypeStop(0.5, 10, 12), new TypeStop(1, 16, 20), new TypeStop(2, 24, 28)]),
    );
    expect([0.75, 1, 1.5].map((factor) => style.scaledSize(at(factor)))).toEqual([13, 16, 20]);
    expect([0.75, 1, 1.5].map((factor) => style.scaledLineHeight(at(factor)))).toEqual([16, 20, 24]);
  });

  it('refuses a table whose stop at 1 is not the style\'s own', () => {
    const table = TypeScaling.stops([new TypeStop(1, 17, 22), new TypeStop(2, 30, 36)]);
    expect(() => new TypeStyle(16, 22, 'regular', 0, table)).toThrow(/stop at a factor of 1 is 17 on 22, and the style is 16 on 22/);
    expect(() => new TypeStyle(17, 20, 'regular', 0, table)).toThrow(/17 on 22, and the style is 17 on 20/);
    // A `with` that sets the scaling runs C#'s accessor, and one that sets the size alone does not.
    const platform = new TypeStyle(16, 22, 'regular');
    expect(() => withPatch(platform, { scaling: table })).toThrow(/17 on 22, and the style is 16 on 22/);
    expect(withPatch(new TypeStyle(17, 22, 'regular', 0, table), { size: 20 }).size).toBe(20);
  });

  it('scales the table with the size, and builds a style from it', () => {
    const doubled = body.withSize(34);
    expect([doubled.size, doubled.lineHeight]).toEqual([34, 44]);
    expect(doubled.scaledSize(at(f(53 / 17)))).toBe(106);
    expect(doubled.scaledLineHeight(at(f(53 / 17)))).toBe(124);
    const built = TypeStyle.ofSize(1, 'medium', 0.1, TypeScaling.platform).withStops([new TypeStop(1, 17, 22), new TypeStop(2, 30, 36)]);
    expect([built.size, built.lineHeight, built.weight]).toEqual([17, 22, 'medium']);
    expect(built.scaledSize(at(1.5))).toBe(23.5);
  });

  it('refuses a size that follows the window', () => {
    expect(() => body.withFluidSize(34, 4.2, 54)).toThrow(/grows by stops/);
  });
});

describe('a size that follows the window', () => {
  const heading = TypeStyle.ofSize(40, 'bold', 0, TypeScaling.platform).withFluidSize(34, f(4.2), 54);

  it.each([
    [400, 51, 63.75],
    [1500, 62.999996, 78.74999],
    [2400, 81, 101.25],
  ])('grows at its two ends in a window %s dp wide', (window, size, lineHeight) => {
    const drawn = heading.atWindow(window, at(1.5));
    expect(drawn.size).toBe(f(size));
    expect(drawn.lineHeight).toBe(f(lineHeight));
    expect(drawn.fluid).toBeNull();
    expect(drawn.scaling.equals(TypeScaling.fixed)).toBe(true);
  });

  it('is set at its ceiling, grown, where no window is known', () => {
    expect(heading.scaledSize(at(1.5))).toBe(81);
  });
});

describe('a table whose numbers are not exact in binary (#343, the preship review)', () => {
  it('holds the single a size that crossed as text is, so a table at 13.6 on 16.4 materializes', () => {
    const style = typeStyle([13.6, 16.4, 'regular', 0, [[1, 13.6, 16.4], [2, 20, 24]]] as unknown as TypeTuple);

    expect(style.size).toBe(f(13.6));
    expect(style.lineHeight).toBe(f(16.4));
    expect(style.scaledSize(at(1))).toBe(f(13.6));
    expect(style.scaledLineHeight(at(1))).toBe(f(16.4));
  });

  it('holds singles in the constructor, so withSize of a size that is not one still finds its stop', () => {
    const resized = body.withSize(13.6);

    expect(resized.size).toBe(f(13.6));
    expect(resized.scaledSize(at(1))).toBe(f(13.6));
  });

  it('hands singles from the hydration of a scaling, as the compiler describes it', () => {
    const spec = {
      of: TypeScaling,
      members: { kind: enumRestorer, growth: singleRestorer, ceiling: singleRestorer, table: [{ of: TypeStop, members: { scale: singleRestorer, size: singleRestorer, lineHeight: singleRestorer } }] },
    } as unknown as HydrationSpec;
    const wire = { kind: 'stops', growth: 0, ceiling: null, table: [{ scale: 1, size: 13.6, lineHeight: 16.4 }, { scale: 1.2, size: 17.6, lineHeight: 20.2 }] };

    const hydrated = hydrate(wire, spec) as TypeScaling;

    expect(hydrated.table![0].size).toBe(f(13.6));
    expect(hydrated.equals(TypeScaling.stops([new TypeStop(1, 13.6, 16.4), new TypeStop(1.2, 17.6, 20.2)]))).toBe(true);
    const linear = hydrate({ kind: 'linear', growth: 0.3, ceiling: 1.15, table: null }, spec) as TypeScaling;
    expect(linear.equals(TypeScaling.linear(0.3, 1.15))).toBe(true);
  });
});

describe('WithSize over a table with flat rows (#343, the preship review)', () => {
  // Apple's Caption 2 states 11/13 at four sizes: a line box rounded at one stop and not at its neighbours broke the order.
  it.each([12, 14, 15, 20])('resizes Caption 2 to %s, and keeps its table in order', (size) => {
    const resized = caption2.withSize(size);

    expect(resized.size).toBe(size);
    expect(resized.scaledSize(at(1))).toBe(size);
    expect(resized.scaledLineHeight(at(1))).toBe(resized.lineHeight);
    const table = resized.scaling.table!;
    for (let i = 1; i < table.length; i++) {
      expect(table[i].size).toBeGreaterThanOrEqual(table[i - 1].size);
      expect(table[i].lineHeight).toBeGreaterThanOrEqual(table[i - 1].lineHeight);
    }
    // the four stops that were as the style's own are the new size, exactly, and their line boxes are one
    expect(new Set(table.slice(0, 4).map((stop) => stop.size))).toEqual(new Set([size]));
    expect(new Set(table.slice(0, 4).map((stop) => stop.lineHeight)).size).toBe(1);
  });
});

describe('what the scaling types refuse', () => {
  it('refuses a growth that cannot be, in the words .NET uses', () => {
    const growth = /A growth must be a finite number from 0 to under 2: .* from 2 on no size is left at the smallest factor, 0.5\./;
    expect(() => TypeScaling.linear(-1, 2)).toThrow(growth);
    expect(() => TypeScaling.linear(Number.POSITIVE_INFINITY)).toThrow(growth);
    // WinUI's formula can state a growth past 2 for a small size, and 0.5 would then set it at a negative size.
    expect(() => TypeScaling.linear(2.5)).toThrow(growth);
    // At 2 itself the size is 0 there: a text nobody can see.
    expect(() => TypeScaling.linear(2)).toThrow(growth);
    expect(TypeScaling.linear(1.9).growth).toBe(Math.fround(1.9));
    expect(() => TypeScaling.linear(1, 0.5)).toThrow('A ceiling must be at least 1.');
    expect(() => TypeScaling.linear(1, Number.NaN)).toThrow('A ceiling must be at least 1.');
  });

  it('refuses a table that cannot be, saying what is wrong', () => {
    expect(() => TypeScaling.stops([])).toThrow('A table of stops needs at least one stop.');
    expect(() => TypeScaling.stops([new TypeStop(0.8, 14, 19), new TypeStop(1.2, 19, 24)])).toThrow('The table states no size at a factor of 1.');
    expect(() => TypeScaling.stops([new TypeStop(0, 14, 19), new TypeStop(1, 17, 22)])).toThrow('Stop 0 states a factor that is not a finite number above 0.');
    expect(() => TypeScaling.stops([new TypeStop(1, 17, 22), new TypeStop(0.9, 14, 19)])).toThrow(
      'The factors of the stops must strictly ascend, and stop 1 does not.',
    );
    expect(() => TypeScaling.stops([new TypeStop(1, 17, 22), new TypeStop(2, 16, 30)])).toThrow(
      "A size must not be smaller than the one before it, and stop 1's is.",
    );
    expect(() => TypeScaling.stops([new TypeStop(1, 17, 22), new TypeStop(2, 30, 20)])).toThrow(
      "A line height must not be smaller than the one before it, and stop 1's is.",
    );
    expect(() => TypeScaling.stops([new TypeStop(1, 0, 22)])).toThrow('Stop 0 states a size that is not a finite number above 0.');
    expect(() => TypeScaling.stops([new TypeStop(1, 17, Number.NaN)])).toThrow('Stop 0 states a line height that is not a finite number above 0.');
  });

  it('refuses a type scale that cannot be', () => {
    expect(() => TypeScale.proportional(0)).toThrow('The type scale must be a finite number above 0.');
    expect(() => TypeScale.ofPlatform(Number.NaN, (size) => size)).toThrow('The type scale must be a finite number above 0.');
  });

  it('compares two scalings by their table, and two type scales by their factor and function', () => {
    const one = TypeScaling.stops([new TypeStop(1, 17, 22), new TypeStop(2, 30, 36)]);
    expect(one.equals(TypeScaling.stops([new TypeStop(1, 17, 22), new TypeStop(2, 30, 36)]))).toBe(true);
    expect(one.equals(TypeScaling.stops([new TypeStop(1, 17, 22), new TypeStop(2, 31, 36)]))).toBe(false);
    expect(TypeScaling.linear(1).equals(TypeScaling.linear(1, Number.POSITIVE_INFINITY))).toBe(true);
    expect(TypeScaling.linear(1).ceiling).toBeNull();
    const platform = (size: number) => size * 2;
    expect(TypeScale.ofPlatform(1.3, platform).equals(TypeScale.ofPlatform(1.3, platform))).toBe(true);
    expect(TypeScale.ofPlatform(1.3, platform).equals(TypeScale.proportional(1.3))).toBe(false);
    expect(TypeScale.none.equals(TypeScale.proportional(1))).toBe(true);
    expect(TypeScale.proportional(1.5).sizeOf(16)).toBe(24);
  });
});
