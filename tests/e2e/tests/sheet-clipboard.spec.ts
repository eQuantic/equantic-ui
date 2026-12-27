import { test, expect, type Page } from '@playwright/test';
import { hydration } from '../support/pages';

/**
 * What a sheet's copy puts on the browser's own clipboard, and what a paste takes from it (#2269).
 *
 * The dashboard's `/sheet` screen has 200 rows and 14 columns, and the ledger holds something down to row 43. A copy is the
 * browser's `copy` event, written by the engine and read back here from the clipboard itself, and the paste is the browser's
 * too, so an empty cell only clears another one when its text reached the clipboard on the way.
 */

const door = (page: Page) => page.getByRole('textbox', { name: 'Spreadsheet', exact: true });
const nameBox = (page: Page) => page.getByRole('textbox', { name: 'Name box', exact: true });
/** The clipboard as it stands, asked again until a copy has reached it: the browser writes it after its event. */
const clipboard = (page: Page) => expect.poll(() => page.evaluate(() => navigator.clipboard.readText()));

/** Goes to a cell the way a person does: Ctrl+G, its address, Enter. */
async function goTo(page: Page, address: string): Promise<void> {
  await page.keyboard.press('Control+g');
  await expect(nameBox(page)).toBeFocused();
  await page.keyboard.type(address);
  await page.keyboard.press('Enter');
  await expect(door(page)).toHaveValue(new RegExp(`^${address}, `));
}

test.describe("The dashboard's sheet and the clipboard", () => {
  test.beforeEach(async ({ page, context }) => {
    await context.grantPermissions(['clipboard-read', 'clipboard-write']);
    await page.setViewportSize({ width: 1280, height: 900 });
    await page.goto('/sheet');
    await hydration(page);
    await door(page).focus();
    await page.evaluate(() => navigator.clipboard.writeText('before'));
  });

  test('a copy of the whole sheet ends at the last row that holds something', async ({ page }) => {
    // The first one takes the ledger's own block, and the second the sheet.
    await page.keyboard.press('ControlOrMeta+a');
    await expect(door(page)).toHaveValue(/^A1:I43, /);
    await page.keyboard.press('ControlOrMeta+a');
    await expect(door(page)).toHaveValue(/^A1:N200, /);
    await page.keyboard.press('ControlOrMeta+c');

    await clipboard(page).toMatch(/^Ledger\tAmount\t/);
    const lines = (await page.evaluate(() => navigator.clipboard.readText())).split('\n');
    // The 43 lines and the line break the text of a selection that goes on past them ends with.
    expect(lines).toHaveLength(44);
    expect(lines[43]).toBe('');
    expect(lines[42]).toMatch(/^Average\t/);
  });

  test('an empty cell pasted over a full one clears it', async ({ page }) => {
    await goTo(page, 'J5');
    await page.keyboard.press('ControlOrMeta+c');
    await clipboard(page).toBe('\n');

    await goTo(page, 'A2');
    await expect(door(page)).toHaveValue('A2, Entry 1');
    await page.keyboard.press('ControlOrMeta+v');
    await expect(door(page)).toHaveValue('A2, blank');
    await page.keyboard.press('ControlOrMeta+z');
    await expect(door(page)).toHaveValue('A2, Entry 1');
  });

  test('a cell copied from the sheet lands where it is pasted', async ({ page }) => {
    await goTo(page, 'A2');
    await page.keyboard.press('ControlOrMeta+c');
    await clipboard(page).toBe('Entry 1');
    await goTo(page, 'J5');
    await page.keyboard.press('ControlOrMeta+v');
    await expect(door(page)).toHaveValue('J5, Entry 1');
  });
});
