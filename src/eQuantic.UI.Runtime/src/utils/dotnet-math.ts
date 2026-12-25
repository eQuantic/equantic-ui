/**
 * .NET-compat math helpers.
 *
 * Part of the eQuantic.UI .NET-compatibility runtime: faithful implementations of .NET numeric
 * semantics that JavaScript lacks natively. The transpiler emits calls to these where C# behavior
 * differs from the JS built-ins.
 */
import { exception } from './exceptions';

/** A `MidpointRounding` as it crosses: enums are their member names on this side. */
export type MidpointRounding =
  | 'toEven'
  | 'awayFromZero'
  | 'toZero'
  | 'toNegativeInfinity'
  | 'toPositiveInfinity';

/**
 * Rounds like .NET's `Math.Round(double, int, MidpointRounding)` — by default banker's rounding
 * (ToEven), which JavaScript's `Math.round` is not (it sends every half toward +Infinity).
 *
 * The SAME arithmetic .NET runs, not an approximation of it: scale by the power of ten, round the
 * scaled double, divide back — and leave a value at or past 1e16 alone, where every double is a
 * whole number already. The midpoint is detected EXACTLY: `0.5015 * 1000` is 501.49999999999994,
 * so .NET answers 0.501 and so does this — a tolerance here once called it a half and answered
 * 0.502, and rounded 2.5000000001 down to 2. A digit count outside 0..15 throws, as .NET's does.
 */
export function round(value: number, digits = 0, mode: MidpointRounding = 'toEven'): number {
  if (!Number.isInteger(digits) || digits < 0 || digits > 15) {
    throw exception(
      'System.ArgumentOutOfRangeException',
      'Rounding digits must be between 0 and 15, inclusive.',
    );
  }
  if (!Number.isFinite(value) || Math.abs(value) >= 1e16) return value;
  if (digits === 0) return roundBy(value, mode, false);
  const power10 = 10 ** digits;
  return roundBy(value * power10, mode, false) / power10;
}

/**
 * Rounds like .NET's `MathF.Round(float, int, MidpointRounding)`: the same algorithm in SINGLE
 * precision — the scaling multiply and the dividing back are float operations, each rounded, and
 * the limit is 1e8. A digit count outside 0..6 throws, as .NET's does.
 */
export function roundSingle(value: number, digits = 0, mode: MidpointRounding = 'toEven'): number {
  if (!Number.isInteger(digits) || digits < 0 || digits > 6) {
    throw exception(
      'System.ArgumentOutOfRangeException',
      'Rounding digits must be between 0 and 6, inclusive.',
    );
  }
  if (!Number.isFinite(value) || Math.abs(value) >= 1e8) return value;
  if (digits === 0) return roundBy(value, mode, true);
  const power10 = 10 ** digits;
  return Math.fround(roundBy(Math.fround(value * power10), mode, true) / power10);
}

const MODES: ReadonlySet<string> = new Set<MidpointRounding>([
  'toEven',
  'awayFromZero',
  'toZero',
  'toNegativeInfinity',
  'toPositiveInfinity',
]);

function requireMode(mode: MidpointRounding): void {
  if (!MODES.has(mode)) {
    throw exception(
      'System.ArgumentException',
      `The value '${String(mode)}' is not valid for this usage of the type MidpointRounding.`,
    );
  }
}

/**
 * `Math.Round(double, MidpointRounding)`, the overload that takes a mode and no digits. .NET's reads
 * the mode FIRST (a switch over it), so one that is not a mode throws even for a value not rounded,
 * infinite or past 1e16. The digits overload returns such a value unread, which is what `round`
 * does. Measured on .NET 10: `Math.Round(Infinity, (MidpointRounding)99)` throws and
 * `Math.Round(Infinity, 2, (MidpointRounding)99)` answers Infinity.
 */
export function roundWithMode(value: number, mode: MidpointRounding): number {
  requireMode(mode);
  return round(value, 0, mode);
}

/** `MathF.Round(float, MidpointRounding)`: the same order in single precision. */
export function roundSingleWithMode(value: number, mode: MidpointRounding): number {
  requireMode(mode);
  return roundSingle(value, 0, mode);
}

/**
 * A whole number by .NET's rule for each mode. AwayFromZero is .NET's managed form, transcribed:
 * add the largest value below one half, carrying the sign, and truncate — exact at every double
 * (and, with `single`, at every single, the addition rounded as a float operation).
 */
function roundBy(x: number, mode: MidpointRounding, single: boolean): number {
  switch (mode) {
    case 'toEven':
      return roundHalfToEven(x);
    case 'awayFromZero': {
      const almostHalf = single ? 0.4999999701976776 : 0.49999999999999994;
      const nudged = x + (x < 0 || Object.is(x, -0) ? -almostHalf : almostHalf);
      return Math.trunc(single ? Math.fround(nudged) : nudged);
    }
    case 'toZero':
      return Math.trunc(x);
    case 'toNegativeInfinity':
      return Math.floor(x);
    case 'toPositiveInfinity':
      return Math.ceil(x);
    default:
      throw exception(
        'System.ArgumentException',
        `The value '${String(mode)}' is not valid for this usage of the type MidpointRounding.`,
      );
  }
}

/**
 * The nearest whole number, a half going to the even neighbour. `Math.round` answers the nearest
 * with halves UP; a half is recognised exactly because `r - x` is exact (the two lie within a
 * factor of two of each other), and only then does an odd answer step down. The sign of zero is
 * `Math.round`'s, which is .NET's: `Round(-0.4)` is -0.
 */
function roundHalfToEven(x: number): number {
  const r = Math.round(x);
  return r - x === 0.5 && r % 2 !== 0 ? r - 1 : r;
}

/**
 * .NET's `Math.Log(a, newBase)` — and `MathF`'s with `single`: NaN for a base of 1, and for a base
 * of 0 or +Infinity unless `a` is 1, where the bare quotient of the two logarithms answers a number.
 */
export function logBase(a: number, newBase: number, single = false): number {
  if (Number.isNaN(a)) return a;
  if (Number.isNaN(newBase)) return newBase;
  if (newBase === 1) return NaN;
  if (a !== 1 && (newBase === 0 || newBase === Infinity)) return NaN;
  return single
    ? Math.fround(Math.fround(Math.log(a)) / Math.fround(Math.log(newBase)))
    : Math.log(a) / Math.log(newBase);
}

/**
 * .NET's `float.Hypot`, transcribed: the squares and their root in DOUBLE, rounded once to a
 * single — and an infinite side answers +Infinity even beside a NaN, as .NET's does.
 */
export function hypotSingle(x: number, y: number): number {
  if (Number.isFinite(x) && Number.isFinite(y)) {
    const ax = Math.abs(x);
    const ay = Math.abs(y);
    if (ax === 0) return ay;
    if (ay === 0) return ax;
    return Math.fround(Math.sqrt(ax * ax + ay * ay));
  }
  return x === Infinity || x === -Infinity || y === Infinity || y === -Infinity ? Infinity : NaN;
}

// ---------------------------------------------------------------------------------------------
// The *Pi trigonometric family — a LITERAL port of .NET's implementation (dotnet/runtime
// Double.cs, itself based on amd/aocl-libm-ose, BSD-3). .NET does NOT call the platform libm for
// these: it reduces the argument in raw double arithmetic (the residue of `0.5 - fractional`
// carries its rounding error on purpose) and evaluates its own minimax polynomials — so the only
// way to answer what .NET answers, bit for bit, is to run the same reduction into the same
// polynomials. SinPi(1) is 0 and CosPi(0.5) is 0, where Math.sin(Math.PI) is 1.22e-16; and
// TanPi(0.25) is 0.9999999999999999 because that is what .NET computes there.
// ---------------------------------------------------------------------------------------------

const TWO_52 = 4503599627370496;
const TWO_53 = 9007199254740992;

/** amd `sin_piby4`: minimax sin on [0, π/4], with an optional tail correction. */
function sinForIntervalPiBy4(x: number, xTail: number): number {
  const C1 = -0.166666666666666646259241729;
  const C2 = +0.833333333333095043065222816e-2;
  const C3 = -0.19841269836761125688538679e-3;
  const C4 = +0.275573161037288022676895908448e-5;
  const C5 = -0.25051132068021699772257377197e-7;
  const C6 = +0.1591814430448591368526682e-9;

  const xx = x * x;
  const xxx = xx * x;

  let result = C6;
  result = result * xx + C5;
  result = result * xx + C4;
  result = result * xx + C3;
  result = result * xx + C2;

  if (xTail === 0.0) {
    result = xx * result + C1;
    result = xxx * result + x;
  } else {
    result = x - (xx * (0.5 * xTail - xxx * result) - xTail - xxx * C1);
  }
  return result;
}

/** amd `cos_piby4`: minimax cos on [0, π/4], with an optional tail correction. */
function cosForIntervalPiBy4(x: number, xTail: number): number {
  const C1 = +0.41666666666666665390037e-1;
  const C2 = -0.13888888888887398280412e-2;
  const C3 = +0.248015872987670414957399e-4;
  const C4 = -0.275573172723441909470836e-6;
  const C5 = +0.208761463822329611076335e-8;
  const C6 = -0.11382639806794485959088e-10;

  const xx = x * x;
  const tmp1 = 0.5 * xx;
  const tmp2 = 1.0 - tmp1;

  let result = C6;
  result = result * xx + C5;
  result = result * xx + C4;
  result = result * xx + C3;
  result = result * xx + C2;
  result = result * xx + C1;

  result *= xx * xx;
  result += 1.0 - tmp2 - tmp1 - x * xTail;
  result += tmp2;
  return result;
}

/** amd `tan_piby4`: Remez [2, 3] tan on [0, 0.68], transformed near π/4, optionally reciprocal. */
function tanForIntervalPiBy4(x: number, xTail: number, isReciprocal: boolean): number {
  const PiBy4Head = 7.85398163397448278999e-1;
  const PiBy4Tail = 3.06161699786838240164e-17;

  let transform = 0;
  if (x > +0.68) {
    transform = 1;
    x = PiBy4Head - x + (PiBy4Tail - xTail);
    xTail = 0.0;
  } else if (x < -0.68) {
    transform = -1;
    x = PiBy4Head + x + (PiBy4Tail + xTail);
    xTail = 0.0;
  }

  const tmp1 = x * x + 2.0 * x * xTail;

  let denominator = -0.232371494088563558304549252913e-3;
  denominator = +0.260656620398645407524064091208e-1 + denominator * tmp1;
  denominator = -0.515658515729031149329237816945 + denominator * tmp1;
  denominator = +1.11713747927937668539901657944 + denominator * tmp1;

  let numerator = +0.224044448537022097264602535574e-3;
  numerator = -0.229345080057565662883358588111e-1 + numerator * tmp1;
  numerator = +0.372379159759792203640806338901 + numerator * tmp1;

  let tmp2 = x * tmp1;
  tmp2 *= numerator / denominator;
  tmp2 += xTail;

  let result = x + tmp2;

  if (transform !== 0) {
    if (isReciprocal) {
      result = transform * ((2 * result) / (result - 1)) - 1.0;
    } else {
      result = transform * (1.0 - (2 * result) / (1 + result));
    }
  } else if (isReciprocal) {
    // -1.0 / (x + tmp2) to full precision: split both into 32-bit heads through the bit view.
    trigFloat[0] = result;
    trigBits[0] &= 0xffffffff00000000n;
    const z1 = trigFloat[0];
    const z2 = tmp2 - (z1 - x);

    const reciprocal = -1.0 / result;
    trigFloat[0] = reciprocal;
    trigBits[0] &= 0xffffffff00000000n;
    const reciprocalHead = trigFloat[0];
    result = reciprocalHead + reciprocal * (1.0 + reciprocalHead * z1 + reciprocalHead * z2);
  }

  return result;
}

const trigFloat = new Float64Array(1);
const trigBits = new BigUint64Array(trigFloat.buffer);

/** sin(πx), exactly as .NET computes it — 0 at integers, ±1 at half-integers. */
export function sinPi(x: number): number {
  if (!Number.isFinite(x)) return NaN;
  const ax = Math.abs(x);
  if (ax >= TWO_52) return x * 0.0; // an integer
  if (ax > 0.25) {
    const integral = Math.trunc(ax); // exact below 2^52
    const fractional = ax - integral;
    const sign = (x > 0.0 ? 1.0 : -1.0) * (integral % 2 === 1 ? -1.0 : 1.0);
    if (fractional <= 0.25)
      return fractional !== 0.0 ? sign * sinForIntervalPiBy4(fractional * Math.PI, 0.0) : x * 0.0;
    if (fractional <= 0.5)
      return fractional !== 0.5
        ? sign * cosForIntervalPiBy4((0.5 - fractional) * Math.PI, 0.0)
        : sign;
    if (fractional <= 0.75) return sign * cosForIntervalPiBy4((fractional - 0.5) * Math.PI, 0.0);
    return sign * sinForIntervalPiBy4((1.0 - fractional) * Math.PI, 0.0);
  }
  if (ax >= 1.220703125e-4) return sinForIntervalPiBy4(x * Math.PI, 0.0);
  if (ax >= 7.450580596923828e-9) {
    const value = x * Math.PI;
    return value - value * value * value * (1.0 / 6.0);
  }
  return x * Math.PI;
}

/** cos(πx), exactly as .NET computes it — ±1 at integers, 0 at half-integers. */
export function cosPi(x: number): number {
  if (!Number.isFinite(x)) return NaN;
  const ax = Math.abs(x);
  if (ax >= TWO_53) return 1.0; // an even integer
  if (ax >= TWO_52) {
    // An integer whose parity is the low bit of its representation in [2^52, 2^53).
    trigFloat[0] = ax;
    return (trigBits[0] & 1n) === 1n ? -1.0 : 1.0;
  }
  if (ax > 0.25) {
    const integral = Math.trunc(ax);
    const fractional = ax - integral;
    const sign = integral % 2 === 1 ? -1.0 : 1.0;
    if (fractional <= 0.25)
      return fractional !== 0.0 ? sign * cosForIntervalPiBy4(fractional * Math.PI, 0.0) : sign;
    if (fractional <= 0.5)
      return fractional !== 0.5
        ? sign * sinForIntervalPiBy4((0.5 - fractional) * Math.PI, 0.0)
        : 0.0;
    if (fractional <= 0.75) return -sign * sinForIntervalPiBy4((fractional - 0.5) * Math.PI, 0.0);
    return -sign * cosForIntervalPiBy4((1.0 - fractional) * Math.PI, 0.0);
  }
  if (ax >= 6.103515625e-5) return cosForIntervalPiBy4(x * Math.PI, 0.0);
  if (ax >= 7.450580596923828e-9) {
    const value = x * Math.PI;
    return 1.0 - value * value * 0.5;
  }
  return 1.0;
}

/** tan(πx), exactly as .NET computes it — ±0 at integers, ±∞ at half-integers by parity. */
export function tanPi(x: number): number {
  if (!Number.isFinite(x)) return NaN;
  const ax = Math.abs(x);
  const sign = x > 0.0 ? 1.0 : -1.0;
  if (ax >= TWO_53) return sign * 0.0; // an even integer
  if (ax >= TWO_52) {
    trigFloat[0] = ax;
    return sign * ((trigBits[0] & 1n) === 1n ? -0.0 : 0.0);
  }
  if (ax > 0.25) {
    const integral = Math.trunc(ax);
    const fractional = ax - integral;
    if (fractional <= 0.25) {
      if (fractional !== 0.0) return sign * tanForIntervalPiBy4(fractional * Math.PI, 0.0, false);
      return sign * (integral % 2 === 1 ? -0.0 : 0.0);
    }
    if (fractional <= 0.5) {
      if (fractional !== 0.5)
        return -sign * tanForIntervalPiBy4((0.5 - fractional) * Math.PI, 0.0, true);
      return sign * (integral % 2 === 1 ? -Infinity : Infinity);
    }
    if (fractional <= 0.75)
      return sign * tanForIntervalPiBy4((fractional - 0.5) * Math.PI, 0.0, true);
    return -sign * tanForIntervalPiBy4((1.0 - fractional) * Math.PI, 0.0, false);
  }
  if (ax >= 6.103515625e-5) return tanForIntervalPiBy4(x * Math.PI, 0.0, false);
  if (ax >= 7.450580596923828e-9) {
    const value = x * Math.PI;
    return value + value * value * value * (1.0 / 3.0);
  }
  return x * Math.PI;
}

// ---------------------------------------------------------------------------------------------
// The bit-adjacent double surface: the next representable value, the raw exponent, the fused
// multiply-add. One shared view over the same 8 bytes reads a double's bits.
// ---------------------------------------------------------------------------------------------

const floatView = new Float64Array(1);
const bitsView = new BigInt64Array(floatView.buffer);

/** The next representable double above x (.NET BitIncrement): ±0 → Epsilon, -∞ → -MaxValue. */
export function bitIncrement(x: number): number {
  if (Number.isNaN(x) || x === Infinity) return x;
  if (x === -Infinity) return -1.7976931348623157e308;
  if (x === 0) return 5e-324;
  floatView[0] = x;
  bitsView[0] += x > 0 ? 1n : -1n;
  return floatView[0];
}

/** The next representable double below x (.NET BitDecrement): ±0 → -Epsilon, +∞ → MaxValue. */
export function bitDecrement(x: number): number {
  if (Number.isNaN(x) || x === -Infinity) return x;
  if (x === Infinity) return 1.7976931348623157e308;
  if (x === 0) return -5e-324;
  floatView[0] = x;
  bitsView[0] += x > 0 ? -1n : 1n;
  return floatView[0];
}

const singleView = new Float32Array(1);
const singleBitsView = new Int32Array(singleView.buffer);

/** The next representable SINGLE above x (.NET MathF.BitIncrement): ±0 → float.Epsilon,
 * -∞ → float.MinValue. The value is a single already, so the 32-bit view holds it exactly. */
export function bitIncrementSingle(x: number): number {
  if (Number.isNaN(x) || x === Infinity) return x;
  if (x === -Infinity) return -3.4028234663852886e38;
  if (x === 0) return 1.401298464324817e-45;
  singleView[0] = x;
  singleBitsView[0] += x > 0 ? 1 : -1;
  return singleView[0];
}

/** The next representable SINGLE below x (.NET MathF.BitDecrement): ±0 → -float.Epsilon,
 * +∞ → float.MaxValue. */
export function bitDecrementSingle(x: number): number {
  if (Number.isNaN(x) || x === -Infinity) return x;
  if (x === Infinity) return 3.4028234663852886e38;
  if (x === 0) return -1.401298464324817e-45;
  singleView[0] = x;
  singleBitsView[0] += x > 0 ? -1 : 1;
  return singleView[0];
}

/**
 * The IEEE 754 remainder, as .NET computes it (`Math.IEEERemainder`, and `MathF`'s with
 * `single`): from the exact `x % y`, choosing the alternative one divisor away when it is nearer —
 * and, at an exact tie, the one whose quotient rounds half-to-even. Not `x - y·round(x / y)`,
 * which rounds the quotient, the product and the difference, and answers a different last bit.
 */
export function ieeeRemainder(x: number, y: number, single = false): number {
  const f = single ? Math.fround : (v: number) => v;
  if (Number.isNaN(x)) return x;
  if (Number.isNaN(y)) return y;
  const regularMod = x % y;
  if (Number.isNaN(regularMod)) return NaN;
  if (regularMod === 0 && (x < 0 || Object.is(x, -0))) return -0;
  const alternativeResult = f(regularMod - Math.abs(y) * (x > 0 ? 1 : x < 0 ? -1 : 0));
  if (Math.abs(alternativeResult) === Math.abs(regularMod)) {
    const divisionResult = f(x / y);
    return Math.abs(roundHalfToEven(divisionResult)) > Math.abs(divisionResult)
      ? alternativeResult
      : regularMod;
  }
  return Math.abs(alternativeResult) < Math.abs(regularMod) ? alternativeResult : regularMod;
}

/** The unbiased base-2 exponent (.NET ILogB): subnormals count down from the mantissa's top bit;
 * 0 answers Int32.MinValue and NaN/∞ Int32.MaxValue, exactly as .NET defines them. */
export function ilogb(x: number): number {
  if (Number.isNaN(x) || x === Infinity || x === -Infinity) return 2147483647;
  if (x === 0) return -2147483648;
  floatView[0] = x;
  const bits = bitsView[0] & 0x7fffffffffffffffn;
  const exponent = Number(bits >> 52n);
  if (exponent > 0) return exponent - 1023;
  // Subnormal: the value is mantissa × 2^-1074, so the floor-log2 comes off the bit length.
  const mantissa = bits & 0xfffffffffffffn;
  return mantissa.toString(2).length - 1 - 1074;
}

/** x · 2^n rounded once (.NET ScaleB). The power of two goes in by steps, since 2^n alone may be past
 * what a double holds where the answer is not (#2712), and a step down stops 2^53 short of the smallest
 * normal double, so only the last one rounds. No double is left standing past the third step. */
export function scaleB(x: number, n: number): number {
  let left = Math.max(-2907, Math.min(n, 3069));
  let scaled = x;
  for (; left > 1023; left -= 1023) scaled *= 2 ** 1023;
  for (; left < -1022; left += 969) scaled *= 2 ** -969;
  return scaled * 2 ** left;
}

/** `kept` · 2^n rounded once, where `kept` is a value already rounded and `lost` what that left out. Below the smallest
 * normal double fewer digits are held, and `kept` can stand on the middle of two answers that the value itself does not:
 * `scaleB` goes to the even one, and the sign of `lost` says whether that was the nearer. */
function scaleRounded(kept: number, lost: number, n: number): number {
  const scaled = scaleB(kept, n);
  if (Math.abs(scaled) > 2 ** -1022) return scaled;
  const over = kept - scaleB(scaled, -n);
  return Math.abs(over) === scaleB(1, -1075 - n) && over * lost > 0
    ? scaled + Math.sign(over) * Number.MIN_VALUE
    : scaled;
}

/** a·b + c with ONE rounding (.NET FusedMultiplyAdd). It is worked out over a and b between 1 and 2, where neither the
 * product nor its split overflows, and what each step loses is kept: the last two losses are added to an odd digit where
 * they do not fit one double (Boldo and Melquiond), which is what keeps the sum from standing on a middle that a·b + c
 * does not stand on (#2822). */
export function fma(a: number, b: number, c: number): number {
  if (!Number.isFinite(a) || !Number.isFinite(b) || a === 0 || b === 0) return a * b + c;
  // a·b is a finite REAL here, so an infinite (or NaN) c absorbs it — even when the ROUNDED
  // product would have overflowed the other way (fma(1e308, 10, -∞) is -∞, not NaN).
  if (!Number.isFinite(c)) return c;
  if (c === 0) return a * b;
  const [across, down] = [ilogb(a), ilogb(b)];
  const scale = across + down;
  // Two hundred digits apart, the smaller one only says on which side of the larger the sum stands.
  const apart = ilogb(c) - scale;
  if (apart > 200) return c;
  const [x, y] = [scaleB(a, -across), scaleB(b, -down)];
  const added = apart < -200 ? Math.sign(c) * 2 ** -200 : scaleB(c, -scale);
  const product = x * y;
  const productLost = lostBy(x, y, product);
  const under = added + productLost;
  const sum = product + under;
  const [first, second] = [lostAdding(added, productLost, under), lostAdding(product, under, sum)];
  let rest = first + second;
  const restLost = lostAdding(first, second, rest);
  floatView[0] = rest;
  if (restLost !== 0 && (bitsView[0] & 1n) === 0n)
    rest = restLost > 0 ? bitIncrement(rest) : bitDecrement(rest);
  const kept = sum + rest;
  return scaleRounded(kept, rest - (kept - sum), scale);
}

/** What rounding a + b to `sum` lost, exactly (TwoSum). */
function lostAdding(a: number, b: number, sum: number): number {
  const bVirtual = sum - a;
  return a - (sum - bVirtual) + (b - bVirtual);
}

/** What rounding a·b to `product` lost, exactly (TwoProduct): the Veltkamp split by 2^27 + 1 leaves
 * halves whose products carry no rounding. */
function lostBy(a: number, b: number, product: number): number {
  const SPLIT = 134217729;
  const at = SPLIT * a;
  const aHi = at - (at - a);
  const aLo = a - aHi;
  const bt = SPLIT * b;
  const bHi = bt - (bt - b);
  const bLo = b - bHi;
  return aHi * bHi - product + aHi * bLo + aLo * bHi + aLo * bLo;
}

/**
 * .NET's `Math.Pow`, which asks the platform's C library: the double nearest the power, but for a few
 * in a thousand. An engine may multiply a whole power out instead and round at every step, as
 * JavaScriptCore does up to the thousandth, so `Math.pow(Math.PI, 12)` ends in another digit in Safari
 * (#2671). A whole power is multiplied out here to within 2^-96 of itself, what each product lost kept
 * beside it, and rounded once. Every other one is the engine's, whose library answers as .NET's does, but
 * the one by -0.5, which Safari and Firefox round twice. A base of 1, and of -1 under an infinite
 * exponent, answers 1 as C# has it, where JavaScript answers NaN.
 */
export function pow(x: number, y: number): number {
  if (x === 1 || (x === -1 && Math.abs(y) === Infinity)) return 1;
  if (y === -0.5 && x > 0 && x < Infinity) return overRoot(x);
  const engines = Math.pow(x, y);
  if (!Number.isInteger(y) || y < 3 || y > 1000 || !Number.isFinite(x) || x === 0) return engines;
  // A whole number a double holds was multiplied out with nothing to round.
  if (Number.isInteger(x) && Number.isSafeInteger(engines)) return engines;

  // The base between 1 and 2, whose power neither overflows nor loses a product's low half.
  const exponent = ilogb(x);
  let base = scaleB(x, -exponent);
  let baseLost = 0;
  let power = 1;
  let powerLost = 0;
  for (let left = y; ; ) {
    if (left % 2 === 1) {
      const product = power * base;
      const lost = lostBy(power, base, product) + (power * baseLost + powerLost * base);
      power = product + lost;
      powerLost = lost - (power - product);
    }
    left = Math.trunc(left / 2);
    if (left === 0) break;
    const square = base * base;
    const lost = lostBy(base, base, square) + 2 * base * baseLost;
    base = square + lost;
    baseLost = lost - (base - square);
  }
  return scaleRounded(power, powerLost, exponent * y);
}

/** 1 / √x rounded once, for a finite x above zero (#2826). The root and the division each round, and what the two left,
 * 1 - x·r², is worked out exactly enough to right the last digit: over an x between 1 and 4, where nothing is lost. */
function overRoot(x: number): number {
  const half = Math.floor(ilogb(x) / 2);
  const over = scaleB(x, -2 * half);
  const near = 1 / Math.sqrt(over);
  const square = near * near;
  const whole = square * over;
  const left = 1 - whole - (lostBy(square, over, whole) + lostBy(near, near, square) * over);
  return scaleB(near + (near * left) / 2, -half);
}

/**
 * a·b + c with ONE rounding, to SINGLE precision (.NET `MathF.FusedMultiplyAdd`). The product of
 * two singles is exact in a double, so only the sum can round: it is kept exact as hi + lo
 * (TwoSum) and rounded once to a single — the low half breaking the one tie that rounding hi alone
 * cannot see, when hi lands exactly between two singles.
 */
export function fmaSingle(a: number, b: number, c: number): number {
  const product = a * b;
  if (!Number.isFinite(product) || !Number.isFinite(c)) return Math.fround(product + c);
  const hi = product + c;
  const lo = lostAdding(product, c, hi);
  const rounded = Math.fround(hi);
  if (lo === 0 || rounded === hi) return rounded;
  const other = rounded > hi ? bitDecrementSingle(rounded) : bitIncrementSingle(rounded);
  if ((rounded + other) / 2 !== hi) return rounded;
  return lo > 0 === rounded > hi ? rounded : other;
}

// ---------------------------------------------------------------------------------------------
// The min/max family with .NET's tie and NaN rules. Magnitude comparisons serve doubles AND
// longs (a BigInt has no NaN and no -0, so the extra checks are inert for it).
// ---------------------------------------------------------------------------------------------

function isNegativeValue(x: number | bigint): boolean {
  return x < 0 || Object.is(x, -0);
}

function magnitude(x: number | bigint): number | bigint {
  return x < 0 ? -x : x;
}

/** The value with the LARGER magnitude; ties go to the positive one; NaN propagates. */
export function maxMagnitude(a: number, b: number): number;
export function maxMagnitude(a: bigint, b: bigint): bigint;
export function maxMagnitude(a: number | bigint, b: number | bigint): number | bigint {
  if (typeof a === 'number' && Number.isNaN(a)) return a;
  if (typeof b === 'number' && Number.isNaN(b)) return b;
  const am = magnitude(a);
  const bm = magnitude(b);
  if (am > bm) return a;
  if (am < bm) return b;
  return isNegativeValue(a) ? b : a;
}

/** The value with the SMALLER magnitude; ties go to the negative one; NaN propagates. */
export function minMagnitude(a: number, b: number): number;
export function minMagnitude(a: bigint, b: bigint): bigint;
export function minMagnitude(a: number | bigint, b: number | bigint): number | bigint {
  if (typeof a === 'number' && Number.isNaN(a)) return a;
  if (typeof b === 'number' && Number.isNaN(b)) return b;
  const am = magnitude(a);
  const bm = magnitude(b);
  if (am < bm) return a;
  if (am > bm) return b;
  return isNegativeValue(a) ? a : b;
}

/** MaxMagnitude, except NaN is IGNORED — the other operand answers (.NET *Number semantics). */
export function maxMagnitudeNumber(a: number, b: number): number {
  if (Number.isNaN(a)) return b;
  if (Number.isNaN(b)) return a;
  return maxMagnitude(a, b);
}

/** MinMagnitude, except NaN is IGNORED. */
export function minMagnitudeNumber(a: number, b: number): number {
  if (Number.isNaN(a)) return b;
  if (Number.isNaN(b)) return a;
  return minMagnitude(a, b);
}

/** Math.max, except NaN is IGNORED (.NET MaxNumber). +0 beats -0, as Math.max already knows. */
export function maxNumber(a: number, b: number): number {
  if (Number.isNaN(a)) return b;
  if (Number.isNaN(b)) return a;
  return Math.max(a, b);
}

/** Math.min, except NaN is IGNORED (.NET MinNumber). */
export function minNumber(a: number, b: number): number {
  if (Number.isNaN(a)) return b;
  if (Number.isNaN(b)) return a;
  return Math.min(a, b);
}

/** The n-th root, sign-aware for odd roots of negatives (.NET RootN): RootN(-8, 3) is -2. */
export function rootN(x: number, n: number): number {
  if (n === 2) return Math.sqrt(x);
  if (n === 3) return Math.cbrt(x);
  if (x < 0 && n % 2 !== 0) return -Math.pow(-x, 1 / n);
  return Math.pow(x, 1 / n);
}
