import { test, expect } from '@playwright/test';
import { photograph, type Picture } from '../support/png';
import { open } from '../support/pages';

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
