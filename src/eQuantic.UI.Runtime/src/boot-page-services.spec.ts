import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

/**
 * A page is built by the container (#2070). Its constructor takes what its author wrote, and the way the app's
 * registrations fill it is the static eqc writes beside it, `$fromServices`. Driven through the real boot, with a FRESH
 * graph of modules every time, since the boot latches: a first load and a navigation each built the page with no
 * argument, so a page that takes a value by its interface threw on the first member it read.
 */
const app = () => document.getElementById('app')!;

async function pages() {
  await import('@equantic/runtime');
  const { StatelessComponent } = await import('./core/component');
  const { Text } = await import('./shared/vocabulary');
  type Built = import('./shared/nodes').VisualNodeValue;
  type Mark = { of(text: string): string };

  /** As eqc writes `Marked(IMark? mark = null)`, routed by the app, which registers the interface. */
  class Marked extends StatelessComponent {
    static $typeId = 'App.Marked';
    constructor(private readonly mark: Mark | null = null) {
      super();
    }
    static $fromServices(): Marked {
      return new this({ of: (text) => `*${text}` });
    }
    build(): Built {
      return new Text(this.mark ? this.mark.of('a') : 'no mark', 'label') as unknown as Built;
    }
  }

  /** A page that extends one and takes nothing: how its base is built says nothing of it. */
  class Plain extends Marked {
    static override $typeId = 'App.Plain';
    constructor() {
      super(null);
    }
  }
  return { Marked, Plain };
}

beforeEach(() => {
  vi.resetModules();
  vi.spyOn(console, 'log').mockImplementation(() => {});
});

afterEach(() => {
  delete (window as { __EQ_CONFIG?: unknown }).__EQ_CONFIG;
  document.body.innerHTML = '';
  history.replaceState(null, '', '/');
  for (const page of ['Marked', 'Plain']) vi.doUnmock(`/_equantic/${page}.js`);
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

async function boot(page: 'Marked' | 'Plain', path: string): Promise<void> {
  const { Marked, Plain } = await pages();
  vi.doMock('/_equantic/Marked.js', () => ({ Marked }));
  vi.doMock('/_equantic/Plain.js', () => ({ Plain }));
  history.replaceState(null, '', path);
  document.body.innerHTML = '<div id="app"></div>';
  window.__EQ_CONFIG = {
    page,
    routes: [
      { pattern: '/', page: 'Plain' },
      { pattern: '/marked', page: 'Marked' },
    ],
  } as unknown as typeof window.__EQ_CONFIG;
  window.__EQ_DEV__ = false;
  await (await import('../../eQuantic.UI.Sdk/Resources/boot')).boot();
}

describe('a page whose constructor the container fills', () => {
  it('is handed what the app registered on a first load', async () => {
    await boot('Marked', '/marked');

    expect(app().textContent).toBe('*a');
  });

  it('is handed it when a navigation brings the page in', async () => {
    await boot('Plain', '/');
    expect(app().textContent, 'a page is not built the way its base is').toBe('no mark');

    vi.stubGlobal(
      'fetch',
      vi.fn(async () => new Response('{}', { headers: { 'content-type': 'application/json' } })),
    );
    await (
      window as unknown as { __eqRouter: { navigate(href: string): Promise<boolean> } }
    ).__eqRouter.navigate('/marked');

    expect(app().textContent).toBe('*a');
  });
});
