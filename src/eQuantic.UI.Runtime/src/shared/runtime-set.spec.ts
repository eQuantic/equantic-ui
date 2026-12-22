/**
 * What the runtime's set holds apart from the core (#2196): the library is not in the aggregator the core is built from, each
 * twin is a module a page imports from the entry the manifest names, and the lowering of a code surface registers once, under
 * the one URL the set gives its module.
 */

import { afterEach, describe, expect, it, vi } from 'vitest';
import * as runtimeExports from './runtime-exports';
import * as indexExports from '../index';
import modules from './components/modules.generated.json';

describe('the library the core does not carry', () => {
  // The twins that are a type and no value (an interface's) have no module to hold. A few of them are exported by the
  // aggregator as the values their interface defaults are, which is the core's own.
  const twins = Object.keys(modules.entries).filter((name) => !modules.typeOnly.includes(name));

  // The one exception is named by the library's own file: a base class that reads its derived classes from the aggregator.
  it('has no twin in the aggregator, but the ones a base class reads, and none in the entry the runtime is served from', () => {
    const owned = modules.owners.flatMap((owner) => owner.exports);
    const held = [...twins, ...owned];

    expect(held.filter((name) => name in runtimeExports)).toEqual([...modules.aggregated].sort());
    expect(held.filter((name) => name in indexExports)).toEqual([...modules.aggregated].sort());
  });

  it('holds the code editor and the engine behind it', () => {
    expect(modules.entries.CodeRange).toBe('eQuantic.UI.Code');
    expect(modules.entries.CodeEditor).toBe('CodeEditor');
    expect(modules.owners.map((owner) => owner.module)).toContain('shared/code-surface-node');
  });

  it('holds the hand-written modules that are an entry of their own, none of them in the aggregator or the entry', () => {
    expect(modules.standalone.map((module) => module.module)).toContain('utils/regex');
    const exported = modules.standalone.flatMap((module) => module.exports);
    expect(exported).toContain('Regex');
    expect(exported.filter((name) => name in runtimeExports || name in indexExports)).toEqual([]);
  });

  it('holds the sheet engine, the markdown renderer and the nodes whose lowering is deferred', () => {
    expect(modules.entries.SheetController).toBe('eQuantic.UI.Sheet');
    expect(modules.entries.Markdown).toBe('Markdown');
    const owners = modules.owners.map((owner) => owner.module);
    expect(owners).toContain('shared/sheet-surface-node');
    expect(owners).toContain('shared/table-nodes');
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
