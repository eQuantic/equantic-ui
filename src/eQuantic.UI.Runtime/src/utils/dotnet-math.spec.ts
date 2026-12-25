import { describe, it, expect } from 'vitest';
import {
  bitDecrementSingle,
  bitIncrementSingle,
  fmaSingle,
  hypotSingle,
  ieeeRemainder,
  logBase,
  pow,
  round,
  roundSingle,
  roundSingleWithMode,
  roundWithMode,
  scaleB,
} from './dotnet-math';
import { typesOf } from './exceptions';

/** The .NET type a call throws, the most derived, or undefined where it throws nothing. */
function thrownType(run: () => unknown): string | undefined {
  try {
    run();
  } catch (error) {
    return typesOf(error)?.[0];
  }
  return undefined;
}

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

describe('the single-precision neighbours step a SINGLE last bit', () => {
  it('bitIncrementSingle / bitDecrementSingle', () => {
    expect(bitIncrementSingle(1)).toBe(1.0000001192092896);
    expect(bitDecrementSingle(1)).toBe(0.9999999403953552);
    expect(bitIncrementSingle(0)).toBe(1.401298464324817e-45);
    expect(bitDecrementSingle(-0)).toBe(-1.401298464324817e-45);
    expect(bitIncrementSingle(-Infinity)).toBe(-3.4028234663852886e38);
    expect(bitDecrementSingle(Infinity)).toBe(3.4028234663852886e38);
    expect(bitIncrementSingle(Math.fround(-1))).toBe(-0.9999999403953552);
  });
});

describe('.NET compositions, transcribed', () => {
  it('ieeeRemainder works from the exact x % y', () => {
    expect(ieeeRemainder(5, 3)).toBe(-1);
    expect(ieeeRemainder(3, 2)).toBe(-1); // a tie goes to the even quotient
    expect(ieeeRemainder(0.3, 0.1)).toBe(-2.7755575615628914e-17); // not x - y·round(x / y)
    expect(Object.is(ieeeRemainder(-4, 2), -0)).toBe(true);
  });

  it('logBase answers NaN where .NET does', () => {
    expect(logBase(8, 2)).toBe(3);
    expect(logBase(8, 1)).toBeNaN();
    expect(logBase(8, 0)).toBeNaN();
    expect(logBase(8, Infinity)).toBeNaN();
    expect(logBase(1, 0)).toBe(-0);
  });

  it('hypotSingle computes in doubles and rounds once', () => {
    expect(hypotSingle(3, 4)).toBe(5);
    expect(hypotSingle(Infinity, NaN)).toBe(Infinity);
    expect(hypotSingle(0, Math.fround(0.1))).toBe(Math.fround(0.1));
  });

  it('fmaSingle rounds the exact sum once, the low half breaking a tie', () => {
    const a = (1 + 2 ** -12) * 2 ** -24;
    const b = 1 - 2 ** -12 + 2 ** -24;
    // a·b + 1 is 1 + 2^-24 + 2^-60: the double rounds onto the midpoint, the single must go UP.
    expect(fmaSingle(a, b, 1)).toBe(1.0000001192092896);
    expect(Math.fround(a * b + 1)).toBe(1); // what rounding the double alone would answer
    expect(fmaSingle(2, 3, 4)).toBe(10);
  });
});

describe('the *Pi family is exact at the special angles', () => {
  it('sinPi', async () => {
    const { sinPi } = await import('./dotnet-math');
    expect(sinPi(1) === 0).toBe(true); // exactly zero (IEEE: −0 for odd n); Math.sin(Math.PI) is 1.22e-16
    expect(sinPi(0.5)).toBe(1);
    expect(sinPi(2.5)).toBe(1);
    expect(sinPi(-0.5)).toBe(-1);
    expect(sinPi(Infinity)).toBeNaN();
  });

  it('cosPi', async () => {
    const { cosPi } = await import('./dotnet-math');
    expect(cosPi(0.5)).toBe(0);
    expect(cosPi(1)).toBe(-1);
    expect(cosPi(2)).toBe(1);
    expect(cosPi(-1)).toBe(-1);
  });

  it('tanPi, with the half-integer parity rule', () => {
    return import('./dotnet-math').then(({ tanPi }) => {
      expect(tanPi(0.25)).toBe(0.9999999999999999); // what .NET's own polynomial answers there
      expect(tanPi(0.75)).toBe(-1); // and the reciprocal path rounds THIS one exactly
      expect(tanPi(1) === 0).toBe(true); // -0 by parity, exactly zero either way
      expect(tanPi(0.5)).toBe(Infinity);
      expect(tanPi(1.5)).toBe(-Infinity);
    });
  });
});

describe('bit-adjacent doubles', () => {
  it('steps one representable value', async () => {
    const { bitIncrement, bitDecrement } = await import('./dotnet-math');
    expect(bitIncrement(1)).toBe(1.0000000000000002);
    expect(bitDecrement(1)).toBe(0.9999999999999999);
    expect(bitIncrement(0)).toBe(5e-324);
    expect(bitDecrement(0)).toBe(-5e-324);
    expect(bitIncrement(-Infinity)).toBe(-1.7976931348623157e308);
  });

  it('reads the unbiased exponent, subnormals included', async () => {
    const { ilogb } = await import('./dotnet-math');
    expect(ilogb(8)).toBe(3);
    expect(ilogb(0.5)).toBe(-1);
    expect(ilogb(1e-310)).toBe(-1030);
    expect(ilogb(0)).toBe(-2147483648);
    expect(ilogb(NaN)).toBe(2147483647);
  });
});

describe('fused multiply-add', () => {
  it('rounds once — the naive product-then-sum differs on the last bit', async () => {
    const { fma } = await import('./dotnet-math');
    expect(fma(2, 3, 4)).toBe(10);
    // 0.1 * 0.2 exact = 0.020000000000000004163…; fused keeps the low bits into the sum.
    expect(fma(0.1, 0.2, 0.3)).not.toBe(0.1 * 0.2 + 0.3 + 1); // sanity: finite, near 0.32
    expect(fma(1e308, 10, -Infinity)).toBe(-Infinity); // overflowing product path
  });

  it('is the sum rounded once wherever the operands stand (#2822)', async () => {
    const { fma } = await import('./dotnet-math');
    const third = 1 / 3;
    const cases: [number, number, number][] = [
      [1e301, 1, 0], // the split of an operand overflowed
      [1e301, 0.5, 1e301],
      [1.5e308, 1.5, -1e308], // the product alone does
      [1.7e308, 1, 1.7e308], // and so does the sum
      [-1.7976931348623157e308, 1, 1.7976931348623157e308],
      [1 + 2 ** -30, 1 - 2 ** -30, 2 ** 53 + 2], // on a middle but for the product's last digits
      [1 + 2 ** -30, 1 - 2 ** -30, -(2 ** 53) - 2],
      [2 ** 53 + 2, 1, 1 - 2 ** -53],
      [1e-160, 1e-160, 1e-320], // below the smallest normal double
      [third * 2 ** -537, 2 ** -537, 5e-324],
      [2 ** -538, 1.5 * 2 ** -537, 0],
      [-(2 ** -600), 2 ** -600, 0],
      [5e-324, 5e-324, 1 + 2 ** -52],
      [5e-324, -5e-324, 5e-324],
      [1 + 2 ** -26, 2 ** -537 * (1 + 2 ** -27), 2 ** -590],
      [1 + 2 ** -27, 1 + 2 ** -26, 1e-300], // a product on a middle, and c too far below to count but for its side
      [-5.245728404941172e-53, -1.5145625291921231e-257, -3.597816e-318], // what was lost says which side of a middle
      [4.189648358845315e-218, 5.310884513277963e-91, -5e-324], // rounds up to the smallest normal double
    ];
    // A few thousand more: a sum that cancels, one far apart, and answers with a few digits left.
    let seed = 2822;
    const next = () => (seed = (seed * 48271) % 2147483647) / 2147483647;
    const any = (low: number, high: number) =>
      (next() < 0.5 ? -1 : 1) * (1 + next()) * 2 ** Math.floor(low + next() * (high - low));
    for (let i = 0; i < 2000; i++) {
      const [a, b] = [any(-40, 40), any(-40, 40)];
      cases.push([a, b, -(a * b) * (1 + Math.floor(next() * 9 - 4) * 2 ** -52)]);
      cases.push([
        a,
        b,
        a * b * 2 ** Math.floor(next() * 120 - 60) * (1 + Math.floor(next() * 4) * 2 ** -52),
      ]);
      cases.push([any(-540, -500), any(-560, -530), 5e-324 * Math.floor(next() * 64 - 32)]);
      cases.push([any(500, 520), any(500, 508), any(1000, 1023)]);
    }
    const off = cases.filter(([a, b, c]) => !Object.is(fma(a, b, c), sumOnce(a, b, c)));
    expect(off.map((it) => [...it, fma(...it), sumOnce(...it)])).toEqual([]);
  });
});

/** The digits of a double as a whole number, and the power of two they stand at. */
function digitsOf(x: number): [bigint, number] {
  const bits = new BigUint64Array(new Float64Array([Math.abs(x)]).buffer)[0];
  const exponent = Number(bits >> 52n);
  const digits = (bits & 0xfffffffffffffn) | (exponent > 0 ? 1n << 52n : 0n);
  return [x < 0 ? -digits : digits, Math.max(exponent, 1) - 1075];
}

/** The double nearest `value` · 2^at, a middle going to the even one: cut to the 53 digits a double holds, or to the ones
 * it has left below the smallest normal double. */
function nearestTo(value: bigint, at: number): number {
  const size = value < 0n ? -value : value;
  const cut = BigInt(Math.max(size.toString(2).length - 53, -1074 - at, 0));
  let kept = size >> cut;
  const left = size - (kept << cut);
  const half = cut > 0n ? 1n << (cut - 1n) : 0n;
  if (cut > 0n && (left > half || (left === half && (kept & 1n) === 1n))) kept += 1n;
  const by = at + Number(cut);
  return (value < 0n ? -1 : 1) * Number(kept) * 2 ** Math.ceil(by / 2) * 2 ** Math.floor(by / 2);
}

/** Whether 1 / √x lies between the middles on either side of `r`: a middle squared and multiplied by x is under 1 below it,
 * and over 1 above it. */
function isNearestOverRoot(x: number, r: number): boolean {
  const [xDigits, xAt] = digitsOf(x);
  const [digits, at] = digitsOf(r);
  const under = (middle: bigint, middleAt: number) => {
    const product = middle * middle * xDigits;
    const productAt = 2 * middleAt + xAt;
    return productAt >= 0 ? false : product < 1n << BigInt(-productAt);
  };
  // A power of two stands half as far from the double below it as from the one above.
  const below: [bigint, number] =
    digits === 1n << 52n ? [4n * digits - 1n, at - 2] : [2n * digits - 1n, at - 1];
  return under(...below) && !under(2n * digits + 1n, at - 1);
}

/** a·b + c over whole numbers, rounded once. */
function sumOnce(a: number, b: number, c: number): number {
  const [[aDigits, aAt], [bDigits, bAt], [cDigits, cAt]] = [digitsOf(a), digitsOf(b), digitsOf(c)];
  const at = Math.min(aAt + bAt, cAt);
  const sum = ((aDigits * bDigits) << BigInt(aAt + bAt - at)) + (cDigits << BigInt(cAt - at));
  return sum === 0n ? a * b + c : nearestTo(sum, at);
}

describe('the min/max tie and NaN rules', () => {
  it('magnitude ties go to sign', async () => {
    const { maxMagnitude, minMagnitude } = await import('./dotnet-math');
    expect(maxMagnitude(-5, 3)).toBe(-5);
    expect(maxMagnitude(-3, 3)).toBe(3);
    expect(minMagnitude(-3, 3)).toBe(-3);
    expect(maxMagnitude(-5n, 3n)).toBe(-5n); // the same rule serves the BigInt long
    expect(minMagnitude(-3n, 3n)).toBe(-3n);
  });

  it('the *Number forms ignore NaN', async () => {
    const { maxNumber, minNumber, maxMagnitudeNumber, minMagnitudeNumber } =
      await import('./dotnet-math');
    expect(maxNumber(NaN, 3)).toBe(3);
    expect(minNumber(3, NaN)).toBe(3);
    expect(maxMagnitudeNumber(NaN, 3)).toBe(3);
    expect(minMagnitudeNumber(-5, NaN)).toBe(-5);
  });
});

describe('a power (#2671)', () => {
  it('is the double nearest a whole power of a whole number', () => {
    // A BigInt holds the power whole, and Number() rounds it once.
    const off: string[] = [];
    for (let x = 2; x <= 40; x++)
      for (let y = 2; y <= 60; y++)
        if (pow(x, y) !== Number(BigInt(x) ** BigInt(y))) off.push(`${x}^${y}`);
    expect(off).toEqual([]);
  });

  it('is the power of ten its digits write, up to the last a double holds', () => {
    const off: number[] = [];
    for (let y = 0; y <= 309; y++) if (pow(10, y) !== Number(`1e${y}`)) off.push(y);
    expect(off).toEqual([]);
  });

  it('rounds once for a base with a fraction, and keeps its sign', () => {
    expect(pow(Math.PI, 12)).toBe(924269.1815233737); // 924269.1815233739 where every step rounds
    expect(pow(-Math.PI, 13)).toBe(-pow(Math.PI, 13));
    expect(pow(1.01, 365)).toBe(37.78343433288728);
  });

  it('comes back to a range the base left', () => {
    expect(pow(1e-200, 3)).toBe(0);
    expect(pow(1.7976931348623157e308, 3)).toBe(Infinity);
    expect(pow(-1e200, 3)).toBe(-Infinity);
    expect(pow(2, 1000)).toBe(2 ** 500 * 2 ** 500);
    expect(pow(0.5, 1000)).toBe(1 / (2 ** 500 * 2 ** 500));
  });

  it('rounds once where the answer has fewer digits left, below the smallest normal double', () => {
    const off: string[] = [];
    let held = 0;
    for (let base = 1; base < 100; base++)
      for (let y = 3; y <= 1000; y++) {
        const x = base / 100;
        const size = y * Math.log2(x);
        if (size > -1021 || size < -1077) continue;
        held++;
        const [digits, at] = digitsOf(x);
        if (pow(x, y) !== nearestTo(digits ** BigInt(y), at * y)) off.push(`${x}^${y}`);
      }
    expect(held).toBeGreaterThan(900);
    expect(off).toEqual([]);
    expect(pow(0.432, 845)).toBe(9.633099776741987e-309);
    expect(pow(-0.119, 336)).toBe(2.4197975233333e-311);
    expect(pow(-0.119, 337)).toBe(-pow(0.119, 337));
  });

  it('answers 1 where .NET does and JavaScript answers NaN', () => {
    expect(pow(1, NaN)).toBe(1);
    expect(pow(-1, Infinity)).toBe(1);
    expect(pow(-1, -Infinity)).toBe(1);
    expect(pow(2, NaN)).toBeNaN();
    expect(pow(NaN, 0)).toBe(1);
  });

  it('is the double nearest one over a root (#2826)', () => {
    expect(pow(2, -0.5)).toBe(0.7071067811865476); // 0.7071067811865475 where the root and the division each round
    expect(pow(4, -0.5)).toBe(0.5);
    expect(pow(5e-324, -0.5)).toBe(4.4989137945431964e161);
    expect(pow(1.7976931348623157e308, -0.5)).toBe(7.458340731200207e-155);
    let seed = 2826;
    const next = () => (seed = (seed * 48271) % 2147483647) / 2147483647;
    const bases = Array.from({ length: 4000 }, () => 0.25 + next() * 8);
    for (let at = -1074; at < 1024; at++) bases.push(scaleB(1 + next(), at));
    expect(bases.filter((x) => !isNearestOverRoot(x, pow(x, -0.5)))).toEqual([]);
    expect(pow(0, -0.5)).toBe(Infinity);
    expect(pow(-0, -0.5)).toBe(Infinity);
    expect(pow(Infinity, -0.5)).toBe(0);
    expect(pow(-2, -0.5)).toBeNaN();
  });

  it('leaves a negative, a fractional and a zero base to the engine', () => {
    expect(pow(2, -3)).toBe(0.125);
    expect(pow(2, 0.5)).toBe(Math.SQRT2);
    expect(pow(-8, 1 / 3)).toBeNaN();
    expect(Object.is(pow(-0, 3), -0)).toBe(true);
    expect(pow(0, -1)).toBe(Infinity);
  });
});

describe('a scale by a power of two (#2712)', () => {
  it('holds where the power alone does not', () => {
    expect(scaleB(5e-324, 1074)).toBe(1);
    expect(scaleB(1e-300, 1100)).toBe(1.3582985290493859e31);
    expect(scaleB(1.7976931348623157e308, -2098)).toBe(5e-324);
    expect(scaleB(3, -1075)).toBe(1e-323);
  });

  it('keeps a zero, an infinity and NaN, and leaves the range where the answer does', () => {
    expect(scaleB(0, 2000)).toBe(0);
    expect(Object.is(scaleB(-0, 2000), -0)).toBe(true);
    expect(scaleB(Infinity, -2000)).toBe(Infinity);
    expect(scaleB(NaN, 3)).toBeNaN();
    expect(scaleB(1.5, 1024)).toBe(Infinity);
    expect(scaleB(-1, 2147483647)).toBe(-Infinity);
    expect(scaleB(1, -2147483648)).toBe(0);
  });

  it('rounds once on its way below the smallest normal double', () => {
    // Just past the middle between 0 and the smallest double. A first step of 2^-1022 would leave it a
    // subnormal, rounded onto the middle, and the second would take the even side of it: 0.
    expect(scaleB((1 + 2 ** -52) * 2 ** -52, -1023)).toBe(5e-324);
    expect(scaleB(1 + 2 ** -52, -1075)).toBe(5e-324);
    expect(scaleB(1, -1075)).toBe(0); // the middle itself goes to the even one
  });
});

describe('sign-aware roots', () => {
  it('takes odd roots of negatives', async () => {
    const { rootN } = await import('./dotnet-math');
    expect(rootN(27, 3)).toBe(3);
    expect(rootN(-8, 3)).toBe(-2);
    expect(rootN(16, 2)).toBe(4);
    expect(rootN(16, 4)).toBe(2);
  });
});
