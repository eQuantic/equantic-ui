/**
 * The browser's twin of a colour token that states a pair at each contrast level (#2480): the same answers as C#'s
 * `ColorToken` at Standard, Medium and More, in either order of the two calls, equality by what the token paints, and
 * what `toJSON` writes for each of the six shapes of the wire's rule (design.md, "Measured", 5). The C# half is
 * `ATokenStepsUpAtEachContrastLevelTests`, and the two are run against each other by `ColorTokenMembersConformanceTests`.
 */

import { describe, expect, it } from 'vitest';
import { tokenValue } from './css-values';
import photonData from './theme-bridge.photon.json';
import { materializeTheme, type ThemeData } from './theme-bridge';
import { ReferenceTones } from './reference-tones';
import type { ColorValue } from './nodes';
import { ColorToken, Point } from './value-types';
import { equals } from '../utils/equals';

const rgb = (r: number, g: number, b: number): ColorValue => ({ r, g, b, a: 255 });
const A = rgb(0x10, 0x20, 0x30);
const B = rgb(0xe0, 0xd0, 0xc0);
const C = rgb(0x11, 0x44, 0x77);
const D = rgb(0xaa, 0xbb, 0xcc);
const E = rgb(0x01, 0x02, 0x03);
const F = rgb(0xfe, 0xfd, 0xfc);

const sixLegs = () => new ColorToken(A, B).withMedium(C, D).withMore(E, F);

describe('a token states a pair at each level', () => {
  it('gives the same token in either order', () => {
    const mediumFirst = new ColorToken(A, B).withMedium(C, D).withMore(E, F);
    const moreFirst = new ColorToken(A, B).withMore(E, F).withMedium(C, D);

    expect(moreFirst.equals(mediumFirst)).toBe(true);
    for (const token of [mediumFirst, moreFirst]) {
      expect(token.resolve('light', 'medium')).toEqual(C);
      expect(token.resolve('light', 'more')).toEqual(E);
      expect(token.resolve('dark', 'medium')).toEqual(D);
      expect(token.resolve('dark', 'more')).toEqual(F);
      expect(token.resolve('light', 'standard')).toEqual(A);
    }
  });

  it('answers its More pair at Medium when it states only More', () => {
    const token = new ColorToken(A, B).withMore(E, F);
    expect(token.resolve('light', 'medium')).toEqual(E);
    expect(token.mediumDark).toEqual(F);
    expect(token.differsAtMedium).toBe(false);
  });

  it('answers its Medium pair at More when it states only Medium, never dropping back to Standard', () => {
    const token = new ColorToken(A, B).withMedium(C, D);
    expect(token.resolve('light', 'more')).toEqual(C);
    expect(token.resolve('dark', 'more')).toEqual(D);
    expect(token.differsAtMore).toBe(true);
  });

  it('keeps a Medium pair stated equal to Standard, for a token that steps up at More alone', () => {
    const token = new ColorToken(A, B).withMedium(A, B).withMore(E, F);
    expect([token.resolve('light', 'standard'), token.resolve('light', 'medium'), token.resolve('light', 'more')]).toEqual([A, A, E]);
    expect(new ColorToken(A, B).withMore(E, F).withMedium(A, B).equals(token)).toBe(true);
  });

  it('keeps a More leg stated equal to its Standard one', () => {
    const token = new ColorToken(A, B).withMore(A, F).withMedium(C, D);
    expect(token.resolve('light', 'more')).toEqual(A);
    expect(token.resolve('dark', 'more')).toEqual(F);
    expect(token.resolve('light', 'medium')).toEqual(C);
  });

  it('answers Standard at every level when it states nothing above it', () => {
    const token = new ColorToken(A, B);
    for (const level of ['standard', 'medium', 'more'] as const) {
      expect(token.resolve('light', level)).toEqual(A);
      expect(token.resolve('dark', level)).toEqual(B);
    }
    expect([token.differsAtMore, token.differsAtMedium]).toEqual([false, false]);
  });

  it('reads a pair that arrives with one leg as the leg the token answers without it', () => {
    const token = new ColorToken(A, B, E, undefined, undefined, D);
    expect([token.moreLight, token.moreDark]).toEqual([E, D]);
    expect([token.mediumLight, token.mediumDark]).toEqual([E, D]);
  });
});

describe('two tokens are equal when they paint the same', () => {
  it('ignores a Medium pair stated equal to the More one', () => {
    const stated = new ColorToken(A, B).withMore(E, F).withMedium(E, F);
    const plain = new ColorToken(A, B).withMore(E, F);
    expect(stated.equals(plain)).toBe(true);
    expect(stated.getHashCode()).toBe(plain.getHashCode());
    expect(new ColorToken(A, B).withMore(A, B).equals(new ColorToken(A, B))).toBe(true);
  });

  it('tells two tokens that differ at one level apart', () => {
    const other = new ColorToken(A, B).withMedium(C, rgb(1, 1, 1)).withMore(E, F);
    expect(other.equals(sixLegs())).toBe(false);
  });

  it('answers false against a value of another type, as .NET does, and never throws', () => {
    const token = sixLegs();
    for (const other of [new Point(1, 2), {}, 'text', 5, null, undefined]) expect(token.equals(other)).toBe(false);
    expect(equals(token, new Point(1, 2))).toBe(false);
    expect(equals(new Point(1, 2), token)).toBe(false);
  });

  it('is equal to a token built anew from what it answers', () => {
    const token = sixLegs();
    const again = new ColorToken(token.light, token.dark).withMore(token.moreLight, token.moreDark).withMedium(token.mediumLight, token.mediumDark);
    expect(again.equals(token)).toBe(true);
    expect(again.getHashCode()).toBe(token.getHashCode());
  });
});

describe('a token derived from another keeps every level', () => {
  const legs = (t: ColorToken) => [t.light, t.dark, t.moreLight, t.moreDark, t.mediumLight, t.mediumDark];

  it('scales the alpha of all six legs', () => {
    const half = sixLegs().withOpacity(0.5);
    expect(legs(half).map((c) => c.a)).toEqual([128, 128, 128, 128, 128, 128]);
    expect(legs(half).map(({ r, g, b }) => [r, g, b])).toEqual(legs(sixLegs()).map(({ r, g, b }) => [r, g, b]));
  });

  it('takes the midpoint of all six legs', () => {
    const other = new ColorToken(rgb(0, 0, 0), rgb(10, 0, 0)).withMedium(rgb(20, 0, 0), rgb(30, 0, 0)).withMore(rgb(40, 0, 0), rgb(50, 0, 0));
    const middle = sixLegs().midpointWith(other);
    expect(legs(middle).map((c) => c.r)).toEqual(legs(sixLegs()).map((c, i) => (c.r + legs(other)[i].r + 1) >> 1));
  });
});

describe('what a token writes for the wire, by the fewest legs that say it (C# EqJson)', () => {
  const shapes: [string, ColorToken, string[]][] = [
    ['flat', new ColorToken(A, B), ['light', 'dark']],
    ['states only More', new ColorToken(A, B).withMore(E, F), ['light', 'dark', 'moreLight', 'moreDark']],
    ['states only Medium', new ColorToken(A, B).withMedium(C, D), ['light', 'dark', 'moreLight', 'moreDark']],
    ['states both', sixLegs(), ['light', 'dark', 'moreLight', 'moreDark', 'mediumLight', 'mediumDark']],
    [
      'steps up at More alone',
      new ColorToken(A, B).withMedium(A, B).withMore(E, F),
      ['light', 'dark', 'moreLight', 'moreDark', 'mediumLight', 'mediumDark'],
    ],
    [
      'has its More pair back at Standard',
      new ColorToken(A, B).withMedium(C, D).withMore(A, B),
      ['light', 'dark', 'moreLight', 'moreDark', 'mediumLight', 'mediumDark'],
    ],
  ];

  for (const [name, token, keys] of shapes)
    it(`writes ${keys.length === 2 ? 'two' : keys.length === 4 ? 'four' : 'six'} legs for a token that ${name}, and reads them back equal`, () => {
      const written = token.toJSON() as Record<string, ColorValue>;
      expect(Object.keys(written)).toEqual(keys);
      const back = new ColorToken(written.light, written.dark, written.moreLight, written.moreDark, written.mediumLight, written.mediumDark);
      expect(back.equals(token)).toBe(true);
    });
});

describe('the printed form lists every public member, in the order C# declares them', () => {
  it('puts the Medium members after DiffersAtMore', () => {
    const text = sixLegs().toString();
    const order = ['Light', 'Dark', 'MoreLight', 'MoreDark', 'DiffersAtMore', 'MediumLight', 'MediumDark', 'DiffersAtMedium'].map((n) => text.indexOf(`${n} = `));
    expect(order.every((at) => at >= 0)).toBe(true);
    expect([...order].sort((a, b) => a - b)).toEqual(order);
  });
});

describe('the web writes a colour from its Standard and More pairs alone', () => {
  it('lowers a token with a Medium pair of its own to the text it lowers to without it', () => {
    const withMedium = new ColorToken(A, B).withMedium(C, D).withMore(E, F);
    const without = new ColorToken(A, B).withMore(E, F);
    expect(tokenValue(withMedium)).toBe(tokenValue(without));
  });

  it('writes a token that states only Medium with its Medium pair as the one painted at More', () => {
    const value = tokenValue(new ColorToken(A, B).withMedium(C, D));
    expect(value).toBe(tokenValue(new ColorToken(A, B).withMore(C, D)));
    expect(value).toContain('--eq-on-more');
  });
});

describe('the theme bridge reads a token of two, four or six colours', () => {
  const tuple = (c: ColorValue) => [c.r, c.g, c.b, c.a];
  for (const [name, token, keys] of shapes_for_bridge()) {
    it(`revives a token that ${name} equal to what was written`, () => {
      const written = token.toJSON() as Record<string, ColorValue>;
      const colours = keys.map((key) => tuple(written[key]));
      const data = photonData as unknown as { surfaces: Record<string, unknown> };
      const theme = materializeTheme({ ...data, surfaces: { ...data.surfaces, border: colours } } as unknown as ThemeData);

      expect(colours.length).toBe(keys.length);
      expect(theme.border.equals(token)).toBe(true);
      expect(theme.border.resolve('light', 'medium')).toEqual(token.resolve('light', 'medium'));
      expect(theme.border.resolve('dark', 'more')).toEqual(token.resolve('dark', 'more'));
    });
  }
});

function shapes_for_bridge(): [string, ColorToken, string[]][] {
  const four = ['light', 'dark', 'moreLight', 'moreDark'];
  const six = [...four, 'mediumLight', 'mediumDark'];
  return [
    ['is flat,', new ColorToken(A, B), ['light', 'dark']],
    ['states only More,', new ColorToken(A, B).withMore(E, F), four],
    ['states only Medium,', new ColorToken(A, B).withMedium(C, D), four],
    ['states both,', sixLegs(), six],
    ['steps up at More alone,', new ColorToken(A, B).withMedium(A, B).withMore(E, F), six],
    ['has its More pair back at Standard,', new ColorToken(A, B).withMedium(C, D).withMore(A, B), six],
  ];
}

describe('a reference tone at the middle level', () => {
  it('is derived against the surface\'s Medium legs and reaches 4.5:1 against them', () => {
    const surface = new ColorToken(rgb(255, 255, 255), rgb(18, 18, 18))
      .withMore(rgb(255, 255, 255), rgb(0, 0, 0))
      .withMedium(rgb(244, 232, 208), rgb(64, 64, 72));
    const hues = [new ColorToken(rgb(0x4c, 0xaf, 0x50), rgb(0x80, 0xc0, 0x80))];
    const luminance = (c: ColorValue) => {
      const lin = (v: number) => (v / 255 <= 0.04045 ? v / 255 / 12.92 : Math.pow((v / 255 + 0.055) / 1.055, 2.4));
      return 0.2126 * lin(c.r) + 0.7152 * lin(c.g) + 0.0722 * lin(c.b);
    };
    const ratio = (a: ColorValue, b: ColorValue) => (Math.max(luminance(a), luminance(b)) + 0.05) / (Math.min(luminance(a), luminance(b)) + 0.05);

    const [tone] = ReferenceTones.derive(hues, surface);

    expect(tone.differsAtMedium).toBe(true);
    for (const mode of ['light', 'dark'] as const)
      for (const level of ['standard', 'medium', 'more'] as const)
        expect(ratio(tone.resolve(mode, level), surface.resolve(mode, level)), `${mode} at ${level}`).toBeGreaterThanOrEqual(4.5);
  });
});
