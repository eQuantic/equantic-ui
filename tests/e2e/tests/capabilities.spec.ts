import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { test, expect, type Page } from '@playwright/test';
import { hydration, open } from '../support/pages';

/**
 * A page downloads the capabilities it asks for and no other (#2340), and the surfaces it draws and no other (#2341), judged by
 * the modules the browser fetched.
 *
 * What a browser can do is read from the manifest of the set the sample serves, so a capability added to the runtime is in this
 * case the day it arrives. The build's own tests read the graph eqc wrote; this one reads what the browser requested, which is
 * where a module the boot or another module brings along would show.
 */

const manifest = JSON.parse(readFileSync(
  join(__dirname, '../../../samples/DefaultUIDashboard/wwwroot/_equantic/runtime/runtime.modules.json'), 'utf8')) as
  { capabilities: Record<string, { class: string; file: string }>; imports: Record<string, string[]> };

/** The classes a browser answers the SDK's capabilities with, each a module of the set of its own name. */
const realizations = new Set(Object.values(manifest.capabilities).map((capability) => capability.class));

/** The names of the set's modules the page at `route` fetched, once it is on screen and idle. */
async function modulesOf(page: Page, route: string): Promise<string[]> {
  await open(page, route);
  await hydration(page);
  await page.waitForLoadState('load');
  return page.evaluate(() => performance.getEntriesByType('resource')
    .map((entry) => /\/_equantic\/runtime\/[0-9a-f]{16}\/(.+)\.js$/.exec(new URL(entry.name).pathname)?.[1])
    .filter((name): name is string => name !== undefined));
}

test('the manifest says what a browser can do', () => {
  expect(realizations.size, 'an empty list would pass every case below').toBeGreaterThan(20);
});

for (const [route, asked] of [
  ['/live', ['WebServerEvents']],
  ['/clock', ['WebAppLifecycle', 'WebClock']],
  ['/passkeys', ['WebClock', 'WebPasskeys']],
  ['/header', []],
] as const) {
  test(`${route} fetches ${asked.length ? asked.join(' and ') : 'no capability'}`, async ({ page }) => {
    const modules = await modulesOf(page, route);

    expect(modules, 'the page runs from the set').toContain('runtime');
    expect(modules.filter((module) => realizations.has(module)).sort()).toEqual([...asked]);
  });
}

test('the page that asks for the events of the server receives them', async ({ page }) => {
  await open(page, '/live');

  await expect(page.getByText(/ \(#\d+\)$/), 'a quote arrived as the record the server wrote').toBeVisible();
  await expect(page.getByText(/^[1-9]\d* received, connected/)).toBeVisible();
});

test('a page with no table fetches no table, and the one that draws it does', async ({ page }) => {
  expect(await modulesOf(page, '/table')).toContain('TableView');
  expect(await modulesOf(page, '/header')).not.toContain('TableView');
});
