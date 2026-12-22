import { expect, test, type Page } from '@playwright/test';

/**
 * What the server loaded stays with the component it was loaded for (#2677). The dashboard's /server-data serves a
 * keyed list whose rows each count their stock on the server, which the browser cannot do again. The browser asked for
 * a row's count by the place it stood in, so a list that changed showed the wrong rows: a removed first row stayed on
 * the page, and a reversed list did not move.
 */
async function rows(page: Page): Promise<string[]> {
  return (await page.getByText(/ in stock/).allTextContents()).map((text) => text.trim());
}

const served = ['Bolts: 120 in stock, picked', 'Nuts: 80 in stock', 'Washers: 45 in stock'];

test('a keyed list keeps what the server loaded for each row, whatever the page does to it (#2677)', async ({ page }) => {
  await page.goto('/server-data');
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
  expect(await rows(page), 'as the server wrote it, hydrated').toEqual(served);

  const press = (name: string) => page.getByRole('button', { name, exact: true }).click();

  await press('Reverse');
  await expect.poll(() => rows(page)).toEqual(['Washers: 45 in stock', 'Nuts: 80 in stock', 'Bolts: 120 in stock, picked']);

  await press('Remove the first');
  await expect.poll(() => rows(page)).toEqual(['Nuts: 80 in stock', 'Bolts: 120 in stock, picked']);

  await press('Add screws first');
  await expect.poll(() => rows(page)).toEqual(['Screws: 0 in stock', 'Nuts: 80 in stock', 'Bolts: 120 in stock, picked']);

  await press('Reverse');
  await press('Pick the last');
  await expect.poll(() => rows(page)).toEqual(['Bolts: 120 in stock', 'Nuts: 80 in stock', 'Screws: 0 in stock, picked']);
});

test('the rows arrive the same by a link from another screen (#2677)', async ({ page }) => {
  await page.goto('/');
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
  await page.evaluate(() => {
    const link = document.querySelector<HTMLAnchorElement>('a[href="/server-data"]');
    if (!link) throw new Error('no link to /server-data on the page');
    link.click();
  });
  await expect.poll(() => rows(page)).toEqual(served);

  await page.getByRole('button', { name: 'Remove the first', exact: true }).click();
  await expect.poll(() => rows(page)).toEqual(['Nuts: 80 in stock', 'Washers: 45 in stock']);
});
