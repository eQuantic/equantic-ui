import { afterEach, describe, expect, it } from 'vitest';
import { installCulture, INVARIANT_FORMAT, type CultureFormat } from './culture';
import { textInfo } from './format-culture';

/**
 * `TextInfo` read by .NET's names (#2208): the list separator a formula's arguments are typed with. The conformance
 * suite (`FormulaPrimitivesConformanceTests`) compares it with .NET's in five cultures, with the data the server
 * writes; these name the rules for the invariant culture and for a page whose data did not travel.
 */
afterEach(() => installCulture('', '', {}));

describe('textInfo', () => {
  it('reads the invariant culture whatever the page is in', () => {
    const data: CultureFormat = { ...INVARIANT_FORMAT, textInfo: { listSeparator: ';' } };
    installCulture('pt-BR', 'pt-BR', {}, data);
    expect(textInfo(true).listSeparator).toBe(',');
  });

  it('reads the data the culture travelled with, which is not its decimal separator', () => {
    // de-CH writes a decimal point and lists with a semicolon.
    const data: CultureFormat = {
      ...INVARIANT_FORMAT,
      numberFormat: { ...INVARIANT_FORMAT.numberFormat, numberDecimalSeparator: '.' },
      textInfo: { listSeparator: ';' },
    };
    installCulture('de-CH', 'de-CH', {}, data);
    expect(textInfo(false).listSeparator).toBe(';');
    expect(INVARIANT_FORMAT.textInfo.listSeparator).toBe(',');
  });

  it("answers the invariant culture's for a culture whose data did not travel, never a guess from Intl", () => {
    installCulture('pt-BR', 'pt-BR', {});
    expect(textInfo(false).listSeparator).toBe(',');
  });
});
