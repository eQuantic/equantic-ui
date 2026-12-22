import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { test, expect, type Page } from '@playwright/test';

/**
 * Contrast levels on the web (#340): the system's setting is the input, read by the browser as
 * `prefers-contrast: more`, and the page steps up with nothing the app wrote. The theme's stylesheet
 * declares its colour variables again under that query, and every atomic class reads a theme colour
 * through its variable, so the proof is the painted colour of the elements, not the variable alone.
 */

const rgb = (hex: string): string => {
  const n = parseInt(hex.slice(1), 16);
  return `rgb(${(n >> 16) & 255}, ${(n >> 8) & 255}, ${n & 255})`;
};

/** Muted text, Standard and More, in each mode: tokens.json's `color.text.muted` and `color.more`. */
const MUTED = {
  light: { standard: rgb('#5F6B7A'), more: rgb('#475261') },
  dark: { standard: rgb('#ACB7C5'), more: rgb('#C5D1DF') },
};

/**
 * Waits for the page to hydrate and for the renders the boot schedules once it has, before anything reads or marks
 * its elements. Hydration writes each served element's attributes as the client's tree says them (#1302), so a mark
 * written on the server's markup before the runtime adopted it goes with every attribute the client does not name,
 * and the renders that follow hydration (the density the pointer asks for, the one arm the window holds) land on the
 * next frame. Marked once `load` fired, on a loaded machine where the page's module arrived after it, no element
 * kept its mark and the colours read back were none at all (#2037).
 */
async function hydrated(page: Page): Promise<void> {
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
  await nextFrames(page);
}

/** Two frames, so a render the runtime scheduled (it renders on the next animation frame) has landed. */
async function nextFrames(page: Page): Promise<void> {
  await page.evaluate(
    () => new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))));
}

/** A selector for every element painted in `colour`, numbered in document order. */
async function markPainted(page: Page, colour: string): Promise<number> {
  return page.evaluate((wanted) => {
    let count = 0;
    for (const element of Array.from(document.body.querySelectorAll('*'))) {
      if (getComputedStyle(element).color === wanted) element.setAttribute('data-muted-probe', String(count++));
    }
    return count;
  }, colour);
}

async function colourOfMarked(page: Page): Promise<string[]> {
  return page.evaluate(() =>
    Array.from(document.querySelectorAll('[data-muted-probe]')).map((element) => getComputedStyle(element).color));
}

for (const scheme of ['light', 'dark'] as const) {
  test(`muted text steps up when the system asks for more contrast (${scheme})`, async ({ page }) => {
    await page.emulateMedia({ colorScheme: scheme, contrast: 'no-preference' });
    await page.goto('/');
    await hydrated(page);

    const marked = await markPainted(page, MUTED[scheme].standard);
    expect(marked, 'the dashboard paints muted text').toBeGreaterThan(0);

    await page.emulateMedia({ colorScheme: scheme, contrast: 'more' });
    expect(new Set(await colourOfMarked(page)), 'every muted element now paints the More leg')
      .toEqual(new Set([MUTED[scheme].more]));

    await page.emulateMedia({ colorScheme: scheme, contrast: 'no-preference' });
    expect(new Set(await colourOfMarked(page)), 'and steps back down with the setting')
      .toEqual(new Set([MUTED[scheme].standard]));
  });
}

test('a screen the runtime builds after a navigation reads the same level', async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'light', contrast: 'more' });
  await page.goto('/');
  // Clicked before the runtime owns the links, the navigation is the server's, and the screen is not one it built.
  await hydrated(page);
  const link = page.locator('a[href="/form"]').first();
  await expect(link).toHaveCount(1);
  await link.click();
  await page.waitForURL((url) => url.pathname === '/form');
  // The router pushes the URL before it fetches the page's state and builds the screen, so the URL alone does not say
  // the screen is there. Its title is written as it is built, and it draws on the next frame.
  await page.waitForFunction(() => document.title.startsWith('Form'));
  await nextFrames(page);

  expect(await markPainted(page, MUTED.light.standard), 'no muted text paints its Standard leg at More').toBe(0);
  expect(await markPainted(page, MUTED.light.more), 'the screen the runtime built paints the More leg').toBeGreaterThan(0);
});

interface SlotColour {
  name: string;
  /** The colour as the server writes it: two, four or six legs. */
  wire: string;
  /** What .NET answers for it: light and dark, then the More pair, then the Medium pair. */
  legs: string[];
}

/** What `ASlotsColourCrossesWithEveryPairTests` writes, a colour of each shape a theme can state. */
const SLOT_COLOURS: SlotColour[] = JSON.parse(readFileSync(join(__dirname, '..', '..', '..',
  'src', 'eQuantic.UI.Runtime', 'src', 'shared', 'slot-colours.fixture.json'), 'utf8')).shapes;

/**
 * A colour a theme states in a slot is a colour of its own, with no variable of the theme's behind it: the class the
 * browser writes holds the legs it read. It read the first two, so a field stepped up as the server drew it and stayed
 * at its Standard border from the moment the page hydrated (#2703). The slot is stated in the script the server links
 * the theme by, in the form the server writes it in, and every field the browser draws reads it from there.
 */
for (const legs of [4, 6]) {
  const colour = SLOT_COLOURS.find((shape) => shape.legs[0] !== shape.legs[2] && JSON.parse(shape.wire).length === legs)!;
  test(`a slot's colour of ${legs} legs steps up once the browser has drawn it`, async ({ page }) => {
    const rgbOf = (leg: string) => `rgb(${leg.split(' ').slice(0, 3).join(', ')})`;
    let stated = 0;
    await page.route('**/_equantic/shell/*.js', async (route) => {
      const response = await route.fetch();
      const script = await response.text();
      if (!script.startsWith('window.__EQ_THEME__')) return route.fulfill({ response });
      stated++;
      return route.fulfill({
        response,
        body: `${script}window.__EQ_THEME__.input = { ...window.__EQ_THEME__.input, borderColor: ${colour.wire} };\n`,
      });
    });
    const borders = () => page.evaluate(() => Array.from(document.body.querySelectorAll('*'))
      .map((element) => getComputedStyle(element))
      .filter((style) => parseFloat(style.borderTopWidth) > 0)
      .map((style) => style.borderTopColor));

    await page.emulateMedia({ colorScheme: 'light', contrast: 'no-preference' });
    await page.goto('/form');
    await hydrated(page);
    expect(stated, 'the server links the theme').toBe(1);
    const drawn = (await borders()).filter((border) => border === rgbOf(colour.legs[0])).length;
    expect(drawn, 'the fields the browser drew read the slot').toBeGreaterThan(0);

    await page.emulateMedia({ colorScheme: 'light', contrast: 'more' });
    const raised = await borders();
    expect(raised.filter((border) => border === rgbOf(colour.legs[2])).length, 'every one of them steps up').toBe(drawn);
    expect(raised, 'and none stays at its Standard colour').not.toContain(rgbOf(colour.legs[0]));
  });
}
