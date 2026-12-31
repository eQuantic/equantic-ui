import { test, expect, type Frame, type Page } from '@playwright/test';
import { hydration } from '../support/pages';

/**
 * A page that frames another and talks to it both ways, in a real browser (#2078). The sample's
 * `/frames` page, served at `localhost`, frames the same app at `127.0.0.1`, which the browser treats as
 * another site, as an editor and the site it edits are:
 *
 * - the framed page posts `select` through `IFrameHost`, and the frame's `OnMessage` hears it with the
 *   framed page's origin, as the browser stamped it;
 * - the framing page posts `refresh` through the frame's `Post`, and the framed page's subscription
 *   hears it.
 *
 * The framed page talks only to `Eq:FrameHost:AllowedOrigins` (the server's port at `localhost`,
 * set in playwright.config.ts), and the framing page hears only the origin it framed. A message from any
 * other origin is dropped on both sides: one the page posts to itself, one the framed document posts to
 * itself, and, with the framing page served at `127.0.0.1` (allowed to frame by
 * `Eq:ContentSecurityPolicy:FrameAncestors`, and NOT a frame host), every message both ways.
 */

const port = process.env.E2E_PORT ?? '5200';
const envelope = (kind: string, data: string) => JSON.stringify({ channel: 'eq.frame', kind, data });

/** The framed page, once it has hydrated and asked whether it is framed. */
async function framed(page: Page, expected = 'Shown in a frame'): Promise<Frame> {
  const element = page.locator('iframe[title="The framed page"]');
  await expect(element).toBeVisible({ timeout: 20_000 });
  const frame = (await element.elementHandle())!.contentFrame();
  const inside = (await frame)!;
  await expect(inside.getByText(expected, { exact: true })).toBeVisible({ timeout: 20_000 });
  return inside;
}

test.describe('Frame messages', () => {
  // An exception or a rejected promise nothing handled fails the test that left it, in either page.
  const uncaught = new WeakMap<Page, string[]>();
  test.beforeEach(({ page }) => {
    const errors: string[] = [];
    uncaught.set(page, errors);
    page.on('pageerror', (error) => errors.push(error.message));
  });
  test.afterEach(({ page }) => {
    expect(uncaught.get(page), 'errors nothing in the page handled').toEqual([]);
  });

  test('the framed page posts select, the frame hears it with its origin, and refresh goes back', async ({ page }) => {
    await page.goto(`http://localhost:${port}/frames`);
    await hydration(page);
    const inside = await framed(page);
    expect(new URL(inside.url()).origin).toBe(`http://127.0.0.1:${port}`);

    await inside.getByRole('button', { name: 'Select the title', exact: true }).click();
    await expect(
      page.getByText(`Heard 1: select text:Home_Title from http://127.0.0.1:${port}`, { exact: true }),
    ).toBeVisible();

    await page.getByRole('button', { name: 'Refresh the framed page', exact: true }).click();
    await expect(inside.getByText('Refreshed 1 for text:Home_Title', { exact: true })).toBeVisible();

    // A new post goes again, once: the same post built again by another rebuild sends nothing.
    await page.getByRole('button', { name: 'Refresh the framed page', exact: true }).click();
    await expect(inside.getByText('Refreshed 2 for text:Home_Title', { exact: true })).toBeVisible();
    await inside.getByRole('button', { name: 'Select the title', exact: true }).click();
    await expect(page.getByText(/^Heard 2: select/)).toBeVisible();
    // The page built again with version 2 still in its tree: had it been sent again, it would be here.
    await page.waitForTimeout(500);
    await expect(inside.getByText('Refreshed 2 for text:Home_Title', { exact: true })).toBeVisible();
  });

  test('a message from any other window or origin is dropped on both sides', async ({ page }) => {
    await page.goto(`http://localhost:${port}/frames`);
    await hydration(page);
    const inside = await framed(page);

    // The framing page's own window, from its own origin: not the frame's window, not the frame's origin.
    await page.evaluate((data) => window.postMessage(data, '*'), envelope('select', 'forged'));
    // The framed document's own window: not the page that frames it.
    await inside.evaluate((data) => window.postMessage(data, '*'), envelope('refresh', 'forged'));
    // Then a real one each way, which arrives after the forged ones, so their absence is measured.
    await inside.getByRole('button', { name: 'Select the title', exact: true }).click();
    await expect(page.getByText(/^Heard 1: select text:Home_Title/)).toBeVisible();
    await page.getByRole('button', { name: 'Refresh the framed page', exact: true }).click();
    await expect(inside.getByText('Refreshed 1 for text:Home_Title', { exact: true })).toBeVisible();
    await expect(page.getByText(/forged/)).toHaveCount(0);
    await expect(inside.getByText(/forged/)).toHaveCount(0);
  });

  test('a framing page of an origin the app does not allow is neither heard nor heard from', async ({ page }) => {
    // 127.0.0.1 may frame the app's pages (frame-ancestors) and is not a frame host: it frames the app
    // at localhost, which posts only to the origins it allows, and drops what this page posts.
    await page.goto(`http://127.0.0.1:${port}/frames`);
    await hydration(page);
    const inside = await framed(page);
    expect(new URL(inside.url()).origin).toBe(`http://localhost:${port}`);

    await inside.getByRole('button', { name: 'Select the title', exact: true }).click();
    await page.getByRole('button', { name: 'Refresh the framed page', exact: true }).click();
    // Long enough for either message to have arrived, had the browser delivered it or a side heard it.
    await page.waitForTimeout(500);

    await expect(page.getByText('Nothing heard yet', { exact: true })).toBeVisible();
    await expect(inside.getByText('Not refreshed', { exact: true })).toBeVisible();
  });

  test('outside a frame the framed page says so, and its post goes nowhere', async ({ page }) => {
    const posted: unknown[] = [];
    await page.exposeFunction('notePost', (args: unknown) => posted.push(args));
    await page.addInitScript(() => {
      const original = window.postMessage.bind(window);
      window.postMessage = ((...args: Parameters<typeof window.postMessage>) => {
        (window as unknown as { notePost: (a: unknown) => void }).notePost(args[0]);
        return original(...args);
      }) as typeof window.postMessage;
    });
    const response = await page.goto(`http://localhost:${port}/frames/inside`);

    // The server renders it unframed, and the browser's first frame is that one.
    expect(await response!.text()).toContain('Not in a frame');
    await expect(page.getByText('Not in a frame', { exact: true })).toBeVisible({ timeout: 20_000 });
    expect((await hydration(page)).hydrated, 'something listens to the press, so its post is what goes nowhere').toBe(true);
    await page.getByRole('button', { name: 'Select the title', exact: true }).click();
    await page.waitForTimeout(300);

    expect(posted.filter((data) => typeof data === 'string' && data.includes('"eq.frame"'))).toEqual([]);
  });
});
