import type { Page, Response } from '@playwright/test';

/**
 * What every case that opens a page of the sample needs: its routes, and the moment a page has drawn.
 *
 * Each wait is bounded, and one that runs out says which page it was and what never came (#2495). A page fails to come up in two
 * ways. The runtime never runs, so nothing writes `window.__EQ_HYDRATION__`, and a wait with no limit of its own held the whole
 * case until the case's own limit. Or the runtime runs and the page's module does not load, or throws: the record is written at
 * once, with `hydrated` false and the reason, and the server's markup stays on screen with nothing behind it, so a case that only
 * waits for the record takes it for a page that came up (`notAdopted`).
 */

/** What the runtime says it did with the server's markup, on `window.__EQ_HYDRATION__`, once the page is on screen. */
export type Hydration = { hydrated: boolean; routed: string; drewOver: string[]; differences: unknown[] };

/** How long a page has to load, and then to hydrate, in milliseconds: many times what one takes on a busy machine. */
const LIMIT = 15_000;

/**
 * How long a case that visits `routes` pages one after the other may take, in milliseconds: each one's load and hydration at their
 * limit, and what the case does with it. A case that gives itself less ends at its own limit when no page comes up, and names none.
 */
export const limitFor = (routes: number): number => routes * (2 * LIMIT + 5_000);

/** The pages the client draws over today although they came up, with the reason the runtime gives: a fix removes its line. */
export const drawnOver: Record<string, string> = {
  '/passkeys': "the client's tree did not match the server's markup",
};

/** Why the page at `route` did not adopt the server's markup, or null when it did or is one `drawnOver` names for that reason. */
export function notAdopted(route: string, record: Hydration): string | null {
  if (record.hydrated) return null;
  const reason = record.drewOver.join('; ');
  return reason === drawnOver[route] ? null : `did not adopt the server's markup: ${reason}`;
}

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
