import { describe, it, expect } from 'vitest';
import { round, roundSingle, roundSingleWithMode, roundWithMode } from './rounding';
import { thrownType } from './test-thrown-type';

describe("round (banker's rounding, like .NET Math.Round)", () => {
  it('rounds halves to the even neighbour', () => {
    expect(round(0.5)).toBe(0);
    expect(round(1.5)).toBe(2);
    expect(round(2.5)).toBe(2); // not 3 (JS Math.round would give 3)
    expect(round(3.5)).toBe(4);
    expect(round(4.5)).toBe(4);
  });

  it('handles negatives symmetrically', () => {
    expect(round(-2.5)).toBe(-2);
    expect(round(-3.5)).toBe(-4);
  });

  it('rounds non-midpoints normally', () => {
    expect(round(2.4)).toBe(2);
    expect(round(2.6)).toBe(3);
    expect(round(-2.6)).toBe(-3);
  });

  it('respects a digit count', () => {
    expect(round(3.14159, 2)).toBe(3.14);
    expect(round(3.14159, 4)).toBe(3.1416);
    expect(round(0.125, 2)).toBe(0.12); // midpoint -> even
  });

  it('passes through non-finite values', () => {
    expect(round(Infinity)).toBe(Infinity);
    expect(Number.isNaN(round(NaN))).toBe(true);
  });

  it('detects a midpoint EXACTLY — near a half is not a half', () => {
    expect(round(2.5000000001)).toBe(3);
    expect(round(0.5015, 3)).toBe(0.501); // 0.5015 * 1000 is 501.49999999999994
    expect(Object.is(round(-0.4), -0)).toBe(true); // the sign of zero is .NET's
  });

  it('leaves a value past 1e16 alone and refuses a digit count past 15, as .NET does', () => {
    expect(round(12345678901234567, 2)).toBe(12345678901234567);
    expect(thrownType(() => round(1, 16))).toBe('System.ArgumentOutOfRangeException');
    expect(thrownType(() => round(1, -1))).toBe('System.ArgumentOutOfRangeException');
  });

  it('rounds by every MidpointRounding mode', () => {
    expect(round(2.5, 0, 'awayFromZero')).toBe(3);
    expect(round(-2.5, 0, 'awayFromZero')).toBe(-3);
    expect(round(0.49999999999999994, 0, 'awayFromZero')).toBe(0); // the largest value below a half
    expect(round(2.345, 2, 'awayFromZero')).toBe(2.35); // 2.345 * 100 is 234.50000000000003
    expect(round(1.7, 0, 'toZero')).toBe(1);
    expect(round(-1.5, 0, 'toNegativeInfinity')).toBe(-2);
    expect(round(1.2, 0, 'toPositiveInfinity')).toBe(2);
    expect(thrownType(() => round(1, 0, 'sideways' as never))).toBe('System.ArgumentException');
  });
});

describe('the overload with a mode and no digits reads the mode first, as .NET does', () => {
  it('throws for a mode that is not one, even where the value is not rounded', () => {
    expect(thrownType(() => roundWithMode(Infinity, 'sideways' as never))).toBe(
      'System.ArgumentException',
    );
    expect(thrownType(() => roundWithMode(1e17, 'sideways' as never))).toBe(
      'System.ArgumentException',
    );
    expect(thrownType(() => roundSingleWithMode(1e9, 'sideways' as never))).toBe(
      'System.ArgumentException',
    );
  });

  it('leaves the digits overload returning such a value unread, as .NET does', () => {
    expect(round(Infinity, 2, 'sideways' as never)).toBe(Infinity);
    expect(roundSingle(1e9, 2, 'sideways' as never)).toBe(1e9);
  });

  it('rounds like the digits overload with no digits otherwise', () => {
    expect(roundWithMode(2.5, 'awayFromZero')).toBe(3);
    expect(roundSingleWithMode(2.5, 'toEven')).toBe(2);
  });
});

describe('roundSingle (MathF.Round: the same algorithm in single precision)', () => {
  it('scales and divides back as float operations', () => {
    expect(roundSingle(Math.fround(1.2345), 2)).toBe(Math.fround(1.23));
    expect(roundSingle(Math.fround(2.5))).toBe(2);
    expect(roundSingle(Math.fround(2.5), 0, 'awayFromZero')).toBe(3);
  });

  it('refuses a digit count past 6 and leaves 1e8 and beyond alone', () => {
    expect(thrownType(() => roundSingle(1, 7))).toBe('System.ArgumentOutOfRangeException');
    expect(roundSingle(Math.fround(123456792), 2)).toBe(Math.fround(123456792));
  });
});
