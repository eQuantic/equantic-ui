/**
 * The culture a text is being written in: the active format culture, or the invariant one inside a conversion that asks for
 * it, with its symbols and its patterns. Whatever writes a value reads them here, the numbers (`number-text.ts`), the dates
 * (`date-text.ts`) and a duration alike, so no one of them brings another (#3044).
 */
import {
  activeFormatData,
  formatLocale,
  INVARIANT_FORMAT,
  type CultureFormat,
  type DateTimeFormatData,
  type NumberFormatData,
  type TextInfoData,
} from './culture';
import type { PictureSymbols } from './number-picture';

/**
 * .NET's InvariantCulture, as the closest thing Intl has to one: a "." decimal point and a ","
 * group separator, which is what en-US gives. There is no invariant LOCALE in Intl, so the
 * conversion is named here rather than guessed at six call sites.
 */
const INVARIANT_LOCALE = 'en-US';

/**
 * Depth rather than a flag: `format` can be reached again from inside a formatter, and a plain
 * boolean would be cleared by the inner call while the outer one still needed it. Safe without a
 * lock because nothing in this file awaits — a formatter runs to completion before anything else.
 */
let invariantDepth = 0;

/** What `write` writes, in the invariant culture whoever reads the page. */
export function inInvariantCulture(write: () => string): string {
  invariantDepth++;
  try {
    return write();
  } finally {
    invariantDepth--;
  }
}

/** What `write` writes in the culture in force, inside an invariant conversion too: .NET hands a format's culture to a
 * value that takes one, and asks any other for its `ToString()`. */
export function inTheCultureInForce(write: () => string): string {
  const outer = invariantDepth;
  invariantDepth = 0;
  try {
    return write();
  } finally {
    invariantDepth = outer;
  }
}

/**
 * Whether the text being written is the invariant culture's: an explicitly invariant conversion —
 * `value.ToString("0.##", CultureInfo.InvariantCulture)`, which an author writes precisely so the
 * number does NOT follow whoever is reading it — or a page with no culture installed, which is in
 * the invariant culture as a .NET thread with none is (#471).
 */
function isInvariant(): boolean {
  return invariantDepth > 0 || formatLocale() === undefined;
}

/** The locale every `Intl` call in this file reads: the active format culture, or the invariant
 * culture's nearest, never the host's own. */
export function activeFormatLocale(): string {
  return isInvariant() ? INVARIANT_LOCALE : (formatLocale() ?? INVARIANT_LOCALE);
}

/** The active culture's format data: the invariant culture's in an invariant conversion, and null
 * for a culture whose data did not travel, which this file reads through `Intl` instead. */
export function cultureFormat(): CultureFormat | null {
  return invariantDepth > 0 ? INVARIANT_FORMAT : activeFormatData();
}

const symbolsByLocale = new Map<string, PictureSymbols>();
const symbolsByData = new WeakMap<CultureFormat, PictureSymbols>();

/**
 * The culture's number symbols, as its `NumberFormatInfo` holds them: the data the server wrote
 * from .NET (#455: `ar-SA`'s per mille is `؉`, and `ar`'s minus sign carries a left-to-right mark
 * that `Intl` keeps outside its sign), or, for a culture whose data did not travel, what `Intl`
 * writes in its locale, which is the same CLDR .NET's is built from.
 */
export function symbols(): PictureSymbols {
  const data = cultureFormat();
  if (data !== null) {
    let known = symbolsByData.get(data);
    if (known === undefined) {
      const number = data.numberFormat;
      known = {
        decimal: number.numberDecimalSeparator,
        group: number.numberGroupSeparator,
        groupSizes: number.numberGroupSizes,
        minus: number.negativeSign,
        plus: number.positiveSign,
        percent: number.percentSymbol,
        perMille: number.perMilleSymbol,
      };
      symbolsByData.set(data, known);
    }
    return known;
  }
  const locale = activeFormatLocale();
  const key = locale;
  let found = symbolsByLocale.get(key);
  if (found === undefined) {
    const part = (parts: Intl.NumberFormatPart[], type: string, fallback: string): string =>
      parts.find((candidate) => candidate.type === type)?.value ?? fallback;
    const grouped = new Intl.NumberFormat(locale, { useGrouping: 'always' }).formatToParts(
      -12345678901234567890n,
    );
    // The last run of digits is the group next to the point, and the one before it the size every
    // other group repeats: en-IN groups 3 then 2.
    const runs = grouped
      .filter((candidate) => candidate.type === 'integer')
      .map((run) => run.value.length);
    const primary = runs[runs.length - 1];
    const secondary = runs[runs.length - 2];
    found = {
      decimal: part(new Intl.NumberFormat(locale).formatToParts(1.5), 'decimal', '.'),
      group: part(grouped, 'group', ','),
      groupSizes: runs.length < 2 ? [] : primary === secondary ? [primary] : [primary, secondary],
      minus: part(grouped, 'minusSign', '-'),
      plus: part(
        new Intl.NumberFormat(locale, { signDisplay: 'always' }).formatToParts(1),
        'plusSign',
        '+',
      ),
      percent: part(
        new Intl.NumberFormat(locale, { style: 'percent' }).formatToParts(1),
        'percentSign',
        '%',
      ),
      // `Intl` has no per mille sign; CLDR's is `‰` in every culture but the Arabic-script ones,
      // whose data travels from the server.
      perMille: '‰',
    };
    symbolsByLocale.set(key, found);
  }
  return found;
}

/** What `NumberFormatInfo` reads for a culture whose data did not travel, by locale. */
const numberFormatsByLocale = new Map<string, NumberFormatData>();

/**
 * `NumberFormatInfo.CurrentInfo` and `CultureInfo.CurrentCulture.NumberFormat` (`invariant` false), and
 * the invariant culture's (`invariant` true): the object the culture travels as, whose members are .NET's
 * own under their own names (#1765). For a culture whose data did not travel, the separators and signs
 * `Intl` writes in its locale and the invariant culture's patterns, which is how `C` is laid out then.
 */
export function numberFormatInfo(invariant: boolean): NumberFormatData {
  if (invariant) return INVARIANT_FORMAT.numberFormat;
  const data = cultureFormat();
  if (data !== null) return data.numberFormat;
  const locale = activeFormatLocale();
  const known = numberFormatsByLocale.get(locale);
  if (known !== undefined) return known;
  const { decimal, group, groupSizes, minus, plus, percent, perMille } = symbols();
  const found: NumberFormatData = {
    ...INVARIANT_FORMAT.numberFormat,
    numberDecimalSeparator: decimal,
    numberGroupSeparator: group,
    numberGroupSizes: [...groupSizes],
    negativeSign: minus,
    positiveSign: plus,
    currencyDecimalSeparator: decimal,
    currencyGroupSeparator: group,
    currencyGroupSizes: [...groupSizes],
    percentSymbol: percent,
    percentDecimalSeparator: decimal,
    percentGroupSeparator: group,
    percentGroupSizes: [...groupSizes],
    perMilleSymbol: perMille,
  };
  numberFormatsByLocale.set(locale, found);
  return found;
}

/** What `DateTimeFormatInfo` reads for a culture whose data did not travel, by locale. */
const dateTimeFormatsByLocale = new Map<string, DateTimeFormatData>();

/** The literal `Intl` writes between the first two numeric parts of `options` in `locale`. */
function separatorIntlWrites(locale: string, options: Intl.DateTimeFormatOptions): string {
  const parts = new Intl.DateTimeFormat(locale, options).formatToParts(new Date(2026, 10, 28, 13, 45));
  const first = parts.findIndex((part) => part.type !== 'literal');
  const literal = parts.slice(first + 1).find((part) => part.type === 'literal');
  // As it is, spaces included: hu-HU's and ko-KR's is ". " in .NET too.
  return literal?.value ?? '';
}

/**
 * `DateTimeFormatInfo.CurrentInfo` and `CultureInfo.CurrentCulture.DateTimeFormat` (`invariant` false), and the
 * invariant culture's (`invariant` true): the object the culture travels as, read by .NET's own names (#1969). For a
 * culture whose data did not travel, the separators `Intl` writes in its locale and the invariant culture's patterns.
 */
export function dateTimeFormatInfo(invariant: boolean): DateTimeFormatData {
  if (invariant) return INVARIANT_FORMAT.dateTimeFormat;
  const data = cultureFormat();
  if (data !== null) return data.dateTimeFormat;
  const locale = activeFormatLocale();
  const known = dateTimeFormatsByLocale.get(locale);
  if (known !== undefined) return known;
  const found: DateTimeFormatData = {
    ...INVARIANT_FORMAT.dateTimeFormat,
    dateSeparator: separatorIntlWrites(locale, { year: 'numeric', month: '2-digit', day: '2-digit' }),
    timeSeparator: separatorIntlWrites(locale, { hour: '2-digit', minute: '2-digit', hourCycle: 'h23' }),
  };
  dateTimeFormatsByLocale.set(locale, found);
  return found;
}

/**
 * `CultureInfo.CurrentCulture.TextInfo` (`invariant` false) and the invariant culture's (`invariant` true): the
 * object the culture travels as, read by .NET's own names. A culture whose data did not travel answers the
 * invariant culture's `,`: the browser holds no list separator of its own to ask, and one guessed from the
 * decimal separator would be wrong for de-CH, which has a point and lists with `;`.
 */
export function textInfo(invariant: boolean): TextInfoData {
  if (invariant) return INVARIANT_FORMAT.textInfo;
  return cultureFormat()?.textInfo ?? INVARIANT_FORMAT.textInfo;
}
