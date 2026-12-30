import { existsSync, readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { NODE_KINDS } from './node-kinds.generated';
import './lowering';
import { STRATEGIES } from './lowering/strategies';
import { isDeferred, strategyOf } from './lowering/registry';

/**
 * The suite that enumerates: the table's compile-time door (`satisfies` over `NodeKind`, so `tsc` names a kind with
 * no entry) cannot see an entry written past the types, and a union is erased at run time, so the generator also
 * writes the list of kinds (`NODE_KINDS`) for this suite to walk.
 *
 * A kind is lowered by the core, or its entry is `deferredTo(owner)`: the lowering of a node only some pages show
 * rides the module of the node's class, which registers it when it loads. What holds that together is here: each owner
 * registers its kind, no module of the core imports a deferred lowering, each of those has its owner for its only
 * importer, and a deferred kind lowered before its owner ran fails loudly instead of drawing nothing.
 */

/** Every owner module the table names, as the suite loads it: alone, in a module graph of its own. */
const OWNERS: Record<string, () => Promise<unknown>> = {
  'shared/animated-builder-node': () => import('./animated-builder-node'),
  'shared/camera-preview-node': () => import('./camera-preview-node'),
  'shared/canvas-node': () => import('./canvas-node'),
  'shared/code-surface-node': () => import('./code-surface-node'),
  'shared/custom-layout-nodes': () => import('./custom-layout-nodes'),
  'shared/focus-nodes': () => import('./focus-nodes'),
  'shared/hero-node': () => import('./hero-node'),
  'shared/layout-builder-node': () => import('./layout-builder-node'),
  'shared/listener-node': () => import('./listener-node'),
  'shared/measured-node': () => import('./measured-node'),
  'shared/overlay-nodes': () => import('./overlay-nodes'),
  'shared/raw-gesture-detector-node': () => import('./raw-gesture-detector-node'),
  'shared/sheet-surface-node': () => import('./sheet-surface-node'),
  'shared/sortable-nodes': () => import('./sortable-nodes'),
  'shared/table-nodes': () => import('./table-nodes'),
  'shared/web-frame-node': () => import('./web-frame-node'),
  'shared/zone-nodes': () => import('./zone-nodes'),
};

const table = STRATEGIES as Record<string, Parameters<typeof isDeferred>[0]>;
const deferred = NODE_KINDS.flatMap((kind) => {
  const entry = table[kind];
  return entry !== undefined && isDeferred(entry) ? [{ kind, owner: entry.owner }] : [];
});

describe('every node kind the vocabulary declares has a lowering', () => {
  it('the list is the vocabulary, and has no kind twice', () => {
    expect(NODE_KINDS.length).toBeGreaterThan(60);
    expect(new Set(NODE_KINDS).size).toBe(NODE_KINDS.length);
  });

  it.each([...NODE_KINDS])('%s has an entry in the table', (kind) => {
    expect(table[kind], `the table has no entry for the node kind '${kind}'`).toBeDefined();
  });

  it('answers nothing for a string that is no kind', () => {
    expect(strategyOf('holograph')).toBeUndefined();
  });

  it('defers the kinds only some pages show, to owners the suite knows', () => {
    expect(deferred.length).toBeGreaterThan(10);
    for (const { kind, owner } of deferred) expect(Object.keys(OWNERS), `${kind}'s owner`).toContain(owner);
  });
});

describe('a deferred kind is registered by importing its owner alone', () => {
  afterEach(() => vi.resetModules());

  it.each(deferred.map(({ kind, owner }) => [kind, owner]))('%s, by %s', async (kind, owner) => {
    vi.resetModules();
    await OWNERS[owner]();
    const { strategyOf: freshStrategyOf } = await import('./lowering/registry');

    expect(freshStrategyOf(kind), `importing ${owner} did not register the node kind '${kind}'`).toBeDefined();
  });
});

describe('a deferred kind lowered before its owner has loaded', () => {
  afterEach(() => {
    vi.doUnmock('./code-surface-node');
    vi.resetModules();
  });

  it("throws, naming the kind and the module that registers it, and draws nothing in its place", async () => {
    vi.resetModules();
    // The owner never ran: its module is an empty one, which is what a page whose code builds no code surface has.
    vi.doMock('./code-surface-node', () => ({}));
    await import('./runtime-exports'); // registers the element engine, as a page's boot does
    const { lowerVisualNode } = await import('./lowering');
    const { Text } = await import('./vocabulary');
    const { ColorToken } = await import('./value-types');
    const context = { textPrimary: new ColorToken({ r: 0, g: 0, b: 0, a: 255 }, { r: 255, g: 255, b: 255, a: 255 }) };
    // A plain object of the node's shape: its class is the module that never ran.
    const surface = { nodeKind: 'codeSurface', child: new Text('x'), options: null, notes: [] } as unknown as Parameters<typeof lowerVisualNode>[0];

    expect(() => lowerVisualNode(surface, context)).toThrow(/'codeSurface'.*shared\/code-surface-node/);
  });
});

describe('a deferred registration', () => {
  it('accepts the same strategy twice and refuses another for the kind', async () => {
    vi.resetModules();
    const { registerLowering } = await import('./lowering/registry');
    const first = { lower: () => null };
    const another = { lower: () => null };

    registerLowering('canvas', first);
    expect(() => registerLowering('canvas', first)).not.toThrow();
    expect(() => registerLowering('canvas', another)).toThrow(/'canvas' already has a lowering/);
    vi.resetModules();
  });
});

// ---- the import graph --------------------------------------------------------------------------------------------
//
// The modules' own text is the only thing that says which imports a bundler follows, so it is read the way the
// specs here read a fixture: from the package root, vitest's cwd.

const SRC = 'src';

/** The modules under a folder, each named with forward slashes as `importsOf` names them: on Windows `join` writes
 * backslashes, and every comparison below would then match nothing and pass having checked nothing. */
function sources(directory: string): string[] {
  return readdirSync(join(SRC, directory)).flatMap((name) => {
    const path = join(directory, name).replace(/\\/g, '/');
    if (statSync(join(SRC, path)).isDirectory()) return name === '__fixtures__' ? [] : sources(path);
    return name.endsWith('.ts') && !name.endsWith('.spec.ts') && !name.endsWith('.type-test.ts') ? [path] : [];
  });
}

/** What `importsOf` answered for each module: the owners' test asks for every module's imports once per lowering, and
 * reading the tree again each time took it past vitest's 5 seconds on a busy machine. */
const read = new Map<string, readonly string[]>();

/** The modules a module imports at run time: a type-only import is erased, and `import x from './x'` and `import './x'` both load it. */
function importsOf(path: string): readonly string[] {
  let found = read.get(path);
  if (!found) read.set(path, (found = readImports(path)));
  return found;
}

function readImports(path: string): string[] {
  const text = readFileSync(join(SRC, path), 'utf8').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '');
  const found: string[] = [];
  const statement = /^(?:import|export)\s+(type\s+)?(?:([^'";]*?)\s+from\s+)?'(\.[^']*)'/gm;
  for (const match of text.matchAll(statement)) {
    const [, typeOnly, specifiers, target] = match;
    if (typeOnly) continue;
    if (specifiers && /^\{[^}]*\}$/.test(specifiers.trim()) && specifiers.replace(/[{}]/g, '').split(',').every((part) => !part.trim() || part.trim().startsWith('type '))) continue;
    const base = join(path, '..', target).replace(/\\/g, '/');
    const resolved = [`${base}.ts`, `${base}/index.ts`].find((candidate) => existsSync(join(SRC, candidate)));
    if (resolved) found.push(resolved);
  }
  return found;
}

const ALL = sources('.');
const OWNER_FILES = new Set(Object.keys(OWNERS).map((owner) => `${owner}.ts`));
const LOWERING = sources('shared/lowering');

/** The lowering modules that register a kind: the deferred ones, by what they do and not by what they are called. */
const registrars = LOWERING.filter((path) => /\bregisterLowering\(/.test(readFileSync(join(SRC, path), 'utf8')) && path !== 'shared/lowering/registry.ts');
const registeredBy = (path: string): string[] =>
  [...readFileSync(join(SRC, path), 'utf8').matchAll(/\bregisterLowering\('(\w+)'/g)].map((match) => match[1]);

describe('the core lowering reaches no deferred lowering', () => {
  /** Everything the walk loads, not entering an owner module: the owner is where a deferred lowering is allowed in. */
  function reachedFromTheCore(): Set<string> {
    const seen = new Set<string>();
    const pending = ['shared/lowering/index.ts'];
    while (pending.length > 0) {
      const path = pending.pop()!;
      if (seen.has(path)) continue;
      seen.add(path);
      if (OWNER_FILES.has(path)) continue;
      pending.push(...importsOf(path));
    }
    return seen;
  }

  it('finds the deferred lowerings, by the kinds they register', () => {
    expect(registrars.length).toBe(17);
    expect(registrars.flatMap(registeredBy).sort()).toEqual(deferred.map(({ kind }) => kind).sort());
  });

  it('holds no module of one in what lowering/index.ts loads', () => {
    const core = reachedFromTheCore();
    // Not vacuous: the walk the core loads is in it, so a path read another way cannot make this pass.
    expect(core.has('shared/lowering/walk.ts'), 'lowering/index.ts reaches the walk').toBe(true);
    // An owner module is the door a deferred lowering comes in by: the core reaching one, by a value import a type
    // import was meant to be, would load that lowering with the core while the check below still passed.
    for (const owner of OWNER_FILES) expect(core.has(owner), `${owner} is reached from lowering/index.ts`).toBe(false);
    for (const path of registrars) expect(core.has(path), `${path} is reached from lowering/index.ts without crossing its owner`).toBe(false);
  });

  it('gives each one exactly its owner for importer, and the owner registers what the table says', () => {
    // Each file is read once, not once for each registrar.
    const imports = new Map(ALL.map((path) => [path, importsOf(path)]));
    for (const path of registrars) {
      const importers = ALL.filter((candidate) => imports.get(candidate)!.includes(path));
      const kinds = registeredBy(path);
      const owners = new Set(kinds.map((kind) => `${deferred.find((entry) => entry.kind === kind)?.owner}.ts`));
      expect(owners.size, `${path} registers kinds of different owners: ${kinds.join(', ')}`).toBe(1);
      expect(importers, `${path} is imported by something other than its owner`).toEqual([...owners]);
    }
  });
});

describe('the lowering folder has no import cycle', () => {
  // A cycle between family modules once left a strategy's `settle` undefined under vitest, in silence: a module
  // evaluated while its importer was half done reads an import that is not there yet.
  it('finds no way back to a module from what it imports', () => {
    const inFolder = new Set(LOWERING);
    const edges = new Map(LOWERING.map((path) => [path, importsOf(path).filter((target) => inFolder.has(target))]));
    // Not vacuous: the families import the walk and the shared styles, so a graph with no edge was read wrong.
    expect([...edges.values()].flat().length, 'the lowering folder has edges to walk').toBeGreaterThan(0);
    const finished = new Set<string>();

    function walkFrom(path: string, trail: string[]): void {
      if (trail.includes(path)) {
        throw new Error(`The lowering folder has an import cycle: ${[...trail.slice(trail.indexOf(path)), path].join(' -> ')}`);
      }
      if (finished.has(path)) return;
      for (const target of edges.get(path) ?? []) walkFrom(target, [...trail, path]);
      finished.add(path);
    }

    expect(LOWERING.length).toBeGreaterThan(20);
    expect(() => LOWERING.forEach((path) => walkFrom(path, []))).not.toThrow();
  });
});
