import { test, expect, type CDPSession, type Page } from '@playwright/test';
import { hydration, open } from '../support/pages';

// On the hydration site: /board, a board two fingers on a trackpad move and enlarge, which says what it heard.

/**
 * Two fingers on a trackpad, from the browser's own events to the C# that moves a board (#1662). What only a browser can prove
 * is that a pinch over the board leaves the page at its size, which it zooms everywhere else, and that a swipe and a pinch it
 * makes itself are read as far and as much as they went. Playwright's wheel is a wheel's, with a notch's numbers.
 */

const said = (page: Page) => page.getByText(/^The board is/).textContent();

/** Two fingers that part, or meet, over a point of the page. */
const pinch = (cdp: CDPSession, x: number, y: number, scaleFactor: number) =>
  cdp.send('Input.synthesizePinchGesture', { x, y, scaleFactor, relativeSpeed: 800, gestureSourceType: 'mouse' });

const pageScale = (page: Page) => page.evaluate(() => window.visualViewport!.scale);

async function board(page: Page): Promise<{ x: number; y: number; cdp: CDPSession }> {
  await open(page, '/board');
  expect((await hydration(page)).hydrated).toBe(true);
  const box = (await page.locator('[data-eq-pan-zoom]').boundingBox())!;
  return { x: box.x + 120, y: box.y + 80, cdp: await page.context().newCDPSession(page) };
}

test('a pinch enlarges the board it is over and not the page, and the page anywhere else', async ({ page }) => {
  const { x, y, cdp } = await board(page);

  await pinch(cdp, x, y, 2);

  await expect.poll(() => said(page)).toMatch(/^The board is still at 0, 0, (1\.9|2\.0)\d times its size, after 0 turns/);
  expect(await pageScale(page)).toBe(1);

  await pinch(cdp, x, y + 300, 2);
  await expect.poll(() => pageScale(page)).toBeGreaterThan(1.5);
  expect(await said(page)).toContain('is still at 0, 0');
});

test('two fingers that swipe carry the board with them', async ({ page }) => {
  const { x, y, cdp } = await board(page);

  await cdp.send('Input.synthesizeScrollGesture', { x, y, yDistance: 30, speed: 800, preventFling: true, gestureSourceType: 'mouse' });

  await expect.poll(() => said(page)).toBe('The board is still at 0, 30, 1.00 times its size, after 0 turns of a wheel.');
});

test("a wheel's turn is a turn, and moves the board nowhere", async ({ page }) => {
  const { x, y } = await board(page);

  await page.mouse.move(x, y);
  await page.mouse.wheel(0, 120);

  await expect.poll(() => said(page)).toBe('The board is still at 0, 0, 1.00 times its size, after 1 turns of a wheel.');
});
