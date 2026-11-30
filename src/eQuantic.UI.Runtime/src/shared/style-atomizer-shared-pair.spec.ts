import { afterEach, describe, expect, it } from 'vitest';
import { atomicDeclaration, atomizeEntries } from './style-atomizer';
import { photonTheme } from './design-system.generated';
import { getPhotonTheme, setPhotonTheme } from './photon-context';
import { ColorToken, type AppTheme } from './value-types';
import { standardTokenValue, tokenValue } from './css-values';

/**
 * The twin's half of `ContrastLevelStylesheetTests.ARoleWhosePairAnotherRoleShares_ReadsItsOwnVariable` (#1951).
 * A colour written with its More pair holds its Standard pair, so when another role's whole value IS that pair,
 * the map must match a written value whole before it looks inside one, and look for the colours written with a
 * More pair before the plain ones. Looked at the other way round, the plain role's variable was written inside
 * the stepped role's value, and the stepped role never read its own.
 */
describe('a theme colour whose Standard pair another role shares reads its own variable', () => {
  const previous = getPhotonTheme();
  afterEach(() => setPhotonTheme(previous));

  /** Photon's theme with its Border answered by BorderStrong's Standard pair, and no More pair. */
  function sharedPairTheme(): AppTheme {
    const strong = photonTheme.borderStrong;
    return Object.create(photonTheme, {
      border: { value: new ColorToken(strong.light, strong.dark) },
    }) as AppTheme;
  }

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
    // Inside a composite value it is read first too. Its fallback may still nest the plain role's variable,
    // which is #2009, so the start is what is pinned, as the C# test pins it.
    expect(written('border', `1px solid ${tokenValue(strong)}`)).toMatch(
      /^1px solid var\(--eq-color-border-strong, /,
    );
  });
});
