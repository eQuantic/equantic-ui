import { expect, test, type Page } from '@playwright/test';
import { hydration, open } from '../support/pages';

/**
 * A link to another part of the page on screen moves the reader and keeps the page (#3145). The browser moves by itself and
 * fires `popstate`, the event Back fires, and the router took it for a navigation: it asked the server for the page and built
 * it again, so what had been typed, opened or counted was gone. Only a browser fires that event for a link, each in its own
 * order around the scroll (Chromium before it, Firefox after), and moves the focus with it. The page is the hydration site's
 * `/parts`.
 */
// On the hydration site: /parts, a page taller than the window with a part far down it, and /parts/opened, which goes to one.
// Firefox too: it scrolls to the part before it fires `popstate`, where Chromium does after (#3145).

/** What the page asked of the server, and the navigations it announced, since it came up. */
async function visit(page: Page): Promise<{ asked: string[]; announced: () => Promise<number> }> {
  await open(page, '/parts');
  await hydration(page);
  await page.evaluate(() => {
    (window as any).announced = 0;
    addEventListener('click', () => ((window as any).pressed = Math.round(scrollY)), true);
    document.addEventListener('eq:navigate', () => (window as any).announced++);
  });
  const asked: string[] = [];
  page.on('request', (request) => {
    if (request.headers()['x-eq-navigate']) asked.push(new URL(request.url()).pathname + new URL(request.url()).search);
  });
  return { asked, announced: () => page.evaluate(() => (window as any).announced as number) };
}

/** Leaves something in the page: a count of two and a name. */
async function fill(page: Page): Promise<string> {
  await page.getByRole('button', { name: 'Add one' }).click();
  await page.getByRole('button', { name: 'Add one' }).click();
  await page.getByRole('textbox', { name: 'Name' }).fill('Ada');
  await expect(page.getByText('Count 2')).toBeVisible();
  return page.getByText(/^Visit \d+$/).innerText();
}

async function holds(page: Page, seen: string): Promise<void> {
  await expect(page.getByText('Count 2')).toHaveCount(1);
  await expect(page.getByRole('textbox', { name: 'Name' })).toHaveValue('Ada');
  await expect(page.getByText(seen, { exact: true })).toHaveCount(1);
}

const top = (page: Page, id: string) => page.evaluate((id) => Math.round(document.getElementById(id)!.getBoundingClientRect().top), id);
const offset = (page: Page) => page.evaluate(() => Math.round(scrollY));
/** Where the window stood at the last press: a browser may still bring back into view the field that was typed in. */
const pressed = (page: Page) => page.evaluate(() => (window as any).pressed as number);

test('a link to a part of the page goes there, and the page keeps what it holds', async ({ page }) => {
  const { asked, announced } = await visit(page);
  const seen = await fill(page);

  await page.getByRole('link', { name: 'To the far part' }).click();
  await expect.poll(() => top(page, 'far')).toBeLessThan(2);
  expect(new URL(page.url()).hash).toBe('#far');
  await holds(page, seen);

  // The browser moved the focus there too: the next stop is the one after the part, not the one after the link.
  await page.keyboard.press('Tab');
  await expect(page.getByRole('button', { name: 'After the far part' })).toBeFocused();

  // What the page holds is still alive.
  await page.getByRole('button', { name: 'Add one' }).click();
  await expect(page.getByText('Count 3')).toBeVisible();
  expect(asked, 'nothing was asked of the server').toEqual([]);
  expect(await announced(), 'nothing navigated').toBe(0);
});

test('Back over the link returns the reader where they pressed it, and Forward to the part', async ({ page }) => {
  const { asked, announced } = await visit(page);
  const seen = await fill(page);
  await page.evaluate(() => scrollTo({ top: 300, behavior: 'instant' }));
  await page.getByRole('link', { name: 'To the far part' }).click();
  await expect.poll(() => top(page, 'far')).toBeLessThan(2);
  const from = await pressed(page);
  expect(from, 'the top is where Back went').toBeGreaterThan(0);

  await page.goBack();
  await expect.poll(() => offset(page)).toBe(from);
  await holds(page, seen);

  await page.goForward();
  await expect.poll(() => top(page, 'far')).toBeLessThan(2);
  await holds(page, seen);

  // `#top` names no element here, and is the top of the document.
  await page.getByRole('link', { name: 'Back to the top' }).click();
  await expect.poll(() => offset(page)).toBe(0);
  await page.goBack();
  await expect.poll(() => offset(page)).toBeGreaterThan(1000);
  await page.goForward();
  await expect.poll(() => offset(page)).toBe(0);
  await holds(page, seen);
  expect(asked).toEqual([]);
  expect(await announced()).toBe(0);
});

test('code that goes to a part of the page keeps it too', async ({ page }) => {
  const { asked, announced } = await visit(page);
  const seen = await fill(page);

  await page.getByRole('button', { name: 'Take me there', exact: true }).click();
  await expect.poll(() => top(page, 'far')).toBeLessThan(2);
  await holds(page, seen);

  const from = await pressed(page);
  await page.goBack();
  await expect.poll(() => offset(page)).toBe(from);
  await holds(page, seen);
  expect(asked).toEqual([]);
  expect(await announced()).toBe(0);
});

test('code that goes there with an empty query keeps the document', async ({ page }) => {
  const { asked } = await visit(page);
  const seen = await fill(page);

  await page.getByRole('button', { name: 'Take me there with nothing asked' }).click();
  await expect.poll(() => top(page, 'far')).toBeLessThan(2);
  await holds(page, seen);
  expect(await page.evaluate(() => 'announced' in window), 'the browser loaded no document').toBe(true);
  expect(asked).toEqual([]);
});

test('an address with another query is another page, and Back from it too', async ({ page }) => {
  const { asked, announced } = await visit(page);
  await fill(page);

  await page.getByRole('link', { name: 'Another visit, at the far part' }).click();
  await expect(page.getByText('Count 0')).toHaveCount(1);
  await expect.poll(() => top(page, 'far')).toBeLessThan(2);
  expect(asked).toEqual(['/parts?from=5']);

  await page.goBack();
  await expect.poll(() => asked).toEqual(['/parts?from=5', '/parts']);
  await expect.poll(announced).toBe(2);
});

test('Back before the next page has come keeps the page that never left', async ({ page }) => {
  const { asked, announced } = await visit(page);
  const seen = await fill(page);
  let release!: () => void;
  const held = new Promise<void>((resolve) => (release = resolve));
  await page.route('**/parts/opened', async (route) => {
    await held;
    await route.continue().catch(() => {});
  });

  await page.getByRole('link', { name: 'A page that opens at a part' }).click();
  await expect.poll(() => new URL(page.url()).pathname).toBe('/parts/opened');
  await page.goBack();
  const answered = page.waitForResponse('**/parts/opened');
  release();
  await answered;
  await page.evaluate(() => new Promise((done) => requestAnimationFrame(() => requestAnimationFrame(done))));

  await holds(page, seen);
  await expect(page.getByText('The opened page is')).toHaveCount(0);
  expect(asked).toEqual(['/parts/opened']);
  expect(await announced(), 'the page that never came was no page view').toBe(0);
});

test('a page let go before it came, whose module then fails, leaves the page on screen', async ({ page }) => {
  const { announced } = await visit(page);
  const seen = await fill(page);
  let release!: () => void;
  const held = new Promise<void>((resolve) => (release = resolve));
  await page.route(/OpenedPartPage\.js/, async (route) => {
    await held;
    await route.fulfill({ contentType: 'text/javascript', body: "throw new Error('broken as it loads');" });
  });

  await page.getByRole('link', { name: 'A page that opens at a part' }).click();
  await expect.poll(() => new URL(page.url()).pathname).toBe('/parts/opened');
  await page.goBack();
  const answered = page.waitForResponse(/OpenedPartPage\.js/);
  release();
  await answered;
  await page.evaluate(() => new Promise((done) => setTimeout(done, 300)));

  await holds(page, seen);
  await expect(page.getByText('Application error.')).toHaveCount(0);
  expect(await announced()).toBe(0);
});

test('a page that did not come is asked for again by a move within it', async ({ page }) => {
  const { asked } = await visit(page);
  await page.route(/OpenedPartPage\.js/, (route) =>
    route.fulfill({ contentType: 'text/javascript', body: "throw new Error('broken as it loads');" }));

  await page.getByRole('link', { name: 'A page that opens at a part' }).click();
  await expect(page.getByText('Application error.')).toHaveCount(1);
  await page.evaluate(() => (location.hash = '#today'));

  await expect.poll(() => asked).toEqual(['/parts/opened', '/parts/opened']);
});

test('a page that goes to a part of itself as it mounts is drawn once, at that part', async ({ page }) => {
  const { asked, announced } = await visit(page);
  await page.evaluate(() => scrollTo({ top: 300, behavior: 'instant' }));

  await page.getByRole('link', { name: 'A page that opens at a part' }).click();
  await expect(page.getByText('The opened page is mounted')).toHaveCount(1);
  await expect.poll(() => top(page, 'today')).toBeLessThan(2);
  await expect.poll(announced).toBe(1);
  expect(asked).toEqual(['/parts/opened']);

  // Its own entry holds no place of the page before it: Back over the move is the top it opened at.
  await page.goBack();
  await expect.poll(() => offset(page)).toBe(0);
  await expect(page.getByText('The opened page is mounted')).toHaveCount(1);
});
