/**
 * The browser is asked which scheme its system is in by one module (#2613): `utils/app-mode.ts`, whose answer a
 * component reads as `context.appMode`. Asked by whoever wanted it, the answer was the one of the moment, and what
 * showed it stayed behind when the system changed. This reads the runtime's source, the boot the served bundle starts
 * from included, and refuses the media query in any other file. A stylesheet's `@media` rule asks nothing of a script,
 * so a line that writes one is not an offence.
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
const FRAME = join('src', 'utils', 'app-mode.ts');

const asks = (file: string) =>
  readFileSync(file, 'utf8')
    .split('\n')
    .some((line) => /prefers-color-scheme/.test(line) && !/@media/.test(line));

describe('the browser is asked for its scheme once', () => {
  it('names the media query in the frame module and nowhere else', () => {
    const offences = ['src', join('..', 'eQuantic.UI.Sdk', 'Resources')]
      .flatMap(sources)
      .filter((file) => file !== FRAME && asks(file))
      .map((file) => relative('.', file).split(sep).join('/'));

    expect(offences, "read the frame's answer, appMode() in utils/app-mode.ts").toEqual([]);
    // The guard reads something: the frame's own module is among the sources, and it names the query.
    expect(asks(FRAME)).toBe(true);
  });
});
