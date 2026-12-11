import { test, expect, type Page } from '@playwright/test';

/**
 * The document preloads its page's module graph (#2196), judged by the browser's own resource timing.
 *
 * The server writes one `<link rel="modulepreload">` per module of the core's closure and of the page's and the layout's graph,
 * read from the graph eqc wrote beside the bundle. Each names the URL the browser then imports the module by, so the module the
 * link fetched is the one the page evaluates: had a link named another URL (the page without its version, a module of the set
 * outside the import map's folder), the browser would fetch the module twice, once for the link and once for the import.
 *
 * So the code page, the largest graph of the dashboard, is loaded first in a fresh page and held to four things: every module it
 * fetches was fetched once, by a link (`initiatorType` is `link`), and every link was used; every module was requested before
 * the page's own module had arrived, so none waited for the import that names it; the strict policy refused nothing; and nothing
 * failed. The suite runs the sample in Production; the same file runs against a Development server by pointing `E2E_PORT` at one,
 * where the dev runtime's closure is preloaded in place of the core's.
 */

type Fetched = { name: string; initiatorType: string; startTime: number; responseEnd: number };

/** Every violation the policy raises from the page's first byte. */
async function watchViolations(page: Page): Promise<void> {
  await page.addInitScript(() => {
    const seen: string[] = [];
    (window as unknown as { __violations: string[] }).__violations = seen;
    document.addEventListener(
      'securitypolicyviolation',
      (event) => seen.push(`${event.effectiveDirective} refused ${event.blockedURI || 'inline'}`),
      true,
    );
  });
}

/** Everything the page reports as wrong while it loads: errors thrown, console errors, requests that failed or were refused. */
function watch(page: Page): string[] {
  const problems: string[] = [];
  page.on('pageerror', (error) => problems.push(`error: ${error.message}`));
  page.on('console', (message) => {
    if (message.type() === 'error') problems.push(`console: ${message.text()}`);
  });
  page.on('requestfailed', (request) => {
    const reason = request.failure()?.errorText ?? '';
    // The hot reload's stream, in Development, is cancelled when the document that opened it leaves.
    if (reason.includes('ERR_ABORTED') && new URL(request.url()).pathname.startsWith('/_equantic/hmr')) return;
    problems.push(`failed: ${request.url()} ${reason}`);
  });
  page.on('response', (response) => {
    if (response.status() >= 400 && !response.url().endsWith('/favicon.ico')) problems.push(`${response.status()}: ${response.url()}`);
  });
  return problems;
}

test.use({ video: 'off', trace: 'off' });

test('the code page fetches its whole module graph from the head, each module once, under the strict policy', async ({ page }) => {
  await watchViolations(page);
  const problems = watch(page);

  await page.goto('/code');
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
  await page.waitForLoadState('load');
  // A violation is reported asynchronously, after the work that caused it.
  await page.waitForTimeout(500);

  const links = await page.locator('link[rel="modulepreload"]').evaluateAll((elements) =>
    elements.map((element) => ({ href: (element as HTMLLinkElement).href, nonce: (element as HTMLLinkElement).nonce })));
  const { pageModule, fetched, violations } = await page.evaluate(() => {
    const config = (window as unknown as { __EQ_CONFIG: { page: string; version: string } }).__EQ_CONFIG;
    const modules = performance
      .getEntriesByType('resource')
      .filter((entry) => /\.js(\?|$)/.test(new URL(entry.name).pathname + new URL(entry.name).search))
      .filter((entry) => new URL(entry.name).pathname.startsWith('/_equantic/'))
      .map((entry) => {
        const timing = entry as PerformanceResourceTiming;
        return { name: timing.name, initiatorType: timing.initiatorType, startTime: timing.startTime, responseEnd: timing.responseEnd };
      });
    return {
      pageModule: new URL(`/_equantic/${config.page}.js?v=${config.version}`, location.href).href,
      fetched: modules,
      violations: (window as unknown as { __violations: string[] }).__violations,
    };
  });

  const hrefs = links.map((link) => link.href);
  expect(hrefs, 'the page preloads its own module, under the version the boot imports it with').toContain(pageModule);
  expect(hrefs.some((href) => /\/_equantic\/runtime\/[0-9a-f]{16}\/CodeEditor\.js$/.test(href)),
    'and the code editor, under the set\'s folder the import map resolves it to').toBe(true);
  expect(new Set(hrefs).size, 'each module is named once').toBe(hrefs.length);
  expect(links.every((link) => link.nonce.length > 0), 'every link carries the page\'s nonce').toBe(true);

  const times = new Map<string, number>();
  for (const module of fetched) times.set(module.name, (times.get(module.name) ?? 0) + 1);
  expect([...times].filter(([, count]) => count > 1), 'no module is fetched twice').toEqual([]);
  expect(fetched.map((module) => module.name).sort(), 'the page fetches exactly the modules its links name').toEqual([...hrefs].sort());
  expect(fetched.filter((module: Fetched) => module.initiatorType !== 'link').map((module) => `${module.name} by ${module.initiatorType}`),
    'every module was fetched by its link, none by the import that names it').toEqual([]);

  const page_ = fetched.find((module) => module.name === pageModule);
  expect(page_, 'the page\'s module is among them').toBeDefined();
  expect(fetched.filter((module) => module.startTime >= page_!.responseEnd).map((module) => module.name),
    'every module was requested before the page\'s module had arrived, so none waited for the import that names it').toEqual([]);

  expect(violations, 'the strict policy admits every link by its nonce').toEqual([]);
  expect(problems, 'no console error and no failed request').toEqual([]);
});
