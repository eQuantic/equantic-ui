import { test, expect } from '@playwright/test';
import { hydration, open } from '../support/pages';

/**
 * A code line wider than its view, on the web (#2589).
 *
 * The code page holds a comment longer than any phone, one run, and lines of several runs. Each run is a text that would
 * cut itself with an ellipsis if its row left it short of room, which Photon's did, so this reads the runs a browser laid
 * out: every one as wide as its content, and the sideways view scrolling until the last character is inside it.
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
      cut: inView.filter((run) => run.scrollWidth > Math.ceil(run.getBoundingClientRect().width)).map((run) => run.textContent),
      past: inView.filter((run) => run.getBoundingClientRect().right > right + 0.5).map((run) => run.textContent),
      runs: inView.length,
      mostInARow: Math.max(...rows.values()),
    };
  });

  expect(read.mostInARow, 'the page holds lines of several runs').toBeGreaterThan(3);
  expect(read.cut, 'no run is narrower than its text').toEqual([]);
  expect(read.past, 'scrolled to its end, the view shows the last character of every line').toEqual([]);
});
