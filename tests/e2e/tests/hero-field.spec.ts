import { test, expect } from '@playwright/test';
import { hydration, open } from '../support/pages';

// On the hydration site: /field-flight, a search field that flies from the foot of a page to its head.
// Firefox too: each engine matches the rule that reads the control.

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

  // The box with an edge: the field's in the page, and its copy in what flies, which is written with classes of its own. A
  // state widens an edge by a shadow inside it, so that nothing the box holds moves.
  const edges = await page.evaluate(() => ['[data-eq-hero]:not([inert] *) *', 'body > [popover="manual"][inert] *']
    .map((within) => [...document.querySelectorAll(within)]
      .map((box) => getComputedStyle(box))
      .find(({ borderTopStyle }) => borderTopStyle !== 'none'))
    .map((look) => look && `${look.borderTopColor}, ${look.boxShadow}`));
  expect(edges[0], 'the field at its place shows that it holds text').toContain('0px 0px 0px 3px inset');
  expect(edges[1]).toBe(edges[0]);
});
