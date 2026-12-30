import { test, expect, type Browser, type BrowserContext } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';
import { hydration, limitFor, nextFrames, notAdopted, open, routesOf } from '../support/pages';

/**
 * Every route of the dashboard sample, read by axe as the first document of a fresh page (#2319).
 *
 * axe finds what a reader meets wrong in the markup a page holds once it has drawn: a role whose children it does not
 * allow, a control inside a control, a header with nothing to say, a page with no main landmark. The SDK lowers every
 * component the sample shows, so a finding here is almost always the SDK's, and one the web harness cannot see, since it
 * reads the markup it is handed rather than the rules a browser applies to it. Each route is held to the violations
 * `known` names for it, by rule: a new one fails, and so does one that is gone, whose line the fix removes. A route that
 * does not come up is one axe did not read: it fails the pass by name, in seconds, and the routes after it are read (#2495).
 */

/** Why a rule is still failed, and the issue whose fix removes it: one reason per rule and cause. */
const reason = {
  rows: '#2431: a row owns its cells by aria-owns (#1081); Chromium and VoiceOver build the row tree, axe applies no re-parenting',
  main: '#2436: the vocabulary has no landmark node yet, so no page has a main landmark',
  region: '#2436: with no landmark node, every block of a page stands outside one',
  heading: "#2437: the sample's pages have no level-one heading",
  railName: "#2437: the sample's rail link is labelled without the badge it shows",
  minimum: "#2437: the sample's Minimum field has no title",
  agreed: "#2437: the sample's /i18n checkbox is unlabelled",
  receipts: "#2437: the sample's payout receipts switch is drawn beside its words, not named by them",
} as const;

/** What every page of the console's layout fails, from its layout and its rail. */
const layout: Record<string, string> = {
  'landmark-one-main': reason.main,
  region: reason.region,
  'page-has-heading-one': reason.heading,
  'label-content-name-mismatch': reason.railName,
};

/** What each route still fails, by axe rule, with why. A route not named here fails nothing, and a route is held to
 * exactly its rules: one it no longer fails fails the suite too, so the fix that removes it removes its line. */
const known: Record<string, Record<string, string>> = {
  '/': { ...layout, 'button-name': reason.receipts, label: reason.minimum, 'label-title-only': reason.minimum },
  '/404': layout,
  '/azulejo': layout,
  '/board': layout,
  '/borders': layout,
  '/brushes': layout,
  '/charts': layout,
  '/clock': layout,
  '/code': layout,
  '/colors': layout,
  '/control-states': { 'landmark-one-main': reason.main, region: reason.region, 'label-content-name-mismatch': reason.railName },
  '/csharp': layout,
  '/declarative': layout,
  '/desk': layout,
  '/diff': layout,
  '/field-guide': { 'landmark-one-main': reason.main, region: reason.region, 'label-content-name-mismatch': reason.railName },
  '/files': layout,
  '/focus': layout,
  '/focus/fields': layout,
  '/focus/layers': layout,
  '/fields': layout,
  '/form': layout,
  '/form/lines': layout,
  '/frames': layout,
  '/frames/inside': layout,
  '/gallery': { 'landmark-one-main': reason.main, region: reason.region, 'label-content-name-mismatch': reason.railName },
  '/gestures': layout,
  '/header': layout,
  '/i18n': { ...layout, 'button-name': reason.agreed },
  '/identity': layout,
  '/layout': layout,
  '/live': layout,
  '/map': layout,
  '/markdown': { 'landmark-one-main': reason.main, region: reason.region, 'label-content-name-mismatch': reason.railName },
  '/passkeys': layout,
  '/pictures': layout,
  '/recovery-codes': layout,
  '/rows': layout,
  '/segmented': { 'landmark-one-main': reason.main, region: reason.region, 'label-content-name-mismatch': reason.railName },
  '/server-data': layout,
  '/shadows': layout,
  '/shares': layout,
  '/sheet': { ...layout, 'aria-required-children': reason.rows },
  '/sheet-goldens': { ...layout, 'aria-required-children': reason.rows },
  '/specimen-wall': { 'landmark-one-main': reason.main, region: reason.region, 'label-content-name-mismatch': reason.railName },
  '/table': { ...layout, 'aria-required-children': reason.rows },
  '/ticker': layout,
  '/trail-log': { 'landmark-one-main': reason.main, region: reason.region, 'label-content-name-mismatch': reason.railName },
  '/uploads': layout,
  '/week': layout,
};

/** The routes axe read, what it says of each, and why it could not read each of the others. */
type Reading = { read: string[]; found: Record<string, string[]>; details: string[]; unread: Record<string, string> };

/** Reads each route with axe, in a context of its own, which `prepare` is handed before its page opens. */
async function read(
  browser: Browser,
  baseURL: string | undefined,
  routes: string[],
  prepare: (context: BrowserContext, route: string) => Promise<void> = async () => {},
): Promise<Reading> {
  const reading: Reading = { read: [], found: {}, details: [], unread: {} };
  for (const route of routes) {
    // A fresh context per route, as the first document of a fresh page, which axe needs the page to come from.
    const context = await browser.newContext({ baseURL });
    try {
      await prepare(context, route);
      const page = await context.newPage();
      await open(page, route);
      // Until the page adopted the server's markup, and drew the frame after it. Not until the network is idle: a page
      // that streams the server's events (/live) never is.
      const problem = notAdopted(route, await hydration(page));
      if (problem) throw new Error(`${route}: ${problem}`);
      await nextFrames(page);
      const { violations } = await new AxeBuilder({ page }).analyze();
      reading.read.push(route);
      if (violations.length > 0) reading.found[route] = violations.map((violation) => violation.id).sort();
      for (const violation of violations) {
        reading.details.push(`${route} ${violation.impact} ${violation.id}: ${violation.nodes.length} node(s), first ` +
          `${violation.nodes[0]?.target.join(' ')} | ${violation.nodes[0]?.failureSummary?.replace(/\s+/g, ' ')}`);
      }
    } catch (error) {
      reading.unread[route] = (error as Error).message;
    } finally {
      await context.close();
    }
  }
  return reading;
}

test('every route is read by axe with no violation but the ones it names (#2319)', async ({ browser, page: listing, baseURL }) => {
  const routes = await routesOf(listing);
  test.setTimeout(limitFor(routes.length));
  expect(routes.length).toBeGreaterThan(10);

  const { found, details, unread } = await read(browser, baseURL, routes);

  expect.soft(unread, 'every route draws, and axe reads it').toEqual({});
  // A route axe did not read is held to nothing here: the line above names it.
  const expected = Object.fromEntries(Object.entries(known)
    .filter(([route]) => !(route in unread))
    .map(([route, rules]) => [route, Object.keys(rules).sort()]));
  expect(found, details.join('\n')).toEqual(expected);
});

test('a route that does not come up is named in seconds, and the routes after it are read (#2495)', async ({ browser, baseURL }) => {
  test.setTimeout(limitFor(3));

  const { read: visited, unread } = await read(browser, baseURL, ['/charts', '/board', '/clock'], async (context, route) => {
    // The runtime is missing: the server answers the document, and nothing ever runs it or says so.
    if (route === '/charts') await context.route('**/_equantic/runtime/**', (request) => request.abort());
    // The page's own module is missing: the runtime says so, and leaves the server's markup on screen.
    if (route === '/board') await context.route(/\/_equantic\/[^/]+\.js/, (request) => request.abort());
  });

  expect(Object.keys(unread)).toEqual(['/charts', '/board']);
  expect(unread['/charts']).toContain('/charts: the page did not hydrate, since window.__EQ_HYDRATION__ was never written');
  expect(unread['/board']).toMatch(/^\/board: did not adopt the server's markup: '\w+' did not load$/);
  expect(visited, 'the route after them was read').toEqual(['/clock']);
});
