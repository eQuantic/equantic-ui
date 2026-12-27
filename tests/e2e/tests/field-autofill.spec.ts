import { expect, test, type Page } from '@playwright/test';

// What a field asks to be filled with (#1762), in the page the server wrote and in the one the browser took over: a password
// manager reads the first as soon as it lands, and the second for as long as the page is open.

const field = (page: Page, name: string | RegExp) =>
  page.getByRole('textbox', typeof name === 'string' ? { name, exact: true } : { name });

const asked = { Email: 'email', Password: 'new-password', 'Confirm password': 'new-password' };

test.describe('with no script', () => {
  test.use({ javaScriptEnabled: false });

  test("the server's form says what each field is to be filled with", async ({ page }) => {
    await page.goto('/form');
    for (const [name, word] of Object.entries(asked))
      await expect(field(page, name)).toHaveAttribute('autocomplete', word);
  });
});

test('the form keeps saying it once somebody types in it, and an amount says nothing', async ({ page }) => {
  await page.goto('/form');
  const password = field(page, 'Password');
  await password.fill('long enough');
  await field(page, 'Confirm password').fill('long enough');
  await expect(password).toHaveValue('long enough');

  for (const [name, word] of Object.entries(asked))
    await expect(field(page, name)).toHaveAttribute('autocomplete', word);
  await expect(password).toHaveAttribute('type', 'password');
  await expect(field(page, /Team size/)).not.toHaveAttribute('autocomplete');
});
