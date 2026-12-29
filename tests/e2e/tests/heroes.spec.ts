import { test, expect, type Page } from '@playwright/test';
import { hydration, open } from '../support/pages';

/**
 * The gallery's pictures flying from the wall to the page of the one that is opened, and back (#1561), in a browser's own
 * layout and its own top layer. The clock is held, so every number here is one frame's.
 */

interface Box {
  readonly x: number;
  readonly y: number;
  readonly width: number;
  readonly height: number;
}

const middle = (box: Box): [number, number] => [box.x + box.width / 2, box.y + box.height / 2];
const apart = (a: Box, b: Box): number => Math.hypot(middle(a)[0] - middle(b)[0], middle(a)[1] - middle(b)[1]);

/** What flies now, the largest first: the panel's picture, then its name. */
const flying = (page: Page): Promise<Box[]> =>
  page.evaluate(() =>
    [...document.querySelectorAll('body > [popover="manual"][inert] > *')]
      .map((element) => element.getBoundingClientRect())
      .map(({ x, y, width, height }) => ({ x, y, width, height }))
      .sort((a, b) => b.width * b.height - a.width * a.height));

/** The box and the opacity of the largest Hero in `within`: the panel's picture. */
const picture = (page: Page, within: string): Promise<Box & { opacity: number }> =>
  page.evaluate((selector) => {
    const [largest] = [...document.querySelectorAll(`${selector} [data-eq-hero]:not([inert] *)`)]
      .map((element) => ({ element, box: element.getBoundingClientRect() }))
      .sort((a, b) => b.box.width * b.box.height - a.box.width * a.box.height);
    const { x, y, width, height } = largest.box;
    return { x, y, width, height, opacity: Number(getComputedStyle(largest.element).opacity) };
  }, within);

/** Opens `route` with the clock in the test's hand from the moment the page is up. */
async function held(page: Page, route: string): Promise<void> {
  await page.clock.install();
  await open(page, route);
  await hydration(page);
  await page.clock.pauseAt(new Date(Date.now() + 60_000));
}

/** Runs the clock a frame at a time until `true` is answered: what a navigation loads arrives in real time. */
async function until(page: Page, what: string, is: () => Promise<boolean>): Promise<void> {
  for (let i = 0; i < 400; i++) {
    if (await is()) return;
    await page.clock.runFor(16);
    await new Promise((resolve) => setTimeout(resolve, 10));
  }
  throw new Error(`${what} never came`);
}

const wall = 'a[href="/gallery/6"]';

test('a picture flies to the page that opens, and the page keeps its place meanwhile', async ({ page }, info) => {
  await held(page, '/gallery');
  await page.locator(wall).scrollIntoViewIfNeeded();
  const from = await picture(page, wall);
  await page.locator(wall).click();
  await until(page, 'the flight', async () => (await flying(page)).length > 0);

  const to = await picture(page, 'body');
  expect(to.width).toBeGreaterThan(from.width * 1.5);
  expect(to.opacity).toBe(0);
  const start = await flying(page);
  expect(start).toHaveLength(2);
  expect(apart(start[0], from), 'the flight starts where the picture was').toBeLessThan(30);

  // What the page draws in the picture's place is measured and painted before the first frame that shows it.
  const joints = await page.evaluate(() =>
    [...document.querySelectorAll('[data-eq-hero] + [inert] svg > *')]
      .map((line) => line.getBoundingClientRect())
      .map(({ width, height }) => (width > height ? width : height)));
  expect(joints).toHaveLength(5);
  expect(Math.max(...joints), 'the joints cross the whole room').toBeGreaterThan(to.width * 0.95);

  const widths: number[] = [];
  for (let i = 0; i < 5; i++) {
    const [box] = await flying(page);
    widths.push(box.width);
    await page.screenshot({ path: info.outputPath(`flight-${i}.png`) });
    await page.clock.runFor(50);
  }
  expect(widths).toEqual([...widths].sort((a, b) => a - b));
  expect(new Set(widths).size).toBe(widths.length);

  await page.clock.runFor(200);
  expect(await flying(page)).toEqual([]);
  expect((await picture(page, 'body')).opacity).toBe(1);
  await page.screenshot({ path: info.outputPath('landed.png') });
});

test('a back pressed in flight turns the picture where it is', async ({ page }) => {
  await held(page, '/gallery');
  await page.locator(wall).scrollIntoViewIfNeeded();
  const home = await picture(page, wall);
  await page.locator(wall).click();
  await until(page, 'the flight', async () => (await flying(page)).length > 0);
  await page.clock.runFor(100);
  const [turned] = await flying(page);

  await page.evaluate(() => history.back());
  let last = turned;
  let jump = 0;
  await until(page, 'the wall', async () => {
    const [box] = await flying(page);
    if (!box) return new URL(page.url()).pathname === '/gallery';
    jump = Math.max(jump, apart(box, last));
    last = box;
    return false;
  });
  expect(jump, 'how far the picture moved in one frame').toBeLessThan(120);
  const landed = await picture(page, wall);
  expect(landed.opacity).toBe(1);
  expect(apart(landed, home)).toBeLessThan(2);
});

/**
 * Flies the panel's picture to its page with `own` written on the picture there and `around` on the box it stands in. The
 * rules find the page's element and its copy alike, by the classes both carry.
 */
async function flyUnder(page: Page, own: string, around: string): Promise<void> {
  await page.clock.install();
  await open(page, '/gallery/6');
  await hydration(page);
  const rules = await page.evaluate(([own, around]) => {
    const [drawn] = [...document.querySelectorAll('[data-eq-hero]')]
      .sort((a, b) => b.getBoundingClientRect().width - a.getBoundingClientRect().width);
    const of = (element: Element) => `[class="${element.className}"]`;
    return `${of(drawn)} { ${own}; } ${of(drawn.parentElement!)} { ${around}; }`;
  }, [own, around]);
  await open(page, '/gallery');
  await hydration(page);
  // A sheet the page adopts: its policy takes no style it did not write.
  await page.evaluate((text) => {
    const sheet = new CSSStyleSheet();
    sheet.replaceSync(text);
    document.adoptedStyleSheets = [...document.adoptedStyleSheets, sheet];
  }, rules);
  await page.clock.pauseAt(new Date(Date.now() + 60_000));
  await page.locator(wall).scrollIntoViewIfNeeded();
  await page.locator(wall).click();
  await until(page, 'the flight', async () => (await flying(page)).length > 0);
}

/** What the page draws in the picture's place is cut where the picture is: by a box that clips, and by a scroller. */
for (const overflow of ['hidden', 'hidden auto']) test(`what stands in for a picture is cut by a box of overflow ${overflow}`, async ({ page }) => {
  await flyUnder(page, 'flex-shrink: 0', `overflow: ${overflow}; height: 100px`);

  // The observer cuts what it sees by the boxes a browser cuts it by, which its box on the screen does not say.
  const { box, seen, hero } = await page.evaluate(() => new Promise<{ box: number; seen: number; hero: number }>((resolve) => {
    const stands = document.querySelector('[data-eq-hero] + [inert]')!;
    new IntersectionObserver(([entry], observer) => {
      observer.disconnect();
      resolve({
        box: entry.boundingClientRect.height,
        seen: entry.intersectionRect.height,
        hero: stands.previousElementSibling!.getBoundingClientRect().height,
      });
    }).observe(stands);
  }));
  expect(hero).toBeGreaterThan(200);
  expect(box).toBeCloseTo(hero, 0);
  expect(seen).toBeCloseTo(100, 0);

  await page.clock.runFor(600);
  expect(await flying(page)).toEqual([]);
  const left = await page.evaluate(() => {
    const [drawn] = [...document.querySelectorAll('[data-eq-hero]')]
      .sort((a, b) => b.getBoundingClientRect().width - a.getBoundingClientRect().width);
    return getComputedStyle(drawn.parentElement!).position;
  });
  expect(left, 'the box is as the page made it once the picture lands').toBe('static');
});

test('nothing flies for a reader who asks for less motion', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await held(page, '/gallery');
  await page.locator(wall).click();
  const seen: number[] = [];
  await until(page, 'the panel', async () => {
    seen.push((await flying(page)).length);
    return new URL(page.url()).pathname === '/gallery/6' && (await page.getByText('Tile panel, Évora').count()) > 0;
  });
  for (let i = 0; i < 20; i++) {
    seen.push((await flying(page)).length);
    await page.clock.runFor(16);
  }
  expect(Math.max(...seen)).toBe(0);
  await page.clock.runFor(400);
  expect((await picture(page, 'body')).opacity).toBe(1);
});

/**
 * A picture is drawn as the element it is of: scaled the same both ways by the room it covers, and by its own transform and
 * the ones around it once. Only a browser's layout says so, since the box it answers has them all in it already.
 */
const shapes = [
  { by: 'its transform turns and scales', own: 'transform: rotate(20deg) scale(0.6)', around: 'transform: scale(0.8)', scaled: 0.48 },
  { by: 'the properties of its own turn and scale', own: 'translate: 30px 10%; rotate: 20deg; scale: 0.6', around: 'scale: 0.8', scaled: 0.48 },
  { by: 'its translation alone moves', own: 'translate: 30px 10%', around: 'scale: 0.8', scaled: 0.8 },
];
for (const { by, own, around, scaled } of shapes) test(`a picture ${by} flies as it is drawn`, async ({ page }) => {
  await flyUnder(page, own, around);
  await page.clock.runFor(150);

  const { room, copy, original } = await page.evaluate(() => {
    const largest = (selector: string): HTMLElement =>
      [...document.querySelectorAll<HTMLElement>(selector)].sort(
        (a, b) => b.getBoundingClientRect().width - a.getBoundingClientRect().width)[0];
    /** Where it is on the screen, the width it was laid out at, and what everything around it scales and turns it by. */
    const box = (element: HTMLElement) => {
      const { x, y, width, height } = element.getBoundingClientRect();
      let shape = new DOMMatrix();
      for (let at: Element | null = element; at; at = at.parentElement) {
        const { transform, rotate, scale } = getComputedStyle(at);
        const [wide, high = wide] = scale === 'none' ? [1] : scale.split(' ').map(Number);
        const own = new DOMMatrix().rotate(rotate === 'none' ? 0 : parseFloat(rotate)).scale(wide, high);
        shape = own.multiply(new DOMMatrix(transform === 'none' ? undefined : transform)).multiply(shape);
      }
      return { x, y, width, height, laid: element.offsetWidth, along: shape.a, across: shape.b };
    };
    const flies = largest('body > [popover="manual"][inert] > *');
    const drawn = largest('[data-eq-hero]:not([inert] *)');
    // The gallery's shuttle draws the picture that left under the one that arrives.
    const copies = flies.querySelectorAll<HTMLElement>(`[class="${drawn.className}"]`);
    return { room: box(flies), copy: box(copies[copies.length - 1]), original: box(drawn) };
  });
  const scale = Math.max(room.width / original.width, room.height / original.height);
  // What the rules scale it to, before the flight does.
  expect(Math.hypot(original.along, original.across)).toBeCloseTo(scaled, 2);
  expect(copy.along).toBeCloseTo(original.along * scale, 2);
  expect(copy.across).toBeCloseTo(original.across * scale, 2);
  expect(Math.abs(copy.laid - original.laid)).toBeLessThanOrEqual(1);
  expect(copy.width / (original.width * scale)).toBeCloseTo(1, 1);
  expect(copy.height / (original.height * scale)).toBeCloseTo(1, 1);
  expect(apart(copy, room), 'the picture is in the middle of its room').toBeLessThan(2);
});
