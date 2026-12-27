/**
 * What a type style is written as in CSS (#343), the runtime's twin of the server's `TypeCss`: the same text for each
 * form, held by the literals `TypeCssTests` holds the C# to, so the server's role class and the browser's override are one
 * string and hydration finds no divergence.
 */
import { describe, expect, it } from 'vitest';
import { clipMargin, fontSize, letterSpacing, lineHeight } from './type-css';
import { TypeScaling, TypeStop, TypeStyle } from './value-types';

const f = Math.fround;
const appleFactors = [14, 15, 16, 17, 19, 21, 23, 28, 33, 40, 47, 53].map((size) => f(size / 17));
const appleSizes = [14, 15, 16, 17, 19, 21, 23, 28, 33, 40, 47, 53];
const appleLines = [19, 20, 21, 22, 24, 26, 29, 34, 40, 48, 56, 62];

const forms: [string, TypeStyle, string, string, string][] = [
  ["the platform's curve", TypeStyle.ofSize(17, 'regular', f(0.34), TypeScaling.platform),
    "calc(1.0625 * var(--eq-rem))",
    "1.235295",
    "0.02em"],
  ["a growth with a ceiling", new TypeStyle(34, 40, 'extraBold', f(-0.4), TypeScaling.linear(0.3, 1.15)),
    "clamp(28.9px, calc(23.8px + 0.6375 * var(--eq-rem)), 39.1px)",
    "1.176471",
    "-0.4px"],
  ["a growth with no ceiling", new TypeStyle(17, 24, 'regular', 0, TypeScaling.linear(0.8)),
    "max(10.2px, calc(3.4px + 0.85 * var(--eq-rem)))",
    "1.411765",
    "0"],
  ["a growth of one", new TypeStyle(15, 20, 'regular', 0, TypeScaling.linear(1, 2)),
    "clamp(7.5px, calc(0.9375 * var(--eq-rem)), 30px)",
    "1.333334",
    "0"],
  ["no growth", new TypeStyle(12, 16, 'regular', f(0.2), TypeScaling.fixed),
    "12px",
    "16px",
    "0.2px"],
  ["Apple's Body by stops", new TypeStyle(17, 22, 'regular', 0, TypeScaling.stops(...appleFactors.map((factor, i) => new TypeStop(factor, appleSizes[i], appleLines[i])))),
    "calc(14px + clamp(0px, calc((var(--eq-rem) - 13.17647px) * 1.0625), 39px))",
    "calc(19px + clamp(0px, calc((var(--eq-rem) - 13.17647px) * 1.0625), 7px) + clamp(0px, calc((var(--eq-rem) - 19.76471px) * 1.59375), 3px) + clamp(0px, calc((var(--eq-rem) - 21.64706px) * 1.0625), 5px) + clamp(0px, calc((var(--eq-rem) - 26.35294px) * 1.275), 6px) + clamp(0px, calc((var(--eq-rem) - 31.05882px) * 1.214286), 16px) + clamp(0px, calc((var(--eq-rem) - 44.23529px) * 1.0625), 6px))",
    "0"],
  ["a fluid heading", TypeStyle.ofSize(40, 'bold', 0, TypeScaling.platform).withFluidSize(34, f(4.2), 54),
    "clamp(calc(2.125 * var(--eq-rem)), 4.2vw, calc(3.375 * var(--eq-rem)))",
    "1.25",
    "0em"],
];

describe('a type style as CSS', () => {
  it.each(forms)('writes %s as the server writes it', (_form, style, size, line, tracking) => {
    expect(fontSize(style)).toBe(size);
    expect(lineHeight(style)).toBe(line);
    expect(letterSpacing(style)).toBe(tracking);
  });

  // How far past its box a text cut at its last line draws (#3139), by the line's ratio to the size.
  it.each([
    [40, 38, '0em'], [40, 40, '0.025em'], [56, 59.4, '0.0554em'], [34, 40, '0.1132em'], [15, 20, '0.15em'], [0, 20, '0em'],
  ])('lets a line of %d on %d draw past its box as the server does', (size, line, margin) => {
    expect(clipMargin(new TypeStyle(size, f(line), 'regular'))).toBe(margin);
  });

  it('lets a table of stops draw past its box by its tightest line', () => {
    expect(clipMargin(forms[5][1])).toBe('0.1099em');
  });
});
