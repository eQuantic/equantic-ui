import { describe, expect, it } from 'vitest';
import { hasNonWhiteSpace, isWhiteSpace, trim, trimEnd, trimStart } from './white-space';

/** .NET's white space, the list `char.IsWhiteSpace` answers true for (see white-space.ts). */
const DOTNET = [
  0x09, 0x0a, 0x0b, 0x0c, 0x0d, 0x20, 0x85, 0xa0, 0x1680, 0x2000, 0x2001, 0x2002, 0x2003, 0x2004,
  0x2005, 0x2006, 0x2007, 0x2008, 0x2009, 0x200a, 0x2028, 0x2029, 0x202f, 0x205f, 0x3000,
];

describe('white space is .NET\'s', () => {
  it('classifies every code unit as the list says', () => {
    const white: number[] = [];
    for (let unit = 0; unit < 0x10000; unit++) if (isWhiteSpace(String.fromCharCode(unit))) white.push(unit);
    expect(white).toEqual(DOTNET);
  });

  it('counts NEXT LINE and not the byte order mark, where JavaScript does the opposite', () => {
    expect(isWhiteSpace('\u0085'), 'NEXT LINE').toBe(true);
    expect(isWhiteSpace('\ufeff'), 'the byte order mark').toBe(false);
    expect(isWhiteSpace('\ud835\udc00'), 'a surrogate pair is never white').toBe(false);
  });

  it('trims what it counts, and only that', () => {
    const text = '\u0085 a \ufeff';
    expect(trimStart(text)).toBe('a \ufeff');
    expect(trimEnd(text)).toBe(text);
    expect(trim(text)).toBe('a \ufeff');
    expect(trim(' \t\u3000x\u2028 ')).toBe('x');
  });

  it('reads null, empty and white as holding nothing', () => {
    expect(hasNonWhiteSpace(null)).toBe(false);
    expect(hasNonWhiteSpace(undefined)).toBe(false);
    expect(hasNonWhiteSpace('')).toBe(false);
    expect(hasNonWhiteSpace('\u0085 ')).toBe(false);
    expect(hasNonWhiteSpace('\ufeff'), 'the byte order mark is text').toBe(true);
  });

  // Checked by the runtime's own tsc, which reads this file: a predicate that took the false branch
  // for null would read the white label below as `never`, and `.length` on it would not compile.
  it('proves a string only where it answers true', () => {
    const label: string = '   ';
    if (!hasNonWhiteSpace(label)) expect(label.length, 'a white label is still a string').toBe(3);
    const name: string | null = label.length > 0 ? 'x' : null;
    if (!hasNonWhiteSpace(name)) throw new Error('a name was expected');
    const narrowed: string = name;
    expect(narrowed).toBe('x');
  });

  it('trims the characters it is handed, a char or an array of them, and nothing else', () => {
    expect(trim('xxaxx', 'x')).toBe('a');
    expect(trim('xyaxy', ['x', 'y'])).toBe('a');
    expect(trimStart('xxaxx', 'x')).toBe('axx');
    expect(trimEnd('xxaxx', 'x')).toBe('xxa');
    expect(trim(' xa x ', 'x'), 'a space is no x').toBe(' xa x ');
    expect(trim('xxxx', 'x')).toBe('');
  });

  it('trims white space where the characters are null or none, as .NET does', () => {
    expect(trim('  a  ', [])).toBe('a');
    expect(trim('  a  ', null)).toBe('a');
    expect(trimStart('\u0085a', [])).toBe('a');
    expect(trimEnd('a\u3000', null)).toBe('a');
  });

  // The one clock here is vitest's limit, and it stands far from both answers (#2545). A loop trims these runs in about
  // a millisecond, and a pattern that backtracks over a run of white space followed by something else takes minutes:
  // measured under the runtime the suite runs on, `/^\s+|\s+$/g` takes 2.7 s over 50,000 spaces before a character, and
  // 117 s over this line. A quadratic trim fails on the limit by an order of magnitude, and a loaded runner cannot make
  // the loop meet it, so the test asserts no time of its own.
  it('trims a long line of white space in linear time', { timeout: 10_000 }, () => {
    const run = ' '.repeat(400_000);
    expect(trim(run + 'x' + run + 'y' + run)).toBe('x' + run + 'y');
  });
});
