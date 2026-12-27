import { expect, test, type Page } from '@playwright/test';
import { hydration } from '../support/pages';

/**
 * What the server loaded stays with the component it was loaded for (#2677). The dashboard's /server-data serves one
 * list twice, with a key on every row and with none, and each row counts its stock on the server, which the browser
 * cannot do again. The browser asked for a row's count by the place it stood in, so a list that changed showed the
 * wrong rows: a removed first row stayed on the page, and a reversed list did not move. The page's bench hands a list
 * to a component that loads (#2942) and draws another the server loaded, which the reader changes (#2943).
 */
async function lists(page: Page): Promise<{ keyed: string[]; plain: string[] }> {
  const rows = (await page.getByText(/ in stock/).allTextContents()).map((text) => text.trim());
  return { keyed: rows.slice(0, rows.length / 2), plain: rows.slice(rows.length / 2) };
}

const both = (rows: string[]) => ({ keyed: rows, plain: rows });

const served = both(['Bolts: 120 in stock, picked', 'Nuts: 80 in stock', 'Washers: 45 in stock']);

const press = (page: Page, name: string) => page.getByRole('button', { name, exact: true }).click();

async function open(page: Page, path: string): Promise<void> {
  await page.goto(path);
  await hydration(page);
}

test('the rows left after the first one is removed keep their own data (#2677)', async ({ page }) => {
  await open(page, '/server-data');
  expect(await lists(page), 'as the server wrote it, hydrated').toEqual(served);

  await press(page, 'Remove the first');
  await expect.poll(() => lists(page)).toEqual(both(['Nuts: 80 in stock', 'Washers: 45 in stock']));
});

test('a list that is reversed, extended and marked keeps what was loaded for each row (#2677)', async ({ page }) => {
  await open(page, '/server-data');

  await press(page, 'Reverse');
  await expect
    .poll(() => lists(page))
    .toEqual(both(['Washers: 45 in stock', 'Nuts: 80 in stock', 'Bolts: 120 in stock, picked']));

  // The server never saw the screws: a key says so, and without one the row keeps what its place held.
  await press(page, 'Add screws first');
  await expect.poll(() => lists(page)).toEqual({
    keyed: ['Screws: 0 in stock', 'Washers: 45 in stock', 'Nuts: 80 in stock', 'Bolts: 120 in stock, picked'],
    plain: ['Screws: 45 in stock', 'Washers: 45 in stock', 'Nuts: 80 in stock', 'Bolts: 120 in stock, picked'],
  });

  // A mark is the page's to give, and a row keeps its count beside it.
  await press(page, 'Reverse');
  await expect.poll(async () => (await lists(page)).keyed[0]).toBe('Bolts: 120 in stock, picked');
  await press(page, 'Pick the last');
  await expect.poll(async () => (await lists(page)).keyed).toEqual([
    'Bolts: 120 in stock',
    'Nuts: 80 in stock',
    'Washers: 45 in stock',
    'Screws: 0 in stock, picked',
  ]);
  expect((await lists(page)).plain.slice(0, 3)).toEqual(['Bolts: 120 in stock', 'Nuts: 80 in stock', 'Washers: 45 in stock']);
});

test('a layout that builds during a navigation keeps the bar of the page on screen, with its data (#2770, #3145)', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 800 });
  await open(page, '/stock/bolts');
  const bar = page.getByText(/, shelf /);
  await expect(bar).toHaveText('bolts, shelf 4');

  // The next page's data stays on its way until the layout has built, after the address has moved.
  let arrive = () => {};
  const held = new Promise<void>((resolve) => (arrive = resolve));
  await page.route('**/stock/nuts', async (route) => {
    await held;
    await route.continue();
  });
  await page.getByRole('link', { name: 'Nuts', exact: true }).click();
  await expect(page).toHaveURL(/\/stock\/nuts$/);
  await press(page, 'Navigation');
  await expect(page.getByRole('dialog'), 'the layout has built').toBeVisible();
  await expect(bar, 'the item is the one of the page on screen').toHaveText('bolts, shelf 4');

  arrive();
  await expect(bar).toHaveText('nuts, shelf 7');
});

test('the rows arrive the same by a link from another screen (#2677)', async ({ page }) => {
  await open(page, '/');
  await page.evaluate(() => {
    const link = document.querySelector<HTMLAnchorElement>('a[href="/server-data"]');
    if (!link) throw new Error('no link to /server-data on the page');
    link.click();
  });
  await expect.poll(() => lists(page)).toEqual(served);

  await press(page, 'Remove the first');
  await expect.poll(() => lists(page)).toEqual(both(['Nuts: 80 in stock', 'Washers: 45 in stock']));
});

const line = (page: Page, start: string) =>
  page
    .getByText(new RegExp(`^${start}`))
    .first()
    .textContent();

test('what a component adds to the list its page handed it reaches the page (#2942)', async ({ page }) => {
  await open(page, '/server-data');
  expect(await line(page, 'A crate to')).toBe('A crate to Lisbon: Bolts');

  await press(page, 'Pack nuts');
  await expect.poll(() => line(page, 'A crate to')).toBe('A crate to Lisbon: Bolts, Nuts');
  expect(await line(page, 'On the bench')).toBe('On the bench: Bolts, Nuts');

  // Put away and taken out again, it finds where it goes by the list it was handed, which has changed since.
  await press(page, 'Put the crate and the pick list away');
  await expect(page.getByText(/^A crate to/)).toHaveCount(0);
  await press(page, 'Take the crate and the pick list out');
  await expect.poll(() => line(page, 'A crate to')).toBe('A crate to Lisbon: Bolts, Nuts');
});

test('a list the server loaded comes back as it was loaded, whatever was done to it (#2943)', async ({ page }) => {
  await open(page, '/server-data');
  expect(await line(page, 'Left to pick')).toBe('Left to pick: Bolts, Nuts, Washers');

  await press(page, 'Cross off the first');
  await expect.poll(() => line(page, 'Left to pick')).toBe('Left to pick: Nuts, Washers');

  await press(page, 'Put the crate and the pick list away');
  await expect(page.getByText(/^Left to pick/)).toHaveCount(0);
  await press(page, 'Take the crate and the pick list out');
  await expect.poll(() => line(page, 'Left to pick')).toBe('Left to pick: Bolts, Nuts, Washers');
});
