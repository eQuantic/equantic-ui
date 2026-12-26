import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

/**
 * A page that applies its mode as it mounts (#2613), an app that keeps the choice in a store of its own: whatever way
 * the page reached the document, what shows the mode says the one it is drawn in. The boot named the page current only
 * after the mount, so the change was told to the page that was leaving, or to none. Driven through the real boot, with a
 * FRESH graph of modules every time, since the boot latches and the mode is a module's.
 */
const nextFrame = () => new Promise((resolve) => setTimeout(resolve, 50));
const root = document.documentElement;
const app = () => document.getElementById('app')!;

/** The pages, built from the graph the boot reads. */
async function pages() {
  await import('@equantic/runtime');
  const { StatefulComponent } = await import('./core/component');
  const { Text } = await import('./shared/vocabulary');
  const { WebThemeController } = await import('./shared/devices/theme-controller');
  type Built = import('./shared/nodes').VisualNodeValue;

  class ShowsTheMode extends StatefulComponent {
    static $typeId = 'App.ShowsTheMode';
    build(context: { appMode: string }): Built {
      return new Text(`drawn ${context.appMode}`, 'label') as unknown as Built;
    }
  }

  class AppliesDark extends ShowsTheMode {
    static override $typeId = 'App.AppliesDark';
    override onMount(): void {
      new WebThemeController().apply('dark');
    }
  }

  /** Counts each time it was taken down. */
  class Leaves extends ShowsTheMode {
    static override $typeId = 'App.Leaves';
    static left = 0;
    override onUnmount(): void {
      Leaves.left++;
    }
  }

  class FailsToMount extends ShowsTheMode {
    static override $typeId = 'App.FailsToMount';
    override onMount(): void {
      throw new Error('the store was closed');
    }
  }

  return { ShowsTheMode, AppliesDark, Leaves, FailsToMount };
}

beforeEach(() => {
  vi.resetModules();
  vi.spyOn(console, 'log').mockImplementation(() => {});
  root.style.colorScheme = 'light dark';
  root.removeAttribute('data-theme');
  history.replaceState(null, '', '/');
});

afterEach(() => {
  delete (window as { __EQ_CONFIG?: unknown }).__EQ_CONFIG;
  document.cookie = 'eq-theme=; path=/; max-age=0';
  document.body.innerHTML = '';
  root.style.colorScheme = '';
  root.removeAttribute('data-theme');
  for (const page of ['ShowsTheMode', 'AppliesDark', 'Leaves', 'FailsToMount'])
    vi.doUnmock(`/_equantic/${page}.js`);
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

async function boot(page: 'ShowsTheMode' | 'AppliesDark' | 'Leaves', served: boolean) {
  const built = await pages();
  const { ShowsTheMode, AppliesDark, Leaves, FailsToMount } = built;
  vi.doMock('/_equantic/ShowsTheMode.js', () => ({ ShowsTheMode }));
  vi.doMock('/_equantic/AppliesDark.js', () => ({ AppliesDark }));
  vi.doMock('/_equantic/Leaves.js', () => ({ Leaves }));
  vi.doMock('/_equantic/FailsToMount.js', () => ({ FailsToMount }));
  document.body.innerHTML = '<div id="app"></div>';
  if (served) {
    // What the server wrote: the same tree, built light, with nothing mounted.
    const server = document.createElement('div');
    new ShowsTheMode().mount(server);
    document.body.innerHTML = `<div id="app" data-ssr="true">${server.innerHTML}</div>`;
  }
  window.__EQ_CONFIG = {
    page,
    routes: [
      { pattern: '/', page: 'ShowsTheMode' },
      { pattern: '/dark', page: 'AppliesDark' },
      { pattern: '/leaves', page: 'Leaves' },
      { pattern: '/fails', page: 'FailsToMount' },
    ],
  } as unknown as typeof window.__EQ_CONFIG;
  window.__EQ_DEV__ = false;
  await (await import('../../eQuantic.UI.Sdk/Resources/boot')).boot();
  return built;
}

/** Follows a link of the app to `path`. */
async function follow(path: string): Promise<void> {
  vi.stubGlobal(
    'fetch',
    vi.fn(async () => new Response('{}', { headers: { 'content-type': 'application/json' } })),
  );
  await (
    window as unknown as { __eqRouter: { navigate(href: string): Promise<boolean> } }
  ).__eqRouter.navigate(path);
  await nextFrame();
}

describe('a mode a page applies as it mounts', () => {
  it('is shown by the page the server drew light, once it hydrates', async () => {
    history.replaceState(null, '', '/dark');
    await boot('AppliesDark', true);
    const served = app().firstElementChild;
    await nextFrame();

    expect(app().textContent).toBe('drawn dark');
    expect(app().firstElementChild, 'the markup was adopted').toBe(served);
  });

  it('is shown by a page the browser draws itself', async () => {
    history.replaceState(null, '', '/dark');
    await boot('AppliesDark', false);
    await nextFrame();

    expect(app().textContent).toBe('drawn dark');
  });

  it('is shown by a page a navigation brings in', async () => {
    await boot('ShowsTheMode', false);
    expect(app().textContent).toBe('drawn light');

    await follow('/dark');

    expect(app().textContent).toBe('drawn dark');
  });
});

describe('a page that fails to mount', () => {
  /** The page a navigation brings in is the document's before it mounts, so nothing but the boot holds the one leaving. */
  it('still has the page it replaces taken down', async () => {
    vi.spyOn(console, 'error').mockImplementation(() => {});
    history.replaceState(null, '', '/leaves');
    const { Leaves } = await boot('Leaves', false);
    expect(app().textContent).toBe('drawn light');

    await follow('/fails');

    expect(app().querySelector('.eq-status-page'), 'the boot says the page failed').not.toBeNull();
    expect(Leaves.left).toBe(1);
  });
});
