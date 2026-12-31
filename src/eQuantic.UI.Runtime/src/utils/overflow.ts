/**
 * What C# does at the edge of a fixed-width number, and JavaScript does not.
 *
 * A C# `int` is 32 bits: past 2,147,483,647 it wraps (unchecked, the default) or throws
 * (`checked`). A JavaScript number is a double: it keeps counting. The compiler truncates a
 * wrapped result inline (`| 0`, `Math.imul`, `& 0xFF`, `BigInt.asIntN(64, …)`) in the default
 * context and in `unchecked` alike (#1807), and asks here for the one case
 * that needs a decision at run time — the checked context, where going out of range is an
 * OverflowException.
 */
import { AppDictionary } from './app-dictionary';
import { keyText, type PairParts } from './dictionary';
import { exception } from './exceptions';

const RANGES: Record<number, [min: number, max: number]> = {
  8: [-128, 127],
  16: [-32_768, 32_767],
  32: [-2_147_483_648, 2_147_483_647],
};

/** A checked arithmetic result: the value itself, or an overflow thrown exactly where C# throws it. */
export function checked(
  value: number | bigint,
  bits: 8 | 16 | 32 | 64,
  unsigned = false,
): number | bigint {
  if (typeof value === 'bigint') {
    // A BigInt checked into ANY width — 64 for long arithmetic, narrower for a checked cast
    // (`checked((int)aLong)` throws past 2^31-1, exactly where C# does).
    const width = BigInt(bits);
    const ok = unsigned
      ? value >= 0n && value <= 2n ** width - 1n
      : value >= -(2n ** (width - 1n)) && value <= 2n ** (width - 1n) - 1n;
    if (!ok) throw exception('System.OverflowException', 'Arithmetic operation resulted in an overflow.');
    return value;
  }
  if (bits === 64) {
    // A checked NUMBER against the 64-bit edge (`checked((long)aDouble)`). The edges must be the
    // doubles C# compares against: 2^63 and 2^64 are exact, 2^63-1 is not (it rounds UP to 2^63,
    // so `> max` would let the exact edge through) — compare with >= against the power itself.
    const ok = unsigned
      ? value >= 0 && value < 18446744073709551616
      : value >= -9223372036854775808 && value < 9223372036854775808;
    if (!ok || !Number.isFinite(value))
      throw exception('System.OverflowException', 'Arithmetic operation resulted in an overflow.');
    return value;
  }
  const [min, max] = RANGES[bits];
  const low = unsigned ? 0 : min;
  const high = unsigned ? max * 2 + 1 : max;
  if (value < low || value > high || !Number.isFinite(value)) {
    throw exception('System.OverflowException', 'Arithmetic operation resulted in an overflow.');
  }
  return value;
}

/**
 * An explicit cast of a double or a float to an `int`, as .NET 9 and later cast it on every platform:
 * the whole part, the type's end past its range, and 0 for a NaN (#1015). `| 0` wraps a double modulo
 * 2^32 where .NET saturates. A narrower width takes the low bits of this int, as the JIT narrows it:
 * `(byte)300.0` is 44 and `(byte)1e12` is 255.
 */
export function saturate(value: number): number {
  if (value !== value) return 0;
  if (value >= 2147483647) return 2147483647;
  if (value <= -2147483648) return -2147483648;
  return Math.trunc(value) + 0;
}

/** {@link saturate} for a `uint`, which has a range of its own: -1.0 is 0. */
export function saturateUnsigned(value: number): number {
  if (value !== value || value <= 0) return 0;
  if (value >= 4294967295) return 4294967295;
  return Math.trunc(value);
}

/**
 * {@link saturate} for a `long` or a `ulong`, a BigInt here. The ends are compared with the doubles
 * 2^63 and 2^64, since neither type's largest value is a double.
 */
export function saturateLong(value: number, unsigned = false): bigint {
  if (value !== value) return 0n;
  if (unsigned) {
    if (value <= 0) return 0n;
    return value >= 18446744073709551616 ? 18446744073709551615n : BigInt(Math.trunc(value));
  }
  if (value >= 9223372036854775808) return 9223372036854775807n;
  return value <= -9223372036854775808 ? -9223372036854775808n : BigInt(Math.trunc(value));
}

/**
 * .NET's `Math.DivRem` for an integer that is a plain number here: the truncated quotient and the
 * remainder — or the throw .NET throws. A zero divisor is a DivideByZeroException where JavaScript
 * would answer Infinity and NaN; `int.MinValue / -1` overflows a 32-bit int and throws; a narrower
 * width computes in int and converts the quotient back, so `DivRem((short)-32768, (short)-1)` wraps.
 */
export function divRem(
  left: number,
  right: number,
  bits: 8 | 16 | 32,
  unsigned = false,
): [number, number] {
  if (right === 0) throw exception('System.DivideByZeroException', 'Attempted to divide by zero.');
  if (bits === 32 && !unsigned && left === -2_147_483_648 && right === -1) {
    throw exception('System.OverflowException', 'Arithmetic operation resulted in an overflow.');
  }
  const quotient = Math.trunc(left / right);
  const shift = 32 - bits;
  // An integer has no signed zero, and `-1 / 3` and `-6 % 3` are both -0 here. `| 0` settles it on
  // the signed widths, where both results fit an int32; an unsigned pair never produces one.
  if (unsigned) {
    return [bits === 32 ? quotient : quotient & ((1 << bits) - 1), left % right];
  }
  return [bits === 32 ? quotient | 0 : (quotient << shift) >> shift, (left % right) | 0];
}

/**
 * The same for a long, which is a BigInt here. BigInt division already truncates, and it throws for
 * a zero divisor, but a RangeError of its own; and `long.MinValue / -1` is exact in a BigInt, where
 * .NET's 64-bit quotient overflows.
 */
export function divRemLong(left: bigint, right: bigint): [bigint, bigint] {
  if (right === 0n) throw exception('System.DivideByZeroException', 'Attempted to divide by zero.');
  if (left === -9_223_372_036_854_775_808n && right === -1n) {
    throw exception('System.OverflowException', 'Arithmetic operation resulted in an overflow.');
  }
  return [left / right, left % right];
}

const DIVIDE_BY_ZERO = 'Attempted to divide by zero.';
const OVERFLOW = 'Arithmetic operation resulted in an overflow.';
const INT_MIN = -2_147_483_648;
const LONG_MIN = -9_223_372_036_854_775_808n;

/**
 * C#'s integer `/` for a width a plain number carries, where the divisor is not a constant that
 * settles it: truncated toward zero as the transpiler always wrote it, and the throws .NET throws.
 * A zero divisor is a DivideByZeroException where JavaScript answers Infinity or NaN, and
 * `int.MinValue / -1` an OverflowException where JavaScript answers 2147483648, in a checked
 * context or not. The narrower widths compute in int and an unsigned value is never negative, so
 * only a zero divisor reaches them.
 */
export function intDiv(left: number, right: number): number {
  if (right === 0) throw exception('System.DivideByZeroException', DIVIDE_BY_ZERO);
  if (right === -1 && left === INT_MIN) throw exception('System.OverflowException', OVERFLOW);
  return Math.trunc(left / right);
}

/** C#'s integer `%`: the same throws, `int.MinValue % -1` included, where JavaScript answers -0. */
export function intRem(left: number, right: number): number {
  if (right === 0) throw exception('System.DivideByZeroException', DIVIDE_BY_ZERO);
  if (right === -1 && left === INT_MIN) throw exception('System.OverflowException', OVERFLOW);
  return left % right;
}

/**
 * C#'s `/` for a long, a BigInt here: BigInt division already truncates, and it throws for a zero
 * divisor, but a RangeError of its own; `long.MinValue / -1` is exact in a BigInt, where .NET's
 * 64-bit quotient overflows.
 */
export function longDiv(left: bigint, right: bigint): bigint {
  if (right === 0n) throw exception('System.DivideByZeroException', DIVIDE_BY_ZERO);
  if (right === -1n && left === LONG_MIN) throw exception('System.OverflowException', OVERFLOW);
  return left / right;
}

/** C#'s `%` for a long: the same throws, `long.MinValue % -1` included. */
export function longRem(left: bigint, right: bigint): bigint {
  if (right === 0n) throw exception('System.DivideByZeroException', DIVIDE_BY_ZERO);
  if (right === -1n && left === LONG_MIN) throw exception('System.OverflowException', OVERFLOW);
  return left % right;
}

const LONG_MAX = 9_223_372_036_854_775_807n;

/**
 * An `int` added to `Enumerable.Sum`'s total as .NET adds it, in a checked context whatever the context of
 * the call (#1808): past the type's range it throws OverflowException, where the reduce kept counting and
 * answered 2147483648. Each addition is checked, in order, so a total that leaves the range throws even when
 * a later element would bring it back, as .NET's does for any sequence it adds one element at a time. (.NET
 * adds a long enough array or list in vector lanes instead, whose grouping is the machine's vector width,
 * so its own answer to such a sequence is the machine's.)
 *
 * Its own function rather than {@link checked}: inside the reduce, one comparison of the width it knows
 * costs nothing a sum of a million ints measures, where `checked` reads the width and the value's type at
 * every element and took two and a half times as long, and seven times for a long, whose bounds it builds
 * as BigInts at each call.
 */
export function addInt(total: number, value: number): number {
  const next = total + value;
  if (next > 2_147_483_647 || next < INT_MIN) throw exception('System.OverflowException', OVERFLOW);
  return next;
}

/** {@link addInt} for a `long`, a BigInt here. */
export function addLong(total: bigint, value: bigint): bigint {
  const next = total + value;
  if (next > LONG_MAX || next < LONG_MIN) throw exception('System.OverflowException', OVERFLOW);
  return next;
}

const NEGATING_THE_MINIMUM = 'Negating the minimum value of a twos complement number is invalid.';

/**
 * `Math.Abs` of a signed integer a plain number carries, an `sbyte`, a `short` or an `int`, and the type's
 * own `Abs`, as .NET answers it (#1808). The magnitude of the type's MinValue is one past its largest
 * value, so .NET throws, in an unchecked context too, where `Math.abs` answered a value outside the type:
 * 2147483648 for an int.
 */
export function abs(value: number, bits: 8 | 16 | 32): number {
  if (value === -(2 ** (bits - 1))) throw exception('System.OverflowException', NEGATING_THE_MINIMUM);
  return Math.abs(value);
}

/** {@link abs} for a `long` or an `nint`, a BigInt here, whose MinValue's magnitude is 2^63. */
export function absLong(value: bigint): bigint {
  if (value === LONG_MIN) throw exception('System.OverflowException', NEGATING_THE_MINIMUM);
  return value < 0n ? -value : value;
}

/**
 * A signed integer's `CopySign`, as .NET answers it (#1808): the value's magnitude, with the sign's sign. It
 * takes the magnitude first, so the type's MinValue throws wherever the sign is not negative, and answers
 * itself where it is. A zero with a negative sign is 0, which an integer has only one of: `-0` was the
 * double's other zero, which `1 / x` tells apart.
 */
export function copySign(value: number, sign: number, bits: 8 | 16 | 32): number {
  if (sign < 0) return value < 0 ? value : 0 - value;
  return abs(value, bits);
}

/** {@link copySign} for a `long` or an `nint`, a BigInt here. */
export function copySignLong(value: bigint, sign: bigint): bigint {
  if (sign < 0n) return value < 0n ? value : -value;
  return absLong(value);
}

/**
 * A long (a BigInt) converted to a single the way .NET converts it: rounded ONCE, to nearest with
 * ties to even, from all 64 bits. `Math.fround(Number(l))` rounds twice — to 53 bits and then to 24
 * — and a value just above a midpoint between two singles lands ON the midpoint at the first step,
 * so the second goes to the even neighbour instead of up (4611686293305294849 did). Below 2^53 the
 * double is exact and the single rounding is the only one.
 */
export function singleFromLong(value: bigint): number {
  const negative = value < 0n;
  const magnitude = negative ? -value : value;
  if (magnitude < 9007199254740992n) return Math.fround(Number(value));
  const shift = BigInt(magnitude.toString(2).length - 24);
  let mantissa = magnitude >> shift;
  const rest = magnitude & ((1n << shift) - 1n);
  const half = 1n << (shift - 1n);
  if (rest > half || (rest === half && (mantissa & 1n) === 1n)) mantissa += 1n;
  const result = Number(mantissa) * 2 ** Number(shift);
  return negative ? -result : result;
}

/**
 * Out of range is an ERROR in .NET and a shrug in JavaScript: `"ab".substring(9)` is "" and
 * `xs[9]` is undefined, where the CLR throws. A program that would stop loudly on the server keeps
 * running in the browser with an absent value spreading through it, and surfaces somewhere else
 * entirely — a blank render, a NaN, a page that is subtly wrong rather than plainly broken.
 */
export function substring(value: string, start: number, length?: number): string {
  // The three cases .NET tells apart, because which one it is says where the bug is.
  if (start < 0) throw exception('System.ArgumentOutOfRangeException', 'startIndex cannot be less than zero.');
  if (start > value.length)
    throw exception('System.ArgumentOutOfRangeException', 'startIndex cannot be larger than length of string.');
  if (length === undefined) return value.slice(start);
  if (length < 0) throw exception('System.ArgumentOutOfRangeException', 'length cannot be less than zero.');
  if (start + length > value.length) {
    throw exception('System.ArgumentOutOfRangeException', 'Index and length must refer to a location within the string.');
  }
  return value.slice(start, start + length);
}

/**
 * A dictionary's indexer read, on the runtime's `Dictionary` or a `SortedDictionary` or `SortedList`,
 * whose own `get` answers undefined for a key that is not there, where .NET throws.
 *
 * `V = any`, deliberately: eqc annotates every dictionary `any` (the class has no `Record` spelling),
 * and inference from an `any` map finds no candidate for `V`, which would land on `unknown` and refuse
 * every read in a transpiled twin. A typed map still infers its value type. The C# compiler is the
 * type layer for what a dictionary holds.
 */
export function mapGet<K, V = any>(
  map: { has(key: K): boolean; get(key: K): V | undefined; readonly parts?: PairParts },
  key: K,
): V {
  if (map instanceof AppDictionary) return map.get(key) as V;
  if (key === null || key === undefined) throw exception('System.ArgumentNullException', "Value cannot be null. (Parameter 'key')");
  // One lookup where the key is there: `has` is asked only when `get` answers undefined, which is
  // either a missing key or a stored undefined, and a value-keyed map finds a key by a linear scan.
  const value = map.get(key);
  if (value === undefined && !map.has(key)) {
    throw exception(
      'System.Collections.Generic.KeyNotFoundException',
      `The given key '${keyText(key, map.parts?.[0])}' was not present in the dictionary.`,
    );
  }
  return value as V;
}

/**
 * A runtime map's entry WRITE, through the map's own `set`, answering the value written as C#'s
 * assignment does: `set` answers the map, so `var r = (m[k] += 2) * 10` multiplied the map. A null
 * key is refused as {@link mapGet} refuses it, since .NET's indexer throws on a write too, where
 * `set` would have filed the entry under null.
 */
export function mapSet<K, V>(map: { set(key: K, value: V): unknown }, key: K, value: V): V {
  if (!(map instanceof AppDictionary) && (key === null || key === undefined))
    throw exception('System.ArgumentNullException', "Value cannot be null. (Parameter 'key')");
  map.set(key, value);
  return value;
}
