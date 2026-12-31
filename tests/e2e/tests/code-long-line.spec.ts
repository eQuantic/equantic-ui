import { test, expect } from '@playwright/test';
import { hydration, open } from '../support/pages';

/**
 * A code line wider than its view, on the web (#2589).
 *
 * The code page holds a comment longer than any phone, one run, and lines of several runs. A line is a text that would cut
 * itself with an ellipsis if its row left it short of room, which Photon's did, so this reads the texts a browser laid out:
 * every one as wide as its content, and the sideways view scrolling until the last character is inside it.
 */
test('a code line wider than the view keeps every run whole and scrolls to its last character', async ({ page }) => {
  await page.setViewportSize({ width: 420, height: 800 });
  await open(page, '/code');
  await hydration(page);

  const read = await page.evaluate(() => {
    const runs = [...document.querySelectorAll<HTMLElement>('span')].filter(
      (span) => span.childElementCount === 0 && getComputedStyle(span).fontFamily.includes('mono') && !!span.textContent,
    );
    const viewOf = (run: HTMLElement): HTMLElement | null => {
      for (let at = run.parentElement; at; at = at.parentElement) {
        if (['auto', 'scroll'].includes(getComputedStyle(at).overflowX) && at.scrollWidth > at.clientWidth) return at;
      }
      return null;
    };
    const inView = runs.filter((run) => viewOf(run) !== null);
    const view = viewOf(inView.find((run) => run.textContent!.includes('A deliberately long line'))!)!;
    view.scrollLeft = view.scrollWidth;
    const right = view.getBoundingClientRect().right;
    const rows = new Map<number, number>();
    for (const run of inView) {
      const box = run.getBoundingClientRect();
      rows.set(Math.round(box.top), (rows.get(Math.round(box.top)) ?? 0) + 1);
    }
    return {
      // A run flows in its line, and the line is what is cut.
      cut: inView.map((run) => (run.parentElement!.tagName === 'SPAN' ? run.parentElement! : run))
        .filter((text) => text.scrollWidth > Math.ceil(text.getBoundingClientRect().width)).map((text) => text.textContent),
      past: inView.filter((run) => run.getBoundingClientRect().right > right + 0.5).map((run) => run.textContent),
      runs: inView.length,
      mostInARow: Math.max(...rows.values()),
    };
  });

  expect(read.mostInARow, 'the page holds lines of several runs').toBeGreaterThan(3);
  expect(read.cut, 'no line is narrower than its text').toEqual([]);
  expect(read.past, 'scrolled to its end, the view shows the last character of every line').toEqual([]);
});

/**
 * A line far longer than any view (#3144). The editor draws the columns in view, so the browser never adds the widths of
 * a thousand texts, each rounded up to a pixel's sixty-fourth: at the end of 9,900 characters that had walked the code
 * two letters past the caret. Only a browser can say that the caret and the text beside it agree.
 */
test('the end of a line of ten thousand characters is drawn where the caret stands', async ({ page }) => {
  await page.goto('/diff');
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
  await page.getByRole('textbox', { name: 'Invoice.cs', exact: true }).focus();
  await page.keyboard.insertText(Array.from({ length: 990 }, (_, i) => `w${String(i).padStart(4, '0')} + 7 `).join('') + 'theEnd');

  // Where a word of the caret's line starts and ends, and the caret: the first such word, since the line reads on past it.
  const read = (word: string) => page.evaluate((said) => {
    const surface = document.activeElement!.closest('.eq-code-surface')!;
    const caret = surface.querySelector('.eq-code-caret')!.getBoundingClientRect();
    const runs = [...surface.querySelectorAll('span')].filter((run) => {
      const box = run.getBoundingClientRect();
      return !run.childElementCount && !!run.textContent && box.top < caret.bottom && box.bottom > caret.top;
    });
    const text = runs.map((run) => run.firstChild as Text).find((node) => node.data.includes(said));
    if (!text) return null;
    const range = document.createRange();
    range.setStart(text, text.data.indexOf(said));
    range.setEnd(text, text.data.indexOf(said) + said.length);
    const { left, right } = range.getBoundingClientRect();
    return { caret: caret.left, left, right, runs: runs.length };
  }, word);

  // Typed, it leaves the caret at its end.
  await expect.poll(() => read('theEnd'), { message: 'the columns the caret went to are drawn' }).not.toBeNull();
  const end = (await read('theEnd'))!;
  expect(Math.abs(end.right - end.caret), 'the text ends where the caret stands').toBeLessThan(1);
  expect(end.runs, 'the runs in view, of the 3,000 the line has').toBeLessThan(500);

  await page.keyboard.press('Home');
  await expect.poll(() => read('w0000'), { message: 'and those of its start' }).not.toBeNull();
  const start = (await read('w0000'))!;
  expect(Math.abs(start.left - start.caret), 'the text starts where the caret stands').toBeLessThan(1);
});

/**
 * The page a server writes, before a script has run. Nothing is measured there. A line that filled the code was cut to its
 * ellipsis (#3157), and a gutter as wide as numbers of no width showed none of them, so the code moved as they came (#3159).
 * A touch screen, whose density is the one a server writes for: a browser with a mouse draws the page again, more compact.
 */
for (const path of ['/code', '/diff']) {
  test(`the code of ${path} is whole in the page a server writes, and stays where it is`, async ({ browser, baseURL }) => {
    const read = async (javaScriptEnabled: boolean) => {
      const context = await browser.newContext({
        baseURL, javaScriptEnabled, isMobile: true, hasTouch: true, viewport: { width: 1000, height: 800 },
      });
      const page = await context.newPage();
      await page.goto(path);
      if (javaScriptEnabled) await hydration(page);
      const texts = await page.evaluate(() => [...document.querySelectorAll<HTMLElement>('span')]
        .filter((text) => text.parentElement!.tagName !== 'SPAN' && getComputedStyle(text).fontFamily.includes('mono')
          && text.checkVisibility() && !!text.textContent!.trim()
          // The digits that hold the gutter open, which nobody sees.
          && !/^0+$/.test(text.textContent!))
        .map((text) => ({ said: text.textContent!, runs: text.childElementCount, left: text.getBoundingClientRect().left,
          top: text.getBoundingClientRect().top, cut: text.scrollWidth > text.clientWidth })));
      await context.close();
      return texts;
    };
    const written = await read(false);

    expect(Math.max(...written.map((text) => text.runs)), 'the page holds lines of several colours').toBeGreaterThan(3);
    expect(written.filter((text) => text.said.trim() === '30').length, 'and their numbers').toBeGreaterThan(0);
    expect(written.filter((text) => text.cut).map((text) => text.said), 'nothing is cut').toEqual([]);

    const drawn = await read(true);
    expect(drawn.filter((text) => text.cut).map((text) => text.said), 'nor once it is measured').toEqual([]);
    const seen = written.filter((text) => text.top < 800);
    // A line is known by how it starts: once the page lives, two of them take a hint between their words (#1124).
    const start = (said: string) => said.slice(0, 16);
    const moved = seen.filter((text) =>
      !drawn.some((after) => start(after.said) === start(text.said) && Math.abs(after.left - text.left) < 1.5));
    expect(moved.map((text) => text.said), 'and nothing moves then').toEqual([]);
  });
}
