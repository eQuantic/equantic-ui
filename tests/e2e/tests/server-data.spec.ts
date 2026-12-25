import { expect, test, type Page } from '@playwright/test';

/**
 * What the server loaded stays with the component it was loaded for (#2677). The dashboard's /server-data serves one
 * list twice, with a key on every row and with none, and each row counts its stock on the server, which the browser
 * cannot do again. The browser asked for a row's count by the place it stood in, so a list that changed showed the
 * wrong rows: a removed first row stayed on the page, and a reversed list did not move.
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
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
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
