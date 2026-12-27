/**
 * A number's text, as .NET writes it: a specifier's (`N2`, `C`, `X8`), a picture's (`#,##0.00`), or its own with neither.
 * It takes JavaScript's numbers, and a decimal by its digits, which the decimal hands over itself: nothing here names a
 * class, so a page that writes an `int` with a format brings no other type (#3044).
 */
import type { NumberFormatData } from './culture';
import {
  exactOfBigInt,
  exactOfDigits,
  exactOfDouble,
  exactOfScaled,
  fromSignificant,
  isZero,
  plainText,
  roundFraction,
  roundSignificant,
  scaled,
  type ExactDecimal,
  type Tie,
} from './exact-decimal';
import { exception } from './exceptions';
import { activeFormatLocale, cultureFormat, symbols } from './format-culture';
import { drawPicture, type PictureNumber } from './number-picture';
import { double, single } from './real-text';

/** Which C# number a JavaScript number stands for, by the name of its .NET type. A number cannot
 * say it is a double, a single or an int, so whoever knows passes it: the compiler, from the static
 * type, at every call it writes. A float's digits are not the double's (#378), an integer rounds a
 * formatted half away from zero where a double rounds it to even (#393), and only an integer takes
 * `D`, `X` and `B` (#455). A value whose type did not travel (one typed as an object, a generic) is
 * `unknown`, and read by what it holds. A long and a decimal say what they are on their own, as a
 * BigInt and a Decimal. */
export type NumberKind = 'unknown' | 'double' | 'single' | IntegerKind;

/** An integer that travels as a JavaScript number. Its width is what `X` and `B` write a negative
 * one at, as its two's complement: `((short)-1).ToString("X")` is `FFFF`, an int's is `FFFFFFFF`
 * (#445), and a `nint`'s is the platform's, sixteen F's on the 64-bit hosts .NET serves from (#455).
 * An unsigned one is never negative, and its bits are its digits. */
export type IntegerKind =
  | 'sbyte'
  | 'byte'
  | 'int16'
  | 'uint16'
  | 'int32'
  | 'uint32'
  | 'nint'
  | 'nuint';

const INTEGER_BITS: Readonly<Record<IntegerKind, number>> = {
  sbyte: 8,
  byte: 8,
  int16: 16,
  uint16: 16,
  int32: 32,
  uint32: 32,
  nint: 64,
  nuint: 64,
};

function isInteger(kind: NumberKind): kind is IntegerKind {
  return Object.prototype.hasOwnProperty.call(INTEGER_BITS, kind);
}

/**
 * The number the formatter was handed, as what writing it takes: its exact digits, how a half
 * rounds, whether a zero keeps its sign, and what only its own type says of it.
 */
interface Numeric {
  readonly exact: ExactDecimal;
  readonly tie: Tie;
  /** A double's and a float's zero keeps its sign (`-0.00`, and so does a negative value that
   * rounds to zero); a decimal's and an integer's does not (measured, #393). */
  readonly signedZero: boolean;
  /** How many significant digits .NET keeps before it draws a custom picture: 15 of a double's
   * and 7 of a float's, then the picture rounds those half away from zero. A decimal and an integer
   * are drawn from every digit they have. */
  readonly pictureDigits: number | null;
  /** Its text with no precision, which `G` and `R` write as no specifier does. */
  readonly plain: () => string;
  /** What `D`, `X` and `B` write of an integer, asked only by them, or null for a number .NET refuses them of. */
  readonly integer: { readonly value: () => bigint; readonly bits: () => bigint } | null;
}

function real(value: number, kind: NumberKind): Numeric {
  const integer = isInteger(kind);
  return {
    exact: exactOfDouble(value),
    tie: integer ? 'halfExpand' : 'halfEven',
    signedZero: !integer,
    pictureDigits: integer ? null : kind === 'single' ? 7 : 15,
    plain: () => shortest(value, kind),
    integer: integral(value, kind) ? { value: () => BigInt(value), bits: () => bitsOf(value, kind) } : null,
  };
}

/** A number kept by its digits, a long and a decimal: every one is drawn, a half rounds away from zero, and a zero has no sign. */
function digital(exact: ExactDecimal, plain: () => string, integer: Numeric['integer']): Numeric {
  return { exact, tie: 'halfExpand', signedZero: false, pictureDigits: null, plain, integer };
}

/**
 * `Intl.NumberFormat`'s options as NumberFormat v3 takes them (ES2023): a rounding mode, and a sign
 * shown for negative numbers but not for a zero. The formatter needs v3 for those and for reading a
 * STRING as an exact decimal (`format('9007199254740993')` keeps its last digit, where a number
 * would round to `…992`): V8 10.6 (Chrome and Edge 106), SpiderMonkey (Firefox 116), and
 * JavaScriptCore (Safari 15.4, Bun) have it, and the conformance suite runs on the last.
 */
type ExactOptions = Intl.NumberFormatOptions & { roundingMode?: Tie };

/** The digits `Intl` writes after the point at most; .NET takes a precision up to 999,999,999. */
const INTL_FRACTION_LIMIT = 100;

/** .NET's FormatException message for a specifier the type does not take. */
const BAD_SPECIFIER = 'Format specifier was invalid.';

const formatters = new Map<string, Intl.NumberFormat>();

/** The `Intl.NumberFormat` for these options in the locale in force, built once: building one
 * costs far more than formatting with it, and a page formats the same few shapes over and over. */
function numberFormat(options: ExactOptions): Intl.NumberFormat {
  const locale = activeFormatLocale();
  const key = `${locale ?? ''}|${JSON.stringify(options)}`;
  let formatter = formatters.get(key);
  if (formatter === undefined) {
    formatter = new Intl.NumberFormat(locale, options);
    formatters.set(key, formatter);
  }
  return formatter;
}

/**
 * Formats a number from its exact digits. `Intl` reads a STRING digit for digit where it would
 * read a number as its shortest text, so `(0.1).ToString("F20")` keeps the `555` .NET writes, and
 * it rounds by the tie rule of the value's type. The scale-and-round this replaced turned 0.265
 * into 0.26 under `F2`, where the double just above the half is 0.27, and threw past 15 digits.
 * `value` is what is written, when that is not the number itself (the invariant percent).
 */
function exactly(
  number: Numeric,
  options: ExactOptions,
  value: ExactDecimal = number.exact,
): string {
  const settings: ExactOptions = {
    ...options,
    roundingMode: number.tie,
    signDisplay: number.signedZero ? 'auto' : 'negative',
    // .NET groups every number longer than a group, where `Intl` leaves a four-digit one alone in
    // the cultures whose data asks for two digits in the first group: es-ES writes 1.234 (#445).
    useGrouping: options.useGrouping === false ? false : 'always',
  };
  const places = options.maximumFractionDigits ?? 0;
  if (places > INTL_FRACTION_LIMIT) return pastIntlsDigits(number, settings, value, places);
  return numberFormat(settings).format(plainText(value) as Intl.StringNumericLiteral);
}

/**
 * A precision past the digits `Intl` writes after the point: `(0.1).ToString("F101")` is legal
 * and exact in .NET, and it was cut to 100 digits here. The value is rounded here, by its type's
 * rule, and `Intl` lays out the rest: the sign, the groups, the currency or the percent, and the
 * separator the digits are written after.
 */
function pastIntlsDigits(
  number: Numeric,
  settings: ExactOptions,
  value: ExactDecimal,
  places: number,
): string {
  // A percent is rounded where it is written, after the times 100 `Intl` would have applied.
  const percent = settings.style === 'percent';
  const rounded = roundFraction(percent ? scaled(value, 2) : value, places, number.tie);
  const text = plainText({ ...rounded, negative: false });
  const point = text.indexOf('.');
  const whole = point < 0 ? text : text.slice(0, point);
  const fraction = (point < 0 ? '' : text.slice(point + 1)).padEnd(places, '0');
  // One digit after the point stands in for them: a 5 keeps a value that is not zero from reading
  // as one, so its sign shows under either sign display, and a 0 lets a zero keep its type's rule.
  const stand = exactOfDigits(rounded.negative, whole + (isZero(rounded) ? '0' : '5'), -1);
  const parts = numberFormat({
    ...settings,
    minimumFractionDigits: 1,
    maximumFractionDigits: 1,
  }).formatToParts(plainText(percent ? scaled(stand, -2) : stand) as Intl.StringNumericLiteral);
  return parts.map((part) => (part.type === 'fraction' ? fraction : part.value)).join('');
}

/** The sign a rounded number is written with: a zero keeps one only where its type does. */
function signOf(number: Numeric, minus: string): string {
  return number.exact.negative && (number.signedZero || !isZero(number.exact)) ? minus : '';
}

/**
 * A CUSTOM numeric format is a picture of the number — `0.0`, `#,##0.00;(#,##0.00)`, `0%` —
 * rather than one of the single-letter standard specifiers, and it is drawn as .NET draws it
 * (`drawPicture`). It used to fall through to `value.toString()`, so `$"{bytes / 1024.0:0.0} KB"`
 * reached the browser as `0.72265625 KB`.
 *
 * .NET draws a double's picture from its first 15 significant digits (a float's 7), and the
 * picture rounds those half away from zero: `(1.005).ToString("0.00")` is `1.01`, where `F2` of
 * the same double is `1.00`. A decimal and an integer are drawn from every digit they have.
 */
function formatCustomNumber(number: Numeric, format: string): string {
  const exact =
    number.pictureDigits === null
      ? number.exact
      : fromSignificant(roundSignificant(number.exact, number.pictureDigits, 'halfEven'));
  const digits = isZero(exact) ? '' : exact.digits;
  const picture: PictureNumber = {
    negative: exact.negative,
    digits,
    scale: digits.length === 0 ? 0 : digits.length + exact.exponent,
    floating: number.signedZero,
  };
  return drawPicture(picture, format, symbols());
}

/** The four specifiers .NET lays out from the culture's patterns (`Number.Formatting.cs`). */
type Laid = 'N' | 'F' | 'C' | 'P';

/**
 * .NET's tables for a negative `N`, a currency and a percent, which a culture's `NumberFormatInfo`
 * indexes: `#` is the number, `-` the culture's negative sign, `$` its currency symbol and `%` its
 * percent symbol, and anything else is written as it stands. Their spaces are U+0020, which is what
 * .NET writes where CLDR, and `Intl` with it, has a no-break space (#634).
 */
const NEGATIVE_NUMBER = ['(#)', '-#', '- #', '#-', '# -'];
const POSITIVE_CURRENCY = ['$#', '#$', '$ #', '# $'];
const NEGATIVE_CURRENCY = [
  '($#)', '-$#', '$-#', '$#-', '(#$)', '-#$', '#-$', '#$-', '-# $',
  '-$ #', '# $-', '$ #-', '$ -#', '#- $', '($ #)', '(# $)', '$- #',
];
const POSITIVE_PERCENT = ['# %', '#%', '%#', '% #'];
const NEGATIVE_PERCENT = [
  '-# %', '-#%', '-%#', '%-#', '%#-', '#-%', '#%-', '-% #', '# %-', '% #-', '% -#', '#- %',
];

/** How a specifier lays a number out: the culture's digits with no precision, its separators, the
 * group sizes (none for `F`), and its patterns for a positive and a negative value. */
interface Layout {
  readonly digits: number;
  readonly decimal: string;
  readonly group: string;
  readonly sizes: readonly number[];
  readonly positive: string;
  readonly negative: string;
}

function layoutOf(letter: Laid, info: NumberFormatData): Layout {
  switch (letter) {
    case 'C':
      return {
        digits: info.currencyDecimalDigits,
        decimal: info.currencyDecimalSeparator,
        group: info.currencyGroupSeparator,
        sizes: info.currencyGroupSizes,
        positive: POSITIVE_CURRENCY[info.currencyPositivePattern],
        negative: NEGATIVE_CURRENCY[info.currencyNegativePattern],
      };
    case 'P':
      return {
        digits: info.percentDecimalDigits,
        decimal: info.percentDecimalSeparator,
        group: info.percentGroupSeparator,
        sizes: info.percentGroupSizes,
        positive: POSITIVE_PERCENT[info.percentPositivePattern],
        negative: NEGATIVE_PERCENT[info.percentNegativePattern],
      };
    case 'N':
      return {
        digits: info.numberDecimalDigits,
        decimal: info.numberDecimalSeparator,
        group: info.numberGroupSeparator,
        sizes: info.numberGroupSizes,
        positive: '#',
        negative: NEGATIVE_NUMBER[info.numberNegativePattern],
      };
    case 'F':
      return {
        digits: info.numberDecimalDigits,
        decimal: info.numberDecimalSeparator,
        group: '',
        sizes: [],
        positive: '#',
        negative: '-#',
      };
  }
}

/**
 * `N`, `F`, `C` and `P` as .NET's `Number.Formatting` lays them out from the culture's
 * `NumberFormatInfo` (#634): the value, a percent's times 100, rounded to the precision asked or to
 * the culture's own digits by the type's tie rule, its whole part grouped by the specifier's group
 * sizes, and set in the culture's pattern for its sign. `Intl` laid them out, and its ICU is not
 * .NET's: it wrote ar-EG's own digits where .NET writes ASCII ones, a no-break space where .NET's
 * pattern has a plain one, and two digits with no precision where .NET reads the culture's, three on
 * ICU.
 */
function laidOut(number: Numeric, letter: Laid, specified: number | null, info: NumberFormatData): string {
  const layout = layoutOf(letter, info);
  const places = specified ?? layout.digits;
  const rounded = roundFraction(letter === 'P' ? scaled(number.exact, 2) : number.exact, places, number.tie);
  // A zero keeps its sign where its type does: a double's `-0.00`, never an integer's or a decimal's.
  const negative = rounded.negative && (number.signedZero || !isZero(rounded));
  const text = plainText({ ...rounded, negative: false });
  const point = text.indexOf('.');
  const whole = groupDigits(point < 0 ? text : text.slice(0, point), layout.sizes, layout.group);
  const fraction = point < 0 ? '' : text.slice(point + 1);
  const digits = places > 0 ? whole + layout.decimal + fraction.padEnd(places, '0') : whole;
  let out = '';
  for (const part of negative ? layout.negative : layout.positive) {
    if (part === '#') out += digits;
    else if (part === '-') out += info.negativeSign;
    else if (part === '$') out += info.currencySymbol;
    else if (part === '%') out += info.percentSymbol;
    else out += part;
  }
  return out;
}

/** A whole number's digits in groups, as .NET's `FormatFixed` writes them: the size next to the
 * point first, each after it once, the last one repeating, and a 0 that ends the grouping. */
function groupDigits(whole: string, sizes: readonly number[], separator: string): string {
  if (sizes.length === 0) return whole;
  const groups: string[] = [];
  let end = whole.length;
  let at = 0;
  let size = sizes[0];
  while (size > 0 && end > size) {
    groups.push(whole.slice(end - size, end));
    end -= size;
    if (at < sizes.length - 1) size = sizes[++at];
  }
  groups.push(whole.slice(0, end));
  return groups.reverse().join(separator);
}

/**
 * `N`, `F`, `C` and `P` for a culture whose data did not travel (a switch with no server to ask),
 * laid out by `Intl`: close, not exact, which is why the data travels. Nothing names the culture's
 * currency there, and `Intl` wants an ISO code, so `C` writes .NET's generic ¤ in the invariant
 * culture's patterns, "¤n" and "(¤n)", rather than guess a country.
 */
function laidOutByIntl(number: Numeric, letter: Laid, specified: number | null): string {
  const precision = specified ?? 2;
  const digits: ExactOptions = { minimumFractionDigits: precision, maximumFractionDigits: precision };
  switch (letter) {
    case 'N':
      return exactly(number, digits);
    case 'F':
      return exactly(number, { ...digits, useGrouping: false });
    case 'P':
      return exactly(number, { style: 'percent', ...digits });
    case 'C': {
      const text = exactly(number, digits);
      const { minus } = symbols();
      return text.startsWith(minus) ? `(¤${text.slice(minus.length)})` : `¤${text}`;
    }
  }
}

/**
 * `E` and `e`: one digit, the point, `precision` more (six by default), then the exponent with its
 * sign and at least three digits — `1.23E+004`. The digits are the exact value's, rounded by the
 * type's tie rule, so `(1.25).ToString("E1")` is `1.2E+000` and `(1.25m).ToString("E1")` is
 * `1.3E+000`. It used to fall through to `toString()`, and `{0:E2}` passed EQ2100 to print
 * `12345` where .NET prints `1.23E+004` (#393).
 */
function scientific(number: Numeric, precision: number, marker: 'E' | 'e'): string {
  const rounded = roundSignificant(number.exact, precision + 1, number.tie);
  const { decimal, minus, plus } = symbols();
  const mantissa = rounded.digits[0] + (precision > 0 ? decimal + rounded.digits.slice(1) : '');
  const exponent = rounded.scientific;
  const power = String(Math.abs(exponent)).padStart(3, '0');
  // The exponent's sign is the culture's too: `ar` writes `1.23E\u200e+003`.
  return `${signOf(number, minus)}${mantissa}${marker}${exponent < 0 ? minus : plus}${power}`;
}

/**
 * `G` with a precision: that many significant digits, their trailing zeros dropped, in fixed
 * notation while the exponent lies between -5 and the precision and in scientific notation past
 * it, where the exponent takes at least two digits — `(12345.678m).ToString("G2")` is `1.2E+04`.
 * It was not modelled, and wrote the value as JavaScript prints it.
 */
function generalWithPrecision(number: Numeric, precision: number, marker: 'E' | 'e'): string {
  const rounded = roundSignificant(number.exact, precision, number.tie);
  const { decimal, minus, plus } = symbols();
  const digits = rounded.digits.replace(/0+$/, '') || '0';
  const exponent = rounded.scientific;
  const sign = signOf(number, minus);
  if (exponent > -5 && exponent < precision) {
    const whole = exponent >= 0 ? digits.slice(0, exponent + 1).padEnd(exponent + 1, '0') : '0';
    const fraction =
      exponent >= 0 ? digits.slice(exponent + 1) : '0'.repeat(-exponent - 1) + digits;
    return sign + whole + (fraction.length > 0 ? decimal + fraction : '');
  }
  const mantissa = digits[0] + (digits.length > 1 ? decimal + digits.slice(1) : '');
  const power = String(Math.abs(exponent)).padStart(2, '0');
  return `${sign}${mantissa}${marker}${exponent < 0 ? minus : plus}${power}`;
}

/**
 * A double's infinities and NaN are words, not digits: the culture's own symbols (`∞`, and the
 * invariant culture's `Infinity` and `NaN`), from its data, or as `Intl` writes them in a culture
 * whose data did not travel.
 */
function nonFinite(value: number): string {
  const data = cultureFormat();
  if (data === null) return numberFormat({}).format(value);
  const number = data.numberFormat;
  if (Number.isNaN(value)) return number.nanSymbol;
  return value > 0 ? number.positiveInfinitySymbol : number.negativeInfinitySymbol;
}

/**
 * The shortest digits that read back as the value, in .NET's notation (1E+21, -0), with the
 * active culture's decimal separator and signs (sv-SE writes `−1,5` and `1E−05`, with the minus
 * its data spells, and `ar` writes `1E\u200e+21`): what `G` and `R` write, and the text of a
 * number with no specifier at all. An integer is its digits, and a zero has no sign: `-1 / 2`
 * truncates to -0 in JavaScript, which only a double's text keeps, and to 0 in C#.
 */
function shortest(value: number, kind: NumberKind): string {
  if (!Number.isFinite(value)) return nonFinite(value);
  if (isInteger(kind)) return inCulture(String(value));
  return inCulture(kind === 'single' ? single(value) : double(value));
}

/** A number's invariant text (`-1.5E+21`) in the culture's symbols: its point, its minus signs
 * and the plus of its exponent. The text has at most one of each but the minus. */
function inCulture(text: string): string {
  const { decimal, minus, plus } = symbols();
  if (decimal === '.' && minus === '-' && plus === '+') return text;
  return text.replace('.', decimal).replace(/-/g, minus).replace('+', plus);
}

/** A standard specifier is ONE letter and an optional precision; anything else is a picture. */
const STANDARD = /^([A-Za-z])(\d*)$/;

/** The largest precision .NET takes; a larger one is a FormatException. */
const MAX_PRECISION = 999_999_999;

/**
 * Whether `D`, `X` and `B` can take a JavaScript number: an integer's, never a double's or a
 * float's, whatever it holds, for which .NET throws: `(2.0).ToString("D")` prints nothing (#455).
 * A whole number whose type did not travel (a value typed as an object, a generic) is taken as the
 * integer it holds, since the type that would say otherwise is not there to ask.
 */
function integral(value: number, kind: NumberKind): boolean {
  if (isInteger(kind)) return true;
  return kind === 'unknown' && Number.isInteger(value);
}

/**
 * The bits `X` and `B` write: a negative integer as its two's complement at its type's width. A
 * number whose kind nobody passed is taken as an int, the integer that travels as a number most
 * often, and one below an int's range as a long, the one that can hold it.
 */
function bitsOf(value: number, kind: NumberKind): bigint {
  if (value >= 0) return BigInt(value);
  const width = isInteger(kind) ? INTEGER_BITS[kind] : value >= -0x80000000 ? 32 : 64;
  return BigInt.asUintN(width, BigInt(value));
}

/** The number in `format`, a standard specifier or a picture. */
function formatted(number: Numeric, format: string): string {
  // Anything that is not one letter and its precision is a custom picture, even with no digit
  // place in it: `(5).ToString("Total")` is `Total`.
  const standard = STANDARD.exec(format);
  if (standard === null) return formatCustomNumber(number, format);

  const letter = standard[1];
  const digits = standard[2];
  // Leading zeros are allowed (`F0002` is `F2`), and .NET refuses a precision past its limit.
  const specified = digits.length > 0 ? Number(digits) : null;
  if (specified !== null && specified > MAX_PRECISION) throw exception('System.FormatException', BAD_SPECIFIER);

  const upper = letter.toUpperCase();
  if (upper === 'N' || upper === 'F' || upper === 'C' || upper === 'P') {
    const data = cultureFormat();
    return data !== null
      ? laidOut(number, upper, specified, data.numberFormat)
      : laidOutByIntl(number, upper, specified);
  }

  switch (upper) {
    case 'E': // Scientific — six digits after the point unless told otherwise
      return scientific(number, specified ?? 6, letter === 'e' ? 'e' : 'E');
    case 'D': {
      // Decimal: an integer's digits, padded, and the culture's minus sign (sv-SE's is U+2212)
      if (number.integer === null) throw exception('System.FormatException', BAD_SPECIFIER);
      const whole = number.integer.value();
      const magnitude = (whole < 0n ? -whole : whole).toString();
      return (whole < 0n ? symbols().minus : '') + magnitude.padStart(specified ?? 1, '0');
    }
    case 'X': // Hex, and B, binary (.NET 8): a negative integer's two's complement at its width
    case 'B': {
      if (number.integer === null) throw exception('System.FormatException', BAD_SPECIFIER);
      const text = number.integer.bits().toString(upper === 'X' ? 16 : 2);
      return (letter === 'X' ? text.toUpperCase() : text).padStart(specified ?? 1, '0');
    }
    case 'R': // Round-trip, which .NET Core 3.0 made the shortest digits that read back
      return number.plain();
    case 'G': // General: the shortest text with no precision, that many significant digits with one
      if (specified === null || specified === 0) return number.plain();
      return generalWithPrecision(number, specified, letter === 'g' ? 'e' : 'E');
    default:
      // A letter no number takes (`Z2`) is .NET's FormatException, where it wrote the value.
      throw exception('System.FormatException', BAD_SPECIFIER);
  }
}

/**
 * The text of a number JavaScript holds, a long included, of the .NET type `kind` names: in `format`, or, with none, the
 * number's own text, in the culture in force.
 */
export function numberText(value: number | bigint, format: string | null, kind: NumberKind): string {
  if (typeof value === 'bigint') {
    // All of its digits, in the culture's minus sign.
    const plain = (): string => inCulture(value.toString());
    if (format === null) return plain();
    return formatted(digital(exactOfBigInt(value), plain, { value: () => value, bits: () => BigInt.asUintN(64, value) }), format);
  }
  // What is not a finite number is a word, whatever the format.
  return format === null || !Number.isFinite(value) ? shortest(value, kind) : formatted(real(value, kind), format);
}

/**
 * The text of a decimal, which hands over the digits it is made of: with no format all of them, its scale kept (`12.50m`
 * is `12.50`), and never an integer's specifier, whatever it holds.
 */
export function decimalText(value: { readonly mantissa: bigint; readonly scale: number; toString(): string }, format: string | null): string {
  const plain = (): string => inCulture(value.toString());
  return format === null ? plain() : formatted(digital(exactOfScaled(value.mantissa, value.scale), plain, null), format);
}
