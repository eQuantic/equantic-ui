import { expect, test, type Page, type Route } from '@playwright/test';

// Firefox too: the box a picture holds before its file is each engine's own answer to aspect-ratio (#682).

/**
 * A picture holds its box before its file arrives (#682). The pictures screen is laid out with every picture's response held,
 * read, released and read again: nothing moves, and each box is the one its layout asks for, which only an engine can say.
 */
type Box = { label: string; x: number; y: number; width: number; height: number };

const boxes = (page: Page): Promise<Box[]> =>
  page.evaluate(() =>
    [...document.querySelectorAll<HTMLImageElement>('img')]
      .filter((image) => image.getBoundingClientRect().width > 0)
      .map((image) => {
        const { x, y, width, height } = image.getBoundingClientRect();
        return { label: image.alt, x, y, width, height };
      }),
  );

test('a picture holds its box before its file arrives, and keeps it', async ({ page }) => {
  const held: Route[] = [];
  let holding = true;
  await page.route(/\/(images|brand)\/[^/]+\.(jpg|svg)$/, async (route) => {
    if (holding) held.push(route);
    else await route.continue();
  });

  await page.setViewportSize({ width: 1280, height: 900 });
  // The page hydrates with its pictures still on the way: `load` would wait for them, so the document alone is awaited.
  await page.goto('/pictures', { waitUntil: 'domcontentloaded' });
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
  await expect.poll(() => held.length).toBeGreaterThanOrEqual(3);
  const before = await boxes(page);

  holding = false;
  await Promise.all(held.map((route) => route.continue()));
  await page.waitForFunction(() => [...document.images].every((image) => image.complete && image.naturalWidth > 0));
  const after = await boxes(page);

  expect(after, 'the screen draws its pictures, and one artwork of the pair').toHaveLength(7);
  expect(after).toHaveLength(before.length);
  for (const [index, box] of after.entries()) {
    for (const side of ['x', 'y', 'width', 'height'] as const) {
      expect(before[index][side], `${box.label}: ${side} before its file arrived`).toBeCloseTo(box[side], 0);
    }
  }

  const of = (label: string) => {
    const box = after.find((candidate) => candidate.label === label);
    if (!box) throw new Error(`no picture labelled ${label}`);
    return box;
  };
  const ratio = (label: string) => of(label).width / of(label).height;

  const portrait = of('A figure before two hills, cut to four by five');
  expect(portrait.width, 'the column stops at its cap').toBeCloseTo(540, 0);
  expect(ratio('A figure before two hills, cut to four by five')).toBeCloseTo(4 / 5, 2);
  expect(ratio('The same figure, cut to four by three')).toBeCloseTo(4 / 3, 2);
  expect(ratio("The workshop's hills")).toBeCloseTo(4 / 3, 2);
  expect(of('Sample brand').height).toBeCloseTo(28, 0);
  expect(of('Sample brand').width, 'a logo at a height takes its own width').toBeCloseTo(28 * 4.5, 0);

  const stretched = of('The workshop, beside a taller column');
  expect(stretched.width / stretched.height, 'a row that stretches leaves a picture its aspect').toBeCloseTo(960 / 717, 2);
  expect(stretched.width, 'and it takes the room the row has').toBeLessThan(960);
});

const paired = "Sample brand, in the mode's own ink";

test('a pair of artworks shows one, the mode\'s own', async ({ page }) => {
  const drawn = () =>
    page.evaluate((label) =>
      [...document.querySelectorAll<HTMLImageElement>('img')]
        .filter((image) => image.alt === label && image.getBoundingClientRect().width > 0)
        .map((image) => new URL(image.src).pathname),
    paired);
  const force = (mode: string | null) =>
    page.evaluate((value) => {
      if (value) document.documentElement.setAttribute('data-theme', value);
      else document.documentElement.removeAttribute('data-theme');
    }, mode);

  await page.emulateMedia({ colorScheme: 'light' });
  await page.goto('/pictures');
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
  await force(null);
  expect(await drawn(), 'a light system').toEqual(['/brand/logo.svg']);
  await force('dark');
  expect(await drawn(), 'dark forced on a light system').toEqual(['/brand/logo-dark.svg']);

  // The runtime writes the attribute again when it hears the system change, which can be after the line that follows.
  const heard = await page.evaluateHandle(() => ({
    change: new Promise<void>((resolve) =>
      matchMedia('(prefers-color-scheme: dark)').addEventListener('change', () => resolve(), { once: true })),
  }));
  await page.emulateMedia({ colorScheme: 'dark' });
  await heard.evaluate((it) => it.change);
  await force(null);
  expect(await drawn(), 'a dark system').toEqual(['/brand/logo-dark.svg']);
  await force('light');
  expect(await drawn(), 'light forced on a dark system').toEqual(['/brand/logo.svg']);
});
