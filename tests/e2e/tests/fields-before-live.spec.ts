import { expect, test, type Page } from '@playwright/test';
import { hydration, open } from '../support/pages';

// On the hydration site: /order, a form filled in before its page is live, and /extras, the browser's own controls.
// Firefox too: each engine says what a control shows that nobody touched, and drops the focus of what is replaced.

/**
 * The server's fields are on screen as soon as the document arrives, and the page's module comes when the network brings it
 * (#2874). Each case holds that module back, uses the fields as a person does, and lets it through.
 */
async function openHeldBack(page: Page, route: string, module: string): Promise<() => Promise<void>> {
  let letThrough = () => {};
  const held = new Promise<void>((resolve) => (letThrough = resolve));
  await page.route(`**/_equantic/${module}.js*`, async (request) => {
    await held;
    await request.continue();
  });
  // The module is part of the page's load, so what is waited for is the server's markup.
  await page.goto(route, { waitUntil: 'commit' });
  await page.locator('body *').first().waitFor({ state: 'attached' });
  return async () => {
    letThrough();
    expect((await hydration(page)).hydrated).toBe(true);
  };
}

test('what is typed before the page is live is what the page holds', async ({ page }) => {
  const live = await openHeldBack(page, '/order', 'OrderPage');
  await page.getByLabel('Name').fill('Ada Lovelace');
  // The note's field is drawn again as the page comes up, under who is typing in it.
  await page.getByLabel('A note to the courier who brings it').pressSequentially('Ring');
  await expect(page.getByText('The page holds: , , .')).toBeVisible();

  await live();
  await expect(page.getByText('The page holds: Ada Lovelace, , Ring.')).toBeVisible();
  await page.keyboard.type(' twice');
  await expect(page.getByText('The page holds: Ada Lovelace, , Ring twice.')).toBeVisible();

  await page.getByRole('button', { name: 'Count 0' }).click();
  await expect(page.getByRole('button', { name: 'Count 1' })).toBeVisible();
  await expect(page.getByLabel('Name')).toHaveValue('Ada Lovelace');
  await expect(page.getByLabel('City')).toHaveValue('');
  await expect(page.getByLabel('A note to the courier who brings it')).toHaveValue('Ring twice');
});

test("each of the browser's own controls says what was done with it, and nothing where nobody did", async ({ page }) => {
  const live = await openHeldBack(page, '/extras', 'ExtrasPage');
  await page.getByLabel('wrap').check();
  await page.getByLabel('news').uncheck();
  await page.getByLabel('candles').fill('8');
  await page.getByLabel('photo').setInputFiles({ name: 'cake.png', mimeType: 'image/png', buffer: Buffer.from('cake') });
  await page.getByLabel('language').selectOption('second');
  // Listened to only now: what the person's own gestures said is past.
  await page.evaluate(() => {
    const said: string[] = [];
    (window as unknown as { said: string[] }).said = said;
    for (const event of ['input', 'change'])
      document.addEventListener(event, ({ target }) => said.push(`${(target as Element).id} ${event}`));
  });

  await live();
  expect(await page.evaluate(() => (window as unknown as { said: string[] }).said)).toEqual(
    ['wrap', 'news', 'candles', 'photo', 'language'].flatMap((id) => [`${id} input`, `${id} change`]),
  );
  await expect(page.getByLabel('wrap')).toBeChecked();
  await expect(page.getByLabel('news')).not.toBeChecked();
  await expect(page.getByLabel('language')).toHaveValue('second');
});
