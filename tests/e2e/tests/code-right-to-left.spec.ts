import { test, expect } from '@playwright/test';

// Firefox too: the order of a paragraph that reads both ways is each engine's own work (#3157).

/**
 * Code reads from its left whatever is written in it, and a browser orders each paragraph as a whole. With the line in one
 * text, two strings of Hebrew and the comma between them read from the right: the second was drawn left of the first, while the
 * caret and the selection count their columns from the left. Only a browser orders letters, so only one can say where they are.
 */
test('two strings of Hebrew stand in the order they are written in', async ({ page }) => {
  await page.goto('/diff');
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
  await page.getByRole('textbox', { name: 'Invoice.cs', exact: true }).focus();

  const [shalom, olam] = ['\u05E9\u05DC\u05D5\u05DD', '\u05E2\u05D5\u05DC\u05DD'];
  await page.keyboard.insertText(`Join("${shalom}", "${olam}");`);

  const placesOf = (words: string[]) => page.evaluate((said) => {
    const surface = document.activeElement!.closest('.eq-code-surface')!;
    const caret = surface.querySelector('.eq-code-caret')!.getBoundingClientRect();
    const walker = document.createTreeWalker(surface, NodeFilter.SHOW_TEXT);
    const places: Record<string, { left: number; right: number }> = {};
    for (let node = walker.nextNode(); node; node = walker.nextNode()) {
      const box = node.parentElement!.getBoundingClientRect();
      if (node.parentElement!.closest('textarea') || box.top >= caret.bottom || box.bottom <= caret.top) continue;
      for (const word of said) {
        const at = node.textContent!.indexOf(word);
        if (at < 0 || word in places) continue;
        const range = document.createRange();
        range.setStart(node, at);
        range.setEnd(node, at + word.length);
        const { left, right } = range.getBoundingClientRect();
        places[word] = { left, right };
      }
    }
    return places;
  }, words);

  const words = ['Join', shalom, ',', olam, ';'];
  await expect.poll(async () => Object.keys(await placesOf(words)).length, { message: 'the line is drawn' }).toBe(words.length);
  const places = await placesOf(words);
  for (let at = 1; at < words.length; at++) {
    expect(places[words[at]].left, `"${words[at]}" is after "${words[at - 1]}"`).toBeGreaterThanOrEqual(places[words[at - 1]].right - 0.5);
  }
});
