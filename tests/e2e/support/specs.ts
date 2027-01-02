import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

/**
 * Which specs a configuration runs, read from the specs themselves. A spec that needs anything but the dashboard in Chromium
 * says so on a line of its own, with the reason after it:
 *
 *   // Firefox too: <why both engines>            read in Firefox as well
 *   // WebKit too: <why it says more>             read in WebKit as well
 *   // On the hydration site: <what it reads>     its pages are tests/HydrationSite's (playwright.space.config.ts)
 *   // On a server of its own: <why>              starts one, and nothing runs beside it (playwright.hot.config.ts)
 *
 * A list of names in a configuration is one line that every change with such a spec edits, and a name in one list and not in the
 * other is a spec that runs twice, or never.
 */
export type Mark = 'Firefox too' | 'WebKit too' | 'On the hydration site' | 'On a server of its own';

export function specsSaying(...marks: Mark[]): string[] {
  const folder = join(__dirname, '../tests');
  const said = new RegExp(`^// (?:${marks.join('|')}): \\S`, 'm');
  return readdirSync(folder)
    .filter((name) => name.endsWith('.spec.ts') && said.test(readFileSync(join(folder, name), 'utf8')))
    .map((name) => `**/${name}`);
}
