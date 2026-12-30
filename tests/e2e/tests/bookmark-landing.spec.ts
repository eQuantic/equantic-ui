import { test, expect, type Page } from '@playwright/test';
import { hydration, open } from '../support/pages';

// On the hydration site: /chapters, a pinned bar and three chapters taller than the window, each a bookmark, and
// /chapters/beside, the same ones beside a side bar pinned as tall as the window.

/**
 * A link to the middle of a page stops with its target in view, under the chrome that stays and never behind it (#100, #115,
 * #237). The room a bookmark keeps is the height of a bar the runtime measures after it draws, and the browser makes its own
 * jump when the layout lets it: before that room exists on a page opened at a fragment, and over most of a second where the
 * page scrolls smoothly. Three releases sent a reader to a heading behind the bar, and each was found by a person, because
 * what decides it is where the page stops, which markup does not say.
 */

const WINDOW = { width: 1280, height: 720 };

/** Where the chapter and the bar stand once the page has stopped moving: no scroll for forty frames after its last request. */
async function atRest(page: Page, chapter: string): Promise<{ chapter: number; bar: number; scrolled: number }> {
  await page.waitForLoadState('load');
  return page.evaluate(async (name) => {
    for (let last = NaN, still = 0; still < 40; ) {
      await new Promise((resolve) => requestAnimationFrame(resolve));
      still = window.scrollY === last ? still + 1 : 0;
      last = window.scrollY;
    }
    return {
      chapter: document.getElementById(name)!.getBoundingClientRect().top,
      // The chapters' own bar, which comes after the side bar where the page has one.
      bar: [...document.querySelectorAll('[data-eq-pinned]')].at(-1)!.getBoundingClientRect().bottom,
      scrolled: window.scrollY,
    };
  }, chapter);
}

/** The chapter starts where the bar ends, to within the pixel a scroll offset is rounded to, and the page did move to it. */
function landed(rest: { chapter: number; bar: number; scrolled: number }): void {
  expect(rest.scrolled, 'the page moved').toBeGreaterThan(WINDOW.height);
  expect(rest.bar, 'the bar is drawn').toBeGreaterThan(20);
  expect(rest.chapter, 'the chapter is not behind the bar').toBeGreaterThanOrEqual(rest.bar - 1);
  expect(rest.chapter, 'the chapter is right under the bar').toBeLessThanOrEqual(rest.bar + 2);
}

/** Serves the page with a root that scrolls smoothly, as a page that writes it in a stylesheet of its own does. */
async function smooth(page: Page, address: string): Promise<void> {
  await page.route(`**${address}`, async (route) => {
    // The page's data is asked for at the same address, and is no document to write in.
    if (route.request().resourceType() !== 'document') return route.fallback();
    const answer = await route.fetch();
    const body = await answer.text();
    const styled = body.replace('</head>', '<style>html{scroll-behavior:smooth}</style></head>');
    expect(styled, 'the served page has a head to write in').not.toBe(body);
    await route.fulfill({ response: answer, body: styled });
  });
}

test.use({ viewport: WINDOW });

for (const [address, shown] of [
  ['/chapters', 'under a bar'],
  ['/chapters/beside', 'beside a side bar'],
] as const) {
  for (const how of ['at once', 'smoothly'] as const) {
    test(`a page opened at a chapter ${shown} stops with it under the bar, where the page scrolls ${how}`, async ({ page }) => {
      if (how === 'smoothly') await smooth(page, address);
      await open(page, `${address}#two`);
      expect((await hydration(page)).hydrated).toBe(true);
      landed(await atRest(page, 'two'));
    });

    test(`a link pressed on a page ${shown} stops with its chapter under the bar, where the page scrolls ${how}`, async ({ page }) => {
      if (how === 'smoothly') await smooth(page, address);
      await open(page, address);
      expect((await hydration(page)).hydrated).toBe(true);
      await page.getByRole('link', { name: 'Go to three' }).click();
      // A smooth scroll starts on a later frame, so the page is still where it was for a moment.
      await page.waitForFunction(() => window.scrollY > 0);
      landed(await atRest(page, 'three'));
    });
  }
}
