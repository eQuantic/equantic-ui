import { expect, test, type Page } from '@playwright/test';

/**
 * Reduce Motion and the transitions the SDK writes (#2673): with the setting on, a new value is drawn at once, as Photon
 * draws it, and with it off again the transition takes its own time, on the page that is already open. The computed
 * style is read in a browser because nothing else resolves a `calc()` over a variable a media query sets.
 */

/** The longest a transition takes on each element that declares one, its delay included, in milliseconds. */
const longest = (page: Page): Promise<number[]> =>
  page.evaluate(() =>
    [...document.querySelectorAll('body *')].flatMap((element) => {
      const style = getComputedStyle(element);
      if (style.transitionProperty === 'all') return [];
      const times = `${style.transitionDuration},${style.transitionDelay}`.split(',');
      return [Math.max(...times.map((time) => parseFloat(time) * (time.trim().endsWith('ms') ? 1 : 1000)))];
    }),
  );

// /control-states holds boxes whose states state a motion of their own (#3012).
for (const route of ['/', '/layout', '/clock', '/control-states']) {
  test(`${route}: under Reduce Motion no transition takes any time, and it takes its own again after`, async ({ page }) => {
    await page.emulateMedia({ reducedMotion: 'no-preference' });
    await page.goto(route);
    const before = await longest(page);
    expect(before.filter((time) => time > 0).length).toBeGreaterThan(10);

    await page.emulateMedia({ reducedMotion: 'reduce' });
    const reduced = await longest(page);
    expect(reduced.length).toBeGreaterThan(10);
    expect(reduced.filter((time) => time > 0)).toEqual([]);

    await page.emulateMedia({ reducedMotion: 'no-preference' });
    expect((await longest(page)).filter((time) => time > 0).length).toBeGreaterThan(10);
  });
}

test('a transition that a page writes itself stays as it was written', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto('/');
  const own = await page.evaluate(() => {
    const element = document.createElement('div');
    element.style.transition = 'opacity 300ms ease-out';
    document.body.append(element);
    return getComputedStyle(element).transitionDuration;
  });
  expect(own).toBe('0.3s');
});
