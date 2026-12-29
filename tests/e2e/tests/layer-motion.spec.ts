import { expect, test, type Page } from '@playwright/test';
import { hydration, open } from '../support/pages';

// Firefox too: each engine computes its own transitions, and so which layer can take the focus (#2913).

/**
 * A layer that opens with a motion takes the focus as it opens (#2913), in Chromium and in Firefox, by the keyboard.
 *
 * The dashboard's `/focus/layers` keeps two overlays and an anchored panel mounted, and fades each in and out. The
 * browser is what decides here: it refuses the focus of a hidden element without a word, and which `visibility` an
 * element computes in the frame it opens in is its transition's, which a DOM without layout has none of. Photon runs the
 * same screen by the same keys (`LayerMotionHostTests`).
 */

const ROUTE = '/focus/layers';
const button = (page: Page, name: string) => page.getByRole('button', { name, exact: true });
const words = (page: Page) => page.getByRole('textbox', { name: 'Words' });
const labelText = (page: Page) => page.getByRole('textbox', { name: "Label's text" });

/** Notes, on the page, how opaque its layer was when each control took the focus: under 1 is a layer still fading in. */
async function watchTheFade(page: Page): Promise<void> {
  await page.evaluate(() => {
    const seen: number[] = [];
    (window as unknown as { __faded: number[] }).__faded = seen;
    document.addEventListener('focusin', (event) => {
      const layer = (event.target as Element).closest('.eq-overlay, .eq-anchor-panel');
      if (layer !== null) seen.push(Number(getComputedStyle(layer).opacity));
    });
  });
}

const faded = (page: Page) => page.evaluate(() => (window as unknown as { __faded: number[] }).__faded);

test('a shortcut opens the search with the focus in its field, and Escape leaves the page as it was', async ({ page }) => {
  await open(page, ROUTE);
  await hydration(page);
  await watchTheFade(page);

  await page.keyboard.press('ControlOrMeta+k');
  await expect(words(page)).toBeFocused();
  expect((await faded(page))[0], 'the field has the focus as the layer starts to fade in, not once it has').toBeLessThan(0.5);
  await page.keyboard.type('invoices');
  await expect(words(page)).toHaveValue('invoices');

  await page.keyboard.press('Escape');
  await expect(words(page)).toBeHidden();
  await expect(page.locator('body'), 'nothing had the focus before it opened').toBeFocused();
});

test('a button opens it, and closing by a control or by Escape gives the focus back to the button', async ({ page }) => {
  await open(page, ROUTE);
  await hydration(page);
  for (const close of ['control', 'Escape'] as const) {
    await button(page, 'Search').focus();
    await page.keyboard.press('Enter');
    await expect(words(page)).toBeFocused();
    if (close === 'Escape') await page.keyboard.press('Escape');
    else {
      await page.keyboard.press('Shift+Tab');
      await expect(button(page, 'Close the search')).toBeFocused();
      await page.keyboard.press('Enter');
    }
    await expect(button(page, 'Search')).toBeFocused();
    await expect(words(page)).toBeHidden();
  }
});

test('a layer that asks for nothing starts on its first control, each time it opens', async ({ page }) => {
  await open(page, ROUTE);
  await hydration(page);
  await button(page, 'Filter').focus();
  for (let time = 0; time < 2; time++) {
    await page.keyboard.press('Enter');
    await expect(button(page, 'Apply')).toBeFocused();
    await page.keyboard.press('Tab');
    await expect(button(page, 'Clear')).toBeFocused();
    await page.keyboard.press('Escape');
    await expect(button(page, 'Filter')).toBeFocused();
  }
});

test('an anchored panel gives its field the focus each time it opens', async ({ page }) => {
  await open(page, ROUTE);
  await hydration(page);
  await watchTheFade(page);
  await expect(page.locator('body'), 'closed, it asks the page for nothing').toBeFocused();
  for (const typed of ['one', 'two']) {
    await button(page, 'Label').focus();
    await page.keyboard.press('Enter');
    await expect(labelText(page)).toBeFocused();
    await page.keyboard.press('ControlOrMeta+a');
    await page.keyboard.type(typed);
    await expect(labelText(page)).toHaveValue(typed);
    await page.keyboard.press('Escape');
    await expect(labelText(page)).toBeHidden();
  }
  expect((await faded(page))[0]).toBeLessThan(0.5);
});

test('a panel still fading out takes no Tab', async ({ page }) => {
  await open(page, ROUTE);
  await hydration(page);
  await page.evaluate(() => document.documentElement.style.setProperty('--eq-motion', '100'));
  await button(page, 'Label').focus();
  await page.keyboard.press('Enter');
  await expect(labelText(page)).toBeFocused();
  await page.keyboard.press('Escape');
  await expect(labelText(page)).not.toBeFocused();

  await button(page, 'Label').focus();
  await watchTheFade(page);
  await page.keyboard.press('Tab');
  expect(await faded(page), 'the panel stands after its button, and gives the Tab no stop').toEqual([]);
  await expect(labelText(page), 'and it is on screen all this while').toBeVisible();
});

test('a layer closed before the frame it would take the focus in asks for nothing', async ({ page }) => {
  await open(page, ROUTE);
  await hydration(page);
  await button(page, 'Filter').focus();
  const held = await page.evaluate(async () => {
    const named = (name: string) =>
      [...document.querySelectorAll<HTMLElement>('button')].find((element) => element.textContent?.trim() === name)!;
    const opener = named('Filter');
    const heard: string[] = [];
    document.addEventListener('focusin', (event) => heard.push((event.target as Element).textContent ?? ''));
    opener.click();
    await Promise.resolve();
    named('Clear').click();
    await new Promise((done) => setTimeout(done, 400));
    return { heard, opener: document.activeElement === opener };
  });
  expect(held).toEqual({ heard: [], opener: true });
});

test('under Reduce Motion the layers take the focus too', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await open(page, ROUTE);
  await hydration(page);
  await page.keyboard.press('ControlOrMeta+k');
  await expect(words(page)).toBeFocused();
  await page.keyboard.press('Escape');
  await button(page, 'Label').focus();
  await page.keyboard.press('Enter');
  await expect(labelText(page)).toBeFocused();
});

test('in a tab that draws no frame, a layer takes the focus all the same', async ({ page }) => {
  await open(page, ROUTE);
  await hydration(page);
  // What a browser does in a hidden tab: the function is there and calls nothing back.
  await page.evaluate(() => {
    window.requestAnimationFrame = () => 0;
  });
  await page.keyboard.press('ControlOrMeta+k');
  await expect(words(page)).toBeFocused();
  await page.keyboard.press('Escape');
  await button(page, 'Filter').focus();
  await page.keyboard.press('Enter');
  await expect(button(page, 'Apply')).toBeFocused();
});
