/**
 * Whoever writes a tree on the page says so first (`aboutToWrite`), or a Hero that write takes away flies from no box
 * (#1561). The end of a pass says it for the renderer, which writes what a pass produced, and an animated builder's
 * frame says it for itself. A tree apart from the page holds no Hero that flies, and says nothing.
 *
 * Which modules those are is read from the runtime's own source, so a third one that writes the page is met here.
 */

import { readFileSync } from 'node:fs';
import { basename } from 'node:path';
import { describe, expect, it } from 'vitest';
import { sources } from '../utils/test-sources';

/** A call that writes a virtual tree: on the shared reconciler, or on what a module calls it. */
const WRITES = /(?:getReconciler\(\)|\breconciler)\s*\.\s*(?:reconcile|createDomElement)\(/;

describe('what writes the page', () => {
  it('is the renderer, an animated builder’s frame and a tree apart, and nothing else', () => {
    const writers = sources('src').filter((file) => WRITES.test(readFileSync(file, 'utf8')));
    expect(writers.map((file) => basename(file)).sort()).toEqual([
      'animated-builders.ts',
      'renderer.ts',
      'tree-apart.ts',
    ]);
  });

  it('is told of before an animated builder’s frame is written', () => {
    const text = readFileSync('src/shared/animated-builders.ts', 'utf8');
    const told = text.indexOf('aboutToWrite();');
    expect(told).toBeGreaterThan(0);
    expect(told).toBeLessThan(text.search(WRITES));
  });
});
