import { test, expect, type Page } from '@playwright/test';
import { hydration } from '../support/pages';

/**
 * A Server Action refuses an argument its DataAnnotations refuse, and the form shows the verdict (#1984). The
 * dashboard's /form page submits a Registration whose NotRegistered rule only the server can answer: the browser's
 * own rules pass ana@equantic.tech, the server answers 400 with .NET's validation problem, and the message lands on
 * the Email field with no line of the page's.
 */

const field = (page: Page, name: string) => page.getByRole('textbox', { name, exact: true });

async function fill(page: Page, email: string) {
  await field(page, 'Email').fill(email);
  await field(page, 'Password').fill('long enough');
  await field(page, 'Confirm password').fill('long enough');
}

test("the server's refusal lands on the field it names", async ({ page }) => {
  await page.goto('/form');
  await hydration(page);
  await fill(page, 'ana@equantic.tech');

  const answer = page.waitForResponse((response) => response.url().includes('/api/_equantic/actions'));
  await page.getByRole('button', { name: 'Create account' }).click();
  const response = await answer;

  // The refusal is .NET's own shape, and the action never ran.
  expect(response.status()).toBe(400);
  expect(response.headers()['content-type']).toContain('application/problem+json');
  const problem = await response.json();
  // A model argument's errors are keyed by the path from it, as Microsoft.Extensions.Validation keys them.
  expect(Object.keys(problem.errors)).toEqual(['Email']);

  // The message is on the Email field: shown under it, read as its description, and the field says it is invalid.
  // The account was not created.
  await expect(page.getByText('That address is already registered.').filter({ visible: true })).toHaveCount(1);
  await expect(field(page, 'Email')).toHaveAccessibleDescription(/That address is already registered\./);
  await expect(field(page, 'Email')).toHaveAttribute('aria-invalid', 'true');
  await expect(page.getByText(/^Welcome, /)).toHaveCount(0);
});

test('an address the server accepts creates the account', async ({ page }) => {
  await page.goto('/form');
  await hydration(page);
  await fill(page, 'bea@equantic.tech');

  const answer = page.waitForResponse((response) => response.url().includes('/api/_equantic/actions'));
  await page.getByRole('button', { name: 'Create account' }).click();

  expect((await answer).status()).toBe(200);
  await expect(page.getByText('Welcome, bea@equantic.tech.')).toBeVisible();
  await expect(page.getByText('That address is already registered.')).toHaveCount(0);
});
