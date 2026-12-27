import { test, expect, type Page } from '@playwright/test';
import { hydration } from '../support/pages';

/**
 * The focus of what takes text, moved from code (#1900): the dashboard's `/focus/fields` screen, whose fields, editor and sheet
 * are each held by a `FocusNode`. Photon drives the same screen, compiled from the same file, with the same keys
 * (`FieldFocusHostTests`).
 *
 * What is held here is what only a browser answers: where the caret lands, what typing next writes, what the browser's own Tab
 * selects, and that the first field had the keyboard before any script ran.
 */
// Firefox too: a script's focus and the browser's own Tab leave the caret where each engine puts it (#1900).

const ROUTE = '/focus/fields';

async function open(page: Page): Promise<void> {
  await page.setViewportSize({ width: 1280, height: 900 });
  await page.goto(ROUTE);
  await hydration(page);
}

const keyboardLine = (page: Page) => page.getByRole('group', { name: 'Keyboard', exact: true });
const field = (page: Page, name: string) => page.getByRole('textbox', { name, exact: true });
const button = (page: Page, name: string) => page.getByRole('button', { name, exact: true });

test('a field the server\'s page focused has its caret at the end, and Enter asks for the next one by name', async ({ page }) => {
  await open(page);
  await expect(field(page, 'First name')).toBeFocused();
  await expect(keyboardLine(page), 'its node heard it, whoever moved it').toHaveText('The keyboard is on the first name.');
  await page.keyboard.type(' L');
  await expect(field(page, 'First name')).toHaveValue('Ada L');

  await page.keyboard.press('Enter');
  await expect(field(page, 'Last name')).toBeFocused();
  await expect(keyboardLine(page)).toHaveText('The keyboard is on the last name.');
  await page.keyboard.type('Lovelace');
  await expect(field(page, 'Last name')).toHaveValue('Lovelace');
});

test('the first field has the keyboard as the page is parsed, before any script runs', async ({ browser, baseURL }) => {
  const context = await browser.newContext({ javaScriptEnabled: false, baseURL });
  try {
    const page = await context.newPage();
    await page.goto(ROUTE);
    // No script of the page runs. The engine gives an `autofocus` the keyboard with a frame it draws, which may be after
    // the page's `load`, so the keys wait for it.
    await expect(page.locator('input').first()).toBeFocused();
    await page.keyboard.type('x');
    expect(await page.locator('input').first().inputValue()).toContain('x');
  } finally {
    await context.close();
  }
});

test('Tab selects what a field holds, and goes past a disabled one until it is enabled', async ({ page }) => {
  await open(page);
  await field(page, 'Last name').fill('Byron');
  await field(page, 'First name').click();
  await page.keyboard.press('Tab');
  await expect(field(page, 'Last name')).toBeFocused();
  await page.keyboard.type('King');
  await expect(field(page, 'Last name'), 'what Tab lands on is replaced by what is typed').toHaveValue('King');

  const box = page.getByRole('checkbox', { name: 'Has a nickname' });
  await page.keyboard.press('Tab');
  await expect(box).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(field(page, 'Code'), 'the nickname is disabled').toBeFocused();

  await box.click();
  await expect(field(page, 'Nickname'), 'enabled and asked for in one press').toBeFocused();
  await page.keyboard.type('Countess');
  await expect(field(page, 'Nickname')).toHaveValue('Countess');
});

test('a field asked for again has the caret where the person left it', async ({ page }) => {
  await open(page);
  await field(page, 'Last name').click();
  await page.keyboard.type('abcd');
  await page.keyboard.press('ArrowLeft');
  await page.keyboard.press('ArrowLeft');
  await field(page, 'First name').click();
  await page.keyboard.press('Enter');
  await expect(field(page, 'Last name')).toBeFocused();
  await page.keyboard.type('-');
  await expect(field(page, 'Last name')).toHaveValue('ab-cd');
});

test('a field shown by a press takes the keyboard with its text selected, and one that appears while typing does not', async ({ page }) => {
  await open(page);
  await button(page, 'Rename').click();
  await expect(field(page, 'File name')).toBeFocused();
  await page.keyboard.type('Main.cs');
  await page.keyboard.press('Enter');
  await expect(page.getByRole('group', { name: 'File', exact: true })).toHaveText('Main.cs');

  await field(page, 'Code').click();
  await page.keyboard.type('123');
  await expect(field(page, 'Note')).toBeVisible();
  await page.keyboard.type('4');
  await expect(field(page, 'Code'), 'somebody is typing here').toBeFocused();
  await expect(field(page, 'Code')).toHaveValue('1234');
  await expect(field(page, 'Note')).toHaveValue('');
});

test('an editor a press opens takes what is typed, and its find field gives the keyboard back to the code', async ({ page }) => {
  await open(page);
  await button(page, 'Open it').click();
  await expect(keyboardLine(page)).toHaveText('The keyboard is on the editor.');
  await page.keyboard.type('// x ');
  await expect(page.locator('.eq-code-surface')).toContainText('// x var total = 1;');

  await page.keyboard.press('ControlOrMeta+f');
  await page.keyboard.type('two');
  const find = page.locator('input:focus');
  await expect(find).toHaveValue('two');
  await page.keyboard.press('Escape');
  await expect(find).toHaveCount(0);
  await page.keyboard.type('y');
  await expect(page.locator('.eq-code-surface')).toContainText('// x yvar total = 1;');
});

test('a sheet a press opens takes what is typed into its active cell', async ({ page }) => {
  await open(page);
  await button(page, 'Open the ledger').click();
  await expect(keyboardLine(page)).toHaveText('The keyboard is on the ledger.');
  await page.keyboard.type('7');
  await page.keyboard.press('Enter');
  await page.keyboard.type('8');
  await page.keyboard.press('Enter');
  await expect(page.getByRole('gridcell', { name: /^7/ }).or(page.getByText('7', { exact: true })).first()).toBeVisible();
  await expect(page.getByText('8', { exact: true }).first()).toBeVisible();
});
