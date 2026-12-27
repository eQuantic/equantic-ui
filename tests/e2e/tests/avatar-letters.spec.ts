import { expect, test, type Page } from '@playwright/test';

/**
 * An avatar's letters end at its circle's edge, cut by the line's ellipsis, as Photon draws them (#2596). The box around
 * them kept the text's own width, so letters wider than the circle passed it: by the same on each side while a centred
 * line pushed its start out of reach, and by all of it on one side since it no longer does.
 *
 * jsdom lays nothing out, so this is the browser's own answer, on the avatar of the dashboard's account row: once as the
 * server wrote it, with no script (the C# lowering), and once hydrated.
 */
async function whereTheLettersStand(page: Page, letters: string): Promise<{ start: number; end: number; cut: boolean }> {
  return page.evaluate((written) => {
    const text = [...document.querySelectorAll<HTMLElement>('span')].find(
      (span) => span.hasAttribute('data-letters') || span.textContent === 'AB',
    );
    if (!text) throw new Error('no avatar on the page');
    text.setAttribute('data-letters', '');
    text.textContent = written;
    // The circle is the nearest box as tall as it is wide: the row that centres the letters fills it.
    let circle = text.parentElement!;
    while (circle.offsetWidth !== circle.offsetHeight) circle = circle.parentElement!;
    const [around, at] = [circle.getBoundingClientRect(), text.getBoundingClientRect()];
    return { start: at.left - around.left, end: around.right - at.right, cut: text.scrollWidth > text.clientWidth };
  }, letters);
}

test("an avatar's letters stay inside its circle (#2596)", async ({ browser, baseURL }) => {
  for (const javaScriptEnabled of [false, true]) {
    const context = await browser.newContext({ baseURL, javaScriptEnabled });
    const page = await context.newPage();
    await page.goto('/');
    if (javaScriptEnabled) await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
    const how = javaScriptEnabled ? 'hydrated' : 'as the server wrote it';

    const wide = await whereTheLettersStand(page, 'MWM');
    expect(wide.start, `${how}: letters wider than the circle start at its edge`).toBeCloseTo(0, 0);
    expect(wide.end, `${how}: and end at the other`).toBeCloseTo(0, 0);
    expect(wide.cut, `${how}: where the ellipsis cuts them`).toBe(true);

    const fits = await whereTheLettersStand(page, 'WW');
    expect(fits.start, `${how}: letters that fit are inside it`).toBeGreaterThan(0);
    expect(fits.start, `${how}: in its middle`).toBeCloseTo(fits.end, 0);
    expect(fits.cut, `${how}: and whole`).toBe(false);
    await context.close();
  }
});
