import { test, expect, type Page } from '@playwright/test';

// On the hydration site: /waiting, an indeterminate bar and a skeleton under a theme's motions.

/**
 * A theme states how an indeterminate bar sweeps and how a skeleton shimmers (#2999), and a person who asked for less
 * motion sees both stand still with the skeleton whole. The loops are CSS animations, so only a browser says what they
 * run at: each case reads COMPUTED values, on the markup the server drew (scripts off) and once the runtime has adopted
 * it and drawn it with its own twin of the lowering.
 */

interface Loop {
  duration: string;
  timing: string;
  name: string;
  visibility: string;
}

/** The loop inside the progress bar, then the skeleton's. */
async function loops(page: Page): Promise<Loop[]> {
  return page.locator('.eq-loop').evaluateAll((elements) =>
    elements.map((element) => {
      const style = getComputedStyle(element);
      return {
        duration: style.animationDuration,
        timing: style.animationTimingFunction,
        name: style.animationName,
        visibility: style.visibility,
      };
    }),
  );
}

/** The box a skeleton's glint crosses: its size and whether it is filled. */
async function placeholder(page: Page) {
  return page.locator('.eq-loop-rest-hidden').evaluate((glint) => {
    const box = glint.parentElement!;
    const { width, height } = box.getBoundingClientRect();
    return { width, height, filled: getComputedStyle(box).backgroundColor !== 'rgba(0, 0, 0, 0)' };
  });
}

async function expectMotion(page: Page): Promise<void> {
  await expect(page.locator('.eq-loop')).toHaveCount(2);
  const [sweep, shimmer] = await loops(page);
  expect([sweep.name, sweep.duration, sweep.timing]).toEqual(['eq-slide-x', '2.4s', 'cubic-bezier(0.2, 0, 0, 1)']);
  expect([shimmer.name, shimmer.duration, shimmer.timing]).toEqual(['eq-slide-x', '0.9s', 'linear']);
  expect(shimmer.visibility).toBe('visible');
  expect(await placeholder(page)).toEqual({ width: 200, height: 40, filled: true });
}

async function expectStillness(page: Page): Promise<void> {
  await expect(page.locator('.eq-loop')).toHaveCount(2);
  const [sweep, shimmer] = await loops(page);
  expect(sweep.name, 'the segment rests where it starts').toBe('none');
  expect(shimmer.name).toBe('none');
  expect(shimmer.visibility, 'the glint is not drawn at rest').toBe('hidden');
  expect(await placeholder(page), 'and the skeleton under it is whole').toEqual({ width: 200, height: 40, filled: true });
}

for (const scripts of [false, true]) {
  test.describe(scripts ? 'once the runtime has drawn the page itself' : 'as the server drew the page', () => {
    test.use({ javaScriptEnabled: scripts });

    async function arrive(page: Page): Promise<void> {
      await page.goto('/waiting');
      if (!scripts) return;
      await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
      await page.evaluate(() => new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))));
    }

    test('the sweep and the shimmer run as the theme states them', async ({ page }) => {
      await page.emulateMedia({ reducedMotion: 'no-preference' });
      await arrive(page);
      await expectMotion(page);
    });

    test('both stand still where less motion was asked for', async ({ page }) => {
      await page.emulateMedia({ reducedMotion: 'reduce' });
      await arrive(page);
      await expectStillness(page);
    });
  });
}
