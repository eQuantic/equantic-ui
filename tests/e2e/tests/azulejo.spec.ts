import { test, expect, type Page } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { inflateSync } from 'node:zlib';

/**
 * Cura's azulejo in FIREFOX, held to the goldens Photon's Reference backend draws (#1938). CI holds Chrome to them
 * with `scripts/check-cross-target-goldens.cs`; this makes the same comparison in the other engine, locally, since
 * this suite does not run in CI. The scenes, the tolerances and the fence are the script's:
 *
 * - `fade-probe`, a white box under every kind of mask over black: the browser's red channel is the mask (it blends
 *   sRGB-encoded values, so white at a over black is a), the golden's alpha, within 2/255 at every pixel;
 * - `azulejo-hero`, the hero's field over Cura's cream: every channel within 4/255 at 99% of pixels, and within the edge
 *   bound at any;
 * - the three slabs, `azulejo-quote`, `azulejo-pre-registration` and `azulejo-get-started`, on the cream: held as the
 *   hero is, with their own edge bound, since both targets blend their faint white over the dark ground in the same
 *   space (#1953).
 *
 * And, in Chrome and in Firefox, the page's `KeptMask`: masks and patterns a component holds in its state, which the
 * browser rebuilds as the kinds they are, with the numbers they were built with, on a reload and on a navigation inside
 * the app, and a press where a mask hides everything, which still reaches the pressable under it.
 */

const goldens = join(__dirname, '..', '..', 'eQuantic.UI.Native.Engine.Tests', 'Goldens');

/**
 * The hero's bound at any pixel, the antialiased edges of the tile's circles: the script's. Measured on the first run:
 * 7/255 in Chrome 157, 5/255 in Firefox 159.
 */
const heroEdge = 8;

/**
 * A slab's bound at any pixel, the arc of its rounded corners, which is this browser's own: the script's is Chrome's.
 * Measured in Firefox 146: 26, 26 and 28/255 on the three slabs, the same with WebRender's software setting on and off.
 * Chrome's own rasterizers part on the same arcs, up to 58/255 where it has no GPU, so the script states one (#2412).
 */
const slabEdge = 29;

/**
 * How many pixels of a slab may pass 11/255, the script's bound: the four arcs' and no more, so that a line drawn in a
 * wrong colour fails however close the colour is. Measured in Firefox 146: 103, 102 and 104.
 */
const slabArcs = 120;

interface Picture {
  width: number;
  height: number;
  rgba: Uint8Array;
}

/** An 8-bit RGB or RGBA PNG, any scanline filter: what the goldens and the browser's captures are. */
function decode(png: Buffer): Picture {
  let width = 0;
  let height = 0;
  let channels = 0;
  const parts: Buffer[] = [];
  for (let at = 8; at + 8 <= png.length; ) {
    const length = png.readUInt32BE(at);
    const type = png.toString('ascii', at + 4, at + 8);
    const data = png.subarray(at + 8, at + 8 + length);
    if (type === 'IHDR') {
      width = data.readUInt32BE(0);
      height = data.readUInt32BE(4);
      channels = data[9] === 6 ? 4 : data[9] === 2 ? 3 : 0;
      if (data[8] !== 8 || channels === 0 || data[12] !== 0) throw new Error(`unsupported PNG, colour type ${data[9]}`);
    } else if (type === 'IDAT') parts.push(data);
    else if (type === 'IEND') break;
    at += 12 + length;
  }
  const raw = inflateSync(Buffer.concat(parts));
  const stride = width * channels;
  const rows = new Uint8Array(stride * height);
  for (let y = 0; y < height; y++) {
    const filter = raw[y * (stride + 1)];
    for (let x = 0; x < stride; x++) {
      const value = raw[y * (stride + 1) + 1 + x];
      const left = x >= channels ? rows[y * stride + x - channels] : 0;
      const up = y > 0 ? rows[(y - 1) * stride + x] : 0;
      const corner = x >= channels && y > 0 ? rows[(y - 1) * stride + x - channels] : 0;
      let predicted = 0;
      if (filter === 1) predicted = left;
      else if (filter === 2) predicted = up;
      else if (filter === 3) predicted = (left + up) >> 1;
      else if (filter === 4) {
        const p = left + up - corner;
        const [pa, pb, pc] = [Math.abs(p - left), Math.abs(p - up), Math.abs(p - corner)];
        predicted = pa <= pb && pa <= pc ? left : pb <= pc ? up : corner;
      }
      rows[y * stride + x] = (value + predicted) & 0xff;
    }
  }
  if (channels === 4) return { width, height, rgba: rows };
  const rgba = new Uint8Array(width * height * 4);
  for (let p = 0; p < width * height; p++) {
    rgba.set([rows[p * 3], rows[p * 3 + 1], rows[p * 3 + 2], 255], p * 4);
  }
  return { width, height, rgba };
}

async function photograph(page: Page, scene: string): Promise<Picture> {
  const element = page.locator(`#${scene}`);
  const box = await element.boundingBox();
  expect(box, `${scene} is on the page`).not.toBeNull();
  for (const value of [box!.x, box!.y, box!.width, box!.height]) {
    expect(Number.isInteger(value), `${scene} sits on whole pixels: ${JSON.stringify(box)}`).toBe(true);
  }
  return decode(await page.screenshot({ clip: box!, scale: 'device', animations: 'disabled' }));
}

/** The worst difference, where it is, and how many pixels pass a bound. */
function compare(web: Picture, golden: Picture, alpha: boolean, bound: number) {
  let worst = 0;
  let worstAt = 0;
  let beyond = 0;
  for (let i = 0; i < web.rgba.length; i += 4) {
    let d = 0;
    if (alpha) d = Math.abs(web.rgba[i] - golden.rgba[i + 3]);
    else for (let c = 0; c < 3; c++) d = Math.max(d, Math.abs(web.rgba[i + c] - golden.rgba[i + c]));
    if (d > worst) [worst, worstAt] = [d, i / 4];
    if (d > bound) beyond++;
  }
  const pixels = web.rgba.length / 4;
  return { worst, at: [worstAt % web.width, Math.floor(worstAt / web.width)], beyond, share: beyond / pixels };
}

test.describe('The azulejo, held to the goldens Photon draws', () => {
  test.use({ viewport: { width: 1600, height: 4000 }, deviceScaleFactor: 2 });

  test('in Firefox, the probe is every mask within 2/255, and the hero and the slabs within the rasterizers', async ({ page, browserName }) => {
    test.skip(browserName !== 'firefox', 'this comparison is Firefox\'s; CI holds Chrome to the goldens');
    const errors: string[] = [];
    page.on('pageerror', (error) => errors.push(error.message));
    await page.goto('/azulejo');
    await page.waitForLoadState('networkidle');

    const probe = await photograph(page, 'fade-probe');
    const probeGolden = decode(readFileSync(join(goldens, 'fade-probe.png')));
    expect([probe.width, probe.height]).toEqual([probeGolden.width, probeGolden.height]);
    const probed = compare(probe, probeGolden, true, 2);
    console.log(`fade-probe: worst ${probed.worst}/255 at ${probed.at}`);
    expect(probed.worst, `the mask at ${probed.at}`).toBeLessThanOrEqual(2);

    const hero = await photograph(page, 'azulejo-hero');
    const heroGolden = decode(readFileSync(join(goldens, 'azulejo-hero.png')));
    expect([hero.width, hero.height]).toEqual([heroGolden.width, heroGolden.height]);
    const compared = compare(hero, heroGolden, false, 4);
    console.log(`azulejo-hero: worst ${compared.worst}/255 at ${compared.at}, ${(compared.share * 100).toFixed(2)}% beyond 4`);
    expect(compared.share, 'the pixels beyond 4/255').toBeLessThanOrEqual(0.01);
    expect(compared.worst, `the worst pixel, at ${compared.at}`).toBeLessThanOrEqual(heroEdge);

    for (const slab of ['azulejo-quote', 'azulejo-pre-registration', 'azulejo-get-started']) {
      const web = await photograph(page, slab);
      const golden = decode(readFileSync(join(goldens, `${slab}.png`)));
      expect([web.width, web.height]).toEqual([golden.width, golden.height]);
      const held = compare(web, golden, false, 4);
      console.log(`${slab}: worst ${held.worst}/255 at ${held.at}, ${(held.share * 100).toFixed(2)}% beyond 4`);
      expect(held.share, `${slab}: the pixels beyond 4/255`).toBeLessThanOrEqual(0.01);
      expect(held.worst, `${slab}: the worst pixel, at ${held.at}`).toBeLessThanOrEqual(slabEdge);
      expect(compare(web, golden, false, 11).beyond, `${slab}: the pixels beyond 11/255`).toBeLessThanOrEqual(slabArcs);
    }

    expect(errors).toEqual([]);
  });
});

/**
 * The kept masks are drawn, and a press on the half the linear mask hides reaches the pressable: `elementFromPoint` at
 * that point is the pressable or inside it, and a real click there counts, which a mask that took the pointer, or a
 * cell above it, would stop.
 */
async function keptMaskHoldsAndTakesThePress(page: Page, presses: number): Promise<void> {
  const masked = page.locator('#kept-mask > div').first();
  await expect(masked, 'the linear mask arrived as its kind').toHaveCSS('mask-image', /linear-gradient/);
  await expect(page.locator('#kept-field > div').first(), 'and the radial one as its own').toHaveCSS('mask-image', /radial-gradient/);
  await expect(page.locator('#kept-hero > div').first(), 'a mask held as its own kind').toHaveCSS('mask-image', /radial-gradient/);
  await expect(page.locator('#kept-hero > div > div').first(), 'a drawing held by its base keeps its tile size').toHaveCSS(
    'background-size',
    /30%/,
  );
  const pressable = page.getByRole('button', { name: 'Press the hidden half' });
  await expect(pressable.locator('xpath=./*').first(), 'the grid pattern arrived as its kind').toHaveCSS(
    'background-image',
    /linear-gradient/,
  );

  const box = await page.locator('#kept-mask').boundingBox();
  expect(box, 'the kept mask is on the page').not.toBeNull();
  const point = { x: box!.x + box!.width * 0.8, y: box!.y + box!.height / 2 };
  const hit = await pressable.evaluate(
    (element, { x, y }) => {
      const found = document.elementFromPoint(x, y);
      return found !== null && (found === element || element.contains(found));
    },
    point,
  );
  expect(hit, 'the point the mask hides is the pressable').toBe(true);
  await page.mouse.click(point.x, point.y);
  await expect(pressable, 'a press where the mask hides everything reaches the pressable').toContainText(`Pressed ${presses}`);
  // The press rebuilt the component in the browser, from the state it hydrated: the floats each constructor was handed
  // compare as the server's singles, a mask held as its own kind and a drawing held by its base alike.
  await expect(page.locator('#kept-numbers'), 'what each value was built with came back as it was built').toHaveText('Kept as built');
}

test.describe("A mask held in a page's state, in Chrome and in Firefox", () => {
  test.use({ viewport: { width: 1600, height: 2400 } });

  test('is rebuilt as its kind on a reload and on a navigation, and a press under its zero reaches the pressable', async ({
    page,
  }) => {
    const errors: string[] = [];
    page.on('pageerror', (error) => errors.push(error.message));

    await page.goto('/azulejo');
    await page.waitForLoadState('networkidle');
    await keptMaskHoldsAndTakesThePress(page, 1);

    // Away and back through the app's own links: the document stays, and the state arrives by the navigation's
    // payload, which the twin builds from.
    await page.evaluate(() => ((window as unknown as { __kept: number }).__kept = 1));
    await page.locator('a[href="/colors"]').first().click();
    await page.waitForURL('**/colors');
    await page.locator('a[href="/desk"]').first().click();
    await page.waitForURL('**/desk');
    await page.locator('a[href="/azulejo"]').first().click();
    await page.waitForURL('**/azulejo');
    expect(await page.evaluate(() => (window as unknown as { __kept?: number }).__kept), 'one document').toBe(1);
    await keptMaskHoldsAndTakesThePress(page, 1);

    await page.reload();
    await page.waitForLoadState('networkidle');
    await keptMaskHoldsAndTakesThePress(page, 1);

    expect(errors).toEqual([]);
  });
});
