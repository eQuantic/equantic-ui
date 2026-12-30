import { expect, test, type Page } from '@playwright/test';
import { hydration, mounted, nextFrames, open } from '../support/pages';

/**
 * An `InView` whose child is larger than what it scrolls in counts when it fills that part of the height and of the width it can
 * take there, and one that fits is asked for that part of itself (#3351), as `InViewLargerChildTests` proves it on Photon.
 *
 * What the runtime asks the browser is `in-view-room.spec.ts`. This is what the browser answers: a page scrolled past a post
 * three windows tall, a picture that loads in one, a phone that turns, a list inside the page.
 */
// Firefox too: which part of an element shows, and when a size is heard, is each engine's own (#3351).

/** What stands in the page, from the top: `before` pixels of nothing, the InView, and enough after it to scroll it away. */
interface Scene {
  before: number;
  width: number;
  /** The child's height; it is as tall as what it holds without one. */
  height?: number;
  threshold?: number;
  /** The height of a scroll view the scene is in, with its first pixel at the window's; the page scrolls it otherwise. */
  view?: number;
  /** What is around the whole scene as it mounts, as an entrance is. */
  transform?: string;
}

const WINDOW = { width: 1000, height: 600 };

async function mount(page: Page, scene: Scene): Promise<void> {
  await page.setViewportSize(WINDOW);
  await open(page, '/');
  await hydration(page);
  await mounted(page, async (scene: Scene) => {
    const { StatefulComponent, SizeValue, Column, Box, BoxStyle, ScrollView, InView } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const sized = (width: number, height: number, child?: unknown) =>
      new Box(new BoxStyle({ width: SizeValue.fixed(width), height: SizeValue.fixed(height) }), child);
    const seen: boolean[] = [];
    class Probe extends StatefulComponent {
      scene = scene;
      build() {
        const { before, width, height, threshold, view } = this.scene;
        const child = height === undefined ? new Box(new BoxStyle({ width: SizeValue.fixed(width) }), sized(width, 20)) : sized(width, height);
        const column = new Column(0, 'start', 'start');
        column.add(sized(200, before));
        column.add(new InView(child, (visible: boolean) => seen.push(visible), { threshold: threshold ?? 0.5 }));
        column.add(sized(200, 2000));
        return view === undefined
          ? column
          : new ScrollView(column, 'vertical', { width: SizeValue.fixed(900), height: SizeValue.fixed(view) });
      }
    }
    const host = document.createElement('div');
    host.id = 'scene';
    host.style.cssText = 'position: absolute; left: 0; top: 0; z-index: 1000; background: white;';
    if (scene.transform) host.style.transform = scene.transform;
    host.style.transformOrigin = '0 0';
    document.body.appendChild(host);
    const probe = new Probe();
    probe.mount(host);
    Object.assign(window, { seen, probe });
  }, scene);
  await nextFrames(page);
}

/** What was reported so far, once the frames that would report more are drawn. */
async function seen(page: Page): Promise<boolean[]> {
  await nextFrames(page);
  await nextFrames(page);
  return page.evaluate(() => (window as unknown as { seen: boolean[] }).seen);
}

/** Scrolls what the scene scrolls in to `top`. */
async function scroll(page: Page, top: number): Promise<void> {
  await page.evaluate((top) => (document.querySelector('#scene [data-eq-scroll]') ?? document.scrollingElement!).scrollTo({ top, behavior: 'instant' }), top);
  expect(await page.evaluate(() => (document.querySelector('#scene [data-eq-scroll]') ?? document.scrollingElement!).scrollTop), 'the scene scrolls').toBe(top);
}

/** Draws the scene again with something changed. */
async function change(page: Page, next: Partial<Scene>): Promise<void> {
  await page.evaluate((next) => {
    const { probe } = window as unknown as { probe: { scene: Scene; setState(change: () => void): void } };
    probe.setState(() => (probe.scene = { ...probe.scene, ...next }));
  }, next);
}

for (const [what, size, threshold, before, after] of [
  // `before` is as far as it scrolls with nothing said, and `after` where it counts. The child starts at the window's end, so
  // each is how many of its pixels show.
  ['shorter than the window is asked for half of itself', [400, 200], 0.5, 90, 110],
  ['as short as a heading is asked for its own part, as a table of contents asks it', [672, 40], 0.6, 20, 28],
  ['taller than the window counts once it fills half of it', [400, 900], 0.5, 290, 310],
  ['three windows tall counts once it fills half of one', [400, 1800], 0.5, 290, 310],
  ['wider than the window and taller counts by the width it can take', [2000, 1800], 0.5, 290, 310],
  ['taller than the window reaches a threshold of one when it fills it', [400, 1800], 1, 590, 602],
] as const)
  test(`a child ${what} (#3351)`, async ({ page }) => {
    const [width, height] = size;
    await mount(page, { before: WINDOW.height, width, height, threshold });
    // The browser reports a child it is not showing once, when it is first asked.
    expect(await seen(page), 'it is under the window').toEqual([false]);
    await scroll(page, before);
    expect(await seen(page), `${before} pixels of it show`).toEqual([false]);
    await scroll(page, after);
    expect(await seen(page), `${after} pixels of it show`).toEqual([false, true]);

    // Past it: as much of its end shows as its start did, and then less.
    await scroll(page, WINDOW.height + height - after);
    expect(await seen(page), 'its end shows as much').toEqual([false, true]);
    await scroll(page, WINDOW.height + height - before);
    expect(await seen(page), 'it is left once').toEqual([false, true, false]);
  });

test('a picture that loads makes a child taller than the window, which is still on screen, and leaves it once (#3351)', async ({ page }) => {
  await page.route('**/tall-picture.svg', (route) => route.fulfill({
    contentType: 'image/svg+xml', body: '<svg xmlns="http://www.w3.org/2000/svg" width="400" height="1800"/>',
  }));
  await mount(page, { before: 250, width: 400 });
  expect(await seen(page), 'the line of it there is').toEqual([true]);

  // An app's own markup, of no size until it is there: an `Image` states its own, and moves nothing as it loads. No render hears
  // of it.
  await page.evaluate(async () => {
    const picture = document.createElement('img');
    picture.src = '/tall-picture.svg';
    picture.style.cssText = 'display: block; max-width: none;';
    document.querySelector('[data-eq-inview]')!.append(picture);
    await picture.decode();
  });
  expect(await page.evaluate(() => document.querySelector('[data-eq-inview]')!.getBoundingClientRect().height), 'the picture is there').toBeGreaterThan(1800);
  expect(await seen(page), '350 pixels of it show, of a window of 600').toEqual([true]);
  await page.setViewportSize({ width: 1000, height: 520 });
  expect(await seen(page), '270 of 520').toEqual([true]);
  await page.setViewportSize({ width: 1000, height: 480 });
  expect(await seen(page), '230 of 480').toEqual([true, false]);
});

test('a child that grows on the screen is asked again at its new size, and again when it shrinks (#3351)', async ({ page }) => {
  await mount(page, { before: 400, width: 400, height: 150 });
  expect(await seen(page)).toEqual([true]);
  await change(page, { height: 1800 });
  expect(await seen(page), '200 pixels are a third of the window').toEqual([true, false]);
  await scroll(page, 150);
  expect(await seen(page), 'and 350 more than half of it').toEqual([true, false, true]);
  await scroll(page, 0);
  expect(await seen(page)).toEqual([true, false, true, false]);
  // It fits now, and 200 of its 500 pixels are less than half of it. They are more than a child of 1800 was asked for.
  await change(page, { height: 500 });
  expect(await seen(page), '200 of its 500 pixels').toEqual([true, false, true, false]);
  await scroll(page, 60);
  expect(await seen(page), 'and 260 of them').toEqual([true, false, true, false, true]);
});

test('a child that mounts inside an entrance is measured at the size it is laid out at (#3351)', async ({ page }) => {
  await mount(page, { before: 600, width: 400, height: 1800, threshold: 1, transform: 'scale(0.9)' });
  expect(await seen(page), 'the entrance brings its first 60 pixels in').toEqual([false]);
  await page.evaluate(() => (document.getElementById('scene')!.style.transform = ''));
  await scroll(page, 602);
  expect(await seen(page), 'it fills the window').toEqual([false, true]);
});

for (const transform of ['scale(0)', 'rotate(90deg)', 'scale(1, 0.1)'])
  test(`and one that starts at ${transform} is on screen when it fills the window (#3351)`, async ({ page }) => {
    await mount(page, { before: 600, width: 400, height: 1800, threshold: 1, transform });
    await page.evaluate(() => (document.getElementById('scene')!.style.transform = ''));
    await scroll(page, 590);
    expect((await seen(page)).at(-1), '590 of the 600 pixels').toBe(false);
    await scroll(page, 602);
    expect((await seen(page)).at(-1), 'it fills the window').toBe(true);
  });

test('a phone that turns gives a tall child another room (#3351)', async ({ page }) => {
  await mount(page, { before: 600, width: 400, height: 1800 });
  expect(await seen(page)).toEqual([false]);
  await page.setViewportSize({ width: 600, height: 1000 });
  expect(await seen(page), '400 of the 1000 pixels there are now').toEqual([false]);
  await scroll(page, 120);
  expect(await seen(page), '520 of them').toEqual([false, true]);
  await page.setViewportSize({ width: 1000, height: 900 });
  expect(await seen(page), '420 of 900').toEqual([false, true, false]);
  // Half of a window of 700 is 350, and 220 of it show.
  await page.setViewportSize({ width: 1000, height: 700 });
  expect(await seen(page)).toEqual([false, true, false]);
});

test('in a list the room is the list, whatever part of it the window shows, and follows its size (#3351)', async ({ page }) => {
  await mount(page, { before: 300, width: 400, height: 900, view: 300 });
  expect(await seen(page)).toEqual([false]);
  await scroll(page, 140);
  expect(await seen(page), '140 of the list\'s 300 pixels').toEqual([false]);
  await scroll(page, 160);
  expect(await seen(page), '160 of them').toEqual([false, true]);
  // The list is given another height: 260 of 400 is still over half of it, and 190 is not.
  await change(page, { view: 400 });
  expect(await seen(page), '260 of 400').toEqual([false, true]);
  await scroll(page, 90);
  expect(await seen(page), '190 of 400').toEqual([false, true, false]);
});

test('a render that asks for another threshold is heard, and says nothing the answer does not change (#3351)', async ({ page }) => {
  await mount(page, { before: 400, width: 400, height: 1800 });
  expect(await seen(page), '200 of 600').toEqual([false]);
  await change(page, { threshold: 0.25 });
  expect(await seen(page)).toEqual([false, true]);
  await change(page, { threshold: 0.3 });
  expect(await seen(page)).toEqual([false, true]);
  await change(page, { threshold: 0.9 });
  expect(await seen(page)).toEqual([false, true, false]);
});
