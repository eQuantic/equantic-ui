import { test, expect, type Page } from '@playwright/test';
import { photograph, type Picture } from '../support/png';
import { hydration, open } from '../support/pages';

/**
 * A box's shadows in the browser (#2482), on the sample's `/shadows`: the definition read pixel by pixel as Photon's
 * tests read it, a hover that adds an outer shadow ahead of inner ones read halfway through its transition, and a card
 * at the theme's level 3. CI holds each design language's scene to the golden Photon draws with
 * `scripts/check-cross-target-goldens.cs`.
 */

/** The colour at a pixel, as `r,g,b`. */
function at(picture: Picture, x: number, y: number): string {
  const i = (y * picture.width + x) * 4;
  return [...picture.rgba.slice(i, i + 3)].join(',');
}

/** A computed `box-shadow`, a layer each: the commas inside a colour's parentheses split nothing. */
const layers = (shadow: string): string[] => shadow.split(/,(?![^()]*\))/).map((layer) => layer.trim());

// The server's markup is what the C# realizer wrote, and what a page shows until it hydrates; after it, the twin in the
// browser has lowered the page again. Each case runs on both, so a rule broken on one side is read on it.
for (const [drawn, javaScriptEnabled] of [['as the server wrote it', false], ['hydrated', true]] as const) {
  test.describe(`A box’s shadows, ${drawn}`, () => {
    test.use({ viewport: { width: 1600, height: 4000 }, javaScriptEnabled });

    /** The page as this side draws it: with a runtime, once it has taken the server's markup over. */
    async function shadows(page: Page): Promise<void> {
      await open(page, '/shadows');
      if (javaScriptEnabled) expect((await hydration(page)).hydrated).toBe(true);
    }

    test('the first of a list is on top, a shadow is cut under its box, and a spread keeps a square corner', async ({ page }) => {
      await shadows(page);
      const scene = await photograph(page, 'shadow-definition');

      expect(at(scene, 69, 44), '5 out of the edge, the first ring is on top').toBe('255,0,0');
      expect(at(scene, 79, 44), '15 out, only the second reaches').toBe('0,0,255');
      expect(at(scene, 128, 44), 'under a box with no fill, the page').toBe('255,255,255');
      expect(at(scene, 157, 73), 'the corner of a spread square box is square').toBe('0,0,0');
    });

    test('a shadow cast sideways falls where its offset says', async ({ page }) => {
      await shadows(page);
      const scene = await photograph(page, 'shadow-drawer');

      // Ant's drawer at the end of a window, 10 before its edge: about 240 of 255 with the offsets, and 247 without them.
      expect(scene.rgba[(80 * scene.width + 110) * 4]).toBeLessThan(244);
    });

    test('a hover that adds an outer shadow ahead of inner ones glides it in', async ({ page }) => {
      await shadows(page);
      const found = await page.locator('#shadow-hover').evaluateHandle((root) =>
        [...root.querySelectorAll('*')].find((element) => getComputedStyle(element).boxShadow !== 'none')!);
      const face = found.asElement()!;
      await face.scrollIntoViewIfNeeded();
      const rest = layers(await face.evaluate((element) => getComputedStyle(element as Element).boxShadow));
      expect(rest, 'at rest: the ring’s two, a blank outer layer and the three inner ones').toHaveLength(6);

      // The glide of 200 ms lasts a minute while it is read, so a busy machine is never past it: a time is written over this factor.
      await page.evaluate(() => document.documentElement.style.setProperty('--eq-motion', '300'));
      await face.hover();
      await expect.poll(() => face.evaluate((element) => (element as Element).getAnimations().length), 'the hover sets it gliding')
        .toBeGreaterThan(0);
      const halfway = layers(await face.evaluate((element) => {
        for (const animation of (element as Element).getAnimations()) {
          animation.pause();
          animation.currentTime = 30_000;
        }
        return getComputedStyle(element as Element).boxShadow;
      }));

      expect(halfway, 'the outer layer at half its size, where a change the browser cannot pair jumps to its end')
        .toContainEqual(expect.stringMatching(/^rgba?\(26, 26, 26, 0\.\d+\) 0px -0\.\d+px 0px 0\.\d+px$/));
    });

    test('a card at the theme’s level 3 casts the level’s list', async ({ page }) => {
      await shadows(page);
      const shadow = await page.locator('#shadow-elevation').evaluate((element) => getComputedStyle(element).boxShadow);

      expect(layers(shadow)).toContainEqual(expect.stringMatching(/0px 6px 16px -2px$/));
    });
  });
}
