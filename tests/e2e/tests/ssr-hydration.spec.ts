import { test, expect, type Page } from '@playwright/test';
import { parsable } from '../support/markup';
import { hydration, nextFrames } from '../support/pages';

/**
 * Write-once smoke suite against samples/DefaultUIDashboard — the THREE product guarantees
 * the e2e layer exists to prove on a real browser + real server:
 *
 *   1. Hydration by identity: the classes the client computes for the tree are byte-identical
 *      to the classes the SSR emitted (the atomic style engine's contract — adoption, not repaint).
 *   2. Adopted DOM is ALIVE: events attach to server-rendered markup (no dead buttons).
 *   3. The SPA router owns internal navigation: Link anchors navigate without a full reload.
 */

/**
 * The classes the page holds once it has hydrated, read from the server's markup. A served page carries every arm
 * of an adaptive node, each behind its media gate, and hydrates so; the browser then holds the arm the window's width
 * resolves (#1794, `openspec/specs/adaptive-layout`). A gate the window closes leaves with its arm, and the one it
 * opens stays as the arm's box, keyed by the arm's index, with its node's `display: contents` class in place of the
 * gate's (`one-arm.spec.ts` pins both halves). Every other element is the server's, class for class.
 */
async function heldFingerprint(page: Page, html: string): Promise<string[]> {
  return page.evaluate((markup) => {
    const app = new DOMParser().parseFromString(markup, 'text/html').querySelector('#app');
    if (!app) return [];
    const width = window.innerWidth;
    const at = (spelled: string) => Number(spelled.replace('_', '.'));
    // A gate's name spells its range (C# AdaptiveGates): compact until, medium from and until, expanded from.
    const open = (name: string): boolean | null => {
      let range = /^eq-vc(\d+(?:_\d+)?)$/.exec(name);
      if (range) return width < at(range[1]);
      range = /^eq-vm(\d+(?:_\d+)?)(?:-(\d+(?:_\d+)?))?$/.exec(name);
      if (range) return width >= at(range[1]) && (range[2] === undefined || width < at(range[2]));
      range = /^eq-vx(\d+(?:_\d+)?)$/.exec(name);
      if (range) return width >= at(range[1]);
      return null;
    };
    for (const element of Array.from(app.querySelectorAll('[class]'))) {
      // An arm already removed with its gate takes its elements with it.
      if (!element.isConnected) continue;
      const gate = Array.from(element.classList).find((name) => open(name) !== null);
      if (gate === undefined) continue;
      if (open(gate)) element.setAttribute('class', element.parentElement?.getAttribute('class') ?? '');
      else element.remove();
    }
    const out: string[] = [];
    for (const element of [app, ...Array.from(app.querySelectorAll('*'))]) {
      const classes = element.getAttribute('class');
      if (classes) out.push(classes.split(/\s+/).filter(Boolean).sort().join(' '));
    }
    return out;
  }, parsable(html));
}

/**
 * Lets the page settle the density it runs at before identity is asserted. A first visit is served at the
 * comfortable density, hydrates at it, and then switches the whole page at once to the one its pointer asks
 * for (a desktop mouse asks for the compact one), keeping it in the `eq-density` cookie the server renders at
 * from the next request on (#623, #688). That switch is a deliberate re-render after hydration, so a page
 * compared before the cookie exists differs from its own server markup in every control's size. Once the
 * cookie is there, the server and the browser build at one density and nothing switches.
 */
async function settleDensity(page: Page): Promise<void> {
  await page.goto('/');
  await hydration(page);
  await expect
    .poll(async () => (await page.context().cookies()).some((cookie) => cookie.name === 'eq-density'))
    .toBe(true);
}

test.describe('Write-once SSR + hydration', () => {
  test('hydration keeps the SSR class identity on the showroom', async ({ page }) => {
    // The whole tree — static AND the stateful/animated family — now adopts by identity. The three
    // divergences this test caught are fixed and pinned in unit tests: FlexNode's ES2022 `cross`
    // (vocabulary.spec.ts), the Spacer counterweight's B14 transition missing from the C# realizer
    // (WebRealizerTests), and eqc leaving an unset enum property `undefined` instead of its zero
    // member, which grew presence dots the SSR never emitted (vocabulary.spec.ts).

    await settleDensity(page);
    // The RAW server response, before any script runs — no race with the runtime boot. The page's own
    // request context sends the density cookie, as the browser's navigation below does.
    const response = await page.request.get('/');
    expect(response.status()).toBe(200);
    const ssrHtml = await response.text();
    const appStart = ssrHtml.indexOf('<div id="app"');
    expect(appStart).toBeGreaterThan(-1);
    expect(ssrHtml).toContain('data-ssr="true"');

    await page.goto('/');
    await page.waitForSelector('#app[data-ssr="true"]');
    await hydration(page);
    // The document holds one arm of each adaptive node from the frame after it hydrated.
    await nextFrames(page);

    const csrClasses = await page.evaluate(() => {
      const out: string[] = [];
      const app = document.querySelector('#app');
      if (!app) return out;
      if ((app as HTMLElement).className) {
        out.push((app as HTMLElement).className.split(/\s+/).filter(Boolean).sort().join(' '));
      }
      for (const el of app.querySelectorAll('*')) {
        if (el.getAttribute('class')) {
          out.push(el.getAttribute('class')!.split(/\s+/).filter(Boolean).sort().join(' '));
        }
      }
      return out;
    });

    // The server's markup, with the arm the window resolves held as the browser holds it after hydrating.
    expect(csrClasses).toEqual(await heldFingerprint(page, ssrHtml));
  });

  test('adopted DOM is interactive: the showroom segmented control switches', async ({ page }) => {
    // The flagship screen, not a toy counter: a SegmentedControl from the shared library, rendered
    // by the server and then adopted. Selection is asserted through the semantics the component
    // promises assistive tech, so a control that merely repaints the active pill without moving
    // selection still fails here.
    //
    // Those semantics are RADIO, not a pressed button: `SegmentedControl` sets
    // `Role = PressableRole.Radio` and wraps the options in a radiogroup (one Tab stop, arrows
    // between the options). This test asserted `getByRole('button')` + `aria-pressed` until the
    // component changed underneath it, and an explicit `role="radio"` overrides the implicit button
    // role — so the locator matched nothing and the suite had been failing here ever since.
    await page.goto('/');
    await hydration(page);

    const sevenDays = page.getByRole('radio', { name: '7d', exact: true }).first();
    const ninetyDays = page.getByRole('radio', { name: '90d', exact: true }).first();

    // The screen opens on 30d, so neither of these two starts selected.
    await expect(sevenDays).toHaveAttribute('aria-checked', 'false');
    await expect(ninetyDays).toHaveAttribute('aria-checked', 'false');

    await ninetyDays.click();

    await expect(ninetyDays).toHaveAttribute('aria-checked', 'true');
    await expect(sevenDays).toHaveAttribute('aria-checked', 'false');
  });

  test('the declarative (no-new) page hydrates by identity and stays alive', async ({ page }) => {
    // The factory surface has TWO independent implementations that must agree: SSR runs the real
    // C# `UI.Column(gap, [children])` through the WebRealizer, the client runs the TRANSPILED
    // `UI$column(12, [...])` twin. A divergence in either (the children landing as config instead
    // of add() calls, a default filled as null instead of the twin's own) shows up here as a class
    // mismatch or a dead button — nowhere earlier.
    await settleDensity(page);
    const response = await page.request.get('/declarative');
    expect(response.status()).toBe(200);
    const ssrHtml = await response.text();
    const appStart = ssrHtml.indexOf('<div id="app"');
    expect(appStart).toBeGreaterThan(-1);
    // The children the collection reached SSR at all — an empty container is the old silent bug.
    expect(ssrHtml).toContain('Count: 0');

    await page.goto('/declarative');
    await hydration(page);
    // The document holds one arm of each adaptive node from the frame after it hydrated.
    await nextFrames(page);

    const csrClasses = await page.evaluate(() => {
      const out: string[] = [];
      const app = document.querySelector('#app');
      if (!app) return out;
      if ((app as HTMLElement).className) {
        out.push((app as HTMLElement).className.split(/\s+/).filter(Boolean).sort().join(' '));
      }
      for (const el of app.querySelectorAll('*')) {
        if (el.getAttribute('class')) {
          out.push(el.getAttribute('class')!.split(/\s+/).filter(Boolean).sort().join(' '));
        }
      }
      return out;
    });
    // The server's markup, with the arm the window resolves held as the browser holds it after hydrating.
    expect(csrClasses).toEqual(await heldFingerprint(page, ssrHtml));

    const count = page.getByText(/Count: -?\d+/).first();
    await page.getByRole('button', { name: 'Up' }).first().click();
    await expect(count).toHaveText('Count: 1');
    await page.getByRole('button', { name: 'Down' }).first().click();
    await page.getByRole('button', { name: 'Down' }).first().click();
    await expect(count).toHaveText('Count: -1');
  });

  test("a table's cells keep the ids the server gave them, one element each", async ({ page }) => {
    // A cell's id is what names it to a reader (`aria-labelledby`, `aria-owns`), scoped by the table's
    // place in the tree, which both producers follow the same way (#1115): the scopes the server's first
    // pass wrote are the scopes after hydration, and no id names two elements.
    const scopes = (ids: string[]) => [...new Set(ids.map((id) => id.split('-')[2]))].sort();
    const response = await page.request.get('/sheet');
    expect(response.status()).toBe(200);
    const ssrHtml = await response.text();
    const ssrIds = [...ssrHtml.matchAll(/ id="(eq-tcell-[^"]+)"/g)].map((m) => m[1]);
    expect(ssrIds.length).toBeGreaterThan(0);
    expect(new Set(ssrIds).size).toBe(ssrIds.length);

    await page.goto('/sheet');
    await hydration(page);
    await nextFrames(page);
    await expect(page.getByRole('grid', { name: 'Spreadsheet' })).toBeVisible();
    const ids = await page.evaluate(() =>
      [...document.querySelectorAll('[id^="eq-tcell-"]')].map((element) => element.id),
    );

    expect(ids.length).toBeGreaterThan(0);
    expect(new Set(ids).size).toBe(ids.length);
    expect(scopes(ids)).toEqual(scopes(ssrIds));
  });

  test('Link navigation is SPA (no full reload)', async ({ page }) => {
    // The console's layout draws a sidebar of real <a href> Links around every screen, the showroom
    // '/' among them. Every destination it advertises is a screen this sample declares — a link
    // to a route with no page is a legitimate SERVER round-trip (the 404 needs a real status), so
    // pointing this test at one would assert the opposite of what it is named for.
    await page.goto('/');
    await hydration(page);

    // A full document reload would wipe this marker; SPA navigation keeps it.
    await page.evaluate(() => {
      (window as unknown as { __eqNavProbe: number }).__eqNavProbe = 42;
    });

    await page.getByRole('link', { name: 'Spreadsheet' }).first().click();
    await page.waitForURL('**/sheet');

    // Assert on what ONLY the destination has. "Spreadsheet" is also the label of the nav item just
    // clicked, so matching the text passes on the outgoing sidebar while the swap is still in flight
    // — green whether or not the page ever arrives. The sheet's grid is named the same and is no link.
    // Its hint copy changed with #1072 and failed this case for it, so the role is what is asked (#1369).
    await expect(page.getByRole('grid', { name: 'Spreadsheet' })).toBeVisible();

    const probe = await page.evaluate(
      () => (window as unknown as { __eqNavProbe?: number }).__eqNavProbe,
    );
    expect(probe).toBe(42);
  });

  test('a link to an undeclared route still lands on the 404 screen', async ({ page }) => {
    // The other half of the routing contract, and the reason the test above had to move: a route
    // with no page is served by the SERVER with a true 404 status, not painted client-side. This
    // pins that the fallback screen is reached and the status is honest.
    const response = await page.request.get('/no-such-screen');
    expect(response.status()).toBe(404);

    await page.goto('/no-such-screen');
    await hydration(page);
    await expect(page.getByText('This console has no such screen.').first()).toBeVisible();
  });
});
