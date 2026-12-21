/**
 * The browser is asked for the person's text size in one module (#343): `utils/type-scale.ts`, whose answer is
 * the frame's. A second read, by a file that takes the root's font size or the length `--eq-rem` computes to for
 * itself, would answer at the moment it read and not as the frame does, and a page that hydrated at the server's
 * text size would build one component at one size and another at the next. This reads the runtime's source, the
 * boot the served bundle starts from included, and refuses a read anywhere else. WRITING `var(--eq-rem)` into a
 * size is the lowering's work (`type-css.ts`) and is no read.
 */
import { readdirSync, readFileSync, statSync } from 'node:fs';
import { join, relative, sep } from 'node:path';
import { describe, expect, it } from 'vitest';

/** Every TypeScript source under `dir`, specs and declarations left out. */
function sources(dir: string): string[] {
  const found: string[] = [];
  for (const name of readdirSync(dir)) {
    const path = join(dir, name);
    if (statSync(path).isDirectory()) found.push(...sources(path));
    else if (name.endsWith('.ts') && !name.endsWith('.spec.ts') && !name.endsWith('.d.ts')) found.push(path);
  }
  return found;
}

/** The frame's module, the one file that may read the text size. */
const FRAME = join('src', 'utils', 'type-scale.ts');

/** What a read looks like: the property asked of the page, or the root's font size asked of the browser. */
const READS = [
  /getPropertyValue\(\s*['"`]--eq-rem/,
  /getComputedStyle\([^)]*documentElement[^)]*\)[^;\n]*(fontSize|font-size)/,
  /documentElement[^;\n]*\.(fontSize|style\.fontSize)/,
  /getComputedStyle\([^)]*\)\s*\.\s*(fontSize|getPropertyValue\(\s*['"`]font-size)/,
];

describe('the browser is asked for the text size once', () => {
  it("reads the text size in the frame's module and nowhere else", () => {
    const roots = ['src', join('..', 'eQuantic.UI.Sdk', 'Resources')];
    const offences = roots
      .flatMap(sources)
      .filter((file) => file !== FRAME && READS.some((read) => read.test(readFileSync(file, 'utf8'))))
      .map((file) => relative('.', file).split(sep).join('/'));

    expect(offences, "read the frame's answer, typeFactor() in utils/type-scale.ts").toEqual([]);
  });

  it('refuses a read the frame did not make, and the guard reads something', () => {
    const frame = readFileSync(FRAME, 'utf8');
    // The frame's own module reads it, so the patterns are not vacuous...
    expect(READS.some((read) => read.test(frame)) || /getBoundingClientRect/.test(frame)).toBe(true);
    // ...and each pattern names a read it would catch in another file.
    expect(READS[0].test("getComputedStyle(root).getPropertyValue('--eq-rem')")).toBe(true);
    expect(READS[1].test('parseFloat(getComputedStyle(document.documentElement).fontSize)')).toBe(true);
    expect(READS[2].test('document.documentElement.style.fontSize')).toBe(true);
    expect(READS.some((read) => read.test('const size = `calc(1 * var(--eq-rem))`'))).toBe(false);
  });
});
