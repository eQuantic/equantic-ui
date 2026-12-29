import { test, expect, type Page } from '@playwright/test';
import { hydration, nextFrames, notAdopted, open } from '../support/pages';

// On the hydration site: /search, /ledger, /snippet, /basket and /sign-in, pages that keep an object of their own.

/**
 * What a page keeps beside what its prefetch loads works in a real browser from the first pass (#2922): a focus node, a sheet,
 * a code editor, a form with a rule and an object of a class of the app's. Each page (`tests/HydrationSite`) uses its own once it is mounted and throws when it is
 * not whole, so an error the page leaves is the first thing asked. Then a person's keys and pointer use it, which
 * `HydrationAssertTests`, with no layout and no real focus, cannot.
 */

const errors: string[] = [];

/** Opens `route`, waits until the runtime has adopted it, and holds that the page left no error behind. */
async function adopted(page: Page, route: string): Promise<void> {
  errors.length = 0;
  page.on('pageerror', (error) => errors.push(error.message));
  await open(page, route);
  expect(notAdopted(route, await hydration(page))).toBeNull();
  await nextFrames(page);
  expect(errors, `${route} uses what it holds once it is mounted`).toEqual([]);
}

test('a focus node takes the keyboard where the page asks, and hands it on', async ({ page }) => {
  await adopted(page, '/search');
  await expect(page.getByText('The keyboard is on Lisbon.')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Lisbon' })).toBeFocused();

  await page.getByRole('button', { name: 'Porto' }).click();
  await expect(page.getByText('The keyboard is on Porto.')).toBeVisible();
  // The field's own node hears the pointer, and hands the keyboard to the first result again.
  await page.getByRole('textbox').click();
  await expect(page.getByRole('button', { name: 'Lisbon' })).toBeFocused();
  // The second result is one Tab does not stop at, which its node says.
  await page.keyboard.press('Tab');
  await expect(page.getByRole('button', { name: 'Porto' })).not.toBeFocused();
  expect(errors).toEqual([]);
});

test('a sheet takes an entry from the keyboard and undoes it', async ({ page }) => {
  await adopted(page, '/ledger');
  const rent = page.getByText('Rent', { exact: true });
  await expect(rent).toBeVisible();

  // The active cell's own mark lies over its text, so the pointer is sent where the text is.
  await rent.click({ force: true });
  await page.keyboard.press('ArrowRight');
  await page.keyboard.type('900');
  await page.keyboard.press('Enter');
  const amount = page.getByText('900', { exact: true });
  await expect(amount).toBeVisible();
  await page.keyboard.press('ControlOrMeta+z');
  await expect(amount).toHaveCount(0);
  await expect(rent).toBeVisible();
  expect(errors).toEqual([]);
});

test('an editor takes text from the keyboard and undoes it', async ({ page }) => {
  await adopted(page, '/snippet');
  await expect(page.getByText('2 lines')).toBeVisible();

  await page.getByRole('textbox', { name: 'Snippet' }).focus();
  await page.keyboard.press('Enter');
  await expect(page.getByText('3 lines')).toBeVisible();
  await page.keyboard.press('ControlOrMeta+z');
  await expect(page.getByText('2 lines')).toBeVisible();
  expect(errors).toEqual([]);
});

test('an object of the app goes on from what the server loaded', async ({ page }) => {
  await adopted(page, '/basket');
  await expect(page.getByText('Ada has 0, 0 added here.')).toBeVisible();

  await page.getByRole('button', { name: 'Add tea' }).click();
  await page.getByRole('button', { name: 'Add tea' }).click();
  await expect(page.getByText('Ada has 2, 2 added here.')).toBeVisible();
  await expect(page.getByText('tea', { exact: true })).toHaveCount(2);
  expect(errors).toEqual([]);
});

test('a form refuses what its rule refuses, and takes the rest', async ({ page }) => {
  await adopted(page, '/sign-in');
  const email = page.getByRole('textbox', { name: 'Email' });
  await expect(email).toHaveValue('ada@example.com');

  await email.fill('');
  await email.blur();
  await expect(page.getByText('Say who you are.')).toBeVisible();
  await email.fill('grace@example.com');
  await expect(page.getByText('Say who you are.')).toHaveCount(0);
  expect(errors).toEqual([]);
});
