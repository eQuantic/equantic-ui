import { test, expect } from '@playwright/test';

/**
 * The code editor's go-to chords in a diff, in a browser (#2640).
 *
 * A diff draws no go-to field. The chords opened one all the same, in the side's own state, and everything typed after went on
 * its text until Escape: the code looked frozen. ⌃G is the line's chord on a Mac and Ctrl+G is on the others, so one press asks
 * both conventions.
 */
test('what is typed after a go-to chord is written in the diff', async ({ page }) => {
  await page.goto('/diff');
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
  const side = page.getByRole('textbox', { name: 'Invoice.cs', exact: true });
  const edited = page.getByText(/^Edited: the modified side has \d+ characters\.$/);
  const length = async () => Number(/\d+/.exec((await edited.textContent())!)![0]);

  await side.click({ position: { x: 80, y: 12 } });
  await page.keyboard.type('q');
  await expect(edited).toBeVisible();
  const before = await length();

  await page.keyboard.press('Control+g');
  await page.keyboard.type('x');
  await expect.poll(length, { message: 'the character after the line chord is the code\'s' }).toBe(before + 1);

  await page.keyboard.press('ControlOrMeta+Shift+O');
  await page.keyboard.type('y');
  await expect.poll(length, { message: 'the character after the symbol chord is the code\'s' }).toBe(before + 2);
});
