import { afterEach, describe, expect, it, vi } from 'vitest';
import { RenderManager } from '../dom/renderer';
import { settleAfterWrite } from './settle-after-write';
import type { Surface, SurfaceName } from './surfaces';

/**
 * A surface's after-write half is run by the page and named by nothing of the page (#2341): its module registers it when
 * it loads. What a surface then does is its own spec's; here is that each one registers, by the module that owns its node
 * and by no other, and that the page asks the ones it loaded.
 */

/** Each surface, and the module a page loads when its code builds the node that has it. */
const BROUGHT_BY: Record<SurfaceName, () => Promise<unknown>> = {
  camera: () => import('./camera-preview-node'),
  frame: () => import('./web-frame-node'),
  measured: () => import('./measured-node'),
  table: () => import('./table-nodes'),
  canvas: () => import('./canvas-node'),
  layoutBuilder: () => import('./layout-builder-node'),
  customLayout: () => import('./custom-layout-nodes'),
  surfaceRoom: () => import('./code-surface-node'),
};

const names = Object.keys(BROUGHT_BY) as SurfaceName[];

/** A fresh registry with what `load` registers in it, and which of the surfaces that is. */
async function registeredBy(load: () => Promise<unknown>): Promise<SurfaceName[]> {
  vi.resetModules();
  await load();
  const { registerSurface } = await import('./surfaces');
  // A name that is taken refuses another surface, so asking is trying.
  return names.filter((name) => {
    try {
      registerSurface(name, { settle: () => {} });
      return false;
    } catch {
      return true;
    }
  });
}

describe('a surface is registered by the module of its node', () => {
  afterEach(() => vi.resetModules());

  it.each(names)('%s', async (name) => {
    expect(await registeredBy(BROUGHT_BY[name])).toContain(name);
  });

  it('and by nothing the core loads: a page that draws none of them downloads none', async () => {
    expect(await registeredBy(() => import('./runtime-exports'))).toEqual([]);
  });
});

describe('the page settles and releases the surfaces it loaded', () => {
  afterEach(() => vi.resetModules());

  async function pageWith(loaded: readonly SurfaceName[]) {
    vi.resetModules();
    const calls: string[] = [];
    const { registerSurface } = await import('./surfaces');
    const surface = (name: SurfaceName): Surface => ({
      settle: () => calls.push(`settle ${name}`),
      release: () => calls.push(`release ${name}`),
    });
    for (const name of loaded) registerSurface(name, surface(name));
    return calls;
  }

  it('settles each after a render and after a frame, in one order whatever order they loaded in', async () => {
    const calls = await pageWith([...names].reverse());
    const { settleAfterWrite: settle } = await import('./settle-after-write');

    settle('render');
    expect(calls).toEqual(names.map((name) => `settle ${name}`));
    calls.length = 0;
    settle('frame');
    expect(calls).toEqual(names.map((name) => `settle ${name}`));
  });

  it('lets each go of what an unmount took away, which no pass follows', async () => {
    const calls = await pageWith(['table', 'canvas']);
    const { RenderManager: Manager } = await import('../dom/renderer');
    const manager = new Manager();
    manager.mount({ tag: 'div', attributes: {}, events: {}, children: [] }, document.createElement('div'));

    manager.unmount();
    expect(calls).toEqual(['release table', 'release canvas']);
  });

  it('asks nothing of a page that loaded none', () => {
    expect(() => settleAfterWrite('render')).not.toThrow();
    const manager = new RenderManager();
    manager.mount({ tag: 'div', attributes: {}, events: {}, children: [] }, document.createElement('div'));
    expect(() => manager.unmount()).not.toThrow();
  });

  it('refuses a second surface under a name, and takes the same one twice', async () => {
    vi.resetModules();
    const { registerSurface } = await import('./surfaces');
    const table: Surface = { settle: () => {} };

    registerSurface('table', table);
    expect(() => registerSurface('table', table)).not.toThrow();
    expect(() => registerSurface('table', { settle: () => {} })).toThrow(/'table' is already registered/);
  });
});
