import { test, expect, type Page } from '@playwright/test';
import { hydration } from '../support/pages';

/**
 * The document preloads its page's module graph (#2196), judged by the browser's own resource timing.
 *
 * The server writes one `<link rel="modulepreload">` per module of the core's closure and of the page's and the layout's graph,
 * read from the graph eqc wrote beside the bundle. Each names the URL the browser then imports the module by, so the module the
 * link fetched is the one the page evaluates: had a link named another URL (the page without its version, a module of the set
 * outside the import map's folder), the browser would fetch the module twice, once for the link and once for the import.
 *
 * So the code page, a large graph of the dashboard, is loaded first in a fresh page and held to four things: every module it
 * fetches was fetched once, and every link names a module it fetches; every module was requested before the page's own module
 * had arrived, so none waited for the import that names it; the strict policy refused nothing; and nothing failed. The control
 * loads the same document with its links taken out, and there the page's imports are requested after the page's module, so the
 * timing is what tells a graph fetched in one round from one found an import at a time. (Chromium reports a module a link
 * fetched with the initiator `other`, as it reports one an import fetched, so the initiator tells nothing.) What fetched a
 * script does tell: the shell links its data, the theme's and a named culture's format (#2352), as deferred CLASSIC scripts,
 * which are no module of the graph and which no modulepreload names, so a script a classic `<script src>` of the shell's
 * (`/_equantic/shell/`) fetched is set apart from the modules, by the element, never by the file's extension, and any
 * other classic script under `/_equantic/` stays among them (#2391). The suite runs the
 * sample in Production; the same file runs against a Development server by pointing `E2E_PORT` at one, where the dev runtime's
 * closure is preloaded in place of the core's.
 */

type Fetched = { name: string; startTime: number; responseEnd: number };

/** Loads `path` as the first document of the page, and reads its links and every module of `/_equantic/` it fetched. */
async function load(page: Page, path: string) {
  await page.goto(path);
  await hydration(page);
  await page.waitForLoadState('load');
  // A violation is reported asynchronously, after the work that caused it.
  await page.waitForTimeout(500);
  const links = await page.locator('link[rel="modulepreload"]').evaluateAll((elements) =>
    elements.map((element) => ({ href: (element as HTMLLinkElement).href, nonce: (element as HTMLLinkElement).nonce })));
  const read = await page.evaluate(() => {
    const config = (window as unknown as { __EQ_CONFIG: { page: string; version: string } }).__EQ_CONFIG;
    // The document's classic scripts, by the element that fetched them: the shell's data, run before the boot module.
    // Only the shell's are set apart; any other classic script under /_equantic/ stays among the modules, where a module
    // fetched as a classic script fails the checks.
    const classic = [...document.querySelectorAll('script[src]')]
      .filter((element) => (element as HTMLScriptElement).type !== 'module')
      .map((element) => ({ src: (element as HTMLScriptElement).src, deferred: (element as HTMLScriptElement).defer }));
    const classicUrls = new Set(classic.map((script) => script.src)
      .filter((src) => new URL(src).pathname.startsWith('/_equantic/shell/')));
    const scripts = performance
      .getEntriesByType('resource')
      .filter((entry) => new URL(entry.name).pathname.startsWith('/_equantic/') && new URL(entry.name).pathname.endsWith('.js'));
    const modules = scripts
      .filter((entry) => !classicUrls.has(entry.name))
      .map((entry) => {
        const timing = entry as PerformanceResourceTiming;
        return { name: timing.name, startTime: timing.startTime, responseEnd: timing.responseEnd };
      });
    return {
      pageModule: new URL(`/_equantic/${config.page}.js?v=${config.version}`, location.href).href,
      fetched: modules as { name: string; startTime: number; responseEnd: number }[],
      classic,
      classicFetches: scripts.filter((entry) => classicUrls.has(entry.name)).map((entry) => entry.name),
      violations: (window as unknown as { __violations: string[] }).__violations,
    };
  });
  const pageModule = read.fetched.find((module) => module.name === read.pageModule);
  expect(pageModule, 'the page\'s module is among the modules it fetched').toBeDefined();
  /** The modules requested only once the page's module had arrived: the ones that waited for an import to name them. */
  const late = read.fetched.filter((module: Fetched) => module.startTime >= pageModule!.responseEnd).map((module) => module.name);
  return { links, ...read, late };
}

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

// Asked in English and in Portuguese: each is a culture .NET knows, so its format data travels as the shell's file (#2352).
for (const locale of ['en-US', 'pt-BR']) {
  test.describe(`asked in ${locale}`, () => {
    test.use({ locale });

    test('the code page fetches its whole module graph from the head, each module once, under the strict policy', async ({ page }) => {
      await watchViolations(page);
      const problems = watch(page);

      const { links, pageModule, fetched, violations, late, classic, classicFetches } = await load(page, '/code');

      // The culture's format data, a deferred classic script of the shell's, fetched once and named by no modulepreload.
      const ours = classic.filter((script) => new URL(script.src).pathname.startsWith('/_equantic/'));
      expect(ours.filter((script) => !new URL(script.src).pathname.startsWith('/_equantic/shell/')).map((script) => script.src),
        'every classic script the SDK links is the shell\'s data').toEqual([]);
      expect(ours.filter((script) => !script.deferred).map((script) => script.src),
        'every shell script is deferred, so it runs before the boot module and blocks no paint').toEqual([]);
      const culture = classic.filter((script) => new URL(script.src).pathname.startsWith('/_equantic/shell/culture.'));
      expect(culture.length, `the page asked in ${locale} links its culture's format data as a classic script`).toBe(1);
      expect(classicFetches.filter((name) => name === culture[0].src).length, 'and fetched once').toBe(1);

      const hrefs = links.map((link) => link.href);
      expect(hrefs, 'no modulepreload names the culture\'s data, which is no module').not.toContain(culture[0].src);
      expect(hrefs, 'the page preloads its own module, under the version the boot imports it with').toContain(pageModule);
      expect(hrefs.some((href) => /\/_equantic\/runtime\/[0-9a-f]{16}\/CodeEditor\.js$/.test(href)),
        'and the code editor, under the set\'s folder the import map resolves it to').toBe(true);
      expect(new Set(hrefs).size, 'each module is named once').toBe(hrefs.length);
      expect(links.every((link) => link.nonce.length > 0), 'every link carries the page\'s nonce').toBe(true);

      const times = new Map<string, number>();
      for (const module of fetched) times.set(module.name, (times.get(module.name) ?? 0) + 1);
      expect([...times].filter(([, count]) => count > 1), 'no module is fetched twice, under the link\'s URL and the import\'s').toEqual([]);
      expect(fetched.map((module) => module.name).sort(), 'the page fetches exactly the modules its links name').toEqual([...hrefs].sort());
      expect(late, 'every module was requested before the page\'s module had arrived, so none waited for the import that names it')
        .toEqual([]);

      expect(violations, 'the strict policy admits every link by its nonce').toEqual([]);
      expect(problems, 'no console error and no failed request').toEqual([]);
    });
  });
}

test('the control: the same document without its links finds the page\'s imports one at a time', async ({ page }) => {
  // The server's document, with every modulepreload link taken out before the browser reads it.
  await page.route('**/code', async (route) => {
    const response = await route.fetch();
    const body = (await response.text()).replace(/<link rel="modulepreload"[^>]*>/g, '');
    await route.fulfill({ response, body });
  });
  await watchViolations(page);

  const { links, late } = await load(page, '/code');

  expect(links, 'the links were taken out').toEqual([]);
  expect(late.length, 'the page\'s imports are requested once its module has arrived and named them').toBeGreaterThan(0);
});
