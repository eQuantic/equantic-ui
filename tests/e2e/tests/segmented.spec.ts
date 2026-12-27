import { test, expect, type Locator, type Page } from '@playwright/test';
import { hydration, nextFrames, open } from '../support/pages';

/**
 * The segmented control in the browser (#814), on the sample's `/segmented`: the thumb over a track, the joined
 * segments, and five filters that wrap in a phone's width, after the client has drawn the page. Photon draws the same
 * in `ASegmentedControlOnPhotonTests`.
 */

/** Each segment's box, as the browser laid it: the element its radio holds. */
async function boxes(group: Locator): Promise<{ x: number; y: number; width: number; height: number; cut: boolean }[]> {
  return group.getByRole('radio').evaluateAll((radios) =>
    radios.map((radio) => {
      const box = radio.firstElementChild!;
      const { x, y, width, height } = box.getBoundingClientRect();
      const text = [...box.querySelectorAll('*')].filter((e) => !e.children.length && e.textContent!.trim()).pop()!;
      return { x, y, width, height, cut: text.scrollWidth > text.clientWidth };
    }));
}

const corners = (segment: Locator): Promise<string> =>
  segment.evaluate((radio) => {
    const style = getComputedStyle(radio.firstElementChild!);
    return [style.borderTopLeftRadius, style.borderTopRightRadius, style.borderBottomRightRadius,
      style.borderBottomLeftRadius].join(' ');
  });

async function segmented(page: Page): Promise<Locator> {
  await open(page, '/segmented');
  expect((await hydration(page)).hydrated).toBe(true);
  return page.getByRole('radiogroup');
}

test.describe('The segmented control', () => {
  test('five filters in 390 wrap on two lines, each label whole, and the arrows reach all five', async ({ page }) => {
    const filters = (await segmented(page)).nth(2);
    await filters.scrollIntoViewIfNeeded();

    const laid = await boxes(filters);
    expect(laid.filter((segment) => segment.cut), 'no label is cut').toEqual([]);
    const lines = [...new Set(laid.map((segment) => segment.y))];
    expect(lines.length, 'two lines').toBe(2);
    expect(laid.filter((segment) => segment.y === lines[0]).length).toBe(3);
    const radios = filters.getByRole('radio');
    await radios.nth(0).focus();
    for (const next of [1, 2, 3, 4, 0]) {
      await page.keyboard.press('ArrowRight');
      await nextFrames(page);
      await expect(radios.nth(next), 'the arrow that moves forward follows the segments, not the lines')
        .toHaveAttribute('aria-checked', 'true');
    }
  });

  test('joined segments share their outlines, round their outer corners and mark the chosen one', async ({ page }) => {
    const joined = (await segmented(page)).nth(1);
    await joined.scrollIntoViewIfNeeded();
    const radios = joined.getByRole('radio');

    const laid = await boxes(joined);
    expect(laid[1].x, 'one line between two').toBeCloseTo(laid[0].x + laid[0].width - 1, 1);
    expect(await corners(radios.nth(0))).toBe('999px 0px 0px 999px');
    expect(await corners(radios.nth(1))).toBe('0px 0px 0px 0px');
    expect(await corners(radios.nth(2))).toBe('0px 999px 999px 0px');
    const marks = () => radios.evaluateAll((all) =>
      all.map((radio) => radio.querySelector('svg')!.parentElement!.getBoundingClientRect().width));
    await expect.poll(marks, 'the check of 18 and 8 to its label, in the chosen one alone').toEqual([0, 26, 0]);

    await page.evaluate(() => { document.documentElement.dir = 'rtl'; });
    await nextFrames(page);
    expect(await corners(radios.nth(0)), 'the first is on the right, and rounds there').toBe('0px 999px 999px 0px');
    expect(await corners(radios.nth(2))).toBe('999px 0px 0px 999px');
  });
});
