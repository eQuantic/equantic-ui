import { test, expect } from '@playwright/test';

/**
 * Hangul that is not a whole syllable, on the code grid of a browser (#860).
 *
 * A font draws a vowel or a final with no consonant as wide as a syllable, and two consonants as two of them. The engine counted
 * one cell for the first and two for the second, so the rest of the line was drawn to the right of where the caret stood. Each
 * case is typed with a digit after it, and the digit has to start where the caret before it does.
 */
test('what follows Hangul on a line starts where the caret before it stands', async ({ page }) => {
  await page.goto('/diff');
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
  await page.getByRole('textbox', { name: 'Invoice.cs', exact: true }).focus();

  for (const [name, hangul] of [
    ['a vowel', '\u1161'],
    ['a final', '\u11A8'],
    ['two consonants', '\u1100\u1100'],
    ['a consonant and a syllable', '\u1100\u1100\u1161'],
    ['a syllable', '\u1100\u1161\u11A8'],
  ]) {
    await page.keyboard.insertText(`${hangul}7`);
    await page.keyboard.press('ArrowLeft');
    const off = () => page.evaluate((digitAfter) => {
      const input = document.activeElement!;
      const caret = [...document.querySelectorAll('.eq-code-surface:focus-within .eq-code-caret')][0].getBoundingClientRect();
      const texts = document.createTreeWalker(input.closest('.eq-code-surface')!, NodeFilter.SHOW_TEXT);
      const lefts: number[] = [];
      for (let node = texts.nextNode(); node; node = texts.nextNode()) {
        if (node.parentElement!.closest('textarea')) continue;
        const at = node.textContent!.indexOf(digitAfter);
        if (at < 0) continue;
        const range = document.createRange();
        range.setStart(node, at);
        range.setEnd(node, at + 1);
        const box = range.getBoundingClientRect();
        if (box.top < caret.bottom && box.bottom > caret.top) lefts.push(box.left);
      }
      return lefts.length === 1 ? Math.abs(lefts[0] - caret.left) : `${lefts.length} digits on the caret's line`;
    }, '7');
    await expect.poll(off, { message: `the digit after ${name}` }).toBeLessThan(1);
    await page.keyboard.press('End');
    await page.keyboard.press('Enter');
  }
});
