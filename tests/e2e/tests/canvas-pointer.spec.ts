import { test, expect, type Page } from '@playwright/test';
import { hydration, open } from '../support/pages';

// On the hydration site: /dial, a canvas that listens in a row, under a column that draws one word.

/**
 * A canvas with a handler hears the pointer wherever it stands (#97). What paints nothing takes no pointer, which is a rule the
 * children of a row inherit, so a canvas inside almost any layout drew on every frame and never heard a press, for four
 * releases: the arithmetic behind it was right, and a rendered picture of it too. Which element is under a point is the
 * browser's to say, so this asks it, at points of the canvas the column that stands on it draws nothing at. The word it draws takes
 * its own press (#2871), which also says that the column is over the canvas.
 */

/** What the browser finds at a point of the canvas, given in the canvas's own points. */
const under = (page: Page, x: number, y: number) =>
  page.evaluate(([x, y]) => {
    const canvas = document.querySelector('svg[aria-label="The dial"]')!;
    const box = canvas.getBoundingClientRect();
    const found = document.elementFromPoint(box.left + x, box.top + y);
    return found !== null && canvas.contains(found) ? 'the canvas' : (found?.outerHTML.slice(0, 200) ?? 'nothing');
  }, [x, y]);

/** Its middle and its foot: the column covers both, and its word is at the top. */
const BARE = [[120, 80], [8, 150]] as const;

test.describe('as the server drew it', () => {
  test.use({ javaScriptEnabled: false });

  test('the canvas is what is under the pointer', async ({ page }) => {
    await open(page, '/dial');
    for (const [x, y] of BARE) expect(await under(page, x, y)).toBe('the canvas');
    expect(await under(page, 8, 8)).toContain('Over the dial');
  });
});

test('a press on the canvas reaches it, in its own points', async ({ page }) => {
  await open(page, '/dial');
  expect((await hydration(page)).hydrated).toBe(true);
  const canvas = page.getByRole('img', { name: 'The dial' });
  const box = (await canvas.boundingBox())!;

  for (const [x, y] of BARE) {
    expect(await under(page, x, y)).toBe('the canvas');
    await page.mouse.click(box.x + x, box.y + y);
    await expect(page.getByText(`The dial heard ${x}, ${y}.`)).toBeVisible();
  }
});
