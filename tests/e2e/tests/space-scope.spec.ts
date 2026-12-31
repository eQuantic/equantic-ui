import { test, expect, type Page } from '@playwright/test';

// On the hydration site: /spacing, a page of sections on other spacing grids.

/**
 * The spacing scale a theme states, read by a real browser (#2448). The page (`/spacing`, `tests/HydrationSite`) holds
 * a section under a theme on a 6dp grid, a section nested in it that goes back to the default grid, and text outside
 * both. A step is the variable `--eq-space-s4` and the cascade decides what it is where it is read, so the proof is the
 * COMPUTED value at each label, and the computed padding of an element that writes the step as `var(--eq-space-s4)`
 * placed there, which no component writes yet (every spacing member still takes a float until the next slice). It is
 * read twice: as the server drew it (scripts off) and once the runtime has adopted the page and drawn it with its own
 * twin of the lowering.
 */

const DEFAULT_GRID = { s1: 4, s2: 8, s3: 12, s4: 16, s5: 20, s6: 24, s8: 32, s10: 40, s12: 48, s16: 64 };
const SIX_GRID = { s1: 6, s2: 12, s3: 18, s4: 24, s5: 30, s6: 36, s8: 48, s10: 60, s12: 72, s16: 96 };

const LABELS: Record<string, typeof DEFAULT_GRID> = {
  'outside before': DEFAULT_GRID,
  'inside six': SIX_GRID,
  'back on the default grid': DEFAULT_GRID,
  'inside six again': SIX_GRID,
  'outside after': DEFAULT_GRID,
};

interface Reading {
  variables: Record<string, string>;
  padding: string;
  scoped: boolean;
}

/** What a label's element reads: the ten variables, and the padding of a child that writes `var(--eq-space-s4)`. */
async function read(page: Page, label: string): Promise<Reading> {
  return page.evaluate((text) => {
    const element = Array.from(document.body.querySelectorAll('*')).find(
      (candidate) => candidate.children.length === 0 && candidate.textContent === text,
    );
    if (!element) throw new Error(`no element reads "${text}"`);
    const style = getComputedStyle(element);
    const variables: Record<string, string> = {};
    for (const rung of ['s1', 's2', 's3', 's4', 's5', 's6', 's8', 's10', 's12', 's16'])
      variables[rung] = style.getPropertyValue(`--eq-space-${rung}`).trim();
    const probe = document.createElement('div');
    probe.style.paddingLeft = 'var(--eq-space-s4)';
    element.appendChild(probe);
    const padding = getComputedStyle(probe).paddingLeft;
    probe.remove();
    return { variables, padding, scoped: element.closest('.eq-space-scope') !== null };
  }, label);
}

const px = (grid: typeof DEFAULT_GRID) => Object.fromEntries(Object.entries(grid).map(([k, v]) => [k, `${v}px`]));

async function expectScales(page: Page): Promise<void> {
  const root = await page.evaluate(() => {
    const style = getComputedStyle(document.documentElement);
    return Object.fromEntries(
      ['s1', 's2', 's3', 's4', 's5', 's6', 's8', 's10', 's12', 's16'].map((rung) => [rung, style.getPropertyValue(`--eq-space-${rung}`).trim()]),
    );
  });
  expect(root, ':root declares the app theme\'s scale').toEqual(px(DEFAULT_GRID));

  for (const [label, grid] of Object.entries(LABELS)) {
    const seen = await read(page, label);
    expect(seen.variables, `the ten variables at "${label}"`).toEqual(px(grid));
    expect(seen.padding, `a step written as var(--eq-space-s4) at "${label}"`).toBe(`${grid.s4}px`);
  }

  // Which labels stand inside a section that declares its own scale: the markers are on the two sections' own elements.
  expect((await read(page, 'outside before')).scoped).toBe(false);
  expect((await read(page, 'inside six')).scoped).toBe(true);
  expect((await read(page, 'back on the default grid')).scoped).toBe(true);
  expect((await read(page, 'outside after')).scoped).toBe(false);
  expect(await page.locator('.eq-space-scope').count(), 'two sections declare a scale, one element each').toBe(2);
}

test.describe('a theme states its spacing scale', () => {
  test.describe('as the server drew the page', () => {
    test.use({ javaScriptEnabled: false });

    test('a step resolves against the nearest scale, and the sibling outside keeps the page\'s', async ({ page }) => {
      await page.goto('/spacing');
      await expectScales(page);
    });
  });

  test('a step resolves against the nearest scale once the runtime has drawn the page itself', async ({ page }, info) => {
    await page.goto('/spacing');
    await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
    await page.evaluate(() => new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))));
    await expectScales(page);
    await page.screenshot({ path: info.outputPath('space-scope.png') });
  });
});
