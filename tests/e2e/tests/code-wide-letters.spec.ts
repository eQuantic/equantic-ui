import { test, expect } from '@playwright/test';

// Firefox too: a run's letters stand on their cells by what each engine's canvas says a letter takes (#2932).

/**
 * A run of ideographs or kana is one text of the page, and each letter of it stands on the cells the engine counts (#2932).
 *
 * The page spaces the run with `letter-spacing`, from what its canvas says a letter takes, so only a browser can say that the
 * two agree: a canvas that measured another font, or a browser that kerned the run, would walk the letters away from the
 * caret. The run is longer than one text holds, so the seam between two is in it too, and it ends in kana, which a Mac takes
 * from another font than the kanji, of another advance.
 */
test('the letters of a line in Chinese and Japanese stand on their cells, in a text for each run', async ({ page }) => {
  await page.goto('/diff');
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
  await page.getByRole('textbox', { name: 'Invoice.cs', exact: true }).focus();

  const letters = '\u6F22\u5B57\u4EEE\u540D'.repeat(10) + '\u3072\u3089\u304C\u306A\u30AB\u30BF\u30AB\u30CA';
  const drawn = () => page.evaluate((run) => {
    const surface = document.activeElement!.closest('.eq-code-surface')!;
    const caret = surface.querySelector('.eq-code-caret')!.getBoundingClientRect();
    const walker = document.createTreeWalker(surface, NodeFilter.SHOW_TEXT);
    const lefts: number[] = [];
    let texts = 0;
    let cut = 0;
    for (let node = walker.nextNode(); node; node = walker.nextNode()) {
      const text = node.textContent!;
      if (node.parentElement!.closest('textarea') || !run.includes(text[0])) continue;
      texts++;
      if (node.parentElement!.scrollWidth > node.parentElement!.clientWidth) cut++;
      for (let at = 0; at < text.length; at++) {
        const range = document.createRange();
        range.setStart(node, at);
        range.setEnd(node, at + 1);
        lefts.push(range.getBoundingClientRect().left);
      }
    }
    return { caret: caret.left, lefts, texts, cut };
  }, letters);

  await page.keyboard.insertText(letters);
  await expect.poll(async () => (await drawn()).lefts.length).toBe(letters.length);
  const end = await drawn();
  // 32 kanji, the 8 after them and the 8 kana, or those 16 together where one font has them all.
  expect(end.texts, 'the texts the run is drawn as').toBeLessThanOrEqual(3);
  expect(end.cut, 'the texts wider than their room').toBe(0);

  // Two cells a letter, from where the first one starts to where the caret stands after the last.
  const step = (end.caret - end.lefts[0]) / letters.length;
  const off = end.lefts.map((left, at) => Math.abs(left - (end.lefts[0] + at * step)));
  expect(Math.max(...off), 'how far a letter stands from its cells').toBeLessThan(0.75);

  await page.keyboard.press('Home');
  await expect.poll(async () => { const start = await drawn(); return Math.abs(start.caret - start.lefts[0]); },
    { message: 'the first letter starts where the caret before it stands' }).toBeLessThan(0.75);
});
