import { test, expect, type Page } from '@playwright/test';
import { photograph, type Picture } from '../support/png';
import { hydration, open } from '../support/pages';

// Firefox too: what a mask, a gradient and a blur held in a page's state look like is each engine's own drawing (#1938).

/**
 * A box's fill is a brush (#2528), over the served page at /brushes.
 *
 * Each scene's pixels are the browser's readings `AGradientRunsAsTheBrowserDrawsItTests` holds Photon to, so the two
 * targets are asked the same questions of the same fills. They are read twice: with no script, which is what the
 * server's lowering draws, and once the page has hydrated, which is what the runtime's twin draws. And one brush of
 * each kind, held in a component's state, comes back with every member.
 */

type Rgb = [number, number, number];

/** How far a channel may be from the reading, in 255ths. */
const TOLERANCE = 2;

const gray = (value: number): Rgb => [value, value, value];

const SCENES: { scene: string; reads: [number, number, Rgb][] }[] = [
  {
    scene: 'scene-five',
    reads: [
      [0, 239, [255, 2, 0]],
      [200, 120, [0, 255, 0]],
      [100, 200, [249, 255, 0]],
      [300, 40, [0, 7, 248]],
    ],
  },
  { scene: 'scene-wide', reads: [[399, 0, gray(188)], [0, 239, gray(68)]] },
  { scene: 'scene-tall', reads: [[239, 0, gray(68)], [0, 399, gray(187)]] },
  { scene: 'scene-circle', reads: [[150, 120, gray(128)], [100, 170, gray(128)], [199, 120, gray(254)]] },
  { scene: 'scene-over', reads: [[0, 20, [128, 0, 0]], [399, 20, [255, 127, 127]]] },
  { scene: 'scene-border', reads: [[5, 30, gray(7)], [195, 30, gray(250)]] },
];

const at = (picture: Picture, x: number, y: number): Rgb => {
  const i = (y * picture.width + x) * 4;
  return [picture.rgba[i], picture.rgba[i + 1], picture.rgba[i + 2]];
};

async function readScenes(page: Page, drawnBy: string) {
  for (const { scene, reads } of SCENES) {
    const picture = await photograph(page, scene);
    for (const [x, y, expected] of reads) {
      const actual = at(picture, x, y);
      const off = Math.max(...actual.map((channel, index) => Math.abs(channel - expected[index])));
      expect
        .soft(off, `${scene} at (${x}, ${y}), drawn by ${drawnBy}: ${actual} where the reading is ${expected}`)
        .toBeLessThanOrEqual(TOLERANCE);
    }
  }
}

/** The whole page, so that every scene is inside the viewport's height when it is photographed. */
test.use({ viewport: { width: 1280, height: 2200 } });

test.describe('brushes (#2528)', () => {
  test('the server draws each fill as the browser reads it', async ({ browser, baseURL }) => {
    const context = await browser.newContext({ javaScriptEnabled: false, viewport: { width: 1280, height: 2200 } });
    const page = await context.newPage();
    await page.goto(`${baseURL}/brushes`);
    await readScenes(page, 'the server');
    await context.close();
  });

  test('the runtime draws each fill as the browser reads it', async ({ page }) => {
    await open(page, '/brushes');
    await hydration(page);
    await readScenes(page, 'the runtime');
  });

  test('one brush of each kind held in the state comes back with every member', async ({ page }) => {
    await open(page, '/brushes');
    const record = await hydration(page);
    expect(record.drewOver, "the client's tree matched the server's markup").toEqual([]);
    expect(record.hydrated).toBe(true);

    // A press builds the line again from the state the browser holds, so what it says is the browser's own reading.
    await page.locator('#kept-again').getByRole('button').click();
    await expect(page.locator('#kept-brushes')).toHaveText('Every brush kept, built 1');
  });
});
