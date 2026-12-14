/**
 * The twin of the C# `ReferenceTonesTwinTests` (#989, 7d): the fixture the C# derivation wrote, replayed through the
 * browser's own arithmetic, the 8-bit colour of every leg of every tone equal. A theme built in the browser, a `Theme`
 * section's, derives the tones a formula's references are drawn in as Photon does for the same theme. Regenerate the
 * fixture with EQ_UPDATE_REFERENCE_TONES_FIXTURE=1 on that test.
 */

import { describe, expect, it } from 'vitest';
import fixture from './reference-tones.fixture.json';
import { ReferenceTones } from './reference-tones';
import { SheetTheme } from './sheet-theme';
import { photonTheme } from './design-system.generated';
import { Color, ColorToken, type AppTheme } from './value-types';

const colour = (hex: string) => ({
  r: parseInt(hex.slice(1, 3), 16),
  g: parseInt(hex.slice(3, 5), 16),
  b: parseInt(hex.slice(5, 7), 16),
  a: parseInt(hex.slice(7, 9), 16),
});

const token = (written: string): ColorToken => {
  const [light, dark, moreLight, moreDark] = written.split(' ').map(colour);
  return new ColorToken(light, dark, moreLight, moreDark);
};

/** A token as the fixture writes it: its four legs. */
const written = (t: ColorToken): string =>
  [t.light, t.dark, t.moreLight ?? t.light, t.moreDark ?? t.dark]
    .map((c) => '#' + [c.r, c.g, c.b, c.a].map((v) => v.toString(16).padStart(2, '0')).join(''))
    .join(' ');

describe('the reference tones (C# ReferenceTonesTwinTests cross-pin)', () => {
  it('derives every case of the fixture as the C# derivation does, leg for leg', () => {
    expect(fixture.cases.length).toBeGreaterThanOrEqual(8);
    for (const c of fixture.cases) {
      const tones = ReferenceTones.derive(c.hues.map(token), token(c.surface));
      expect(tones.map(written), c.name).toEqual(c.tones);
    }
  });

  it("keeps the derivations by the hues' and the surface's values, for lists rebuilt per access and for two themes in turn", () => {
    const series = photonTheme.data.series;
    const light = new ColorToken(Color.fromRgb(0xff, 0xff, 0xff), Color.fromRgb(0x14, 0x18, 0x1e));
    const dark = new ColorToken(Color.fromRgb(0x20, 0x20, 0x20), Color.fromRgb(0xe0, 0xe0, 0xe0));

    const first = ReferenceTones.derive([...series], light);
    const other = ReferenceTones.derive([...series], dark);

    expect(ReferenceTones.derive([...series], light), 'the same values in a list built anew').toBe(first);
    expect(ReferenceTones.derive([...series], dark), "and the other theme's answer was kept beside it").toBe(other);
    expect(other.map(written), 'the surfaces answer different tones, so a cache that ignored the surface fails').not.toEqual(
      first.map(written),
    );
    expect(ReferenceTones.derive(series.slice(1), light), 'a list of other hues is another question').toHaveLength(
      series.length - 1,
    );
  });

  it('holds the fixture to cases the walk moves and cases it keeps', () => {
    const sweep = fixture.cases.find((c) => c.name.startsWith('sweep over white'))!;
    const moved = sweep.tones.filter((tone, i) => tone !== sweep.hues[i]).length;
    expect(moved).toBeGreaterThan(20);
    expect(sweep.tones.length - moved).toBeGreaterThan(5);
  });

  it('answers a theme that names no tones with the ones derived from its series over its surface', () => {
    const section = { ...photonTheme, sheet: null } as unknown as AppTheme;
    const photon = fixture.cases.find((c) => c.name === 'Photon')!;
    expect(SheetTheme.referencesOf(section).map(written)).toEqual(photon.tones);
    // The generated Photon theme is the C# one: it names no sheet slot, as C# `PhotonTheme.Instance.Sheet` is null.
    expect(photonTheme.sheet ?? null).toBeNull();
    expect(SheetTheme.referencesOf(photonTheme).map(written)).toEqual(photon.tones);
  });

  it("derives against the slot's own cell background when it names one, and takes tones it names as they are", () => {
    const dark = new ColorToken(Color.fromRgb(0x14, 0x18, 0x1e));
    const onDark = { ...photonTheme, sheet: new SheetTheme({ cellBackground: dark }) } as unknown as AppTheme;
    const derived = SheetTheme.referencesOf(onDark);
    expect(derived.map(written)).toEqual(ReferenceTones.derive(photonTheme.data.series, dark).map(written));
    expect(derived.map(written)).not.toEqual(SheetTheme.referencesOf(photonTheme).map(written));

    const named = [new ColorToken(Color.fromRgb(1, 2, 3))];
    const own = { ...photonTheme, sheet: new SheetTheme({ references: named }) } as unknown as AppTheme;
    expect(SheetTheme.referencesOf(own)).toBe(named);
  });
});
