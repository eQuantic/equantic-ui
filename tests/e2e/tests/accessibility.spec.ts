import { test, expect, type Page } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';

/**
 * Every route of the dashboard sample, read by axe as the first document of a fresh page (#2319).
 *
 * axe finds what a reader meets wrong in the markup a page holds once it has drawn: a role whose children it does not
 * allow, a control inside a control, a header with nothing to say, a page with no main landmark. The SDK lowers every
 * component the sample shows, so a finding here is almost always the SDK's, and one the web harness cannot see, since it
 * reads the markup it is handed rather than the rules a browser applies to it. Each route is held to the violations
 * `known` names for it, by rule: a new one fails, and so does one that is gone, whose line the fix removes.
 */

/** Why a rule is still failed, and the issue whose fix removes it: one reason per rule and cause. */
const reason = {
  rows: '#2431: a row owns its cells by aria-owns (#1081); Chromium and VoiceOver build the row tree, axe applies no re-parenting',
  main: '#2436: the vocabulary has no landmark node yet, so no page has a main landmark',
  region: '#2436: with no landmark node, every block of a page stands outside one',
  heading: "#2437: the sample's pages have no level-one heading",
  railName: "#2437: the sample's rail link is labelled without the badge it shows",
  minimum: "#2437: the sample's Minimum field has no title",
  checkboxes: "#2432: a data table's selection checkboxes have no name",
  agreed: "#2437: the sample's /i18n checkbox is unlabelled",
  scrollers: '#2433: a scroll view that holds nothing focusable takes no place in the Tab order',
  hiddenFocus: '#2434: the code diff hides content the keyboard still reaches',
  contrast: "#2435: a code token's colour on a diff's inserted line holds 3.63:1",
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
  '/': { ...layout, 'button-name': reason.checkboxes, label: reason.minimum, 'label-title-only': reason.minimum },
  '/404': layout,
  '/azulejo': layout,
  '/board': layout,
  '/charts': layout,
  '/clock': layout,
  '/code': layout,
  '/colors': layout,
  '/declarative': layout,
  '/desk': { ...layout, 'scrollable-region-focusable': reason.scrollers },
  '/diff': { ...layout, 'aria-hidden-focus': reason.hiddenFocus, 'color-contrast': reason.contrast },
  '/files': layout,
  '/form': layout,
  '/frames': layout,
  '/frames/inside': layout,
  '/gestures': layout,
  '/header': layout,
  '/i18n': { ...layout, 'button-name': reason.agreed, 'scrollable-region-focusable': reason.scrollers },
  '/identity': layout,
  '/layout': layout,
  '/live': layout,
  '/map': layout,
  '/markdown': { 'landmark-one-main': reason.main, region: reason.region, 'label-content-name-mismatch': reason.railName },
  '/passkeys': layout,
  '/recovery-codes': layout,
  '/rows': { ...layout, 'scrollable-region-focusable': reason.scrollers },
  '/server-data': layout,
  '/sheet': { ...layout, 'aria-required-children': reason.rows },
  '/sheet-goldens': { ...layout, 'aria-required-children': reason.rows },
  '/table': { ...layout, 'aria-required-children': reason.rows },
  '/ticker': layout,
  '/uploads': layout,
  '/week': layout,
};

/** The routes the sample's route table names without a parameter, read the way the browser reads them. */
async function routesOf(page: Page): Promise<string[]> {
  await page.goto('/');
  const routes = await page.evaluate(
    () => (window as unknown as { __EQ_CONFIG: { routes: { pattern: string }[] } }).__EQ_CONFIG.routes.map((route) => route.pattern),
  );
  return routes.filter((pattern) => !pattern.includes('{'));
}

/** Waits until the page says it adopted the server's markup, and has drawn the frame after it. Not until the network is
 * idle: a page that streams the server's events (/live) never is. */
async function drawn(page: Page): Promise<void> {
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
  await page.evaluate(() => new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve))));
}

test('every route is read by axe with no violation but the ones it names (#2319)', async ({ browser, page: listing, baseURL }) => {
  test.setTimeout(600_000);
  const routes = await routesOf(listing);
  expect(routes.length).toBeGreaterThan(10);

  const found: Record<string, string[]> = {};
  const details: string[] = [];
  for (const route of routes) {
    // A fresh context per route, as the first document of a fresh page, which axe needs the page to come from.
    const context = await browser.newContext({ baseURL });
    const page = await context.newPage();
    await page.goto(route);
    await drawn(page);
    const results = await new AxeBuilder({ page }).analyze();
    const rules = results.violations.map((violation) => violation.id).sort();
    if (rules.length > 0) found[route] = rules;
    for (const violation of results.violations) {
      details.push(`${route} ${violation.impact} ${violation.id}: ${violation.nodes.length} node(s), first ` +
        `${violation.nodes[0]?.target.join(' ')} | ${violation.nodes[0]?.failureSummary?.replace(/\s+/g, ' ')}`);
    }
    await context.close();
  }

  const expected = Object.fromEntries(Object.entries(known).map(([route, rules]) => [route, Object.keys(rules).sort()]));
  expect(found, details.join('\n')).toEqual(expected);
});
