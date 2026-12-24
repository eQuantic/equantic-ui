/**
 * The colours a section's scope declares, held to C#'s `ThemeColors` (#2310, #2311): a class both producers write is named by
 * its text, so one name or one value out of order would have hydration find no rule of its own. The fixture is what
 * `SubtreeThemeColoursTests` writes, each theme as the bridge hands it over beside what .NET declares for it.
 */

import { describe, expect, it } from 'vitest';
import { photonTheme } from './design-system.generated';
import { materializeTheme, type ThemeData } from './theme-bridge';
import { colorsOf, sameColors } from './theme-colors';
import type { AppTheme } from './value-types';
import fixture from './theme-colours.fixture.json';

type Declared = { theme: string; block: string; textPrimary: string; statesScrollbars: boolean; literals: Record<string, string> };
const cases = Object.entries(fixture as unknown as Record<string, Declared>);
const revived = (declared: Declared): AppTheme => materializeTheme(JSON.parse(declared.theme) as ThemeData);

describe('the colours of a theme are the ones .NET declares', () => {
  it.each(cases)('%s', (_name, declared) => {
    const colors = colorsOf(revived(declared));

    expect(colors.block.split(';')).toEqual(declared.block.split(';'));
    expect(colors.textPrimary).toBe(declared.textPrimary);
    expect(colors.statesScrollbars).toBe(declared.statesScrollbars);
    const variables = new Map(colors.variables);
    for (const [literal, written] of Object.entries(declared.literals)) expect(variables.get(literal) ?? literal, literal).toBe(written);
  });

  it("answers one object for two themes of the same colours, and tells apart each theme's", () => {
    const [photon, material, stated] = cases.map(([, declared]) => revived(declared));

    expect(colorsOf(photon)).toBe(colorsOf(photonTheme));
    expect(sameColors(photon, photonTheme)).toBe(true);
    expect(sameColors(photon, material)).toBe(false);
    expect(sameColors(photon, stated)).toBe(false);
  });
});
