import { test, expect, type Page } from '@playwright/test';
import { photograph, type Picture } from '../support/png';
import { hydration, open } from '../support/pages';

/**
 * A box's borders in the browser (#712), on the sample's `/borders`: a side drawn alone read pixel by pixel as Photon's
 * tests read it, and a hover that widens a border and moves nothing. CI holds each scene to the golden Photon draws with
 * `scripts/check-cross-target-goldens.cs`.
 */

/** The colour at a pixel, as `r,g,b`. */
function at(picture: Picture, x: number, y: number): string {
  const i = (y * picture.width + x) * 4;
  return [...picture.rgba.slice(i, i + 3)].join(',');
}

/** A computed `box-shadow`, a layer each: the commas inside a colour's parentheses split nothing. */
const layers = (shadow: string): string[] => shadow.split(/,(?![^()]*\))/).map((layer) => layer.trim());

test.describe('A box’s borders', () => {
  test.use({ viewport: { width: 1600, height: 4000 } });

  test('a side alone tapers around the corners it meets', async ({ page }) => {
    await open(page, '/borders');
    const scene = await photograph(page, 'border-side-alone');

    expect(at(scene, 24, 70), '10 above the bottom edge and 4 in, the band reaches up the corner').toBe('0,0,0');
    expect(at(scene, 70, 72), '8 above the bottom edge at the middle, past the side').toBe('255,255,255');
    expect(at(scene, 70, 76), 'inside the side').toBe('0,0,0');
  });

  test('a hover that widens the border leaves the content where it stood', async ({ page }) => {
    await open(page, '/borders');
    const content = page.locator('#border-hover-content');
    const box = page.locator('#border-hover');
    const rest = { content: await content.boundingBox(), box: await box.boundingBox() };

    await box.hover({ position: { x: 2, y: 2 } });
    await expect(box, 'the pointer is over it').toHaveCSS('border-top-width', '3px');
    const hovered = { content: await content.boundingBox(), box: await box.boundingBox() };

    expect(hovered.content, 'the content stands still').toEqual(rest.content);
    expect(hovered.box, 'and the box keeps its size').toEqual(rest.box);
  });
});

// A border that states a cutout (#3011), drawn by the pieces around its child: what a box holds, and what follows it.
test.describe('A border that makes way for a child', () => {
  test.use({ viewport: { width: 1600, height: 4000 } });

  test('holds its content in itself only for a line drawn under it', async ({ page }) => {
    await open(page, '/borders');
    const scene = await photograph(page, 'border-cutout-raised');

    expect(at(scene, 30, 50), 'drawn over its box, the raised child still stands over what follows the box').toBe('0,128,0');
    expect(at(scene, 150, 50), 'drawn inside the edge, the box holds its child, under what follows it').toBe('255,0,0');
  });

  // The piece across the gap ends where the end window begins, so a length read wrong leaves a hole in a side nothing cuts.
  for (const [name, bookmark, row, side] of [
    ['a label on the top', 'border-cutout', 75, 'bottom'],
    ['the same, right to left', 'border-cutout-rtl', 75, 'bottom'],
    ['a label on the bottom', 'border-cutout-bottom', 20, 'top'],
  ] as const) {
    test(`draws the side across from its gap whole, for ${name}`, async ({ page }) => {
      await open(page, '/borders');
      const scene = await photograph(page, bookmark);

      const holes = [];
      for (let x = 25; x < 215; x++) if (at(scene, x, row) !== '0,0,0') holes.push(x);
      expect(holes, `the ${side} side from one corner to the other`).toEqual([]);
    });
  }

  test('a collapsed colour follows the scroll as a plain border’s does, at once', async ({ page }) => {
    await open(page, '/borders');
    const colours = await page.locator('#border-cutout-collapsing').evaluate((section) => {
      const plain = section.querySelector('#border-collapsing-plain')!;
      const piece = section.querySelector('#border-collapsing-cut > .eq-cut-rest')!;
      const before = [getComputedStyle(plain).outlineColor, getComputedStyle(piece).borderTopColor];
      // What a collapsing header publishes, read in the same task: a colour that glides still says the old one.
      section.setAttribute('data-eq-collapse', '');
      (section as HTMLElement).style.setProperty('--eq-collapse', '1');
      return { before, after: [getComputedStyle(plain).outlineColor, getComputedStyle(piece).borderTopColor] };
    });

    expect(colours.before, 'both are black at rest').toEqual(['rgb(0, 0, 0)', 'rgb(0, 0, 0)']);
    expect(colours.after[0], 'the plain box follows the scroll').toContain('1 0 0');
    expect(colours.after[1], 'and so does the cut one’s line').toBe(colours.after[0]);
  });
});

// Two states at once, and a box inside a box: each state's part of a border is its own, on the server's markup and after
// the twin in the browser has lowered the page again.
for (const [drawn, javaScriptEnabled] of [['as the server wrote it', false], ['hydrated', true]] as const) {
  test.describe(`A state’s border drawn over no room, ${drawn}`, () => {
    test.use({ viewport: { width: 1600, height: 4000 }, javaScriptEnabled });

    async function borders(page: Page): Promise<void> {
      await open(page, '/borders');
      if (javaScriptEnabled) expect((await hydration(page)).hydrated).toBe(true);
    }

    test('a focus ring stays under a press that raises the box', async ({ page, browserName }) => {
      await borders(page);
      const control = page.locator('#border-focus-press button');
      await control.scrollIntoViewIfNeeded();
      await control.focus();
      const focused = await photograph(page, 'border-focus-press');
      expect(at(focused, 20, 35), 'focused, the ring is on the box’s start edge').toBe('0,0,0');
      expect(at(focused, 24, 35), 'and the box’s inside is clear').toBe('255,255,255');

      const face = control.locator('> *').first();
      const shadow = () => face.evaluate((element) => getComputedStyle(element).boxShadow);
      const atRest = await shadow();
      // Firefox marks no button active under the space bar, so there the pointer presses the focused control.
      if (browserName === 'firefox') { await control.hover(); await page.mouse.down(); } else await page.keyboard.down('Space');
      await expect.poll(shadow, 'the press raises it').not.toBe(atRest);
      const pressed = await photograph(page, 'border-focus-press');
      if (browserName === 'firefox') await page.mouse.up(); else await page.keyboard.up('Space');

      expect(at(pressed, 20, 35), 'pressed too, the ring stays').toBe('0,0,0');
    });

    test('a box’s hover is not drawn by the box inside it', async ({ page }) => {
      await borders(page);
      await page.locator('#border-nested').hover({ position: { x: 110, y: 60 } });
      const scene = await photograph(page, 'border-nested');

      expect(at(scene, 118, 65), 'the outer box draws its own end side').toBe('0,0,0');
      expect(at(scene, 59, 30), 'the inner one, which is not under the pointer, draws none').toBe('255,255,255');
      expect(at(scene, 21, 30), 'where the inner box stands, over the outer one’s start side').toBe('0,0,0');
    });

    test('a state’s border glides, and the box’s own inner shadow stays', async ({ page }) => {
      await borders(page);
      const face = page.locator('#border-glide > *').first();
      await face.scrollIntoViewIfNeeded();
      const own = 'rgb(255, 0, 0) 0px 0px 6px 0px inset';
      const rest = layers(await face.evaluate((element) => getComputedStyle(element).boxShadow));

      // The glide of 200 ms lasts a minute while it is read, so a busy machine is never past it: a time is written over this factor.
      await page.evaluate(() => document.documentElement.style.setProperty('--eq-motion', '300'));
      await face.hover();
      await expect.poll(() => face.evaluate((element) => element.getAnimations().length), 'the hover sets it gliding').toBeGreaterThan(0);
      const halfway = layers(await face.evaluate((element) => {
        for (const animation of element.getAnimations()) {
          animation.pause();
          animation.currentTime = 30_000;
        }
        return getComputedStyle(element).boxShadow;
      }));

      expect(halfway.at(-1), 'the box’s own shadow is paired with itself and does not move').toBe(own);
      expect(rest.at(-1)).toBe(own);
      expect(rest, 'at rest: the ring’s two, the slot’s four blank ones and the box’s own').toHaveLength(7);
      expect(halfway).toHaveLength(7);
      const bottom = halfway.map((layer) => /^rgba?\(0, 0, 0(?:, 0\.\d+)?\) 0px (-\d+(?:\.\d+)?)px 0px 0px inset$/.exec(layer))
        .find((match) => match !== null);
      expect(Number(bottom?.[1]), 'the bottom side is on its way').toBeGreaterThan(-6);
      expect(Number(bottom?.[1])).toBeLessThan(0);
    });
  });
}
