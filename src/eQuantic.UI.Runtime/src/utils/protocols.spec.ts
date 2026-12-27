import { afterEach, describe, expect, it } from 'vitest';
import { installCulture, INVARIANT_FORMAT } from './culture';
import { dateOnly, dateTime, dateTimeOffset, timeOnly, timeSpan } from './datetime';
import { Decimal } from './decimal';
import { format } from './format';
import { hydrateValue } from './hydrate-value';
import { integerFromObject } from './number-convert';
import { typeOf } from './protocols';
import { sortedDictionary, sortedList, type SortedMap } from './sorted';

// What each class answers a helper that names none of them (#3044). Every value is .NET 10's, and the conformance suite
// (AValueAnswersForItselfConformanceTests) runs both sides of the same answers.
describe('a value answers for itself', () => {
  afterEach(() => installCulture('', '', {}));

  const moment = dateTime.of(2026, 9, 24, 14, 30, 5);
  const day = dateOnly.parse('2026-09-24');
  const time = timeOnly.parse('14:30:05');

  it('writes its own text, as the type it is', () => {
    expect(format(day, null)).toBe('09/24/2026');
    expect(format(time, null)).toBe('14:30');
    expect(format(moment, null)).toBe('09/24/2026 14:30:05');
    expect(format(dateTimeOffset.parse('2026-09-24T14:30:05+05:30'), null)).toBe('09/24/2026 14:30:05 +05:30');
    expect(format(timeSpan.parse('01:02:03.5'), null)).toBe('01:02:03.5000000');
  });

  it('takes the formats of its type, and refuses another’s as .NET does', () => {
    expect(() => format(day, 'HH')).toThrow('Input string was not in a correct format.');
    expect(() => format(time, 'yyyy')).toThrow('Input string was not in a correct format.');
    expect(() => format(Decimal.from('2'), 'D')).toThrow('Format specifier was invalid.');
    expect(() => format(Decimal.from('2'), 'X')).toThrow('Format specifier was invalid.');
    // A long is one of JavaScript's own values: its bits are its type's 64.
    expect(format(-1n, 'X')).toBe('FFFFFFFFFFFFFFFF');
    // An int a payload left with a fraction is written by every specifier that reads no integer.
    expect(format(2.5, 'N1', undefined, undefined, 'int32')).toBe('2.5');
    // What is not a finite number is a word, whatever the format.
    expect([NaN, Infinity, -Infinity].map((value) => format(value, 'N2'))).toEqual(['NaN', 'Infinity', '-Infinity']);
  });

  it('writes in the culture in force', () => {
    const numberFormat = { ...INVARIANT_FORMAT.numberFormat, numberDecimalSeparator: ',', negativeSign: '−' };
    installCulture('sv-SE', 'sv-SE', {}, { ...INVARIANT_FORMAT, numberFormat });
    expect(format(Decimal.from('-2.50'), null)).toBe('−2,50');
    expect(format(timeSpan.parse('01:02:03.5'), 'g')).toBe('1:02:03,5');
  });

  it('says its type, which a refused conversion names', () => {
    expect(() => integerFromObject(moment, 'int')).toThrow("Invalid cast from 'DateTime' to 'Int32'.");
    expect(() => integerFromObject(day, 'int')).toThrow("Unable to cast object of type 'System.DateOnly' to type 'System.IConvertible'.");
    expect(() => dateTime.convert(Decimal.from('2.5'))).toThrow("Invalid cast from 'Decimal' to 'DateTime'.");
    expect(() => dateTime.convert(timeSpan.parse('01:02:03'))).toThrow("Unable to cast object of type 'System.TimeSpan' to type 'System.IConvertible'.");
    // JavaScript's own values say none.
    expect([1, 'a', 2n, true, null, undefined, {}].map(typeOf)).toEqual([undefined, undefined, undefined, undefined, undefined, undefined, undefined]);
  });

  it('restores itself from the wire, by the type the state holds', () => {
    const wire: readonly (readonly [held: unknown, sent: string, reads: string])[] = [
      [moment, '2026-09-25T01:02:03', '09/25/2026 01:02:03'],
      [day, '2026-09-25', '09/25/2026'],
      [time, '01:02:03', '01:02'],
      [dateTimeOffset.parse('2026-09-24T14:30:05+05:30'), '2026-09-25T01:02:03+01:00', '09/25/2026 01:02:03 +01:00'],
      [timeSpan.parse('01:02:03'), '04:05:06', '04:05:06'],
      [Decimal.from('1'), '2.50', '2.50'],
    ];
    for (const [held, sent, reads] of wire) {
      const restored = hydrateValue(held, sent);
      expect([typeOf(restored), format(restored, null)]).toEqual([typeOf(held), reads]);
    }
    expect(hydrateValue(day, null)).toBeNull();
  });

  it('restores a sorted dictionary as the one it was', () => {
    expect((hydrateValue(sortedList<string, number>(), { b: 2, a: 1 }) as SortedMap<string, number>).kind).toBe('list');
    const index = hydrateValue(sortedDictionary<string, number>(), [['b', 2], ['a', 1]]) as SortedMap<string, number>;
    expect(index.kind).toBe('dictionary');
    expect([...index].map((entry) => entry.key)).toEqual(['a', 'b']);
    // How its key and its value are written, which its type says, stays with it.
    const written = sortedDictionary<string, string>(null, undefined, undefined, [null, (value) => String(value).toUpperCase()]);
    const again = hydrateValue(written, [['red', 'low']]) as SortedMap<string, string>;
    expect(() => again.add('red', 'high')).toThrow('Key: [red, HIGH]');
  });
});
