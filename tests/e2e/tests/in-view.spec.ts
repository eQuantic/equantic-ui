import { expect, test, type Page } from '@playwright/test';
import { hydration, mounted, nextFrames, open } from '../support/pages';

/**
 * An `InView` whose child is larger than what it scrolls in counts when it fills that part of the height and of the width it can
 * take there, and one that fits is asked for that part of itself (#3351), as `InViewLargerChildTests` proves it on Photon.
 *
 * What the runtime asks the browser is `in-view-room.spec.ts`. This is what the browser answers: a page scrolled past a post
 * three windows tall, a picture that loads in one, a phone that turns, a list inside the page. A browser answers for every
 * child it is given, on screen or not, and one that is not says nothing (#3353), as `InViewDrawnTests` proves it on Photon. It
 * answers for one element too, where the child may draw none of its own, or become another.
 */
// Firefox too: which part of an element shows, and when a size is heard, is each engine's own (#3351).

/** What stands in the page, from the top: `before` pixels of nothing, the InView, and enough after it to scroll it away. */
interface Scene {
  before: number;
  width: number;
  /** The child's height; it is as tall as what it holds without one. */
  height?: number;
  /** The child is a heading of this level and not a box: another element of the page. */
  heading?: number;
  /** What the child is inside the InView, which draws no box of its own: another InView, or a node that has an arm for a window
   * this narrow and one for a wide one. A `component` draws itself alone. */
  inside?: 'inView' | 'adaptive' | 'component';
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
    const { StatefulComponent, SizeValue, Column, Box, BoxStyle, ScrollView, InView, Text, AdaptiveNode } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const sized = (width: number, height: number, child?: unknown) =>
      new Box(new BoxStyle({ width: SizeValue.fixed(width), height: SizeValue.fixed(height) }), child);
    const seen: boolean[] = [];
    class Section extends StatefulComponent {
      heading = 0;
      build() {
        return Object.assign(new Text('A section', 'titleL'), { headingLevel: this.heading });
      }
    }
    const section = new Section();
    class Probe extends StatefulComponent {
      scene = scene;
      build() {
        const { before, width, height, heading, inside, threshold, view } = this.scene;
        const box = height === undefined ? new Box(new BoxStyle({ width: SizeValue.fixed(width) }), sized(width, 20)) : sized(width, height);
        const plain = heading === undefined ? box : Object.assign(new Text('A section', 'titleL'), { headingLevel: heading });
        const child =
          inside === 'inView' ? new InView(plain, () => {})
          : inside === 'adaptive' ? new AdaptiveNode(sized(200, 60), null, plain)
          : inside === 'component' ? section
          : plain;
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
    Object.assign(window, { seen, probe, section });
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
    expect(await seen(page), 'it is under the window').toEqual([]);
    await scroll(page, before);
    expect(await seen(page), `${before} pixels of it show`).toEqual([]);
    await scroll(page, after);
    expect(await seen(page), `${after} pixels of it show`).toEqual([true]);

    // Past it: as much of its end shows as its start did, and then less.
    await scroll(page, WINDOW.height + height - after);
    expect(await seen(page), 'its end shows as much').toEqual([true]);
    await scroll(page, WINDOW.height + height - before);
    expect(await seen(page), 'it is left once').toEqual([true, false]);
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
  expect(await seen(page), 'the entrance brings its first 60 pixels in').toEqual([]);
  await page.evaluate(() => (document.getElementById('scene')!.style.transform = ''));
  await scroll(page, 602);
  expect(await seen(page), 'it fills the window').toEqual([true]);
});

// Scaled to nothing it is a point at the window's corner, which is on screen as a mark with no area is, and the last brings the
// whole of it into the window while it is drawn. Each is gone when the entrance ends.
for (const [transform, before] of [['scale(0)', [true, false]], ['rotate(90deg)', []], ['scale(1, 0.1)', [true, false]]] as const)
  test(`and one that starts at ${transform} is on screen when it fills the window (#3351)`, async ({ page }) => {
    await mount(page, { before: 600, width: 400, height: 1800, threshold: 1, transform });
    await page.evaluate(() => (document.getElementById('scene')!.style.transform = ''));
    await scroll(page, 590);
    expect(await seen(page), '590 of the 600 pixels').toEqual(before);
    await scroll(page, 602);
    expect(await seen(page), 'it fills the window').toEqual([...before, true]);
  });

test('a phone that turns gives a tall child another room (#3351)', async ({ page }) => {
  await mount(page, { before: 600, width: 400, height: 1800 });
  expect(await seen(page)).toEqual([]);
  await page.setViewportSize({ width: 600, height: 1000 });
  expect(await seen(page), '400 of the 1000 pixels there are now').toEqual([]);
  await scroll(page, 120);
  expect(await seen(page), '520 of them').toEqual([true]);
  await page.setViewportSize({ width: 1000, height: 900 });
  expect(await seen(page), '420 of 900').toEqual([true, false]);
  // Half of a window of 700 is 350, and 220 of it show.
  await page.setViewportSize({ width: 1000, height: 700 });
  expect(await seen(page)).toEqual([true, false]);
});

test('in a list the room is the list, whatever part of it the window shows, and follows its size (#3351)', async ({ page }) => {
  await mount(page, { before: 300, width: 400, height: 900, view: 300 });
  expect(await seen(page)).toEqual([]);
  await scroll(page, 140);
  expect(await seen(page), '140 of the list\'s 300 pixels').toEqual([]);
  await scroll(page, 160);
  expect(await seen(page), '160 of them').toEqual([true]);
  // The list is given another height: 260 of 400 is still over half of it, and 190 is not.
  await change(page, { view: 400 });
  expect(await seen(page), '260 of 400').toEqual([true]);
  await scroll(page, 90);
  expect(await seen(page), '190 of 400').toEqual([true, false]);
});

test('a render that asks for another threshold is heard, and says nothing the answer does not change (#3351)', async ({ page }) => {
  await mount(page, { before: 400, width: 400, height: 1800 });
  expect(await seen(page), '200 of 600').toEqual([]);
  await change(page, { threshold: 0.25 });
  expect(await seen(page)).toEqual([true]);
  await change(page, { threshold: 0.3 });
  expect(await seen(page)).toEqual([true]);
  await change(page, { threshold: 0.9 });
  expect(await seen(page)).toEqual([true, false]);
});

test('a child that mounts under the window says nothing where any sliver counts, until it is there (#3353)', async ({ page }) => {
  await mount(page, { before: 650, width: 400, height: 40, threshold: 0 });
  expect(await seen(page), 'not on screen is what an app takes it for').toEqual([]);
  await scroll(page, 60);
  expect(await seen(page), '10 pixels of it show').toEqual([true]);
  await scroll(page, 700);
  expect(await seen(page), 'it is above the window').toEqual([true, false]);
});

test('a child that becomes another element is on screen, or gone, as what was last reported says (#3353)', async ({ page }) => {
  const tag = () => page.evaluate(() => document.querySelector('#scene [data-eq-inview]')!.tagName);
  await mount(page, { before: 100, width: 400, height: 40, threshold: 0 });
  expect(await seen(page)).toEqual([true]);
  expect(await tag()).toBe('DIV');
  await change(page, { heading: 2 });
  expect(await tag(), 'the reconciler wrote another element').toBe('H2');
  expect(await seen(page), 'it was on screen, and is').toEqual([true]);
  await change(page, { heading: 3, before: 900 });
  expect(await tag()).toBe('H3');
  expect(await seen(page), 'the one that is there now is under the window').toEqual([true, false]);
  await change(page, { heading: 4, before: 950 });
  expect(await tag()).toBe('H4');
  expect(await seen(page), 'and so is the next').toEqual([true, false]);
});

test('a child that only touches the window is not on screen, and is told when it comes in (#3353)', async ({ page }) => {
  await mount(page, { before: WINDOW.height, width: 400, height: 40, threshold: 0 });
  expect(await seen(page), 'the one before it fills the window').toEqual([]);
  await scroll(page, 5);
  expect(await seen(page), '5 pixels of it show').toEqual([true]);
  await scroll(page, WINDOW.height + 40);
  expect(await seen(page), 'its end is at the window\'s start').toEqual([true, false]);
});

for (const threshold of [0, 0.5, 1])
  test(`a mark with no height at the end of a list is on screen where it stands, at a threshold of ${threshold} (#3353)`, async ({ page }) => {
    await mount(page, { before: 700, width: 400, height: 0, threshold });
    expect(await seen(page)).toEqual([]);
    await scroll(page, 100);
    expect(await seen(page), 'the list is at its end').toEqual([true]);
    await scroll(page, 800);
    expect(await seen(page)).toEqual([true, false]);
  });

test('a child drawn beside the window is on screen when it is brought in (#3353)', async ({ page }) => {
  await mount(page, { before: 100, width: 400, height: 40, threshold: 0.5, transform: 'translateY(700px)' });
  expect(await seen(page)).toEqual([]);
  await page.evaluate(() => (document.getElementById('scene')!.style.transform = ''));
  expect(await seen(page)).toEqual([true]);
  await page.evaluate(() => (document.getElementById('scene')!.style.transform = 'translateY(700px)'));
  expect(await seen(page)).toEqual([true, false]);
});

test('and so is one that moves itself (#3353)', async ({ page }) => {
  await mount(page, { before: 100, width: 400, height: 40, threshold: 0.5 });
  const move = (transform: string) => page.evaluate((transform) => (document.querySelector<HTMLElement>('#scene [data-eq-inview]')!.style.transform = transform), transform);
  expect(await seen(page)).toEqual([true]);
  await move('translateY(700px)');
  expect(await seen(page)).toEqual([true, false]);
  await move('');
  expect(await seen(page)).toEqual([true, false, true]);
});

for (const inside of ['inView', 'adaptive'] as const)
  for (const threshold of [0, 0.5])
    test(`a child that draws no box of its own, as ${inside} is, is what is drawn inside it, at a threshold of ${threshold} (#3353)`, async ({ page }) => {
      await mount(page, { before: 700, width: 400, height: 1800, inside, threshold });
      expect(await seen(page)).toEqual([]);
      await scroll(page, 90);
      expect(await seen(page), 'it is under the window').toEqual([]);
      await scroll(page, 450);
      expect(await seen(page), '350 pixels of it show').toEqual([true]);
      await scroll(page, 2520);
      expect(await seen(page), 'it is above the window').toEqual([true, false]);
    });

test('a window made narrow draws another arm, which is on screen as the one before it was, and leaves it (#3353)', async ({ page }) => {
  await mount(page, { before: 100, width: 400, height: 40, inside: 'adaptive', threshold: 0 });
  /** How tall the arm drawn is. */
  const height = () => page.evaluate(() => [...document.querySelectorAll<HTMLElement>('#scene [data-eq-inview] *')].map((box) => box.offsetHeight).find((height) => height > 0));
  expect([await height(), await seen(page)]).toEqual([40, [true]]);
  await page.setViewportSize({ width: 500, height: 600 });
  // A page is drawn again as its window crosses the width of an arm, by the boot. The scene is mounted apart from the page.
  await change(page, {});
  expect(await height()).toBe(60);
  expect(await seen(page), 'the narrow arm is on screen, and so was the wide one').toEqual([true]);
  await scroll(page, 200);
  expect(await seen(page)).toEqual([true, false]);
  await scroll(page, 0);
  expect(await seen(page)).toEqual([true, false, true]);
});

test('a component inside that draws itself alone as another element is heard still (#3353)', async ({ page }) => {
  await mount(page, { before: 100, width: 400, inside: 'component', threshold: 0 });
  expect(await seen(page)).toEqual([true]);
  await page.evaluate(() => {
    const { section } = window as unknown as { section: { heading: number; setState(change: () => void): void } };
    section.setState(() => (section.heading = 2));
  });
  expect(await seen(page), 'it was on screen, and is').toEqual([true]);
  expect(await page.evaluate(() => document.querySelector('#scene [data-eq-inview]')!.tagName)).toBe('H2');
  await scroll(page, 300);
  expect(await seen(page)).toEqual([true, false]);
  await scroll(page, 0);
  expect(await seen(page)).toEqual([true, false, true]);
});
