/**
 * What the runtime's set holds apart from the core (#2196): the code editor's family is not in the aggregator the core
 * is built from, and the lowering of a code surface registers once, under the one URL the set gives its module.
 */

import { afterEach, describe, expect, it, vi } from 'vitest';
import * as runtimeExports from './runtime-exports';
import modules from './components/modules.generated.json';

describe('the family the core does not carry', () => {
  it('has no name in the aggregator', () => {
    const owned = modules.owners.flatMap((owner) => owner.exports);
    const present = [...modules.outOfBarrel, ...owned].filter((name) => name in runtimeExports);

    expect(present).toEqual([]);
  });

  it('holds the code editor and the engine behind it', () => {
    expect(modules.outOfBarrel).toContain('CodeEditor');
    expect(modules.outOfBarrel).toContain('CodeRange');
    expect(modules.entries.CodeRange).toBe('eQuantic.UI.Code');
    expect(modules.entries.CodeEditor).toBe('CodeEditor');
    expect(modules.owners.map((owner) => owner.module)).toContain('shared/code-surface-node');
  });
});

describe('the code surface owner evaluated under a second URL', () => {
  afterEach(() => vi.resetModules());

  // The server serves the set's modules under one URL each, so a document never meets this. The registration stays strict
  // all the same: a lowering that replaced the earlier one would hide two copies of a module, and two copies are two of its
  // state, a code surface's clipboard among them. Another strategy for the kind throws, naming it.
  it('throws, and the earlier strategy stays', async () => {
    vi.resetModules();
    await import('./lowering/code-surface');
    const { strategyOf } = await import('./lowering/registry');
    const earlier = strategyOf('codeSurface');
    expect(earlier).toBeDefined();

    // A specifier held in a variable, which names the module the way a second URL does and which `tsc` reads as a string.
    const secondUrl = './lowering/code-surface?second';
    await expect(import(/* @vite-ignore */ secondUrl)).rejects.toThrow(/'codeSurface' already has a lowering/);
    expect(strategyOf('codeSurface')).toBe(earlier);
  });
});
