import { afterEach, describe, expect, it, vi } from 'vitest';
import type { AppLifecycleStateValue } from '../enums.generated';
import { AppLifecycleRelay, WebAppLifecycle } from './app-lifecycle';
import transitions from './app-lifecycle.fixture.json';

/**
 * The C# `IAppLifecycle` on the web (#1566). The walk between two states is the C# relay's, read from the
 * fixture the C# writes; the states themselves come from the document and the window.
 */
describe('AppLifecycleRelay', () => {
  const table = transitions as Record<AppLifecycleStateValue, Record<AppLifecycleStateValue, AppLifecycleStateValue[]>>;

  it('walks between every pair of states as the C# relay does', () => {
    for (const [from, row] of Object.entries(table))
      for (const [to, steps] of Object.entries(row))
        expect(
          AppLifecycleRelay.stepsBetween(from as AppLifecycleStateValue, to as AppLifecycleStateValue),
          `${from} -> ${to}`,
        ).toEqual(steps);
  });

  it('is detached until the first report, which it enters directly', () => {
    const relay = new AppLifecycleRelay();
    const heard: string[] = [];
    relay.subscribe((state) => heard.push(state));

    expect(relay.current).toBe('detached');
    relay.report('hidden');

    expect(heard).toEqual(['hidden']);
    expect(relay.current).toBe('hidden');
  });

  it('tells every listener each step before the next, once per state said twice', () => {
    const relay = new AppLifecycleRelay();
    relay.report('resumed');
    const heard: string[] = [];
    relay.subscribe((state) => heard.push(`a:${state}`));
    relay.subscribe((state) => heard.push(`b:${state}`));

    relay.report('hidden');
    relay.report('hidden');

    expect(heard).toEqual(['a:inactive', 'b:inactive', 'a:hidden', 'b:hidden']);
  });

  it('stops telling a listener that disposed, from its own callback too', () => {
    const relay = new AppLifecycleRelay();
    const heard: string[] = [];
    const subscription = relay.subscribe((state) => {
      heard.push(state);
      subscription.dispose();
    });

    relay.report('resumed');
    relay.report('hidden');
    subscription.dispose();

    expect(heard).toEqual(['resumed']);
  });

  it('answers current with the step being told while a walk is heard', () => {
    const relay = new AppLifecycleRelay();
    relay.report('resumed');
    const read: string[] = [];
    relay.subscribe((state) => read.push(`${state}:${relay.current}`));

    relay.report('paused');

    expect(read).toEqual(['inactive:inactive', 'hidden:hidden', 'paused:paused']);
  });

  it('tells a report made inside a listener after the walk being told, each whole and in order', () => {
    const relay = new AppLifecycleRelay();
    relay.report('resumed');
    const heard: string[] = [];
    let reentered = false;
    relay.subscribe((state) => {
      heard.push(state);
      if (state !== 'inactive' || reentered) return;
      reentered = true;
      relay.report('resumed');
    });

    relay.report('paused');

    expect(heard).toEqual(['inactive', 'hidden', 'paused', 'hidden', 'inactive', 'resumed']);
    expect(relay.current).toBe('resumed');
  });

  it('ends the walk of a listener that throws where it was told, and hears the next report', () => {
    const relay = new AppLifecycleRelay();
    relay.report('resumed');
    const heard: string[] = [];
    let thrown = false;
    relay.subscribe((state) => {
      heard.push(state);
      if (state !== 'inactive' || thrown) return;
      thrown = true;
      throw new Error('a listener failed');
    });

    expect(() => relay.report('hidden')).toThrow('a listener failed');
    expect(relay.current).toBe('inactive');

    relay.report('hidden');
    expect(heard).toEqual(['inactive', 'hidden']);
  });

  it('tells a listener disposed in the middle of a walk none of the rest of it', () => {
    const relay = new AppLifecycleRelay();
    relay.report('resumed');
    const heard: string[] = [];
    const subscription = relay.subscribe((state) => {
      heard.push(state);
      subscription.dispose();
    });

    relay.report('paused');

    expect(heard).toEqual(['inactive']);
  });
});

describe('WebAppLifecycle', () => {
  let visibility: DocumentVisibilityState = 'visible';
  let focused = true;

  function page(): void {
    Object.defineProperty(document, 'visibilityState', { configurable: true, get: () => visibility });
    vi.spyOn(document, 'hasFocus').mockImplementation(() => focused);
  }

  afterEach(() => {
    vi.restoreAllMocks();
    visibility = 'visible';
    focused = true;
  });

  it('reads where the page stands as soon as it is resolved', () => {
    page();
    expect(new WebAppLifecycle().current).toBe('resumed');

    focused = false;
    expect(new WebAppLifecycle().current).toBe('inactive');

    visibility = 'hidden';
    expect(new WebAppLifecycle().current).toBe('hidden');
  });

  it('hears a background tab and its return, through every state between', () => {
    page();
    const lifecycle = new WebAppLifecycle();
    const heard: string[] = [];
    lifecycle.subscribe((state) => heard.push(state));

    visibility = 'hidden';
    focused = false;
    document.dispatchEvent(new Event('visibilitychange'));
    visibility = 'visible';
    document.dispatchEvent(new Event('visibilitychange'));
    focused = true;
    window.dispatchEvent(new Event('focus'));

    expect(heard).toEqual(['inactive', 'hidden', 'inactive', 'resumed']);
  });

  it('hears the window losing the focus while the page is still in view', () => {
    page();
    const lifecycle = new WebAppLifecycle();
    const heard: string[] = [];
    lifecycle.subscribe((state) => heard.push(state));

    focused = false;
    window.dispatchEvent(new Event('blur'));

    expect(heard).toEqual(['inactive']);
  });

  it('is paused in the back-forward cache and frozen, and detached when unloaded', () => {
    page();
    const lifecycle = new WebAppLifecycle();
    const heard: string[] = [];
    lifecycle.subscribe((state) => heard.push(state));

    // In the order a browser fires them: `pagehide`, THEN the document turned hidden and `visibilitychange`.
    const leave = (persisted: boolean) => {
      const event = new Event('pagehide') as PageTransitionEvent;
      Object.defineProperty(event, 'persisted', { value: persisted });
      window.dispatchEvent(event);
      visibility = 'hidden';
      document.dispatchEvent(new Event('visibilitychange'));
    };
    const back = () => {
      visibility = 'visible';
      document.dispatchEvent(new Event('visibilitychange'));
    };

    leave(true);
    expect(lifecycle.current).toBe('paused');
    back();
    expect(lifecycle.current, 'a page in the cache wakes on pageshow, not on its visibility').toBe('paused');
    window.dispatchEvent(new Event('pageshow'));
    document.dispatchEvent(new Event('freeze'));
    document.dispatchEvent(new Event('resume'));
    leave(false);
    back();
    window.dispatchEvent(new Event('pageshow'));

    expect(heard).toEqual([
      'inactive', 'hidden', 'paused',
      'hidden', 'inactive', 'resumed',
      'inactive', 'hidden', 'paused',
      'hidden', 'inactive', 'resumed',
      'inactive', 'hidden', 'paused', 'detached',
    ]);
    expect(lifecycle.current, 'nothing takes an unloaded page out of detached').toBe('detached');
  });
});
