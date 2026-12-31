/**
 * .NET-compat `DateTime` and `TimeSpan` — exact, timezone-free, tick-precise.
 *
 * JavaScript's `Date` conflates an instant with a timezone, uses a millisecond epoch, and formats
 * nothing like .NET. .NET models both types as a 64-bit count of **ticks** (100-nanosecond units):
 * `DateTime` since 0001-01-01 00:00:00, `TimeSpan` as a signed duration. We reproduce that with a
 * BigInt tick count, so arithmetic is exact (no float drift), `ToString()` matches .NET, and
 * `DateTime - DateTime` yields a `TimeSpan` to the tick.
 *
 * The transpiler emits a factory per constructor shape for `new DateTime(...)` and
 * `new DateTimeOffset(...)` (`dateTime.of`, `dateTime.fromTicks`, …), each argument in its parameter's
 * place, and routes operators (`+ - < > <= >= == !=`) to the methods here.
 *
 * Scope: construction, calendar/component properties, Add* arithmetic, comparison, parameterless
 * `ToString()` (+ a common-pattern `format`), parse of ISO-8601 and the invariant default. A
 * `DateTime` carries its `Kind` (Utc/Local/Unspecified) as .NET's does, and the local time is the
 * time zone the browser runs in, read through `Date`.
 */

import { activeFormatData, INVARIANT_FORMAT, type DateTimeFormatData } from './culture';
import { calendarOf, civilFromDays, DAYS_0001_TO_1970, daysFromCivil, daysInMonth, isLeapYear, LAST_DAY } from './calendar';
import { readMoment, type Moment, type Refusal } from './date-reading';
import { hash } from './hash';
import { dateText, type DateToWrite } from './date-text';
import { exception, is } from './exceptions';
import { round } from './rounding';
import { symbols } from './format-culture';
import { RESTORE, TEXT, TYPE, typeOf } from './protocols';
import { timeSpanText } from './timespan-text';
import { readTimeSpan } from './timespan-reading';
import type { Restorer } from './hydrate-scalars';

/** A null text handed to `Parse`, as .NET words it: `DateTime`, `DateOnly` and `TimeOnly` name it `s`,
 * `TimeSpan` and `DateTimeOffset` name it `input`. Read through null, it was a NullReferenceException. */
const NULL_S = "Value cannot be null. (Parameter 's')";
const NULL_INPUT = "Value cannot be null. (Parameter 'input')";

/**
 * `TryParse(string, out T)` over a type's `Parse`: the value it reads, or undefined where it
 * refuses the text, as .NET's TryParse answers false for a text its Parse refuses and for a null
 * one, and throws for neither. The compiler writes the value or the type's default through the out
 * argument (#718).
 */
function attempt<T>(
  read: (text: string, invariant?: boolean) => T,
): (text: string | null | undefined, invariant?: boolean) => T | undefined {
  return (text, invariant) => {
    if (text == null) return undefined;
    try {
      return read(text, invariant);
    } catch (error) {
      // What Parse refuses a text with; anything else is a fault of the reader, and stays loud.
      if (
        is(error, 'System.FormatException') ||
        is(error, 'System.OverflowException') ||
        is(error, 'System.ArgumentException')
      )
        return undefined;
      throw error;
    }
  };
}

/**
 * The culture a date or a time is read in: the page's, which `Parse` and `TryParse` read with no
 * provider, with the current culture and with a null one, as .NET reads `CultureInfo.CurrentCulture`;
 * or the invariant one, which the compiler asks for where the call names it (#806, #717).
 */
function readingCulture(invariant = false): DateTimeFormatData {
  return invariant
    ? INVARIANT_FORMAT.dateTimeFormat
    : (activeFormatData()?.dateTimeFormat ?? INVARIANT_FORMAT.dateTimeFormat);
}

const TICKS_PER_MICROSECOND = 10n;
const TICKS_PER_MILLISECOND = 10_000n;
const TICKS_PER_SECOND = 10_000_000n;
const TICKS_PER_MINUTE = 600_000_000n;
const TICKS_PER_HOUR = 36_000_000_000n;
const TICKS_PER_DAY = 864_000_000_000n;

// Ticks of 9999-12-31 23:59:59.9999999 — .NET DateTime.MaxValue.
const MAX_DATETIME_TICKS = 3_155_378_975_999_999_999n;

/** The ticks of 1970-01-01, where JavaScript's `Date` counts its milliseconds from. */
const UNIX_EPOCH_TICKS = BigInt(DAYS_0001_TO_1970) * TICKS_PER_DAY;

/**
 * `DateTimeKind`, held as the browser holds a member of any enum that is not [Flags]: its twin name.
 * A value no member names is held as its number, as `(DateTimeKind)7` crosses, and refused (#606).
 */
export type DateTimeKind = 'unspecified' | 'utc' | 'local';

const KINDS: readonly unknown[] = ['unspecified', 'utc', 'local'];

/** A kind that is no `DateTimeKind` member, refused in .NET's words. */
function checkedKind(kind: unknown): DateTimeKind {
  if (!KINDS.includes(kind)) throw exception('System.ArgumentException', "Invalid DateTimeKind value. (Parameter 'kind')");
  return kind as DateTimeKind;
}

/**
 * The offset from UTC the browser's time zone has at an instant, in ticks: what `Date` reads from the
 * zone, daylight saving included. .NET reads the machine's zone the same way, through
 * `TimeZoneInfo.Local` (#626).
 */
function localOffsetAt(utcTicks: bigint): bigint {
  const ms = Number((utcTicks - UNIX_EPOCH_TICKS) / TICKS_PER_MILLISECOND);
  return BigInt(Math.round(-new Date(ms).getTimezoneOffset() * 60_000)) * TICKS_PER_MILLISECOND;
}

/**
 * The offset the browser's time zone has for a clock time it shows, as .NET's
 * `TimeZoneInfo.GetUtcOffset` reads a local time: the one offset that names that clock time, or, for
 * a clock time a transition skips or repeats, the standard one, the smaller of the two around it.
 * A repeated clock time marked as its daylight occurrence (`daylight`, see {@link localOf}) takes
 * the daylight one, the larger. A date's text reads its offset through it, by {@link utcOffsetOf} (#472).
 */
function localOffsetFor(localTicks: bigint, daylight = false): bigint {
  const before = localOffsetAt(localTicks - TICKS_PER_DAY);
  const after = localOffsetAt(localTicks + TICKS_PER_DAY);
  const naming = [before, after].filter((offset) => localOffsetAt(localTicks - offset) === offset);
  if (naming.length === 1) return naming[0];
  const standard = before < after ? before : after;
  return daylight && naming.length === 2 ? (before < after ? after : before) : standard;
}

/**
 * How far east of UTC a date's clock time is, in ticks, as its kind reads it: nothing for a UTC time,
 * and the browser's zone's offset for any other, the daylight one for a repeated hour marked so. A
 * clock time of no kind is read as local, as .NET's `ToUniversalTime` and its `z` read it. The
 * formatter's `o`, `K`, `z` and `U` write from it.
 */
function utcOffsetOf(value: DateTime): bigint {
  return value.kind === 'utc' ? 0n : localOffsetFor(value.ticks, value.ambiguousDaylight);
}

/** What a type the server writes as text restores itself from: that text, read by `read`; anything else passes through. */
function fromText(incoming: unknown, read: (text: string) => unknown): unknown {
  return typeof incoming === 'string' ? read(incoming) : incoming;
}

/** A DateOnly or a TimeOnly as its text is drawn from: a clock time of no kind, read as local where its offset is asked. */
function ofNoKind(type: 'dateOnly' | 'timeOnly', ticks: bigint): DateToWrite {
  return { type, ticks, kind: 'unspecified', offset: () => localOffsetFor(ticks) };
}

/**
 * The local clock time an instant shows, of the local kind, marked where it is the daylight
 * occurrence of a clock time the zone repeats, as .NET marks it beside the kind: read back without
 * the mark, a repeated hour is its standard occurrence, and `ToUniversalTime` landed an hour off the
 * instant it came from (#606).
 */
function localOf(utcTicks: bigint): DateTime {
  const offset = localOffsetAt(utcTicks);
  const local = clampedTicks(utcTicks + offset);
  return new DateTime(local, 'local', offset !== localOffsetFor(local));
}

/** Ticks clamped to the calendar, as .NET's `ToLocalTime` and `ToUniversalTime` clamp a conversion
 * that runs past `MinValue` or `MaxValue`. */
function clampedTicks(ticks: bigint): bigint {
  return ticks < 0n ? 0n : ticks > MAX_DATETIME_TICKS ? MAX_DATETIME_TICKS : ticks;
}

/** The instant now, in UTC ticks, read once for every member that needs it. */
function utcTicksNow(): bigint {
  return UNIX_EPOCH_TICKS + BigInt(Date.now()) * TICKS_PER_MILLISECOND;
}

function pad(n: number, width: number): string {
  const s = Math.abs(n).toString();
  return s.length >= width ? s : '0'.repeat(width - s.length) + s;
}

// ---------------------------------------------------------------------------------------------
// TimeSpan
// ---------------------------------------------------------------------------------------------

export class TimeSpan {
  constructor(readonly ticks: bigint) {}

  // Component parts (whole, truncated toward zero — matching .NET).
  get days(): number {
    return Number(this.ticks / TICKS_PER_DAY);
  }
  get hours(): number {
    return Number((this.ticks / TICKS_PER_HOUR) % 24n);
  }
  get minutes(): number {
    return Number((this.ticks / TICKS_PER_MINUTE) % 60n);
  }
  get seconds(): number {
    return Number((this.ticks / TICKS_PER_SECOND) % 60n);
  }
  get milliseconds(): number {
    return Number((this.ticks / TICKS_PER_MILLISECOND) % 1000n);
  }
  /** The microseconds of the millisecond, a tick being a tenth of one. */
  get microseconds(): number {
    return Number((this.ticks / 10n) % 1000n);
  }
  /** The nanoseconds of the microsecond, in hundreds: a tick is the finest a span holds. */
  get nanoseconds(): number {
    return Number((this.ticks % 10n) * 100n);
  }

  // Fractional totals.
  get totalDays(): number {
    return Number(this.ticks) / Number(TICKS_PER_DAY);
  }
  get totalHours(): number {
    return Number(this.ticks) / Number(TICKS_PER_HOUR);
  }
  get totalMinutes(): number {
    return Number(this.ticks) / Number(TICKS_PER_MINUTE);
  }
  get totalSeconds(): number {
    return Number(this.ticks) / Number(TICKS_PER_SECOND);
  }
  get totalMilliseconds(): number {
    return Number(this.ticks) / Number(TICKS_PER_MILLISECOND);
  }
  get totalMicroseconds(): number {
    return Number(this.ticks) / 10;
  }
  get totalNanoseconds(): number {
    return Number(this.ticks) * 100;
  }

  /**
   * `Multiply(double)` and `*`: the ticks, as a double, times the factor, rounded to the even tick as
   * .NET's `Math.Round` rounds them. A factor that is NaN is .NET's ArgumentException naming it.
   */
  multiply(factor: number): TimeSpan {
    if (Number.isNaN(factor)) throw exception('System.ArgumentException', `${NOT_A_NUMBER} (Parameter 'factor')`);
    return fromDoubleTicks(round(Number(this.ticks) * factor));
  }

  /**
   * `Divide(double)` and `/` by a number: the ticks over the divisor, rounded to the even tick, a NaN
   * divisor refused by its name; `Divide(TimeSpan)` and `/` by a span: the ratio of the two, a double.
   */
  divide(divisor: number): TimeSpan;
  divide(divisor: TimeSpan): number;
  divide(divisor: number | TimeSpan): TimeSpan | number {
    if (divisor instanceof TimeSpan) return Number(this.ticks) / Number(divisor.ticks);
    if (Number.isNaN(divisor)) throw exception('System.ArgumentException', `${NOT_A_NUMBER} (Parameter 'divisor')`);
    return fromDoubleTicks(round(Number(this.ticks) / divisor));
  }

  /** `Add` and `+`: past the range a span holds, .NET's OverflowException. */
  add(other: TimeSpan): TimeSpan {
    return summed(this.ticks + other.ticks);
  }
  /** `Subtract` and `-`: past the range a span holds, .NET's OverflowException. */
  sub(other: TimeSpan): TimeSpan {
    return summed(this.ticks - other.ticks);
  }
  /** `Negate` and a `-` in front: the least span has no positive twin, and .NET refuses it. */
  negate(): TimeSpan {
    if (this.ticks === MIN_TICKS) {
      throw exception('System.OverflowException', 'Negating the minimum value of a twos complement number is invalid.');
    }
    return new TimeSpan(-this.ticks);
  }
  /** `Duration`: the length, which the least span's is past the largest one's, and .NET refuses it. */
  duration(): TimeSpan {
    if (this.ticks === MIN_TICKS) {
      throw exception(
        'System.OverflowException',
        'The duration cannot be returned for TimeSpan.MinValue because the absolute value of TimeSpan.MinValue exceeds the value of TimeSpan.MaxValue.',
      );
    }
    return new TimeSpan(this.ticks < 0n ? -this.ticks : this.ticks);
  }

  /**
   * `CompareTo(TimeSpan)` and `CompareTo(object)`, where a null is less than every value (#569), and a
   * value of another kind is .NET's ArgumentException.
   */
  compareTo(other: TimeSpan | null): number {
    if (other == null) return 1;
    if (!(other instanceof TimeSpan)) throw exception('System.ArgumentException', 'Object must be of type TimeSpan.');
    return this.ticks < other.ticks ? -1 : this.ticks > other.ticks ? 1 : 0;
  }
  /** `Equals(object)`: a TimeSpan of the same ticks, and nothing of another kind (a date has ticks too). */
  equals(other: unknown): boolean {
    return other instanceof TimeSpan && this.ticks === other.ticks;
  }

  /** `GetHashCode()`: its ticks', as `equals` reads them. */
  getHashCode(): number {
    return hash(this.ticks);
  }

  /** .NET "c" (constant) format: `[-][d.]hh:mm:ss[.fffffff]`. A format is the formatter's
   * (`$eq$text$format`), which writes the others (#837). */
  toString(): string {
    return timeSpanText(this.ticks, 'c', '.');
  }

  /** System.Text.Json serializes TimeSpan in the "c" format — same as toString. */
  toJSON(): string {
    return this.toString();
  }

  get [TYPE](): string {
    return 'System.TimeSpan';
  }
  /** Its format is its own, the general forms with the culture's decimal separator: .NET reads its date-time
   * one, which equals the number one in every culture .NET ships (#837). */
  [TEXT](format: string | null): string {
    return format === null ? this.toString() : timeSpanText(this.ticks, format, symbols().decimal);
  }
  [RESTORE](incoming: unknown): unknown {
    return fromText(incoming, timeSpan.parse);
  }
}

const MAX_TICKS = 9_223_372_036_854_775_807n;
const MIN_TICKS = -9_223_372_036_854_775_808n;
/** `long.MaxValue` as the double .NET compares a scaled count with: 2^63, one past it. */
const TICKS_BOUND = 2 ** 63;
const TOO_LONG = 'TimeSpan overflowed because the duration is too long.';
const NOT_A_NUMBER = 'TimeSpan does not accept floating point Not-a-Number values.';

/** A tick count a span can hold, or .NET's refusal: an integer count past it is an argument out of
 * range, where a real one overflows ({@link interval}). */
function checkedTicks(ticks: bigint): TimeSpan {
  if (ticks > MAX_TICKS || ticks < MIN_TICKS) {
    throw exception('System.ArgumentOutOfRangeException', TOO_LONG);
  }
  return new TimeSpan(ticks);
}

/**
 * A count of units, as .NET 7 and later read one. A long, which is a bigint here
 * (`TimeSpan.FromSeconds(90)` binds .NET 9's long overload), is exact. A number is scaled to TICKS
 * in doubles and truncated toward zero, as .NET's double overload does: `FromSeconds(0.00001)` is
 * 100 ticks and `FromMilliseconds(0.5)` 5,000, where rounding to the millisecond, as .NET 6 and
 * earlier did, answered 0 and 10,000, and an integral double past 2^53 ticks keeps the product's
 * rounding. The int overloads (`FromDays(int)`, `FromHours(int)`) arrive as numbers too, and every
 * count inside the range a span holds is exact in doubles for them. Each is checked against that
 * range.
 */
function interval(value: bigint | number, ticksPerUnit: bigint): TimeSpan {
  if (typeof value === 'bigint') return checkedTicks(value * ticksPerUnit);
  if (Number.isNaN(value)) throw exception('System.ArgumentException', NOT_A_NUMBER);
  const ticks = value * Number(ticksPerUnit);
  if (ticks > TICKS_BOUND || ticks < -TICKS_BOUND) throw exception('System.OverflowException', TOO_LONG);
  // A product of exactly 2^63 passes that check, and is MaxValue in .NET.
  return new TimeSpan(ticks === TICKS_BOUND ? MAX_TICKS : BigInt(Math.trunc(ticks)));
}

/** A sum or a difference of two spans: past the range a span holds, .NET's OverflowException. */
function summed(ticks: bigint): TimeSpan {
  if (ticks > MAX_TICKS || ticks < MIN_TICKS) throw exception('System.OverflowException', TOO_LONG);
  return new TimeSpan(ticks);
}

/**
 * A span of a count of ticks a double holds, whole, as .NET's `IntervalFromDoubleTicks` makes it for a
 * product or a quotient: past the range a span holds, or NaN, an OverflowException, and 2^63, one past
 * the largest, `MaxValue`, which .NET's comparison with a long reads it as.
 */
function fromDoubleTicks(ticks: number): TimeSpan {
  if (Number.isNaN(ticks) || ticks > TICKS_BOUND || ticks < -TICKS_BOUND) {
    throw exception('System.OverflowException', TOO_LONG);
  }
  return new TimeSpan(ticks === TICKS_BOUND ? MAX_TICKS : BigInt(ticks));
}

/** A component of .NET 9's factories: an int or a long, or one the call left out. */
type Component = bigint | number | undefined;

/** Microseconds in each component of .NET 9's factories, largest first. */
const MICROSECONDS = [86_400_000_000n, 3_600_000_000n, 60_000_000n, 1_000_000n, 1_000n, 1n];

/**
 * .NET 9's component factories — `FromDays(days, hours, minutes, seconds, milliseconds,
 * microseconds)` and the shorter ones that start lower — for the components from `unit` down:
 * each may be negative, their sum is exact (an Int128 in .NET), and the span it makes is checked.
 * An omitted component is 0. A single argument is the one-unit overload, read by `interval`.
 */
function components(unit: number, ticksPerUnit: bigint) {
  return (value: bigint | number, ...rest: Component[]): TimeSpan => {
    if (rest.length === 0) return interval(value, ticksPerUnit);
    let microseconds = 0n;
    [value, ...rest].forEach((part, i) => {
      microseconds += BigInt(part ?? 0) * MICROSECONDS[unit + i];
    });
    return checkedTicks(microseconds * 10n);
  };
}

export interface TimeSpanFactory {
  (ticks: bigint | number): TimeSpan;
  (hours: number, minutes: number, seconds: number): TimeSpan;
  (days: number, hours: number, minutes: number, seconds: number): TimeSpan;
  (days: number, hours: number, minutes: number, seconds: number, milliseconds: number): TimeSpan;
  fromDays(value: bigint | number, ...components: Component[]): TimeSpan;
  fromHours(value: bigint | number, ...components: Component[]): TimeSpan;
  fromMinutes(value: bigint | number, ...components: Component[]): TimeSpan;
  fromSeconds(value: bigint | number, ...components: Component[]): TimeSpan;
  fromMilliseconds(value: bigint | number, ...components: Component[]): TimeSpan;
  fromMicroseconds(value: bigint | number): TimeSpan;
  fromTicks(value: bigint | number): TimeSpan;
  /** `TimeSpan.Parse`, in the page's culture, or the invariant one where `invariant` says so. */
  parse(text: string, invariant?: boolean): TimeSpan;
  tryParse(text: string | null | undefined, invariant?: boolean): TimeSpan | undefined;
  readonly zero: TimeSpan;
  minValue(): TimeSpan;
  maxValue(): TimeSpan;
  /** `TimeSpan.Compare`: -1, 0 or 1, by the ticks. */
  compare(t1: TimeSpan, t2: TimeSpan): number;
  /** The static `TimeSpan.Equals`: the same ticks. */
  equals(t1: TimeSpan, t2: TimeSpan): boolean;
}

/** Mirrors C# `new TimeSpan(...)` overloads (dispatched by arity) plus the static factories. */
function timeSpanImpl(...args: number[] | bigint[]): TimeSpan {
  if (args.length === 1) {
    const v = args[0];
    return new TimeSpan(typeof v === 'bigint' ? v : BigInt(Math.trunc(v)));
  }
  // (h, m, s) | (d, h, m, s) | (d, h, m, s, ms)
  const n = args as number[];
  let days = 0,
    hours = 0,
    minutes = 0,
    seconds = 0,
    ms = 0;
  if (n.length === 3) [hours, minutes, seconds] = n;
  else if (n.length === 4) [days, hours, minutes, seconds] = n;
  else [days, hours, minutes, seconds, ms] = n;
  const ticks =
    BigInt(days) * TICKS_PER_DAY +
    BigInt(hours) * TICKS_PER_HOUR +
    BigInt(minutes) * TICKS_PER_MINUTE +
    BigInt(seconds) * TICKS_PER_SECOND +
    BigInt(ms) * TICKS_PER_MILLISECOND;
  return new TimeSpan(ticks);
}

// Callable base + attached static factories (fromDays/parse/…): the impl is the overloaded call
// signature and the statics are assigned just below, so the two-step `unknown` cast is required.
export const timeSpan = timeSpanImpl as unknown as TimeSpanFactory;
timeSpan.fromDays = components(0, TICKS_PER_DAY);
timeSpan.fromHours = components(1, TICKS_PER_HOUR);
timeSpan.fromMinutes = components(2, TICKS_PER_MINUTE);
timeSpan.fromSeconds = components(3, TICKS_PER_SECOND);
timeSpan.fromMilliseconds = components(4, TICKS_PER_MILLISECOND);
timeSpan.fromMicroseconds = (v) => interval(v, 10n);
timeSpan.fromTicks = (v) => new TimeSpan(typeof v === 'bigint' ? v : BigInt(Math.trunc(v)));
timeSpan.compare = (t1, t2) => t1.compareTo(t2);
timeSpan.equals = (t1, t2) => t1.ticks === t2.ticks;
timeSpan.parse = (text: string, invariant = false): TimeSpan => {
  if (text == null) throw exception('System.ArgumentNullException', NULL_INPUT);
  // .NET reads the invariant pattern in every culture and the culture's own beside it, whose fraction
  // starts with the culture's decimal separator: `1:02:03,5` in pt-BR (#806, #857).
  const decimal = invariant
    ? '.'
    : (activeFormatData()?.numberFormat.numberDecimalSeparator ?? '.');
  const read = readTimeSpan(text, decimal);
  if (read === 'format')
    throw exception(
      'System.FormatException',
      `String '${text}' was not recognized as a valid TimeSpan.`,
    );
  if (read === 'overflow')
    throw exception(
      'System.OverflowException',
      `The TimeSpan string '${text}' could not be parsed because at least one of the numeric components is out of range or contains too many digits.`,
    );
  if (read === 'index')
    throw exception(
      'System.IndexOutOfRangeException',
      'Index was outside the bounds of the array.',
    );
  return new TimeSpan(read);
};
timeSpan.tryParse = attempt(timeSpan.parse);
(timeSpan as { zero: TimeSpan }).zero = new TimeSpan(0n);
timeSpan.minValue = () => new TimeSpan(-9_223_372_036_854_775_808n);
timeSpan.maxValue = () => new TimeSpan(9_223_372_036_854_775_807n);

// ---------------------------------------------------------------------------------------------
// DateTime
// ---------------------------------------------------------------------------------------------

/** A count past what a date can move by, as `DateTime.AddUnits` refuses one. */
const ADD_OUT_OF_RANGE = "Value to add was out of range. (Parameter 'value')";
/**
 * A result outside 0001-01-01 to 9999-12-31, as .NET refuses one, naming the parameter the member
 * refusing it declares: `value` for `Add` and `AddYears`, `months` for `AddMonths`, `t` for the
 * operators.
 */
function unrepresentable(parameter = 'value'): string {
  return `The added or subtracted value results in an un-representable DateTime. (Parameter '${parameter}')`;
}
/** A count of months past what a date can move by, as `AddMonths` refuses one. */
const BAD_MONTHS = "Months value must be between +/-120000. (Parameter 'months')";
/** A count of years past what a date can move by, as `AddYears` refuses one. */
const BAD_YEARS = "Years value must be between +/-10000. (Parameter 'value')";
/** A `DateTimeOffset` whose UTC time leaves the calendar, as its `ValidateDate` refuses one. */
const UTC_OUT_OF_RANGE =
  "The UTC time represented when the offset is applied must be between year 0 and 10,000. (Parameter 'offset')";

/**
 * A double to a long, as .NET 9 and later convert one: toward zero, NaN to 0, and saturated at the
 * ends of a long. `TimeOnly.AddHours(1e20)` saturates before it wraps, and a NaN count adds nothing.
 */
function toLong(value: number): bigint {
  if (Number.isNaN(value)) return 0n;
  if (value >= TICKS_BOUND) return MAX_TICKS;
  if (value <= -TICKS_BOUND) return MIN_TICKS;
  return BigInt(Math.trunc(value));
}

/**
 * The ticks a count of units moves a date by, as .NET 10's `DateTime.AddUnits` computes them: a
 * count past what a date can move by is refused, then the whole units and the fraction become ticks
 * apart, in doubles where .NET uses doubles, and the fraction is truncated toward zero.
 * `AddSeconds(0.00001)` is 100 ticks and `AddMilliseconds(0.5)` 5,000, where rounding to the
 * millisecond, as .NET 6 and earlier did, answered 0 and 10,000.
 */
function unitTicks(value: number, ticksPerUnit: bigint): bigint {
  if (Math.abs(value) > Number(MAX_DATETIME_TICKS / ticksPerUnit)) {
    throw exception('System.ArgumentOutOfRangeException', ADD_OUT_OF_RANGE);
  }
  const integral = Math.trunc(value);
  return toLong(integral) * ticksPerUnit + toLong((value - integral) * Number(ticksPerUnit));
}

/** Ticks inside the calendar, or the refusal of the member that computed them, as .NET's
 * ArgumentOutOfRangeException naming that member's parameter. */
function calendarTicks(ticks: bigint, parameter = 'value'): bigint {
  if (ticks < 0n || ticks > MAX_DATETIME_TICKS) {
    throw exception('System.ArgumentOutOfRangeException', unrepresentable(parameter));
  }
  return ticks;
}

export class DateTime {
  /**
   * @param ticks the clock time, in ticks from 0001-01-01.
   * @param kind where the clock time is read: `Kind`, which a conversion reads and equality, ordering
   * and the hash leave out, as .NET's do (#606).
   * @param ambiguousDaylight whether a local clock time made from an instant is the daylight
   * occurrence of an hour the zone repeats, which .NET keeps beside the kind so the way back is that
   * instant ({@link localOf}). Arithmetic and `Date` keep it, `SpecifyKind` drops it, and equality,
   * ordering and the hash leave it out, as .NET's do.
   */
  constructor(
    readonly ticks: bigint,
    readonly kind: DateTimeKind = 'unspecified',
    readonly ambiguousDaylight = false,
  ) {}

  /** The same kind, and its mark, at other ticks, as .NET's arithmetic keeps them. */
  private at(ticks: bigint): DateTime {
    return new DateTime(ticks, this.kind, this.ambiguousDaylight);
  }

  private get totalDays(): number {
    return Number(this.ticks / TICKS_PER_DAY);
  }
  private civil() {
    return civilFromDays(this.totalDays);
  }

  get year(): number {
    return this.civil().year;
  }
  get month(): number {
    return this.civil().month;
  }
  get day(): number {
    return this.civil().day;
  }
  get hour(): number {
    return Number((this.ticks / TICKS_PER_HOUR) % 24n);
  }
  get minute(): number {
    return Number((this.ticks / TICKS_PER_MINUTE) % 60n);
  }
  get second(): number {
    return Number((this.ticks / TICKS_PER_SECOND) % 60n);
  }
  get millisecond(): number {
    return Number((this.ticks / TICKS_PER_MILLISECOND) % 1000n);
  }
  /** `Microsecond`: the microseconds past the millisecond, which no member of the twin read (#606). */
  get microsecond(): number {
    return Number((this.ticks / TICKS_PER_MICROSECOND) % 1000n);
  }
  /** `Nanosecond`: the nanoseconds past the microsecond, in steps of a tick's hundred. */
  get nanosecond(): number {
    return Number(this.ticks % TICKS_PER_MICROSECOND) * 100;
  }
  /** Sunday = 0 (matches System.DayOfWeek). 0001-01-01 is a Monday. */
  get dayOfWeek(): number {
    return Number((BigInt(this.totalDays) + 1n) % 7n);
  }
  get dayOfYear(): number {
    const { year } = this.civil();
    return this.totalDays - daysFromCivil(year, 1, 1) + 1;
  }
  get date(): DateTime {
    return this.at(BigInt(this.totalDays) * TICKS_PER_DAY);
  }
  get timeOfDay(): TimeSpan {
    return new TimeSpan(this.ticks % TICKS_PER_DAY);
  }

  /**
   * `ToLocalTime()`: the clock time of this instant in the browser's time zone. A local time is
   * itself, and a time of no kind is read as UTC, as .NET reads it.
   */
  toLocalTime(): DateTime {
    if (this.kind === 'local') return this;
    return localOf(this.ticks);
  }
  /**
   * `ToUniversalTime()`: the UTC clock time of this instant. A UTC time is itself, and a time of no
   * kind is read as local, as .NET reads it.
   */
  toUniversalTime(): DateTime {
    if (this.kind === 'utc') return this;
    return new DateTime(clampedTicks(this.ticks - localOffsetFor(this.ticks, this.ambiguousDaylight)), 'utc');
  }

  addTicks(t: bigint): DateTime {
    return this.at(calendarTicks(this.ticks + t));
  }
  // A fractional count lands on the tick .NET 7 and later land on: see unitTicks.
  addDays(value: number): DateTime {
    return this.addTicks(unitTicks(value, TICKS_PER_DAY));
  }
  addHours(value: number): DateTime {
    return this.addTicks(unitTicks(value, TICKS_PER_HOUR));
  }
  addMinutes(value: number): DateTime {
    return this.addTicks(unitTicks(value, TICKS_PER_MINUTE));
  }
  addSeconds(value: number): DateTime {
    return this.addTicks(unitTicks(value, TICKS_PER_SECOND));
  }
  addMilliseconds(value: number): DateTime {
    return this.addTicks(unitTicks(value, TICKS_PER_MILLISECOND));
  }
  addMicroseconds(value: number): DateTime {
    return this.addTicks(unitTicks(value, TICKS_PER_MICROSECOND));
  }

  /** `AddMonths`: refused past 120000 months either way, or where the result leaves the calendar. */
  addMonths(months: number, parameter = 'months'): DateTime {
    if (months < -120000 || months > 120000) throw exception('System.ArgumentOutOfRangeException', BAD_MONTHS);
    const c = this.civil();
    const i = c.month - 1 + months;
    let year: number, month: number;
    if (i >= 0) {
      month = (i % 12) + 1;
      year = c.year + Math.trunc(i / 12);
    } else {
      month = 12 + ((i + 1) % 12);
      year = c.year + Math.trunc((i - 11) / 12);
    }
    if (year < 1 || year > 9999) throw exception('System.ArgumentOutOfRangeException', unrepresentable(parameter));
    const day = Math.min(c.day, daysInMonth(year, month));
    const datePart = BigInt(daysFromCivil(year, month, day)) * TICKS_PER_DAY;
    return this.at(datePart + (this.ticks % TICKS_PER_DAY));
  }
  /** `AddYears`: refused past 10000 years either way, and where the result leaves the calendar in
   * its own parameter's name. */
  addYears(years: number): DateTime {
    if (years < -10000 || years > 10000) throw exception('System.ArgumentOutOfRangeException', BAD_YEARS);
    return this.addMonths(years * 12, 'value');
  }

  /** DateTime - DateTime -> TimeSpan. */
  diff(other: DateTime): TimeSpan {
    return new TimeSpan(this.ticks - other.ticks);
  }
  /** `Add(TimeSpan)`, and the `+` operator, which names its parameter `t`: refused off the calendar. */
  add(span: TimeSpan, parameter = 'value'): DateTime {
    return this.at(calendarTicks(this.ticks + span.ticks, parameter));
  }
  /** `Subtract(TimeSpan)`, and the `-` operator, which names its parameter `t`. */
  subtract(span: TimeSpan, parameter = 'value'): DateTime {
    return this.at(calendarTicks(this.ticks - span.ticks, parameter));
  }

  /** `CompareTo(DateTime)` and `CompareTo(object)`, where a null is less than every value (#569). */
  compareTo(other: DateTime | null): number {
    if (other == null) return 1;
    return this.ticks < other.ticks ? -1 : this.ticks > other.ticks ? 1 : 0;
  }
  /** `Equals(object)`: a DateTime of the same ticks, and nothing of another kind. */
  equals(other: unknown): boolean {
    return other instanceof DateTime && this.ticks === other.ticks;
  }

  /** `GetHashCode()`: its ticks', as `equals` reads them. */
  getHashCode(): number {
    return hash(this.ticks);
  }

  /** .NET invariant default: `MM/dd/yyyy HH:mm:ss`. With a pattern, see {@link format}. */
  toString(pattern?: string): string {
    if (pattern) return this.format(pattern);
    const c = this.civil();
    return `${pad(c.month, 2)}/${pad(c.day, 2)}/${pad(c.year, 4)} ${pad(this.hour, 2)}:${pad(this.minute, 2)}:${pad(this.second, 2)}`;
  }

  /** Common custom format tokens: yyyy yy MM M dd d HH H mm m ss s. Literals pass through. */
  format(pattern: string): string {
    const c = this.civil();
    const map: Record<string, string> = {
      yyyy: pad(c.year, 4),
      yy: pad(c.year % 100, 2),
      MM: pad(c.month, 2),
      M: String(c.month),
      dd: pad(c.day, 2),
      d: String(c.day),
      HH: pad(this.hour, 2),
      H: String(this.hour),
      mm: pad(this.minute, 2),
      m: String(this.minute),
      ss: pad(this.second, 2),
      s: String(this.second),
    };
    return pattern.replace(/yyyy|yy|MM|M|dd|d|HH|H|mm|m|ss|s/g, (t) => map[t]);
  }

  /**
   * ISO-8601, as System.Text.Json writes a `DateTime`: fractional ticks only when non-zero, and the
   * kind as its suffix, `Z` for UTC and the browser's offset for a local time, where every kind was
   * written as a clock time of no kind.
   */
  toJSON(): string {
    const c = this.civil();
    let s = `${pad(c.year, 4)}-${pad(c.month, 2)}-${pad(c.day, 2)}T${pad(this.hour, 2)}:${pad(this.minute, 2)}:${pad(this.second, 2)}`;
    const frac = this.ticks % TICKS_PER_SECOND;
    if (frac > 0n) s += '.' + frac.toString().padStart(7, '0').replace(/0+$/, '');
    if (this.kind === 'utc') return s + 'Z';
    if (this.kind === 'local') return s + offsetString(localOffsetFor(this.ticks, this.ambiguousDaylight));
    return s;
  }

  get [TYPE](): string {
    return 'System.DateTime';
  }
  [TEXT](format: string | null): string {
    return dateText({ type: 'dateTime', ticks: this.ticks, kind: this.kind, offset: () => utcOffsetOf(this) }, format);
  }
  /** Read as System.Text.Json reads it, its zone included. */
  [RESTORE](incoming: unknown): unknown {
    return fromText(incoming, dateTime.fromJson);
  }
}

/**
 * `DateTime`'s constructors and statics. The compiler names the constructor a `new DateTime(...)`
 * binds and writes each argument in its parameter's place, so no count of arguments has to stand for
 * an overload: the factory took its components by how many it got, and every overload past the
 * second read its arguments in the wrong places (#606).
 */
export interface DateTimeFactory {
  /** `new DateTime(year, month, day[, hour, minute, second[, millisecond[, microsecond]]][, kind])`. */
  of(
    year: number,
    month: number,
    day: number,
    hour?: number,
    minute?: number,
    second?: number,
    millisecond?: number,
    microsecond?: number,
    kind?: DateTimeKind,
  ): DateTime;
  /** `new DateTime(ticks[, kind])`. */
  fromTicks(ticks: bigint | number, kind?: DateTimeKind): DateTime;
  /** `new DateTime(date, time[, kind])`. */
  fromDateAndTime(date: DateOnly, time: TimeOnly, kind?: DateTimeKind): DateTime;
  /** `DateTime.SpecifyKind(value, kind)`: the same clock time, of another kind. */
  specifyKind(value: DateTime, kind: DateTimeKind): DateTime;
  now(): DateTime;
  utcNow(): DateTime;
  today(): DateTime;
  minValue(): DateTime;
  maxValue(): DateTime;
  /** `DateTime.Parse`, in the page's culture, or the invariant one where `invariant` says so. */
  parse(text: string, invariant?: boolean): DateTime;
  tryParse(text: string | null | undefined, invariant?: boolean): DateTime | undefined;
  /**
   * `Convert.ToDateTime` of a text or of an object (#844): null is `MinValue`, where `parse` throws, a
   * text reads as `parse` reads it, and a date is itself. Anything else has no conversion to a date,
   * and .NET names its type: a date or a time of another type by its name, a bool, a long and a
   * decimal by theirs. A number no longer says whether it was an int or a double here, and a char is
   * a text of one character, so those are named, and read, by what the browser holds (#401).
   */
  convert(value: unknown, invariant?: boolean): DateTime;
  /** A `DateTime` as System.Text.Json reads it from the wire: see {@link dateTimeFromJson}. */
  fromJson(text: string): DateTime;
  daysInMonth(year: number, month: number): number;
  isLeapYear(year: number): boolean;
  /** `DateTime.Compare`: -1, 0 or 1, by the ticks, whatever the kinds. */
  compare(t1: DateTime, t2: DateTime): number;
  /** The static `DateTime.Equals`: the same ticks, whatever the kinds. */
  equals(t1: DateTime, t2: DateTime): boolean;
  /** `DateTime.UnixEpoch`: 1970-01-01, UTC. */
  unixEpoch(): DateTime;
}

const BAD_DATE = 'Year, Month, and Day parameters describe an un-representable DateTime.';
const BAD_TIME = 'Hour, Minute, and Second parameters describe an un-representable DateTime.';
const BAD_TICKS = "Ticks must be between DateTime.MinValue.Ticks and DateTime.MaxValue.Ticks. (Parameter 'ticks')";

/** A date's ticks, or .NET's refusal of a year, a month or a day outside the calendar. */
function dateTicks(year: number, month: number, day: number): bigint {
  if (year < 1 || year > 9999 || month < 1 || month > 12 || day < 1 || day > daysInMonth(year, month)) {
    throw exception('System.ArgumentOutOfRangeException', BAD_DATE);
  }
  return BigInt(daysFromCivil(year, month, day)) * TICKS_PER_DAY;
}

/** A clock time's ticks, or .NET's refusal of an hour, a minute or a second outside the day. */
function timeTicks(hour: number, minute: number, second: number): bigint {
  if (hour < 0 || hour > 23 || minute < 0 || minute > 59 || second < 0 || second > 59) {
    throw exception('System.ArgumentOutOfRangeException', BAD_TIME);
  }
  return BigInt(hour) * TICKS_PER_HOUR + BigInt(minute) * TICKS_PER_MINUTE + BigInt(second) * TICKS_PER_SECOND;
}

/** A millisecond or a microsecond, 0 to 999, or .NET's refusal naming the parameter. */
function thousandth(value: number, parameter: string, ticksPerUnit: bigint): bigint {
  if (value < 0 || value > 999) {
    throw exception('System.ArgumentOutOfRangeException', `Valid values are between 0 and 999, inclusive. (Parameter '${parameter}')`);
  }
  return BigInt(value) * ticksPerUnit;
}

/** The components of a clock time, unchecked: what a parsed text and the offsets compute with. */
function fromComponents(
  year: number,
  month: number,
  day: number,
  hour = 0,
  minute = 0,
  second = 0,
  ms = 0,
): DateTime {
  const ticks =
    BigInt(daysFromCivil(year, month, day)) * TICKS_PER_DAY +
    BigInt(hour) * TICKS_PER_HOUR +
    BigInt(minute) * TICKS_PER_MINUTE +
    BigInt(second) * TICKS_PER_SECOND +
    BigInt(ms) * TICKS_PER_MILLISECOND;
  return new DateTime(ticks);
}

/** Ticks the calendar holds, or .NET's refusal of a count outside it. */
function calendarTicksOf(ticks: bigint | number): bigint {
  const value = asBigInt(ticks);
  if (value < 0n || value > MAX_DATETIME_TICKS) throw exception('System.ArgumentOutOfRangeException', BAD_TICKS);
  return value;
}

export const dateTime: DateTimeFactory = {
  // In the order .NET checks them: the millisecond, the kind, the date, the time, and the
  // microsecond, which its constructor adds to what the shorter one built.
  of(year, month, day, hour = 0, minute = 0, second = 0, millisecond = 0, microsecond = 0, kind = 'unspecified') {
    const ms = thousandth(millisecond, 'millisecond', TICKS_PER_MILLISECOND);
    const checked = checkedKind(kind);
    const ticks = dateTicks(year, month, day) + timeTicks(hour, minute, second) + ms;
    return new DateTime(ticks + thousandth(microsecond, 'microsecond', TICKS_PER_MICROSECOND), checked);
  },
  fromTicks(ticks, kind = 'unspecified') {
    const value = calendarTicksOf(ticks);
    return new DateTime(value, checkedKind(kind));
  },
  fromDateAndTime(date, time, kind = 'unspecified') {
    return new DateTime(BigInt(date.dayNumber) * TICKS_PER_DAY + time.ticks, checkedKind(kind));
  },
  specifyKind(value, kind) {
    return new DateTime(value.ticks, checkedKind(kind));
  },
  /** The browser's clock time now, local: `Date` reads both from one instant. */
  now: () => localOf(utcTicksNow()),
  utcNow: () => new DateTime(utcTicksNow(), 'utc'),
  today: () => dateTime.now().date,
  minValue: () => new DateTime(0n),
  maxValue: () => new DateTime(MAX_DATETIME_TICKS),
  daysInMonth,
  isLeapYear,
  compare: (t1, t2) => t1.compareTo(t2),
  equals: (t1, t2) => t1.ticks === t2.ticks,
  unixEpoch: () => new DateTime(UNIX_EPOCH_TICKS, 'utc'),
  parse: (text, invariant) => parseDateTime(text, invariant),
  tryParse: attempt(parseDateTime),
  convert(value, invariant) {
    if (value === null || value === undefined) return dateTime.minValue();
    if (typeof value === 'string') return parseDateTime(value, invariant);
    if (value instanceof DateTime) return value;
    const type = typeOf(value);
    if (type !== undefined && type !== 'System.Decimal') {
      throw exception('System.InvalidCastException', `Unable to cast object of type '${type}' to type 'System.IConvertible'.`);
    }
    const held =
      typeof value === 'boolean'
        ? 'Boolean'
        : typeof value === 'bigint'
          ? 'Int64'
          : type === 'System.Decimal'
            ? 'Decimal'
            : typeof value === 'number' && Number.isInteger(value)
              ? 'Int32'
              : typeof value === 'number'
                ? 'Double'
                : 'Object';
    throw exception('System.InvalidCastException', `Invalid cast from '${held}' to 'DateTime'.`);
  },
  fromJson: (text) => dateTimeFromJson(text),
};

/**
 * What reading ISO-8601 text found: a clock time (the wire form, `yyyy-MM-dd[Thh:mm:ss[.fffffff]]`)
 * with the zone written after it (`Z`, an offset in ticks, or nothing); `'date'` or `'time'` for text of
 * that form whose date or clock does not exist, which .NET refuses in different words; or null for text
 * of another form. Nothing may follow the zone, and an offset past fourteen hours or with a minute past
 * 59 is no zone (found by review, #606). A component out of range normalized into the next day or
 * month, so `2026-02-29` read as March 1 (found by review, #606).
 */
type IsoRead = { ticks: bigint; zone: 'utc' | bigint | null } | 'date' | 'time' | null;

function readIso(text: string): IsoRead {
  // The trailing white space is cut before the pattern reads the text, and the white space before a
  // zone is only read when a zone follows it: two runs of `\s*` either side of an optional zone made
  // a line of spaces cost the square of its length (CodeQL).
  const m = /^(\d{4})-(\d{2})-(\d{2})(?:[T ](\d{2}):(\d{2}):(\d{2})(?:\.(\d+))?)?(?:\s*(Z|[+-]\d{2}:?\d{2}))?$/.exec(
    text.trimEnd(),
  );
  if (!m) return null;
  const [year, month, day, hour, minute, second] = [+m[1], +m[2], +m[3], +(m[4] ?? 0), +(m[5] ?? 0), +(m[6] ?? 0)];
  if (year < 1 || month < 1 || month > 12 || day < 1 || day > daysInMonth(year, month)) return 'date';
  if (hour > 23 || minute > 59 || second > 59) return 'time';
  const frac = m[7] ? BigInt(m[7].padEnd(7, '0').slice(0, 7)) : 0n;
  const ticks = fromComponents(year, month, day, hour, minute, second).ticks + frac;
  if (m[8] === undefined) return { ticks, zone: null };
  if (m[8] === 'Z') return { ticks, zone: 'utc' };
  const digits = m[8].slice(1).replace(':', '');
  const hours = Number(digits.slice(0, 2));
  const minutes = Number(digits.slice(2));
  if (minutes > 59 || hours * 60 + minutes > 14 * 60) return null;
  const offset = BigInt(hours) * TICKS_PER_HOUR + BigInt(minutes) * TICKS_PER_MINUTE;
  return { ticks, zone: m[8][0] === '-' ? -offset : offset };
}

/** The local clock time of the instant a clock time written with a zone names, of the local kind. */
function localFrom(ticks: bigint, zone: 'utc' | bigint): DateTime {
  return localOf(zone === 'utc' ? ticks : ticks - zone);
}

/**
 * `DateTime.Parse`: a date in the culture's order, a clock with its designators and separators, and a
 * time zone written after them, which moves the value to the browser's local time, of the local kind,
 * as .NET's Parse does (#806).
 */
function parseDateTime(text: string, invariant = false): DateTime {
  if (text == null) throw exception('System.ArgumentNullException', NULL_S);
  const culture = readingCulture(invariant);
  const read = readMoment(text, culture);
  if ('refused' in read) throw refusalOf(text, read, culture);
  const ticks = momentTicks(read);
  return read.zone === null ? new DateTime(ticks) : localFrom(ticks, read.zone);
}

/** Today where a text names no date: at `zone` where a `DateTimeOffset` reads one, as .NET takes it, and the
 * local day otherwise. */
function today(zone: Moment['zone']): { year: number; month: number; day: number } {
  if (zone === null) {
    const now = new Date();
    return { year: now.getFullYear(), month: now.getMonth() + 1, day: now.getDate() };
  }
  const at = new Date(Date.now() + Number((zone === 'utc' ? 0n : zone) / TICKS_PER_MILLISECOND));
  return { year: at.getUTCFullYear(), month: at.getUTCMonth() + 1, day: at.getUTCDate() };
}

/** The ticks of the clock time a text names, its date and clock, a clock with no date being today's at `zone`. */
function momentTicks({ date, clock }: Moment, zone: Moment['zone'] = null): bigint {
  const { year, month, day } = date ?? today(zone);
  return (
    fromComponents(year, month, day, clock?.hour ?? 0, clock?.minute ?? 0, clock?.second ?? 0).ticks +
    BigInt(clock?.fraction ?? 0)
  );
}

/** Why a text names no DateTime, in .NET's words for each. */
function refusalOf(text: string, refusal: Refusal, culture: DateTimeFormatData): Error {
  switch (refusal.refused) {
    case 'word':
      return exception(
        'System.FormatException',
        `The string '${text}' was not recognized as a valid DateTime. There is an unknown word starting at index '${refusal.index}'.`,
      );
    case 'clock':
      return unsupported(text, calendarOf(culture.calendar).name);
    case 'zone':
      return exception(
        'System.FormatException',
        `The time zone offset of string '${text}' must be within plus or minus 14 hours.`,
      );
    case 'weekday':
      return exception(
        'System.FormatException',
        `String '${text}' was not recognized as a valid DateTime because the day of week was incorrect.`,
      );
    default:
      return unrecognized(text);
  }
}

/** .NET's refusal of a date or a time that names more than its type holds: a time beside a date. */
function notSpecific(text: string, type: 'DateOnly' | 'TimeOnly'): Error {
  return exception(
    'System.FormatException',
    `String '${text}' contains parts which are not specific to the ${type}.`,
  );
}

/** .NET's refusal of text that names no date it can read. */
function unrecognized(text: string): Error {
  return exception('System.FormatException', `String '${text}' was not recognized as a valid DateTime.`);
}

/** .NET's refusal of text whose clock does not exist: an hour of 24, a minute or a second of 60. It names
 * the culture's calendar, the ISO form's refusal among them, which is read in the Gregorian one (#1191). */
function unsupported(text: string, calendar: string): Error {
  return exception(
    'System.FormatException',
    `The DateTime represented by the string '${text}' is not supported in calendar '${calendar}'.`,
  );
}

/**
 * A `DateTime` as System.Text.Json reads one, what the server renders and a Server Action answers: `Z`
 * is a UTC time, an offset is moved to the browser's local time, and no zone is a clock time of no
 * kind. Hydration dropped the zone, so a UTC value came back of no kind and `ToUniversalTime()` moved
 * it again.
 */
function dateTimeFromJson(text: string): DateTime {
  const iso = readIso(text.trim());
  // System.Text.Json reads ISO-8601 and nothing else: the parser's own forms, `01/15/2024 09:30:00`
  // among them, were accepted (found by review, #606).
  if (iso === null || typeof iso === 'string') {
    throw exception('System.Text.Json.JsonException', 'The JSON value could not be converted to System.DateTime.');
  }
  if (iso.zone === null) return new DateTime(iso.ticks);
  return iso.zone === 'utc' ? new DateTime(iso.ticks, 'utc') : localFrom(iso.ticks, iso.zone);
}

// ---------------------------------------------------------------------------------------------
// DateOnly (.NET 6+) — a calendar date with no time-of-day.
// ---------------------------------------------------------------------------------------------

export class DateOnly {
  /** Days since 0001-01-01 (0001-01-01 = 0), matching .NET DateOnly.DayNumber. */
  constructor(readonly dayNumber: number) {}

  /** `ToDateTime(time[, kind])`: the date at that time of day, of that kind or of none. */
  toDateTime(time: TimeOnly, kind?: DateTimeKind): DateTime {
    return dateTime.fromDateAndTime(this, time, kind);
  }

  private civil() {
    return civilFromDays(this.dayNumber);
  }

  get year(): number {
    return this.civil().year;
  }
  get month(): number {
    return this.civil().month;
  }
  get day(): number {
    return this.civil().day;
  }
  get dayOfWeek(): number {
    return Number((BigInt(this.dayNumber) + 1n) % 7n);
  } // Sunday = 0
  get dayOfYear(): number {
    return this.dayNumber - daysFromCivil(this.civil().year, 1, 1) + 1;
  }

  /** `AddDays`: refused where the day leaves 0001-01-01 to 9999-12-31, as .NET refuses it. */
  addDays(value: number): DateOnly {
    const day = this.dayNumber + Math.trunc(value);
    if (day < 0 || day > LAST_DAY) throw exception('System.ArgumentOutOfRangeException', ADD_OUT_OF_RANGE);
    return new DateOnly(day);
  }
  /** `AddMonths` and `AddYears`: the date's `DateTime` moved, so a count and a result past the
   * calendar are refused in the same words and parameter names .NET's `DateOnly` uses. */
  addMonths(months: number): DateOnly {
    return dateOnly.fromDateTime(this.atMidnight().addMonths(months));
  }
  addYears(years: number): DateOnly {
    return dateOnly.fromDateTime(this.atMidnight().addYears(years));
  }
  private atMidnight(): DateTime {
    return new DateTime(BigInt(this.dayNumber) * TICKS_PER_DAY);
  }

  /** `CompareTo(DateOnly)` and `CompareTo(object)`, where a null is less than every value (#569). */
  compareTo(other: DateOnly | null): number {
    if (other == null) return 1;
    return this.dayNumber < other.dayNumber ? -1 : this.dayNumber > other.dayNumber ? 1 : 0;
  }
  /** `Equals(object)`: a DateOnly of the same day, and nothing of another kind. */
  equals(other: unknown): boolean {
    return other instanceof DateOnly && this.dayNumber === other.dayNumber;
  }

  /** `GetHashCode()`: its day's, as `equals` reads it. */
  getHashCode(): number {
    return hash(this.dayNumber);
  }

  /** .NET invariant short date: `MM/dd/yyyy`. */
  toString(pattern?: string): string {
    const c = this.civil();
    if (pattern) {
      const map: Record<string, string> = {
        yyyy: pad(c.year, 4),
        yy: pad(c.year % 100, 2),
        MM: pad(c.month, 2),
        M: String(c.month),
        dd: pad(c.day, 2),
        d: String(c.day),
      };
      return pattern.replace(/yyyy|yy|MM|M|dd|d/g, (t) => map[t]);
    }
    return `${pad(c.month, 2)}/${pad(c.day, 2)}/${pad(c.year, 4)}`;
  }

  /** ISO `yyyy-MM-dd` (what System.Text.Json reads/writes for DateOnly). */
  toJSON(): string {
    const c = this.civil();
    return `${pad(c.year, 4)}-${pad(c.month, 2)}-${pad(c.day, 2)}`;
  }

  [RESTORE](incoming: unknown): unknown {
    return fromText(incoming, dateOnly.parse);
  }
  get [TYPE](): string {
    return 'System.DateOnly';
  }
  [TEXT](format: string | null): string {
    return dateText(ofNoKind('dateOnly', BigInt(this.dayNumber) * TICKS_PER_DAY), format);
  }
}

export interface DateOnlyFactory {
  (year: number, month: number, day: number): DateOnly;
  fromDayNumber(dayNumber: number): DateOnly;
  fromDateTime(dt: DateTime): DateOnly;
  minValue(): DateOnly;
  maxValue(): DateOnly;
  /** `DateOnly.Parse`, in the page's culture, or the invariant one where `invariant` says so. */
  parse(text: string, invariant?: boolean): DateOnly;
  /** The date a reader TYPED, by the culture's field order, or undefined if it is none. */
  tryParse(text: string | null | undefined, invariant?: boolean): DateOnly | undefined;
}

export const dateOnly = ((year: number, month: number, day: number) =>
  new DateOnly(daysFromCivil(year, month, day))) as DateOnlyFactory;
dateOnly.fromDayNumber = (n) => new DateOnly(n);
dateOnly.fromDateTime = (dt) => new DateOnly(Number(dt.ticks / TICKS_PER_DAY));
dateOnly.minValue = () => new DateOnly(0);
dateOnly.maxValue = () => new DateOnly(daysFromCivil(9999, 12, 31));
/**
 * `DateOnly.Parse`: a typed date, by the culture's field order, the half of parsing that cannot be
 * guessed. `07/08` is July 8th to a reader in Chicago and August 7th to one in São Paulo, and a parser
 * that picks one silently is wrong twelve times a year for half the world. The order comes from the
 * culture's own short date pattern, `DateTimeFormatInfo`'s, which travels with every page
 * (`CultureFormat`, #471), so the client reads a typed date exactly as the server would.
 */
dateOnly.parse = (text: string, invariant = false): DateOnly => {
  if (text == null) throw exception('System.ArgumentNullException', NULL_S);
  const read = readMoment(text, readingCulture(invariant));
  if (!('refused' in read) && (read.clock !== null || read.zone !== null)) throw notSpecific(text, 'DateOnly');
  if ('refused' in read || read.date === null)
    throw exception('System.FormatException', `String '${text}' was not recognized as a valid DateOnly.`);
  return dateOnly(read.date.year, read.date.month, read.date.day);
};

// DateOnly.TryParse of null answered null where .NET answers false (#718).
dateOnly.tryParse = attempt(dateOnly.parse);

// ---------------------------------------------------------------------------------------------
// TimeOnly (.NET 6+) — a time of day with no date. Backed by ticks in [0, TicksPerDay).
// ---------------------------------------------------------------------------------------------

export class TimeOnly {
  constructor(readonly ticks: bigint) {}

  get hour(): number {
    return Number((this.ticks / TICKS_PER_HOUR) % 24n);
  }
  get minute(): number {
    return Number((this.ticks / TICKS_PER_MINUTE) % 60n);
  }
  get second(): number {
    return Number((this.ticks / TICKS_PER_SECOND) % 60n);
  }
  get millisecond(): number {
    return Number((this.ticks / TICKS_PER_MILLISECOND) % 1000n);
  }
  /** The microseconds of the millisecond, a tick being a tenth of one. */
  get microsecond(): number {
    return Number((this.ticks / 10n) % 1000n);
  }
  /** The nanoseconds of the microsecond, in hundreds. */
  get nanosecond(): number {
    return Number((this.ticks % 10n) * 100n);
  }

  /** `Add(TimeSpan)`: the span's ticks on the clock, wrapped within the day. */
  add(span: TimeSpan): TimeOnly {
    return this.wrap(span.ticks);
  }
  /** `IsBetween(start, end)`: from the start, inclusive, to the end, exclusive, across midnight where the
   * end comes first. */
  isBetween(start: TimeOnly, end: TimeOnly): boolean {
    return start.ticks <= end.ticks
      ? start.ticks <= this.ticks && end.ticks > this.ticks
      : start.ticks <= this.ticks || end.ticks > this.ticks;
  }
  /** `ToTimeSpan()`: the time since midnight. */
  toTimeSpan(): TimeSpan {
    return new TimeSpan(this.ticks);
  }
  /** `this - other`: the time from the other one to this, across midnight where this comes first. */
  diff(other: TimeOnly): TimeSpan {
    return this.wrap(-other.ticks).toTimeSpan();
  }

  /** Wraps within a 24h day, matching .NET TimeOnly.Add*. */
  private wrap(deltaTicks: bigint): TimeOnly {
    let t = (this.ticks + deltaTicks) % TICKS_PER_DAY;
    if (t < 0n) t += TICKS_PER_DAY;
    return new TimeOnly(t);
  }
  // One product, converted as .NET 9 and later convert a double, then wrapped: TimeOnly does not
  // split the count into whole units and a fraction, as DateTime does.
  addHours(value: number): TimeOnly {
    return this.wrap(toLong(value * Number(TICKS_PER_HOUR)));
  }
  addMinutes(value: number): TimeOnly {
    return this.wrap(toLong(value * Number(TICKS_PER_MINUTE)));
  }

  /** `CompareTo(TimeOnly)` and `CompareTo(object)`, where a null is less than every value (#569). */
  compareTo(other: TimeOnly | null): number {
    if (other == null) return 1;
    return this.ticks < other.ticks ? -1 : this.ticks > other.ticks ? 1 : 0;
  }
  /** `Equals(object)`: a TimeOnly of the same ticks, and nothing of another kind. */
  equals(other: unknown): boolean {
    return other instanceof TimeOnly && this.ticks === other.ticks;
  }

  /** `GetHashCode()`: its ticks', as `equals` reads them. */
  getHashCode(): number {
    return hash(this.ticks);
  }

  /** .NET invariant short time: `HH:mm`. */
  toString(): string {
    return `${pad(this.hour, 2)}:${pad(this.minute, 2)}`;
  }

  /** ISO `HH:mm:ss[.fffffff]` (what System.Text.Json reads/writes for TimeOnly). */
  toJSON(): string {
    let s = `${pad(this.hour, 2)}:${pad(this.minute, 2)}:${pad(this.second, 2)}`;
    const frac = this.ticks % TICKS_PER_SECOND;
    if (frac > 0n) s += '.' + frac.toString().padStart(7, '0').replace(/0+$/, '');
    return s;
  }

  [RESTORE](incoming: unknown): unknown {
    return fromText(incoming, timeOnly.parse);
  }
  get [TYPE](): string {
    return 'System.TimeOnly';
  }
  [TEXT](format: string | null): string {
    return dateText(ofNoKind('timeOnly', this.ticks), format);
  }
}

export interface TimeOnlyFactory {
  (hour: number, minute: number): TimeOnly;
  (hour: number, minute: number, second: number): TimeOnly;
  (hour: number, minute: number, second: number, millisecond: number): TimeOnly;
  (ticks: bigint): TimeOnly;
  fromTimeSpan(span: TimeSpan): TimeOnly;
  /** The time of day of a moment — .NET's TimeOnly.FromDateTime. */
  fromDateTime(value: DateTime): TimeOnly;
  minValue(): TimeOnly;
  maxValue(): TimeOnly;
  /** `TimeOnly.Parse`, in the page's culture, or the invariant one where `invariant` says so. */
  parse(text: string, invariant?: boolean): TimeOnly;
  tryParse(text: string | null | undefined, invariant?: boolean): TimeOnly | undefined;
}

function timeOnlyImpl(...args: number[] | [bigint]): TimeOnly {
  if (args.length === 1 && typeof args[0] === 'bigint') {
    const [ticks] = args;
    if (ticks < 0n || ticks >= TICKS_PER_DAY) {
      throw exception(
        'System.ArgumentOutOfRangeException',
        "Ticks must be between 0 and and TimeOnly.MaxValue.Ticks. (Parameter 'ticks')",
      );
    }
    return new TimeOnly(ticks);
  }
  const [hour, minute, second = 0, millisecond = 0, microsecond = 0] = args as number[];
  return new TimeOnly(
    timeTicks(hour, minute, second) +
      thousandth(millisecond, 'millisecond', TICKS_PER_MILLISECOND) +
      thousandth(microsecond, 'microsecond', 10n),
  );
}

export const timeOnly = timeOnlyImpl as TimeOnlyFactory;
timeOnly.fromTimeSpan = (span) =>
  new TimeOnly(((span.ticks % TICKS_PER_DAY) + TICKS_PER_DAY) % TICKS_PER_DAY);
timeOnly.fromDateTime = (value: DateTime) =>
  new TimeOnly(((value.ticks % TICKS_PER_DAY) + TICKS_PER_DAY) % TICKS_PER_DAY);
timeOnly.minValue = () => new TimeOnly(0n);
timeOnly.maxValue = () => new TimeOnly(TICKS_PER_DAY - 1n);
timeOnly.parse = (text: string, invariant = false): TimeOnly => {
  if (text == null) throw exception('System.ArgumentNullException', NULL_S);
  // The culture's clock, as .NET 10 reads it: an hour, minutes and seconds of one or two digits each,
  // a fraction after the seconds, and an AM or PM designator, or the culture's own, before or after,
  // in any case. An hour alone needs a designator. The whole text, and a clock that exists: `25:00`
  // read as a day and an hour, and `09:30 junk` as half past nine, where .NET refuses both.
  const read = readMoment(text, readingCulture(invariant));
  if (!('refused' in read) && (read.date !== null || read.zone !== null)) throw notSpecific(text, 'TimeOnly');
  if ('refused' in read || read.clock === null) throw notTimeOnly(text);
  const { hour, minute, second, fraction } = read.clock;
  const ticks =
    BigInt(hour) * TICKS_PER_HOUR +
    BigInt(minute) * TICKS_PER_MINUTE +
    BigInt(second) * TICKS_PER_SECOND +
    BigInt(fraction);
  // A fraction that rounds up to the next day is midnight, as .NET's date-time reader carries it.
  return new TimeOnly(ticks % TICKS_PER_DAY);
};

/** .NET's refusal of a text that is no time of day. */
function notTimeOnly(text: string): Error {
  return exception(
    'System.FormatException',
    `String '${text}' was not recognized as a valid TimeOnly.`,
  );
}

timeOnly.tryParse = attempt(timeOnly.parse);

// ---------------------------------------------------------------------------------------------
// DateTimeOffset — a wall-clock DateTime plus an offset from UTC. Compared/equated by the instant.
// ---------------------------------------------------------------------------------------------

function offsetString(offsetTicks: bigint): string {
  const neg = offsetTicks < 0n;
  const abs = neg ? -offsetTicks : offsetTicks;
  return `${neg ? '-' : '+'}${pad(Number(abs / TICKS_PER_HOUR), 2)}:${pad(Number((abs / TICKS_PER_MINUTE) % 60n), 2)}`;
}

export class DateTimeOffset {
  /** @param localTicks wall-clock ticks; @param offsetTicks offset from UTC in ticks. */
  constructor(
    readonly localTicks: bigint,
    readonly offsetTicks: bigint,
  ) {}

  /** The instant in UTC ticks (local − offset). Comparison/equality use this. */
  get utcTicks(): bigint {
    return this.localTicks - this.offsetTicks;
  }

  private civil() {
    return civilFromDays(Number(this.localTicks / TICKS_PER_DAY));
  }
  get year(): number {
    return this.civil().year;
  }
  get month(): number {
    return this.civil().month;
  }
  get day(): number {
    return this.civil().day;
  }
  get hour(): number {
    return Number((this.localTicks / TICKS_PER_HOUR) % 24n);
  }
  get minute(): number {
    return Number((this.localTicks / TICKS_PER_MINUTE) % 60n);
  }
  get second(): number {
    return Number((this.localTicks / TICKS_PER_SECOND) % 60n);
  }
  get millisecond(): number {
    return Number((this.localTicks / TICKS_PER_MILLISECOND) % 1000n);
  }
  /** `Microsecond` and `Nanosecond`, read from the clock time as a `DateTime`'s are (#606). */
  get microsecond(): number {
    return Number((this.localTicks / TICKS_PER_MICROSECOND) % 1000n);
  }
  get nanosecond(): number {
    return Number(this.localTicks % TICKS_PER_MICROSECOND) * 100;
  }
  get dayOfWeek(): number {
    return Number((BigInt(Number(this.localTicks / TICKS_PER_DAY)) + 1n) % 7n);
  }
  get ticks(): bigint {
    return this.localTicks;
  }
  get offset(): TimeSpan {
    return new TimeSpan(this.offsetTicks);
  }
  /** `TotalOffsetMinutes`: the offset in whole minutes, which is all an offset may hold. */
  get totalOffsetMinutes(): number {
    return Number(this.offsetTicks / TICKS_PER_MINUTE);
  }
  /** `DayOfYear`: the clock time's. */
  get dayOfYear(): number {
    return this.dateTime.dayOfYear;
  }
  get dateTime(): DateTime {
    return new DateTime(this.localTicks);
  }
  /**
   * `LocalDateTime`: this instant's clock time in the browser's time zone, of the local kind, where it
   * answered this value's own clock time (#626). Clamped at the calendar's ends, as .NET clamps it.
   */
  get localDateTime(): DateTime {
    return localOf(this.utcTicks);
  }
  /** `UtcDateTime`: the UTC clock time, of the UTC kind. */
  get utcDateTime(): DateTime {
    return new DateTime(this.utcTicks, 'utc');
  }
  get date(): DateTime {
    return new DateTime(BigInt(Number(this.localTicks / TICKS_PER_DAY)) * TICKS_PER_DAY);
  }
  get timeOfDay(): TimeSpan {
    return new TimeSpan(this.localTicks % TICKS_PER_DAY);
  }

  /** Moves the clock time within the calendar, then checks the UTC time, as .NET's `Add` does. */
  addTicks(t: bigint, parameter = 'value'): DateTimeOffset {
    return this.atClock(calendarTicks(this.localTicks + t, parameter));
  }
  /** A new clock time at this offset, refused where its UTC time leaves the calendar, as .NET's
   * `ValidateDate` refuses it after every move of the clock. */
  private atClock(local: bigint): DateTimeOffset {
    const utc = local - this.offsetTicks;
    if (utc < 0n || utc > MAX_DATETIME_TICKS) {
      throw exception('System.ArgumentOutOfRangeException', UTC_OUT_OF_RANGE);
    }
    return new DateTimeOffset(local, this.offsetTicks);
  }
  addDays(v: number): DateTimeOffset {
    return this.addTicks(unitTicks(v, TICKS_PER_DAY));
  }
  addHours(v: number): DateTimeOffset {
    return this.addTicks(unitTicks(v, TICKS_PER_HOUR));
  }
  addMinutes(v: number): DateTimeOffset {
    return this.addTicks(unitTicks(v, TICKS_PER_MINUTE));
  }
  addSeconds(v: number): DateTimeOffset {
    return this.addTicks(unitTicks(v, TICKS_PER_SECOND));
  }
  addMilliseconds(v: number): DateTimeOffset {
    return this.addTicks(unitTicks(v, TICKS_PER_MILLISECOND));
  }
  addMicroseconds(v: number): DateTimeOffset {
    return this.addTicks(unitTicks(v, TICKS_PER_MICROSECOND));
  }
  /** `AddMonths` and `AddYears` move the clock time as its `DateTime`'s do, refusing a count and a
   * result in their own parameter's name, then check the UTC time. */
  addMonths(months: number): DateTimeOffset {
    return this.atClock(new DateTime(this.localTicks).addMonths(months).ticks);
  }
  addYears(years: number): DateTimeOffset {
    return this.atClock(new DateTime(this.localTicks).addYears(years).ticks);
  }

  /**
   * `ToLocalTime()`: the same instant at the browser's offset for it, which no member answered: a
   * TypeError at run time (#626). A clock time past the calendar's ends is clamped and keeps the
   * offset, as .NET's is.
   */
  toLocalTime(): DateTimeOffset {
    const offset = localOffsetAt(this.utcTicks);
    return new DateTimeOffset(clampedTicks(this.utcTicks + offset), offset);
  }

  /** Same instant, expressed at a different offset. */
  toOffset(offset: TimeSpan): DateTimeOffset {
    return new DateTimeOffset(this.utcTicks + offset.ticks, offset.ticks);
  }
  /** `ToUniversalTime()`: the same instant at offset zero. */
  toUniversalTime(): DateTimeOffset {
    return new DateTimeOffset(this.utcTicks, 0n);
  }

  diff(other: DateTimeOffset): TimeSpan {
    return new TimeSpan(this.utcTicks - other.utcTicks);
  }
  /** `Add(TimeSpan)`, and the `+` operator, which names its parameter `t`, as its clock time's does. */
  add(span: TimeSpan, parameter = 'value'): DateTimeOffset {
    return this.addTicks(span.ticks, parameter);
  }
  /** `Subtract(TimeSpan)`, and the `-` operator, which names its parameter `t`. */
  subtract(span: TimeSpan, parameter = 'value'): DateTimeOffset {
    return this.addTicks(-span.ticks, parameter);
  }

  /** `EqualsExact(other)`: the same clock time at the same offset, where `equals` asks the instant alone. */
  equalsExact(other: DateTimeOffset): boolean {
    return this.localTicks === other.localTicks && this.offsetTicks === other.offsetTicks;
  }
  compareTo(other: DateTimeOffset): number {
    return this.utcTicks < other.utcTicks ? -1 : this.utcTicks > other.utcTicks ? 1 : 0;
  }
  /** `Equals(object)`: a DateTimeOffset of the same instant, and nothing of another kind. */
  equals(other: unknown): boolean {
    return other instanceof DateTimeOffset && this.utcTicks === other.utcTicks;
  }

  /** `GetHashCode()`: its instant's, as `equals` reads it. */
  getHashCode(): number {
    return hash(this.utcTicks);
  }

  /**
   * `ToUnixTimeSeconds()`, a long and so a BigInt (#596): the number it answered met the first long
   * it was mixed with as a TypeError. The ticks are cut to whole seconds from 0001-01-01 before the
   * epoch is taken off, as .NET does, so an instant before 1970 with a fraction of a second rounds
   * down, where a division after the subtraction rounded it toward the epoch: 23:59:59.001 on
   * 1969-12-31 is -1, not 0.
   */
  toUnixTimeSeconds(): bigint {
    return this.utcTicks / TICKS_PER_SECOND - UNIX_EPOCH_TICKS / TICKS_PER_SECOND;
  }
  /** `ToUnixTimeMilliseconds()`, a BigInt, cut as {@link toUnixTimeSeconds} is. */
  toUnixTimeMilliseconds(): bigint {
    return this.utcTicks / TICKS_PER_MILLISECOND - UNIX_EPOCH_TICKS / TICKS_PER_MILLISECOND;
  }

  /** .NET invariant: `MM/dd/yyyy HH:mm:ss zzz`. */
  toString(): string {
    return `${new DateTime(this.localTicks).toString()} ${offsetString(this.offsetTicks)}`;
  }
  /** ISO-8601 with offset, e.g. `2024-01-15T13:30:00-03:00`. */
  toJSON(): string {
    return `${new DateTime(this.localTicks).toJSON()}${offsetString(this.offsetTicks)}`;
  }

  get [TYPE](): string {
    return 'System.DateTimeOffset';
  }
  [TEXT](format: string | null): string {
    return dateText({ type: 'dateTimeOffset', ticks: this.localTicks, kind: 'unspecified', offset: () => this.offsetTicks }, format);
  }
  [RESTORE](incoming: unknown): unknown {
    return fromText(incoming, dateTimeOffset.parse);
  }
}

/**
 * `DateTimeOffset`'s constructors and statics, one factory per constructor shape, each argument in its
 * parameter's place (#606): the factory took its components by how many it got, so a millisecond was
 * read as the offset.
 */
export interface DateTimeOffsetFactory {
  /** `new DateTimeOffset(year, month, day, hour, minute, second[, millisecond[, microsecond]], offset)`. */
  of(
    year: number,
    month: number,
    day: number,
    hour: number,
    minute: number,
    second: number,
    millisecond: number,
    microsecond: number,
    offset: TimeSpan,
  ): DateTimeOffset;
  /** `new DateTimeOffset(ticks, offset)`. */
  fromTicks(ticks: bigint | number, offset: TimeSpan): DateTimeOffset;
  /** `new DateTimeOffset(dateTime[, offset])`: without an offset, the browser's for a time that is not UTC. */
  fromDateTime(dateTime: DateTime, offset?: TimeSpan): DateTimeOffset;
  /** `new DateTimeOffset(date, time, offset)`. */
  fromDateAndTime(date: DateOnly, time: TimeOnly, offset: TimeSpan): DateTimeOffset;
  fromUnixTimeSeconds(seconds: bigint | number): DateTimeOffset;
  fromUnixTimeMilliseconds(ms: bigint | number): DateTimeOffset;
  /** `DateTimeOffset.Now`: the instant now, at the browser's offset for it. */
  now(): DateTimeOffset;
  utcNow(): DateTimeOffset;
  /** `DateTimeOffset.MinValue`, which is also `default(DateTimeOffset)`: 0001-01-01 at +00:00. */
  minValue(): DateTimeOffset;
  /** `DateTimeOffset.MaxValue`: 9999-12-31 23:59:59.9999999 at +00:00. */
  maxValue(): DateTimeOffset;
  /** `DateTimeOffset.Parse`, in the page's culture, or the invariant one where `invariant` says so. */
  parse(text: string, invariant?: boolean): DateTimeOffset;
  tryParse(text: string | null | undefined, invariant?: boolean): DateTimeOffset | undefined;
  /** `DateTimeOffset.Compare`: -1, 0 or 1, by the instants. */
  compare(first: DateTimeOffset, second: DateTimeOffset): number;
  /** The static `DateTimeOffset.Equals`: the same instant. */
  equals(first: DateTimeOffset, second: DateTimeOffset): boolean;
  /** `DateTimeOffset.UnixEpoch`: 1970-01-01 at +00:00. */
  unixEpoch(): DateTimeOffset;
}

/** The furthest an offset reaches from UTC, as .NET bounds it. */
const MAX_OFFSET_TICKS = 14n * TICKS_PER_HOUR;

/** An offset in whole minutes within fourteen hours of UTC, or .NET's refusal of it. */
function checkedOffset(offset: TimeSpan): bigint {
  const ticks = offset.ticks;
  if (ticks % TICKS_PER_MINUTE !== 0n) {
    throw exception('System.ArgumentException', "Offset must be specified in whole minutes. (Parameter 'offset')");
  }
  if (ticks < -MAX_OFFSET_TICKS || ticks > MAX_OFFSET_TICKS) {
    throw exception('System.ArgumentOutOfRangeException', "Offset must be within plus or minus 14 hours. (Parameter 'offset')");
  }
  return ticks;
}

/** A clock time at an offset whose UTC time the calendar holds, or .NET's refusal of it. */
function atOffset(localTicks: bigint, offsetTicks: bigint): DateTimeOffset {
  const utc = localTicks - offsetTicks;
  if (utc < 0n || utc > MAX_DATETIME_TICKS) throw exception('System.ArgumentOutOfRangeException', UTC_OUT_OF_RANGE);
  return new DateTimeOffset(localTicks, offsetTicks);
}

/** A `long` count kept EXACT — these two take a long in .NET, so a bigint must not round-trip
 * through a double on its way to ticks. */
function asBigInt(value: bigint | number): bigint {
  return typeof value === 'bigint' ? value : BigInt(Math.trunc(value));
}

export const dateTimeOffset: DateTimeOffsetFactory = {
  // In the order .NET checks them: the offset, the clock time's own components as its DateTime's
  // constructor checks them, the UTC time, and the microsecond its constructor adds last.
  of(year, month, day, hour, minute, second, millisecond, microsecond, offset) {
    const offsetTicks = checkedOffset(offset);
    const clock = dateTime.of(year, month, day, hour, minute, second, millisecond);
    const value = atOffset(clock.ticks, offsetTicks);
    return atOffset(value.localTicks + thousandth(microsecond, 'microsecond', TICKS_PER_MICROSECOND), offsetTicks);
  },
  fromTicks(ticks, offset) {
    const offsetTicks = checkedOffset(offset);
    return atOffset(dateTime.fromTicks(ticks).ticks, offsetTicks);
  },
  // A local time must name the browser's offset for it, and a UTC time offset zero; without an
  // offset, a time that is not UTC takes the browser's, as .NET reads Unspecified as local.
  fromDateTime(value, offset) {
    if (offset === undefined) {
      const ticks = value.kind === 'utc' ? 0n : localOffsetFor(value.ticks, value.ambiguousDaylight);
      return atOffset(value.ticks, checkedOffset(new TimeSpan(ticks)));
    }
    if (value.kind === 'local' && offset.ticks !== localOffsetFor(value.ticks, value.ambiguousDaylight)) {
      throw exception(
        'System.ArgumentException',
        "The UTC Offset of the local dateTime parameter does not match the offset argument. (Parameter 'offset')",
      );
    }
    if (value.kind === 'utc' && offset.ticks !== 0n) {
      throw exception('System.ArgumentException', "The UTC Offset for Utc DateTime instances must be 0. (Parameter 'offset')");
    }
    return atOffset(value.ticks, checkedOffset(offset));
  },
  fromDateAndTime(date, time, offset) {
    return dateTimeOffset.fromDateTime(dateTime.fromDateAndTime(date, time), offset);
  },
  fromUnixTimeSeconds: (s) => new DateTimeOffset(UNIX_EPOCH_TICKS + asBigInt(s) * TICKS_PER_SECOND, 0n),
  fromUnixTimeMilliseconds: (ms) => new DateTimeOffset(UNIX_EPOCH_TICKS + asBigInt(ms) * TICKS_PER_MILLISECOND, 0n),
  // One instant read for both the clock time and the offset: it carried offset zero with the local
  // clock time, so it named the wrong instant anywhere east or west of UTC (#626).
  now() {
    const utc = utcTicksNow();
    const offset = localOffsetAt(utc);
    return new DateTimeOffset(utc + offset, offset);
  },
  utcNow: () => new DateTimeOffset(utcTicksNow(), 0n),
  compare: (first, second) => first.compareTo(second),
  equals: (first, second) => first.utcTicks === second.utcTicks,
  unixEpoch: () => new DateTimeOffset(UNIX_EPOCH_TICKS, 0n),
  minValue: () => new DateTimeOffset(0n, 0n),
  maxValue: () => new DateTimeOffset(MAX_DATETIME_TICKS, 0n),
  parse: (text, invariant) => parseDateTimeOffset(text, invariant),
  tryParse: attempt(parseDateTimeOffset),
};

/**
 * `DateTimeOffset.Parse`: what `DateTime.Parse` reads, its zone kept as the offset, and the browser's
 * offset for that clock time where the text has none, as .NET takes the local one (#806). It read
 * ISO-8601 with its seconds and nothing else, and refused in words of its own.
 */
function parseDateTimeOffset(text: string, invariant = false): DateTimeOffset {
  if (text == null) throw exception('System.ArgumentNullException', NULL_INPUT);
  const culture = readingCulture(invariant);
  const read = readMoment(text, culture);
  if ('refused' in read) throw refusalOf(text, read, culture);
  const local = momentTicks(read, read.zone);
  const offset = read.zone === null ? localOffsetFor(local) : read.zone === 'utc' ? 0n : read.zone;
  return new DateTimeOffset(local, offset);
}

/** A type of this file from the ISO text EqJson writes for it: `$eq$hydrate$dateTime` and its siblings. */
const readFromText = (read: (text: string) => unknown): Restorer => ({
  restore: (incoming) => (typeof incoming === 'string' ? read(incoming) : incoming),
});

export const dateTimeRestorer: Restorer = readFromText((text) => dateTime.fromJson(text));
export const timeSpanRestorer: Restorer = readFromText((text) => timeSpan.parse(text));
export const dateOnlyRestorer: Restorer = readFromText((text) => dateOnly.parse(text));
export const timeOnlyRestorer: Restorer = readFromText((text) => timeOnly.parse(text));
export const dateTimeOffsetRestorer: Restorer = readFromText((text) => dateTimeOffset.parse(text));
