import { expect, test } from '@playwright/test';

// On the hydration site: /customer-search, whose Server Action takes seconds and counts what stopped it.

/**
 * A page that cancels a Server Action's token ends the request, and the server stops the action (#3013). The
 * hydration site's /customer-search asks at each key and cancels the question before it. A word of one letter takes the
 * server three seconds, so a second letter meets it while it still searches.
 */
test('the next key stops the search before it, in the browser and on the server', async ({ page }) => {
  await page.goto('/customer-search');
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
  const asked: string[] = [];
  page.on('request', (request) => {
    if (request.url().includes('/api/_equantic/actions')) asked.push(request.postDataJSON().arguments);
  });
  const errors: string[] = [];
  page.on('pageerror', (error) => errors.push(error.message));

  const dropped = page.waitForEvent('requestfailed', (request) => request.url().includes('/api/_equantic/actions'));
  await page.getByRole('textbox', { name: 'Name' }).pressSequentially('an', { delay: 400 });
  expect((await dropped).failure()?.errorText).toContain('ERR_ABORTED');

  // Two of the seven hold "an": the action's own default, three at most, crossed with the call that left it out,
  // and the token did not cross at all.
  await expect(page.getByText('Ana Prado, André Nunes')).toBeVisible();
  expect(asked).toEqual([['a', 3], ['an', 3]]);

  // The server counts a search its token stopped, and the count comes with the next answer. The first key's was
  // stopped after the second's answer may have left, so another word asks for it.
  await expect(async () => {
    await page.getByRole('textbox', { name: 'Name' }).fill('');
    await page.getByRole('textbox', { name: 'Name' }).fill('loja');
    await expect(page.getByText(/^Searches the server stopped: [1-9]/)).toBeVisible({ timeout: 2_000 });
  }).toPass({ timeout: 15_000 });
  expect(errors).toEqual([]);
});
