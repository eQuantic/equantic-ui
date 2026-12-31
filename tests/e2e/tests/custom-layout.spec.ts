import { test, expect, type Page } from '@playwright/test';
import { hydration } from '../support/pages';

/**
 * A layout delegate written in C# in a real browser (#1556): the dashboard's /layout page lays out a masonry grid
 * (`MasonryLayout(columns: 3, gap: 12)` in a box 600 wide) and a radial menu (`RadialLayout(radius: 88)` in a box of
 * 240 by 240). The browser runs the transpiled delegate after its layout, and each child's wrapper lands where the
 * delegate's arithmetic puts it, the arithmetic Photon's layout pass runs.
 */

interface Placed {
  width: number;
  height: number;
  /** How far the box's content reaches, which is what a scrolling ancestor scrolls over. */
  reach: { width: number; height: number };
  children: { x: number; y: number; width: number; height: number }[];
}

/** The custom layout holding `text`: its size, and each child's box relative to it, in the children's order. */
async function placesOf(page: Page, text: string): Promise<Placed> {
  return page
    .locator('[data-eq-custom-layout]', { has: page.getByText(text, { exact: true }) })
    .evaluate((box) => {
      const origin = box.getBoundingClientRect();
      return {
        width: origin.width,
        height: origin.height,
        reach: { width: box.scrollWidth, height: box.scrollHeight },
        children: [...box.children].map((child) => {
          const r = child.getBoundingClientRect();
          return { x: r.x - origin.x, y: r.y - origin.y, width: r.width, height: r.height };
        }),
      };
    });
}

test('the server writes every child of a custom layout into the page', async ({ request }) => {
  const html = await (await request.get('/layout')).text();
  // The browser places them; the server's page already holds what they say, for a reader and a crawler alike.
  for (const text of ['tile 1', 'tile 7', 'copy', 'drop']) expect(html).toContain(`>${text}<`);
});

// The delegate of `MasonryLayout(int columns, float gap)` reads `columns` only in its locals' initializers, and the
// twin holds it all the same (#2033): before, it never stored it, every width was NaN in the browser and the
// delegate's own constraints refused it.
test('a masonry grid places each tile under the shortest column, and is as tall as its tallest', async ({ page }) => {
  await page.setViewportSize({ width: 1280, height: 900 });
  await page.goto('/layout');
  await hydration(page);
  await expect(page.getByText('tile 7', { exact: true })).toBeVisible();

  // Three columns of (600 - 2 * 12) / 3 = 192, the tiles' heights 120, 64, 96, 140, 72, 88 and 110 in that order.
  const expected = [
    [0, 0, 120], [204, 0, 64], [408, 0, 96], [204, 76, 140], [408, 108, 72], [0, 132, 88], [408, 192, 110],
  ];
  await expect.poll(async () => (await placesOf(page, 'tile 1')).height).toBeCloseTo(302, 0);
  const grid = await placesOf(page, 'tile 1');
  expect(grid.width).toBeCloseTo(600, 0);
  expect(grid.children).toHaveLength(expected.length);
  grid.children.forEach((child, i) => {
    const [x, y, height] = expected[i];
    expect(child.x, `tile ${i + 1}'s x`).toBeCloseTo(x, 0);
    expect(child.y, `tile ${i + 1}'s y`).toBeCloseTo(y, 0);
    expect(child.width, `tile ${i + 1}'s width`).toBeCloseTo(192, 0);
    expect(child.height, `tile ${i + 1}'s height`).toBeCloseTo(height, 0);
  });
});

test("a radial menu centres each action on its circle, the first at the top and the rest clockwise", async ({ page }) => {
  await page.setViewportSize({ width: 1280, height: 900 });
  await page.goto('/layout');
  await hydration(page);
  await expect(page.getByText('drop', { exact: true })).toBeVisible();

  const menu = await placesOf(page, 'copy');
  expect(menu.width).toBeCloseTo(240, 0);
  expect(menu.height).toBeCloseTo(240, 0);
  // The actions placed toward its edges carry nothing past the box: a page scrolls over what it shows.
  expect(menu.reach).toEqual({ width: 240, height: 240 });
  expect(menu.children).toHaveLength(6);
  menu.children.forEach((child, i) => {
    const angle = (2 * Math.PI * i) / 6 - Math.PI / 2;
    expect(child.x + child.width / 2, `action ${i}'s centre x`).toBeCloseTo(120 + 88 * Math.cos(angle), 0);
    expect(child.y + child.height / 2, `action ${i}'s centre y`).toBeCloseTo(120 + 88 * Math.sin(angle), 0);
    expect(child.height, `action ${i}'s height`).toBeCloseTo(48, 0);
  });
});
