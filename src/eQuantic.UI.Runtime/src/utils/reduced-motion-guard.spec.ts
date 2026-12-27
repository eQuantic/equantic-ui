/**
 * The browser is asked for less motion in one module (#499): `utils/reduced-motion.ts`, whose answer is the
 * frame's. Five reads in three files asked it each on their own, as it was at the moment they read it, so
 * an animated builder hydrating under the setting built otherwise than the server had, and a component could
 * not ask at all. This reads the runtime's source, the boot the served bundle starts from included, and
 * refuses the media query in any other file.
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

/** The frame's module, the one file that may name the query. */
const FRAME = join('src', 'utils', 'reduced-motion.ts');

describe('the browser is asked for less motion once', () => {
  it('names the media query in the frame module and nowhere else', () => {
    const roots = ['src', join('..', 'eQuantic.UI.Sdk', 'Resources')];
    const offences = roots
      .flatMap(sources)
      .filter((file) => file !== FRAME && /prefers-reduced-motion/.test(readFileSync(file, 'utf8')))
      .map((file) => relative('.', file).split(sep).join('/'));

    expect(offences, 'read the frame\'s answer, reducedMotion() in utils/reduced-motion.ts').toEqual([]);
    // The guard reads something: the frame's own module is among the sources, and it names the query.
    expect(/prefers-reduced-motion/.test(readFileSync(FRAME, 'utf8'))).toBe(true);
  });
});
