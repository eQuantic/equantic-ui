import { test, expect, type Page } from '@playwright/test';

// On the hydration site: /colours, sections of a theme of their own beside the page's and one inside another.
// Firefox too: a variable that holds `currentcolor` and `::selection` in a scope are each engine's own answer.

// A Linux runner has no pointer, and Firefox then answers `hover: none`: 6 is a fine pointer that hovers.
test.use({ launchOptions: { firefoxUserPrefs: { 'ui.primaryPointerCapabilities': 6, 'ui.allPointerCapabilities': 6 } } });

/**
 * The colours of a section, read by a real browser (#2310, #2311). The page (`/colours`, `tests/HydrationSite`) holds a
 * section in a theme with an ink, a hint, a selection and a scrollbar of its own, a section nested in it that goes back to
 * the page's theme, and two sections under a box that states a foreground, at rest and under the pointer. What each is
 * painted in is the cascade's answer, so the proof is the COMPUTED colour, and the pixel of a selected glyph. Each case is
 * read as the server drew it (scripts off) and once the runtime has adopted the page, in both modes and at Standard and More.
 */

const rgb = (hex: string): string => {
  const n = parseInt(hex.slice(1), 16);
  return `rgb(${(n >> 16) & 255}, ${(n >> 8) & 255}, ${n & 255})`;
};

/** How far apart two colours are, in the channel where they differ most. */
const apart = (one: string, other: string): number => {
  const [a, b] = [one, other].map((colour) => colour.match(/\d+/g)!.slice(0, 3).map(Number));
  return Math.max(...a.map((channel, at) => Math.abs(channel - b[at])));
};

/** What a glyph's smoothing lets the band behind it add to its middle: Chromium on Linux answers 238 for 240. */
const BLEND = 8;

/** `SectionTheme`'s and Photon's colours, [Standard, More] in each mode. */
const INK = { light: ['#7A1020', '#4A000C'], dark: ['#FFB0B8', '#FFDDE0'] };
const HINT = { light: ['#105A7A', '#003046'], dark: ['#A0D8F0', '#D8F2FF'] };
const PAGE = { light: ['#171B21', '#171B21'], dark: ['#F2F4F7', '#F2F4F7'] };
const LINK = { light: ['#0050A0', '#0050A0'], dark: ['#81BAF3', '#81BAF3'] };
const RING = { light: ['#B00060', '#700040'], dark: ['#FF90D0', '#FFD0EE'] };
const PAGE_RING = { light: ['#0050A0', '#0050A0'], dark: ['#81BAF3', '#81BAF3'] };
const SELECTED = 'rgb(240, 240, 16)';

const labelled = (page: Page, text: string) => page.getByText(text, { exact: true });

const colourOf = (page: Page, text: string): Promise<string> =>
  labelled(page, text).evaluate((element) => getComputedStyle(element).color);

/** The line of the ring drawn inside the control that holds `text`, once Tab reaches it (#2807), or null while the control
 * draws none there. */
async function ringInside(page: Page, text: string): Promise<string | null> {
  const control = page.locator('.eq-pressable').filter({ has: page.getByText(text, { exact: true }) });
  for (let stop = 0; stop < 12; stop++) {
    if (await control.evaluate((element) => element === document.activeElement)) break;
    await page.keyboard.press('Tab');
  }
  await expect(control, `Tab reaches "${text}"`).toBeFocused();
  return control.evaluate((element) =>
    element.getAttribute('data-eq-ring') === 'over' ? getComputedStyle(element, '::after').borderTopColor : null);
}

/** The colour of a glyph that fills its box, selected: `::selection`'s own answer, not the engine's computed style of it. */
async function selectedGlyph(page: Page, near: string): Promise<string> {
  await labelled(page, near).evaluate((element) => {
    const probe = document.createElement('span');
    probe.id = 'selection-probe';
    probe.textContent = '██████';
    // As wide as its glyphs, so its middle is one: a column stretches a child across.
    probe.style.cssText = 'display:block;width:max-content;font:32px/32px monospace';
    element.after(probe);
    const range = document.createRange();
    range.selectNodeContents(probe);
    getSelection()!.removeAllRanges();
    getSelection()!.addRange(range);
  });
  const shot = (await page.locator('#selection-probe').screenshot()).toString('base64');
  const pixel = await page.evaluate(async (data) => {
    const image = new Image();
    image.src = `data:image/png;base64,${data}`;
    await image.decode();
    const canvas = document.createElement('canvas');
    [canvas.width, canvas.height] = [image.width, image.height];
    const context = canvas.getContext('2d')!;
    context.drawImage(image, 0, 0);
    const [r, g, b] = context.getImageData(image.width >> 1, image.height >> 1, 1, 1).data;
    document.getElementById('selection-probe')!.remove();
    return `rgb(${r}, ${g}, ${b})`;
  }, shot);
  return pixel;
}

async function expectColours(page: Page, scheme: 'light' | 'dark', level: 0 | 1): Promise<void> {
  const [ink, hint, own, link] = [INK, HINT, PAGE, LINK].map((colour) => rgb(colour[scheme][level]));
  const painted: Record<string, string> = {
    'outside before': own,
    inside: ink,
    'back on the page': own,
    'inside again': ink,
    'under a foreground': link,
    'under a hover': ink,
    'outside after': own,
  };
  for (const [label, colour] of Object.entries(painted)) expect(await colourOf(page, label), `"${label}"`).toBe(colour);

  const field = page.getByRole('textbox', { name: 'Section field' });
  const drawn = await field.evaluate((element) => ({
    text: getComputedStyle(element).color,
    hint: getComputedStyle(element, '::placeholder').color,
    scrollbars: getComputedStyle(element).scrollbarColor,
  }));
  expect(drawn.text, "the field's text").toBe(ink);
  expect(drawn.hint, "the field's hint").toBe(hint);
  expect(drawn.scrollbars, 'the scrollbars').toContain(rgb('#7A1020'));
  expect(await labelled(page, 'back on the page').evaluate((e) => getComputedStyle(e).scrollbarColor), "the page's").toBe('auto');
}

for (const scheme of ['light', 'dark'] as const) {
  for (const [level, contrast] of (['no-preference', 'more'] as const).entries()) {
    test.describe(`a section's colours (${scheme}, contrast ${contrast})`, () => {
      test.beforeEach(({ page }) => page.emulateMedia({ colorScheme: scheme, contrast }));

      test.describe('as the server drew the page', () => {
        test.use({ javaScriptEnabled: false });

        test('are the nearest theme\'s, and a foreground above wins', async ({ page }) => {
          await page.goto('/colours');
          await expectColours(page, scheme, level as 0 | 1);
        });
      });

      test('are the nearest theme\'s once the runtime has drawn the page, under the pointer and after a press', async ({ page }) => {
        await page.goto('/colours');
        await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
        await page.evaluate(() => new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))));
        await expectColours(page, scheme, level as 0 | 1);

        // Every hover of the SDK's is for a device that can: without one the case would read the ink at rest and blame it.
        expect(await page.evaluate(() => matchMedia('(hover: hover)').matches), 'the browser has a pointer that hovers').toBe(true);
        await labelled(page, 'under a hover').hover();
        await expect.poll(() => colourOf(page, 'under a hover'), 'the colour the box states under the pointer').toBe(rgb(LINK[scheme][level]));

        await labelled(page, 'pressed 0').click();
        await expect(labelled(page, 'pressed 1')).toBeVisible();
        expect(await colourOf(page, 'pressed 1'), 'a component drawn again alone').toBe(rgb(INK[scheme][level]));

        expect(await ringInside(page, 'rung in the section'), 'the ring of a control in the section').toBe(rgb(RING[scheme][level]));
        expect(await ringInside(page, 'rung on the page'), 'and of one that holds a section').toBe(rgb(PAGE_RING[scheme][level]));

        expect(apart(await selectedGlyph(page, 'inside'), SELECTED), 'a selected glyph in the section').toBeLessThanOrEqual(BLEND);
        expect(apart(await selectedGlyph(page, 'back on the page'), SELECTED), 'and in the one that states no colour for it').toBeGreaterThan(BLEND);
      });
    });
  }
}
