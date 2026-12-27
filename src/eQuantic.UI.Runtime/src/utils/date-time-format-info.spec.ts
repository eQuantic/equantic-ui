import { afterEach, describe, expect, it } from 'vitest';
import { installCulture, INVARIANT_FORMAT, type CultureFormat } from './culture';
import { dateTimeFormatInfo } from './format-culture';

/**
 * `DateTimeFormatInfo` read by .NET's names (#1969): what a mask's `/` and `:` stand for. The conformance suite
 * (`CultureSeparatorsConformanceTests`) compares the separators with .NET's in four cultures, with the data the server
 * writes; these name the rules for a page with no data and for the invariant culture.
 */
afterEach(() => installCulture('', '', {}));

describe('dateTimeFormatInfo', () => {
  it('reads the invariant culture whatever the page is in', () => {
    installCulture('de-DE', 'de-DE', {});
    expect(dateTimeFormatInfo(true).dateSeparator).toBe('/');
    expect(dateTimeFormatInfo(true).timeSeparator).toBe(':');
  });

  it("reads the data the culture travelled with", () => {
    const data: CultureFormat = {
      numberFormat: INVARIANT_FORMAT.numberFormat,
      dateTimeFormat: { ...INVARIANT_FORMAT.dateTimeFormat, dateSeparator: '.', timeSeparator: '.' },
      textInfo: INVARIANT_FORMAT.textInfo,
    };
    installCulture('fi-FI', 'fi-FI', {}, data);
    expect(dateTimeFormatInfo(false).dateSeparator).toBe('.');
    expect(dateTimeFormatInfo(false).timeSeparator).toBe('.');
  });

  it("keeps the space .NET keeps in a separator, for a culture whose data did not travel", () => {
    // Measured on .NET 10.0.9: hu-HU's and ko-KR's DateSeparator is ". ", a point and a space, and their
    // TimeSeparator ":".
    for (const culture of ['hu-HU', 'ko-KR']) {
      installCulture(culture, culture, {});
      expect(dateTimeFormatInfo(false).dateSeparator).toBe('. ');
      expect(dateTimeFormatInfo(false).timeSeparator).toBe(':');
    }
  });

  it('asks Intl for the separators of a culture whose data did not travel', () => {
    installCulture('de-DE', 'de-DE', {});
    expect(dateTimeFormatInfo(false).dateSeparator).toBe('.');
    expect(dateTimeFormatInfo(false).timeSeparator).toBe(':');
  });
});
