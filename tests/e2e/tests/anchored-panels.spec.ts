import { test, expect, type Page } from '@playwright/test';
import { hydration, nextFrames, open } from '../support/pages';

/**
 * An open panel stands in the window whatever its anchor leaves it: on the side that has room, and cut to that room, where it
 * scrolls, when neither side has enough (#2696). It opened on the side its placement names alone, so a list near the foot of
 * the window ran out of it and nothing reached its last options.
 *
 * The windows are the point: a tall one, where every menu of the page fits, and shorter ones, where a menu fits on one side
 * and then on none. The rule's own cases are `anchor-panels.spec.ts` and `AnAnchoredPanelOpensWhereItHasRoomTests`.
 */
const INSET = 8;

/** Where the open panel stands, and where the item `at` of it is drawn. */
const panelOf = (page: Page) => page.evaluate(() => {
  const panel = document.querySelector<HTMLElement>('.eq-anchorhost:not(.eq-hoverreveal) > .eq-anchor-panel')!;
  const box = panel.getBoundingClientRect();
  const rows = [...panel.querySelectorAll('[role=menuitem], [role=option]')].map((row) => row.getBoundingClientRect());
  const anchor = panel.parentElement!.getBoundingClientRect();
  const active = document.querySelector(`[aria-controls="${panel.id}"]`)?.getAttribute('aria-activedescendant');
  const row = active ? document.getElementById(active)!.getBoundingClientRect() : null;
  return {
    top: box.top, bottom: box.bottom, window: document.documentElement.clientHeight,
    covers: box.top < anchor.bottom - 0.5 && box.bottom > anchor.top + 0.5,
    content: rows.length === 0 ? 0 : rows[rows.length - 1].bottom - rows[0].top,
    count: rows.length,
    active: row && { top: row.top, bottom: row.bottom },
  };
});

/** The buttons in the window that open a menu or a list, by where they stand among all of them. */
const openers = (page: Page) => page.evaluate(() =>
  [...document.querySelectorAll<HTMLElement>('[aria-haspopup=menu], [aria-haspopup=listbox]')].flatMap((button, index) => {
    const box = button.getBoundingClientRect();
    const seen = box.width > 0 && box.top >= 0 && box.bottom <= document.documentElement.clientHeight
      && button.contains(document.elementFromPoint(box.left + box.width / 2, box.top + box.height / 2));
    return seen ? [index] : [];
  }));

for (const height of [720, 200, 140]) {
  test(`every menu of a page opens inside a window ${height} tall, and the arrows reach its last item`, async ({ page }) => {
    await page.setViewportSize({ width: 1280, height });
    await open(page, '/');
    await hydration(page);
    const found = await openers(page);
    expect(found.length, 'the page shows a button that opens a menu').toBeGreaterThan(0);

    let cut = 0;
    for (const index of found) {
      const opener = page.locator('[aria-haspopup=menu], [aria-haspopup=listbox]').nth(index);
      await opener.click();
      await nextFrames(page);
      const opened = await panelOf(page);
      const what = `opener ${index}, ${JSON.stringify(opened)}`;
      expect(opened.top, `${what}: its top`).toBeGreaterThanOrEqual(INSET - 0.5);
      expect(opened.bottom, `${what}: its foot`).toBeLessThanOrEqual(height - INSET + 0.5);
      expect(opened.covers, `${what}: its button stays in sight`).toBe(false);
      if (opened.content > opened.bottom - opened.top) cut++;

      for (let i = 0; i < opened.count; i++) await page.keyboard.press('ArrowDown');
      await nextFrames(page);
      for (const key of ['ArrowDown', 'ArrowUp']) {
        const { active, top, bottom } = await panelOf(page);
        expect(active, `${what}: the keyboard is on an item`).not.toBeNull();
        expect(active!.top, `${what}: the item it is on, after ${key}`).toBeGreaterThanOrEqual(top - 0.5);
        expect(active!.bottom, `${what}: the item it is on, after ${key}`).toBeLessThanOrEqual(bottom + 0.5);
        await page.keyboard.press(key);
        await nextFrames(page);
      }
      await page.keyboard.press('Escape');
      await expect(page.locator('.eq-anchorhost:not(.eq-hoverreveal) > .eq-anchor-panel')).toHaveCount(0);
    }
    // A page with no fine pointer draws a finger's rows, taller ones, and the middle window has no side for them either: a
    // headless Firefox has none.
    const fine = await page.evaluate(() => matchMedia('(pointer: fine)').matches);
    expect(cut > 0, 'only a window too short for the rows has no side that holds a menu').toBe(height === 140 || (height === 200 && !fine));
  });
}
