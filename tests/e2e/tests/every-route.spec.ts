import { test, expect, type Page } from '@playwright/test';

/**
 * Every route of the dashboard sample, loaded first and reached by navigation (#2196).
 *
 * The runtime is a core and a set of modules, and a page downloads the modules its graph reaches: the components it builds, the
 * engines behind them and the lowering of the nodes it draws. A module a page needs and does not get is a page that does not
 * draw, and only a browser sees it: the server answers 200 with correct markup whatever the page's module imports. So this
 * loads each route as the first document of a fresh page and holds it to three things: no console error and no request that
 * failed, and the page adopted the markup the server sent (`__EQ_HYDRATION__.hydrated`, no difference). Then it reaches each
 * route by a link from the home page, without a reload, and holds the arrival to the same, minus the adoption, which a
 * navigation has no server markup for.
 *
 * The suite runs the sample in Production. The same file runs against a Development server by pointing `E2E_PORT` at one.
 */

/**
 * Routes whose hydration differs from the server's markup, or draws over it, on the dashboard as it was before the library left
 * the core: the same three, with the same differences, were read on that tree (147d61f9a) and are state the browser holds (a
 * mask a page keeps, a button a form disables) or a capability headless Chromium lacks (WebAuthn). Each is a stated exception,
 * so a fourth one is a failure.
 */
const KNOWN_DIFFERENCES = new Set(['/azulejo', '/passkeys', '/recovery-codes']);

type Hydration = { hydrated: boolean; routed: string; drewOver: string[]; differences: unknown[] };

/**
 * What three pages do with the server's markup today, each measured the same on `main` before #2196 (147d61f9a) and so not this
 * case's to judge: the count of differences between what the server sent and what the client built (`azulejo`, `recovery-codes`),
 * and a page the client draws over because its tree is not the server's (`passkeys`). A page not named here holds none, and a
 * number that moves, up or down, fails: a fix removes its line.
 */
const known: Record<string, { differences?: number; drawsOver?: boolean }> = {
  '/azulejo': { differences: 1 },
  '/passkeys': { drawsOver: true },
  '/recovery-codes': { differences: 3 },
};

/** The routes the sample's route table names without a parameter, read the way the browser reads them. */
async function routesOf(page: Page): Promise<string[]> {
  await page.goto('/');
  const routes = await page.evaluate(
    () => (window as unknown as { __EQ_CONFIG: { routes: { pattern: string }[] } }).__EQ_CONFIG.routes.map((route) => route.pattern),
  );
  return routes.filter((pattern) => !pattern.includes('{'));
}

/** What the page says about what it did with the server's markup, once it has said it. */
async function hydration(page: Page): Promise<Hydration> {
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
  return page.evaluate(() => (window as unknown as { __EQ_HYDRATION__: Hydration }).__EQ_HYDRATION__);
}

/** Everything the page reports as wrong while it loads: errors thrown, console errors, requests that failed or were refused. */
function watch(page: Page): string[] {
  const problems: string[] = [];
  page.on('pageerror', (error) => problems.push(`error: ${error.message}`));
  page.on('console', (message) => {
    if (message.type() === 'error') problems.push(`console: ${message.text()}`);
  });
  // A stream the page opened is cancelled when the document that opened it leaves, which is not a failure: the server's events,
  // and in Development the hot reload's, which the frames screen's framed app opens too and drops when the screen goes.
  const streams = ['/_equantic/events', '/_equantic/hmr'];
  page.on('requestfailed', (request) => {
    const reason = request.failure()?.errorText ?? '';
    if (reason.includes('ERR_ABORTED') && streams.some((stream) => new URL(request.url()).pathname.startsWith(stream))) return;
    problems.push(`failed: ${request.url()} ${reason}`);
  });
  page.on('response', (response) => {
    if (response.status() >= 400 && !response.url().endsWith('/favicon.ico')) problems.push(`${response.status()}: ${response.url()}`);
  });
  return problems;
}

// Thirty pages in one case: a recording of each would be most of its time.
test.use({ video: 'off', trace: 'off' });

test.describe('every route of the dashboard', () => {
  test.describe.configure({ timeout: 300_000 });

  test('is the first document of a page, and hydrates', async ({ page }) => {
    const routes = await routesOf(page);
    expect(routes.length, 'the sample declares its routes').toBeGreaterThan(20);

    const failures: string[] = [];
    for (const route of routes) {
      const fresh = await page.context().newPage();
      const problems = watch(fresh);
      try {
        const answer = await fresh.goto(route);
        const record = await hydration(fresh);
        // The page's own requests after it hydrated (a deferred module, a font) are given a moment to fail.
        await fresh.waitForTimeout(500);
        const expected = known[route] ?? {};
        if (record.hydrated === (expected.drawsOver ?? false)) {
          problems.push(expected.drawsOver ? 'adopts the markup now: remove it from `known`' : `did not adopt the server's markup: ${record.drewOver.join('; ')}`);
        }
        if (record.differences.length !== (expected.differences ?? 0)) problems.push(`${record.differences.length} differences from the server's markup, ${expected.differences ?? 0} expected`);
        if (!answer?.ok()) problems.push(`the document answered ${answer?.status()}`);
      } catch (error) {
        problems.push(`threw: ${String(error)}`);
      }
      failures.push(...problems.map((problem) => `${route}: ${problem}`));
      await fresh.close();
    }
    expect(failures).toEqual([]);
  });

  test('is reached from the home page by a link, without a reload', async ({ page }) => {
    const routes = await routesOf(page);
    const problems = watch(page);
    await page.goto('/');
    expect((await hydration(page)).hydrated).toBe(true);
    await page.evaluate(() => {
      (window as unknown as { __eqNavProbe: number }).__eqNavProbe = 42;
    });

    const failures: string[] = [];
    for (const route of routes.filter((route) => route !== '/')) {
      const before = problems.length;
      // The console draws a sidebar of links around the screens, and not to all of them: a link to the route is made and clicked,
      // which the router takes over as it does for a Link the page draws.
      await page.evaluate((target) => {
        const link = document.createElement('a');
        link.href = target;
        link.textContent = target;
        document.querySelector('#app')!.appendChild(link);
        link.click();
        link.remove();
      }, route);
      await page.waitForURL(`**${route}`);
      await page.waitForTimeout(500);
      const alive = await page.evaluate(() => (window as unknown as { __eqNavProbe?: number }).__eqNavProbe);
      if (alive !== 42) failures.push(`${route}: the page reloaded`);
      const drawn = await page.evaluate(() => document.querySelector('#app')?.children.length ?? 0);
      if (drawn === 0) failures.push(`${route}: nothing is drawn`);
      failures.push(...problems.slice(before).map((problem) => `${route}: ${problem}`));
      // And back to the home page, so the next route is reached from it, as the measure reaches it.
      await page.goBack();
      await page.waitForURL(/\/$/);
    }
    expect(failures).toEqual([]);
  });
});
