import { expect, test, type Page } from '@playwright/test';
import { hydration, open } from '../support/pages';

/**
 * A handler brings a node into view (#676): the page, every scroll view around the node, and what is pinned over each one.
 * Only a browser lays the boxes out, scrolls them and glides. The page is the hydration site's `/in-view`, whose bar floats
 * 56 over it and whose panel pins a header of 40.
 */

const BAR = 56;
const HEADER = 40;

async function visit(page: Page, path = '/in-view'): Promise<void> {
  await open(page, path);
  await hydration(page);
}

const press = (page: Page, name: string) => page.getByRole('button', { name, exact: true }).click();
const pageAt = (page: Page) => page.evaluate(() => Math.round(scrollY));

/** The box of the row, tab or line that says `text`. */
const box = (page: Page, text: string) =>
  page.getByText(text, { exact: true }).evaluate((said) => {
    const { left, right, top, bottom } = (said.closest('[data-eq-key]') ?? said).getBoundingClientRect();
    return { left, right, top, bottom };
  });

/** The box of the scroll view around what says `text`. */
const viewOf = (page: Page, text: string) =>
  page.getByText(text, { exact: true }).evaluate((said) => {
    const { left, right, top, bottom } = said.closest('[data-eq-scroll]')!.getBoundingClientRect();
    return { left, right, top, bottom };
  });

const near = (value: number) => ({ from: value - 1, to: value + 1 });
async function lands(read: () => Promise<number>, at: number): Promise<void> {
  const { from, to } = near(at);
  await expect.poll(async () => { const value = await read(); return value >= from && value <= to ? at : value; }).toBe(at);
}

test('a step the handler adds is brought under the floating bar, though it asked first', async ({ page }) => {
  await visit(page);
  await press(page, 'Next step');
  await lands(async () => (await box(page, 'The next step')).top, BAR);
});

test('a node in view moves nothing, and one that is not moves the least', async ({ page }) => {
  await visit(page);
  await press(page, 'Intro');
  await page.waitForTimeout(300);
  expect(await pageAt(page)).toBe(0);

  await press(page, 'Last');
  await lands(async () => (await box(page, 'The last line')).bottom, page.viewportSize()!.height);
  // From below it, the least move is to the bar's edge.
  await press(page, 'Intro');
  await lands(async () => (await box(page, 'The intro')).top, BAR);
});

test('a tab goes to the middle of its strip, and the page stays', async ({ page }) => {
  await visit(page);
  await press(page, 'Tab');
  const strip = await viewOf(page, 'Tab 12');
  await lands(async () => { const { left, right } = await box(page, 'Tab 12'); return (left + right) / 2; }, (strip.left + strip.right) / 2);
  expect(await pageAt(page)).toBe(0);
});

test('the start of a strip read from right to left is its right edge', async ({ page }) => {
  await visit(page);
  await press(page, 'Arabic');
  await lands(async () => (await box(page, 'Arabic 12')).right, (await viewOf(page, 'Arabic 12')).right);
});

test('a row goes under its panel\'s header, and the panel into the page', async ({ page }) => {
  await visit(page);
  await press(page, 'Row');
  // The panel is a view the page moves to show the row at its start: the row is under the bar, the panel's header behind it.
  await lands(async () => (await box(page, 'Row 15')).top - (await viewOf(page, 'Row 15')).top, HEADER);
  await lands(async () => (await box(page, 'Row 15')).top, BAR);
});

test('a node in view stays, though an earlier ask was taking the page away from it', async ({ page }) => {
  await visit(page);
  await press(page, 'There and back');
  await page.waitForTimeout(1500);
  expect(await pageAt(page)).toBe(0);
});

test('where a view fills the window, a node goes under the floating bar, and only the way a person can scroll', async ({ page }) => {
  await visit(page, '/in-view/filled');
  await press(page, 'Line');
  await lands(async () => (await box(page, 'The line')).top, BAR);

  await press(page, 'Cut');
  await lands(async () => (await box(page, 'The cut end')).bottom, page.viewportSize()!.height);
  const across = await page.getByText('The cut end', { exact: true })
    .evaluate((said) => said.closest('[data-eq-scroll]')!.scrollLeft);
  expect(across, 'its view cuts what is past its right edge, and no one could scroll it back').toBe(0);
});

test('it glides, and goes there at once when the call says so', async ({ page }) => {
  await visit(page);
  const frames = async (name: string) => {
    await page.evaluate(() => {
      const w = window as any;
      w.seen = new Set<number>();
      const look = () => { w.seen.add(Math.round(scrollY)); w.looking = requestAnimationFrame(look); };
      look();
    });
    await press(page, name);
    await lands(async () => (await box(page, 'Row 15')).top, BAR);
    return page.evaluate(() => { cancelAnimationFrame((window as any).looking); return (window as any).seen.size as number; });
  };
  expect(await frames('Row'), 'the places the page stood at on the way').toBeGreaterThan(3);
  await page.evaluate(() => scrollTo({ top: 0, behavior: 'instant' }));
  expect(await frames('Row at once'), 'where it was, and where it is').toBe(2);
});

test('a person who asked for less motion sees no glide', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await visit(page);
  await page.evaluate(() => {
    const w = window as any;
    w.seen = new Set<number>();
    const look = () => { w.seen.add(Math.round(scrollY)); requestAnimationFrame(look); };
    look();
  });
  await press(page, 'Row');
  await lands(async () => (await box(page, 'Row 15')).top, BAR);
  expect(await page.evaluate(() => (window as any).seen.size)).toBe(2);
});
