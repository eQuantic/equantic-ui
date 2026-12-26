/**
 * `Math.Round` and `MathF.Round`, apart from the rest of .NET's mathematics (`dotnet-math.ts`): a colour, a size and a date are
 * rounded in every page, and a page that rounds needs no `SinPi` nor a fused multiply-add (#3045).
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
export function roundHalfToEven(x: number): number {
  const r = Math.round(x);
  return r - x === 0.5 && r % 2 !== 0 ? r - 1 : r;
}
