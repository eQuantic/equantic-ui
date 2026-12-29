/// <reference types="vite/client" />
import { afterEach, describe, expect, it } from 'vitest';
import { resetServiceProvider } from './core/service-provider';
import modules from './shared/components/modules.generated.json';
import { CAPABILITIES } from './standalone-modules';
import { provideService, resolveService } from './utils/services';

/**
 * What a browser can do is a list of modules (#2340), each a page's to import where it asks for the interface. The boot
 * registered all of them once, so every page downloaded the camera, the passkeys and the server's stream of events.
 */
const files = import.meta.glob<Record<string, new () => object>>('./shared/devices/*.ts');

const capabilities = Object.entries(CAPABILITIES).map(([name, [module, realization]]) => ({ name, module, realization }));

afterEach(() => resetServiceProvider());

describe("a browser's capabilities", () => {
  it.each(capabilities)('$name is answered by $realization, built by the page that asks for it', async ({ name, module, realization }) => {
    const load = files[`./${module}.ts`];
    expect(load, `${module} is a module of the runtime`).toBeDefined();
    const Realization = (await load())[realization];
    expect(Realization, `${module} exports ${realization}`).toBeTypeOf('function');

    // Nothing has answered it yet: what a page writes is what registers it.
    expect(resolveService(name)).toBeNull();
    const first = resolveService(provideService(name, () => new Realization(), 'singleton'));
    expect(first).toBeInstanceOf(Realization);

    // A second page of the same visit asks again, and is handed the one that is there.
    expect(resolveService(provideService(name, () => new Realization(), 'singleton'))).toBe(first);
  });

  it('is written into the list the set is built from', () => {
    expect(modules.capabilities).toEqual(Object.fromEntries(capabilities.map(({ name, realization }) => [name, realization])));
    for (const { module, realization } of capabilities)
      expect(modules.standalone).toContainEqual(expect.objectContaining({ module, entry: realization }));
  });
});
