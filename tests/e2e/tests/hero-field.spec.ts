import { test, expect } from '@playwright/test';
import { hydration, open } from '../support/pages';

// On the hydration site: /field-flight, a search field that flies from the foot of a page to its head. Firefox too.

/**
 * What flies is a copy of the element (#1561), out of the control the element stands in, and the look a control's text gives
 * a box is a rule that reads that control (#3010). The rule is the browser's to match, so this asks what it computes for both.
 */
test('a field that holds text flies as it is drawn', async ({ page }) => {
  await page.clock.install();
  await open(page, '/field-flight');
  expect((await hydration(page)).hydrated).toBe(true);
  await page.clock.pauseAt(new Date(Date.now() + 60_000));
  await page.getByRole('button', { name: 'Search' }).click();
  await page.clock.runFor(100);

  const edges = await page.evaluate(() => {
    const drawn = document.querySelector<HTMLElement>('[data-eq-hero]:not([inert] *)')!;
    const copy = document.querySelector<HTMLElement>(`body > [popover="manual"][inert] [class="${drawn.className}"]`)!;
    return [drawn, copy].map((box) => {
      const { borderTopWidth, borderTopColor } = getComputedStyle(box);
      return `${borderTopWidth} ${borderTopColor}`;
    });
  });
  expect(edges[0], 'the field at its place shows that it holds text').toMatch(/^4px /);
  expect(edges[1]).toBe(edges[0]);
});
