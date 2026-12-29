/**
 * The runtime's own source, for a spec that holds a rule wherever it is written (`dom/deferred-cleanup.spec.ts`,
 * `shared/before-write.spec.ts`). Only specs import it.
 */

import { readdirSync } from 'node:fs';
import { join } from 'node:path';

/** Every TypeScript source under `dir`, specs and declarations left out. */
export function sources(dir: string): string[] {
  return readdirSync(dir, { withFileTypes: true }).flatMap((entry) => {
    const path = join(dir, entry.name);
    if (entry.isDirectory()) return sources(path);
    return entry.name.endsWith('.ts') && !/\.(spec|d)\.ts$/.test(entry.name) ? [path] : [];
  });
}
