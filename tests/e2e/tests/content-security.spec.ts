import { test, expect, type Page } from '@playwright/test';
import { hydration } from '../support/pages';

/**
 * The dashboard runs under the strict Content-Security-Policy the SDK writes (#1270), in a real
 * browser, and a single violation fails.
 *
 * The sample turns the policy on with `UseContentSecurityPolicy()` and states no source of its own:
 * every script and style the SDK writes carries the request's nonce (#1266), GTM's hosts are added by
 * the SDK (#1267), and the runtime stamps the style elements it creates (#1268). The browser is the
 * judge here, not a reading of the markup: it raises `securitypolicyviolation` for anything the policy
 * refuses, and this suite fails on the first one, naming the directive and what was blocked. Counting
 * that nothing was blocked is not enough, so the listener is installed before the page's first
 * script runs, and the policy itself is asserted on each response.
 */

/** Every violation the page raises from its first byte, as "directive refused source (sample)". */
async function watchViolations(page: Page): Promise<void> {
  await page.addInitScript(() => {
    const seen: string[] = [];
    (window as unknown as { __violations: string[] }).__violations = seen;
    document.addEventListener(
      'securitypolicyviolation',
      (event) => {
        const source = event.blockedURI || 'inline';
        seen.push(`${event.effectiveDirective} refused ${source} at ${event.sourceFile}:${event.lineNumber}` +
          (event.sample ? ` (${event.sample})` : ''));
      },
      true,
    );
  });
}

async function violationsOf(page: Page): Promise<string[]> {
  // A violation is reported asynchronously, after the work that caused it: give the page a moment.
  await page.waitForTimeout(500);
  // Taken out as read, so a client navigation reports only what it caused itself.
  return page.evaluate(() => (window as unknown as { __violations: string[] }).__violations.splice(0));
}

/**
 * The cultures the dashboard serves, read from the app rather than written here: its culture switcher offers each one,
 * and choosing an option writes the request culture's cookie through the app's own culture controller. The culture an
 * option chose is the one that cookie names (`uic=`); `onEach` hears it with what the switch itself raised while the
 * runtime re-rendered the open page into it, and the caller's load asserts the page it serves next is in it. A page
 * served in another culture goes through the server's localization, its strings and the cookie, so a policy proved on
 * the default page proves nothing about it (#2346, #2356).
 */
async function culturesThroughTheSwitcher(
  page: Page,
  onEach: (culture: string, raisedBySwitch: string[]) => Promise<void>,
): Promise<string[]> {
  const switcher = () => page.locator('[aria-haspopup="menu"]').filter({ hasText: /\S/ });
  await page.goto('/i18n');
  await hydration(page);
  // The other menus of the page open on an icon; the switcher's trigger names the language it is in.
  await expect(switcher(), 'the localization screen draws one culture switcher').toHaveCount(1);
  await switcher().click();
  const options = await page.getByRole('menuitem').count();
  expect(options, 'the switcher offers more than one culture').toBeGreaterThan(1);
  await page.keyboard.press('Escape');

  const cultures: string[] = [];
  for (let index = 0; index < options; index++) {
    await page.goto('/i18n');
    await hydration(page);
    await violationsOf(page); // the load of /i18n is the first test's
    const before = (await page.context().cookies()).find((cookie) => cookie.name === '.AspNetCore.Culture')?.value;
    await switcher().click();
    await page.getByRole('menuitem').nth(index).click();
    // The controller writes the cookie at once; the first option may be the culture the page is already in.
    let chosen = '';
    await expect.poll(async () => {
      const cookie = (await page.context().cookies()).find((each) => each.name === '.AspNetCore.Culture');
      if (!cookie || (index > 0 && cookie.value === before)) return '';
      chosen = /uic=([^|]+)/.exec(decodeURIComponent(cookie.value))?.[1] ?? '';
      return chosen;
    }, `choosing option ${index} writes the culture cookie`).not.toBe('');
    // The runtime re-renders the open page into the culture when its catalog arrives, which may be later, and sets
    // <html lang> at that point (Arabic mirrors the page with no reload). What the re-render raised is the switch's own,
    // and no other test switches, so it is collected only once it has landed.
    await expect.poll(() => page.evaluate(() => document.documentElement.lang), `/i18n re-renders into ${chosen}`)
      .toBe(chosen);
    await onEach(chosen, await violationsOf(page));
    cultures.push(chosen);
  }
  return cultures;
}

/** The dashboard's own routes, read from the navigation the home page draws. */
async function routesOf(page: Page): Promise<string[]> {
  await page.goto('/');
  await hydration(page);
  const hrefs = await page.locator('a[href^="/"]').evaluateAll((anchors) =>
    anchors.map((anchor) => (anchor as HTMLAnchorElement).getAttribute('href') ?? ''));
  return [...new Set(['/', ...hrefs.map((href) => href.split('#')[0].split('?')[0])])].filter(Boolean);
}

test.describe('The dashboard under the strict Content-Security-Policy', () => {
  test('every page is served with the policy, and loads with no violation', async ({ page }) => {
    test.setTimeout(180_000); // every screen of the dashboard, each a full load
    await watchViolations(page);
    const routes = await routesOf(page);
    expect(routes.length, 'the home page links the dashboard\'s screens').toBeGreaterThan(5);

    const offences: string[] = [];
    for (const route of routes) {
      const response = await page.goto(route);
      const policy = response?.headers()['content-security-policy'] ?? '';
      expect(policy, `${route} is served with the enforced policy`).toContain("'strict-dynamic'");
      // What the runtime writes as it adopts the page is the page's too.
      await hydration(page);
      for (const violation of await violationsOf(page)) offences.push(`${route}: ${violation}`);
    }

    expect(offences, 'a strict policy refuses nothing the SDK or the sample writes').toEqual([]);
  });

  test('client navigation through every screen raises no violation', async ({ page }) => {
    test.setTimeout(180_000);
    await watchViolations(page);
    const routes = await routesOf(page);

    // What the home page's own load raised is the home page's, not the first route's.
    const offences = (await violationsOf(page)).map((violation) => `/: ${violation}`);
    for (const route of routes.filter((route) => route !== '/')) {
      // A link the router owns: the page is not reloaded, so the runtime builds the screen, and the
      // styles and scripts it adds are judged by the policy the first document was served with.
      // A screen that does not draw the navigation is left for the home page, which links every
      // route, so no route is skipped in silence.
      // The route was read with its query and fragment cut off, so a link that carries one counts.
      const link = page.locator(`a[href="${route}"], a[href^="${route}?"], a[href^="${route}#"]`).first();
      if (await link.count() === 0) {
        await page.goto('/');
        await hydration(page);
        for (const violation of await violationsOf(page)) offences.push(`/: ${violation}`);
      }
      await expect(link, `${route} is linked from the page the navigation starts on`).toHaveCount(1);
      // A mark on this document: a click that reloaded the page would land in a new one without it,
      // and would prove a full load rather than the runtime's navigation.
      await page.evaluate(() => { (window as unknown as { __sameDocument?: true }).__sameDocument = true; });
      await link.click();
      // The path alone: a link that carries a query or a fragment lands on the route with it.
      await page.waitForURL((url) => url.pathname === route);
      expect(await page.evaluate(() => (window as unknown as { __sameDocument?: true }).__sameDocument),
        `${route} is reached without reloading the page`).toBe(true);
      for (const violation of await violationsOf(page)) offences.push(`${route}: ${violation}`);
    }

    expect(offences, 'the runtime adds nothing the policy refuses').toEqual([]);
  });

  test('the first page loads with no violation in every culture the app serves, by its cookie and by its URL', async ({ page }) => {
    test.setTimeout(240_000);
    await watchViolations(page);
    const offences: string[] = [];

    const load = async (url: string, carrier: string, culture?: string) => {
      const response = await page.goto(url);
      await hydration(page);
      const served = await page.evaluate(() => document.documentElement.lang);
      if (culture) expect(served, `${url} by ${carrier} is served in ${culture}`).toBe(culture);
      const policy = response?.headers()['content-security-policy'] ?? '';
      expect(policy, `${url} in ${served} by ${carrier} is served with the enforced policy`).toContain("'strict-dynamic'");
      for (const violation of await violationsOf(page)) offences.push(`${url} in ${served} by ${carrier}: ${violation}`);
      return served;
    };

    // By the cookie the switcher writes: the first page, as a visitor who chose the language loads it next.
    const cultures = await culturesThroughTheSwitcher(page, async (culture, raisedBySwitch) => {
      for (const violation of raisedBySwitch) offences.push(`/i18n switching to ${culture}: ${violation}`);
      await load('/', 'the switcher\'s cookie', culture);
    });
    expect(new Set(cultures).size, `the switcher's options are distinct cultures: ${cultures.join(', ')}`).toBe(cultures.length);
    test.info().annotations.push({ type: 'cultures', description: cultures.join(', ') });

    // By the URL: the culture the request names, with no cookie to fall back on.
    await page.context().clearCookies();
    for (const culture of cultures) await load(`/?culture=${encodeURIComponent(culture)}`, 'the URL', culture);

    expect(offences, 'the policy refuses nothing on the first page, whatever its culture').toEqual([]);
  });
});
