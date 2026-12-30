/**
 * The first ask downloads what answers it (#676): an ask made meanwhile is answered with it, after the render it was made
 * with, and one whose download fails leaves the next free to try again.
 */
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { BuildOwner } from '../shared/components/BuildOwner';

const shown: unknown[] = [];
/** What the next download of the module comes to. */
const downloads = (driver: () => Promise<object>) => vi.doMock('./reveal', driver);

/** Waits until `holds` stops failing: how long a download and the turns after it take is the machine's. */
const until = (holds: () => void) => vi.waitFor(holds, { timeout: 10_000, interval: 5 });

/** A tree that hands over what it was asked, once. */
function tree() {
  let asks: string[] = [];
  const owner = { takeReveals: () => asks.splice(0) } as unknown as BuildOwner;
  return { owner, ask: (name: string) => (asks = [...asks, name]) };
}

const arrived = { bringIntoView: (requests: unknown[]) => shown.push(...requests) };

describe('the module the first ask downloads', () => {
  beforeEach(() => {
    vi.resetModules();
    shown.length = 0;
  });

  it('is downloaded again by the ask after one that failed, which is dropped', async () => {
    const reported = vi.fn();
    vi.stubGlobal('reportError', reported);
    const { askReveals } = await import('./reveal-commit');
    const page = tree();

    downloads(() => Promise.reject(new Error('offline')));
    page.ask('lost');
    askReveals(page.owner);
    await until(() => expect(reported).toHaveBeenCalledOnce());

    downloads(() => Promise.resolve(arrived));
    page.ask('found');
    askReveals(page.owner);
    await until(() => expect(shown).toEqual(['found']));
    vi.unstubAllGlobals();
  });

  it('answers an ask made meanwhile after the render that ask was made with', async () => {
    const { askReveals } = await import('./reveal-commit');
    const { scheduleRenderFlush } = await import('../core/render-scheduler');
    const page = tree();
    let arrive: ((driver: object) => void) | undefined;
    downloads(() => new Promise((resolve) => (arrive = resolve)));

    page.ask('first');
    askReveals(page.owner);
    await until(() => expect(arrive).toBeDefined());
    // A state set while a render runs waits for the next frame, and the module arrives before it.
    scheduleRenderFlush(() => {
      scheduleRenderFlush(() => shown.push('written'));
      page.ask('second');
      askReveals(page.owner);
      arrive!(arrived);
    });
    await until(() => expect(shown).toHaveLength(3));
    expect(shown).toEqual(['written', 'first', 'second']);
  });
});
