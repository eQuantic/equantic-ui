import type { Page, Response } from '@playwright/test';

/**
 * What every case that opens a page of the sample needs: its routes, and the moment a page has drawn.
 *
 * Each wait is bounded, and one that runs out says which page it was and what never came. A page whose module throws, or whose
 * bundle is missing, never writes `window.__EQ_HYDRATION__`, and a wait with no limit of its own held the whole case until the
 * case's own limit, ten minutes in the axe pass, and named neither (#2495).
 */

/** What the runtime says it did with the server's markup, on `window.__EQ_HYDRATION__`, once the page is on screen. */
export type Hydration = { hydrated: boolean; routed: string; drewOver: string[]; differences: unknown[] };

/** How long a page has to load, and then to hydrate, in milliseconds: many times what one takes on a busy machine. */
const LIMIT = 15_000;

/** The routes the sample's route table names without a parameter, read the way the browser reads them. */
export async function routesOf(page: Page): Promise<string[]> {
  await open(page, '/');
  const routes = await page.evaluate(
    () => (window as unknown as { __EQ_CONFIG: { routes: { pattern: string }[] } }).__EQ_CONFIG.routes.map((route) => route.pattern),
  );
  return routes.filter((pattern) => !pattern.includes('{'));
}

/** Loads `route` as the page's document, and answers the server's response to it. */
export async function open(page: Page, route: string): Promise<Response | null> {
  return waited(`${route}: its document did not load`, () => page.goto(route, { timeout: LIMIT }));
}

/** Waits until the page says what it did with the server's markup, and answers what it said. */
export async function hydration(page: Page): Promise<Hydration> {
  const { pathname, search } = new URL(page.url());
  await waited(`${pathname}${search}: the page did not hydrate, since window.__EQ_HYDRATION__ was never written`, () =>
    page.waitForFunction(() => '__EQ_HYDRATION__' in window, undefined, { timeout: LIMIT }));
  return page.evaluate(() => (window as unknown as { __EQ_HYDRATION__: Hydration }).__EQ_HYDRATION__);
}

/** Two frames, so a render the runtime scheduled (it renders on the next animation frame) has landed. */
export async function nextFrames(page: Page): Promise<void> {
  await page.evaluate(
    () => new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))));
}

/** Runs one of Playwright's waits, and says first which page it was for, and what never came, when it fails. */
async function waited<T>(what: string, wait: () => Promise<T>): Promise<T> {
  try {
    return await wait();
  } catch (error) {
    throw new Error(`${what} (${(error as Error).message.split('\n')[0]})`, { cause: error });
  }
}
