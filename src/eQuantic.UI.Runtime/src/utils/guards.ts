/**
 * The argument guards .NET 8 added to its argument exceptions (#1202): `ArgumentNullException.ThrowIfNull`,
 * `ArgumentException.ThrowIfNullOrEmpty` and `ThrowIfNullOrWhiteSpace`, and the nine range guards of
 * `ArgumentOutOfRangeException`, each throwing where .NET throws, the exception .NET throws, with its
 * `ParamName`, its `ActualValue` and its words, measured on .NET 10.
 *
 * What the browser cannot see the compiler hands over: the parameter's name, which C# fills from the
 * caller's argument text; the type's default equality, or its ordering; how a value of the type is
 * written in the current culture, as `string.Format` writes it in the message; and, last and only where it is
 * another value, what one is as the `object` `ActualValue` holds. The last two are called only to throw.
 */
import { box, SINGLE } from './box';
import { exception, receiver } from './exceptions';
import { format } from './format';
import { comparerOf, type Ordering } from './ordering';
import { answers, SIGN } from './protocols';
import { isWhiteSpace } from './white-space';

/** What `ThrowIfNegative` says of a value it refuses. */
const NON_NEGATIVE = 'must be a non-negative value.';

/** The type's `EqualityComparer<T>.Default.Equals`. */
type Equality = (value: unknown, other: unknown) => boolean;

/** What a value of the type is as an `object`: a float and an enum's member boxed with their type, a list compared by
 * reference (#3051). Left out where it is the value itself. */
type AsObject<T> = (value: T) => unknown;

/** A value of the app's own type, or a date, which orders by the `CompareTo` its twin carries. */
interface Comparable {
  compareTo(other: unknown): number;
}

/** `ArgumentNullException.ThrowIfNull(argument, paramName)`. */
export function throwIfNull(argument: unknown, paramName: string | null): void {
  if (argument == null) throw nullArgument(paramName);
}

/** `ArgumentException.ThrowIfNullOrEmpty(argument, paramName)`. */
export function throwIfNullOrEmpty(argument: string | null, paramName: string | null): void {
  if (argument == null) throw nullArgument(paramName);
  if (argument.length === 0) throw invalidArgument('The value cannot be an empty string.', paramName);
}

/**
 * `ArgumentException.ThrowIfNullOrWhiteSpace(argument, paramName)`: white space is `char.IsWhiteSpace`'s,
 * U+0085 included and U+200B not, and an empty string is white.
 */
export function throwIfNullOrWhiteSpace(argument: string | null, paramName: string | null): void {
  if (argument == null) throw nullArgument(paramName);
  for (const unit of argument) {
    if (!isWhiteSpace(unit)) return;
  }
  throw invalidArgument('The value cannot be an empty string or composed entirely of whitespace.', paramName);
}

/** `ArgumentOutOfRangeException.ThrowIfNegative(value, paramName)`. */
export function throwIfNegative<T>(value: T, paramName: string | null, text: (value: T) => string, held?: AsObject<T>): void {
  if (isNegative(value)) throw outOfRange(value, paramName, text, held, NON_NEGATIVE);
}

/**
 * `ArgumentOutOfRangeException.ThrowIfNegative` of a count the runtime itself checks, a capacity or an index
 * of a collection of .NET's, where .NET checks it with that guard: its `ParamName`, its `ActualValue` and its
 * words, the value written as the current culture writes an `int`. The collections wrote the words by hand,
 * so `ActualValue` reached C# as null while the message stated it (#1273).
 *
 * It compares, where `throwIfNegative` reads the sign: an `int` has one zero, and JavaScript answers `-0` for
 * the quotient of -1 and 2 and for the remainder of -4 and 2, which a real's guard refuses as .NET's does.
 */
export function throwIfNegativeCount(value: number, paramName: string): void {
  if (value < 0) throw outOfRange(value, paramName, int32Text, undefined, NON_NEGATIVE);
}

/**
 * `new ArgumentOutOfRangeException(paramName, value, message)`, for a value the runtime refuses on .NET's
 * behalf with words of its own: `ActualValue` answers the value, and the message ends with it, written by
 * `text` as `string.Format` writes it in the current culture. The throws wrote the last line by hand, so
 * the message stated a value `ActualValue` did not hold (#1273, #2676).
 */
export function refusedValue<T>(paramName: string | null, value: T, message: string, text: (value: T) => string): Error {
  return exception('System.ArgumentOutOfRangeException', message, {
    paramName,
    actualValue: value,
    actualText: value == null ? undefined : text(value),
  });
}

/**
 * {@link refusedValue} for an `int`: a count, an index or a capacity. An `int` has one zero, so the `-0` JavaScript
 * computes for a quotient is held as `0`, the one the message states.
 */
export function refusedInt32(paramName: string, value: number, message: string): Error {
  return refusedValue(paramName, value + 0, message, int32Text);
}

/** A `long` as `string.Format` writes it in the current culture. */
export function int64Text(value: bigint): string {
  return format(value, null);
}

/**
 * {@link refusedValue} for a `float`, which `ActualValue`, an `object`, holds boxed with its type, as eqc boxes
 * one: the bare number wrote a double's digits, `-0.10000000149011612` for the -0.1 the message states, and was
 * no `float` to a type test.
 */
export function refusedSingle(paramName: string, value: number, message: string): Error {
  return refusedValue(paramName, box(value, SINGLE), message, () => singleText(value));
}

/** `new ArgumentOutOfRangeException(paramName, message)`, which holds no value and states none. */
export function refused(paramName: string, message: string): Error {
  return exception('System.ArgumentOutOfRangeException', message, { paramName });
}

/** A `float` as `string.Format` writes it in the current culture. */
export function singleText(value: number): string {
  return format(box(value, SINGLE), null);
}

/** `ThrowIfLessThan(capacity, count)`'s exception: a collection trimmed to less than it holds. */
export function refusedCapacity(capacity: number, count: number): Error {
  return refusedInt32('capacity', capacity, `capacity ('${int32Text(capacity)}') must be greater than or equal to '${int32Text(count)}'.`);
}

/** An `int` as `string.Format` writes it in the current culture. */
export function int32Text(value: number): string {
  return format(value, null, undefined, undefined, 'int32');
}

/** `ArgumentOutOfRangeException.ThrowIfZero(value, paramName)`. */
export function throwIfZero<T>(value: T, paramName: string | null, text: (value: T) => string, held?: AsObject<T>): void {
  if (isZero(value)) throw outOfRange(value, paramName, text, held, 'must be a non-zero value.');
}

/** `ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value, paramName)`. */
export function throwIfNegativeOrZero<T>(value: T, paramName: string | null, text: (value: T) => string, held?: AsObject<T>): void {
  if (isNegative(value) || isZero(value)) {
    throw outOfRange(value, paramName, text, held, 'must be a non-negative and non-zero value.');
  }
}

/** `ArgumentOutOfRangeException.ThrowIfEqual(value, other, paramName)`, by the type's default equality. */
export function throwIfEqual<T>(value: T, other: T, paramName: string | null, equals: Equality, text: (value: T) => string, held?: AsObject<T>): void {
  if (equals(value, other)) throw outOfRange(value, paramName, text, held, `must not be equal to '${shownOrNull(other, text)}'.`, shownOrNull);
}

/** `ArgumentOutOfRangeException.ThrowIfNotEqual(value, other, paramName)`. */
export function throwIfNotEqual<T>(value: T, other: T, paramName: string | null, equals: Equality, text: (value: T) => string, held?: AsObject<T>): void {
  if (!equals(value, other)) throw outOfRange(value, paramName, text, held, `must be equal to '${shownOrNull(other, text)}'.`, shownOrNull);
}

/** `ArgumentOutOfRangeException.ThrowIfGreaterThan(value, other, paramName)`. */
export function throwIfGreaterThan<T>(value: T, other: T, paramName: string | null, ordering: Ordering, text: (value: T) => string, held?: AsObject<T>): void {
  if (compared(value, other, ordering) > 0) {
    throw outOfRange(value, paramName, text, held, `must be less than or equal to '${shown(other, text)}'.`);
  }
}

/** `ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(value, other, paramName)`. */
export function throwIfGreaterThanOrEqual<T>(value: T, other: T, paramName: string | null, ordering: Ordering, text: (value: T) => string, held?: AsObject<T>): void {
  if (compared(value, other, ordering) >= 0) {
    throw outOfRange(value, paramName, text, held, `must be less than '${shown(other, text)}'.`);
  }
}

/** `ArgumentOutOfRangeException.ThrowIfLessThan(value, other, paramName)`. */
export function throwIfLessThan<T>(value: T, other: T, paramName: string | null, ordering: Ordering, text: (value: T) => string, held?: AsObject<T>): void {
  if (compared(value, other, ordering) < 0) {
    throw outOfRange(value, paramName, text, held, `must be greater than or equal to '${shown(other, text)}'.`);
  }
}

/** `ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, other, paramName)`. */
export function throwIfLessThanOrEqual<T>(value: T, other: T, paramName: string | null, ordering: Ordering, text: (value: T) => string, held?: AsObject<T>): void {
  if (compared(value, other, ordering) <= 0) {
    throw outOfRange(value, paramName, text, held, `must be greater than '${shown(other, text)}'.`);
  }
}

/**
 * `T.IsNegative(value)`: a number below zero, a negative zero, and a NaN, which .NET's `double.NaN`
 * is, its sign bit set, and whose sign the browser does not show; a long below zero; a decimal by the sign
 * it answers, which zero has none of; and never a char, which is unsigned.
 */
function isNegative(value: unknown): boolean {
  if (typeof value === 'number') return value < 0 || Object.is(value, -0) || Number.isNaN(value);
  if (typeof value === 'bigint') return value < 0n;
  return answers(value, SIGN) && value[SIGN] < 0;
}

/** `T.IsZero(value)`: a negative zero is one, and a decimal at any scale, and the char U+0000. */
function isZero(value: unknown): boolean {
  if (typeof value === 'number') return value === 0;
  if (typeof value === 'bigint') return value === 0n;
  return answers(value, SIGN) ? value[SIGN] === 0 : value === '\0';
}

/**
 * `value.CompareTo(other)`, as the ordering guards call it: through null, the NullReferenceException; a
 * type of the app's or a date by its own `compareTo`; anything else by the ordering .NET's comparer
 * gives its type, a NaN equal to a NaN and before every other number, a string in the current culture.
 */
function compared(value: unknown, other: unknown, ordering: Ordering): number {
  const held = receiver(value);
  return ordering === 'comparable' ? (held as Comparable).compareTo(other) : comparerOf(ordering)(held, other);
}

/** A value in an ordering guard's message: a null as `string.Format` writes it, nothing. */
function shown<T>(value: T, text: (value: T) => string): string {
  return value == null ? '' : text(value);
}

/** A value in an equality guard's message, where .NET writes a null as `null`. */
function shownOrNull<T>(value: T, text: (value: T) => string): string {
  return value == null ? 'null' : text(value);
}

/**
 * The exception a range guard throws: `{paramName} ('{value}') {rule}`, then the parameter's name and the
 * actual value on a line of its own, which .NET leaves out for a null. A null name is written as nothing.
 */
function outOfRange<T>(
  value: T,
  paramName: string | null,
  text: (value: T) => string,
  held: AsObject<T> | undefined,
  rule: string,
  write: (value: T, text: (value: T) => string) => string = shown,
): Error {
  return refusedValue(paramName, held ? held(value) : value, `${paramName ?? ''} ('${write(value, text)}') ${rule}`, () => text(value));
}

/** `new ArgumentNullException(paramName)`. */
function nullArgument(paramName: string | null): Error {
  return exception('System.ArgumentNullException', 'Value cannot be null.', { paramName });
}

/** `new ArgumentException(message, paramName)`. */
export function invalidArgument(message: string, paramName: string | null): Error {
  return exception('System.ArgumentException', message, { paramName });
}
