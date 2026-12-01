import { afterEach, describe, expect, it } from 'vitest';
import { atomicDeclaration, atomizeEntries } from './style-atomizer';
import { getPhotonTheme, setPhotonTheme } from './photon-context';
import { standardTokenValue, tokenValue } from './css-values';
import { sharedPairTheme } from './shared-pair-theme';

/**
 * The twin's half of `ContrastLevelStylesheetTests.ARoleWhosePairAnotherRoleShares_ReadsItsOwnVariable` (#1951, #2009).
 * A colour written with its More pair holds its Standard pair, so when another role's whole value IS that pair,
 * the map must match a written value whole before it looks inside one, and look for the colours written with a
 * More pair before the plain ones. Looked at the other way round, the plain role's variable was written inside
 * the stepped role's value, and the stepped role never read its own.
 */
describe('a theme colour whose Standard pair another role shares reads its own variable', () => {
  const previous = getPhotonTheme();
  afterEach(() => setPhotonTheme(previous));

  /** The value the atomizer writes for a declaration, read back from the class it hands out. */
  const written = (property: string, value: string) =>
    atomicDeclaration(
      { attributes: { class: atomizeEntries({ [property]: value }).class } },
      property,
    );

  it('alone, and inside a border', () => {
    const theme = sharedPairTheme();
    setPhotonTheme(theme);
    const strong = theme.borderStrong;
    const standard = standardTokenValue(strong);
    expect(strong.moreLight ?? strong.moreDark, 'the stepped role has a More pair').toBeDefined();
    expect(tokenValue(theme.border), 'the plain role is the stepped one’s Standard pair').toBe(
      standard,
    );

    expect(written('border-color', tokenValue(strong))).toBe(
      `var(--eq-color-border-strong, ${standard})`,
    );
    expect(written('border-color', tokenValue(theme.border))).toBe(
      `var(--eq-color-border, ${standard})`,
    );
    // Inside a composite value it is read first too, and the value is read once, start to end, so the
    // fallback is the Standard pair as written, never rewritten again into the plain role's variable (#2009).
    expect(written('border', `1px solid ${tokenValue(strong)}`)).toBe(
      `1px solid var(--eq-color-border-strong, ${standard})`,
    );
    expect(written('border', `1px solid ${tokenValue(theme.border)}`)).toBe(
      `1px solid var(--eq-color-border, ${standard})`,
    );
    expect(
      written(
        'box-shadow',
        `0 0 0 1px ${tokenValue(strong)}, 0 0 0 2px ${tokenValue(theme.border)}`,
      ),
    ).toBe(
      `0 0 0 1px var(--eq-color-border-strong, ${standard}), 0 0 0 2px var(--eq-color-border, ${standard})`,
    );
  });
});
