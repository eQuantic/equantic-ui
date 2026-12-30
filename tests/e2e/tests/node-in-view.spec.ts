import { expect, test, type Page } from '@playwright/test';
import { hydration, open } from '../support/pages';

/**
 * A handler brings a node into view (#676): the page, every scroll view around the node, and what is pinned over each one.
 * Only a browser lays the boxes out, scrolls them and glides. The page is the hydration site's `/in-view`, whose bar floats
 * 56 over it and whose panel pins a header of 40, `/in-view/filled`, where a view fills the window, `/in-view/held`,
 * where a header, a table and a scaled list hold the nodes, `/in-view/grown`, where what is above the node grows,
 * `/in-view/beside`, where a bar as tall as the window is pinned beside it, and `/in-view/turned`, whose lists are drawn turned
 * and mirrored.
 */
// On the hydration site: /in-view, /in-view/filled, /in-view/held, /in-view/grown, /in-view/beside and /in-view/turned, whose nodes stand under bars, in strips and in a table.
// Firefox too: each engine rounds where a scroll ends and runs a glide in its own way (#676).

const BAR = 56;
const HEADER = 40;
/** The header the page of `/in-view/held` pins. */
const HELD = 48;

async function visit(page: Page, path = '/in-view'): Promise<void> {
  await open(page, path);
  await hydration(page);
}

const press = (page: Page, name: string) => page.getByRole('button', { name, exact: true }).click();
const pageAt = (page: Page) => page.evaluate(() => Math.round(scrollY));

/** The box of the row, tab or line that says `text`. */
const box = (page: Page, text: string) =>
  page.getByText(text, { exact: true }).evaluate((said) => {
    const { left, right, top, bottom } = (said.closest('[data-eq-key]') ?? said).getBoundingClientRect();
    return { left, right, top, bottom };
  });

/** The box of the scroll view around what says `text`. */
const viewOf = (page: Page, text: string) =>
  page.getByText(text, { exact: true }).evaluate((said) => {
    const { left, right, top, bottom } = said.closest('[data-eq-scroll]')!.getBoundingClientRect();
    return { left, right, top, bottom };
  });

/** Where the page stands once it has stood still for ten frames: a glide's last pixel comes after the box is where it goes. */
const settled = (page: Page) => page.evaluate(() => new Promise<number>((done) => {
  let [last, still] = [scrollY, 0];
  const look = () => {
    still = scrollY === last ? still + 1 : 0;
    last = scrollY;
    if (still < 10) requestAnimationFrame(look);
    else done(Math.round(last));
  };
  requestAnimationFrame(look);
}));

const near = (value: number) => ({ from: value - 1, to: value + 1 });
async function lands(read: () => Promise<number>, at: number): Promise<void> {
  const { from, to } = near(at);
  await expect.poll(async () => { const value = await read(); return value >= from && value <= to ? at : value; }).toBe(at);
}

test('a step the handler adds is brought under the floating bar, though it asked first', async ({ page }) => {
  await visit(page);
  await press(page, 'Next step');
  await lands(async () => (await box(page, 'The next step')).top, BAR);
});

test('a node in view moves nothing, and one that is not moves the least', async ({ page }) => {
  await visit(page);
  await press(page, 'Intro');
  await page.waitForTimeout(300);
  expect(await pageAt(page)).toBe(0);

  await press(page, 'Last');
  await lands(async () => (await box(page, 'The last line')).bottom, page.viewportSize()!.height);
  // From below it, the least move is to the bar's edge.
  await press(page, 'Intro');
  await lands(async () => (await box(page, 'The intro')).top, BAR);
});

test('a tab goes to the middle of its strip, and the page stays', async ({ page }) => {
  await visit(page);
  await press(page, 'Tab');
  const strip = await viewOf(page, 'Tab 12');
  await lands(async () => { const { left, right } = await box(page, 'Tab 12'); return (left + right) / 2; }, (strip.left + strip.right) / 2);
  expect(await pageAt(page)).toBe(0);
});

test('the start of a strip read from right to left is its right edge', async ({ page }) => {
  await visit(page);
  await press(page, 'Arabic');
  await lands(async () => (await box(page, 'Arabic 12')).right, (await viewOf(page, 'Arabic 12')).right);
});

test('a row goes under its panel\'s header, and the panel into the page', async ({ page }) => {
  await visit(page);
  await press(page, 'Row');
  // The panel is a view the page moves to show the row at its start: the row is under the bar, the panel's header behind it.
  await lands(async () => (await box(page, 'Row 15')).top - (await viewOf(page, 'Row 15')).top, HEADER);
  await lands(async () => (await box(page, 'Row 15')).top, BAR);
});

test('of two nodes one handler asks for, the last is in view, from where the first leaves the page', async ({ page }) => {
  await visit(page);
  const intro = (await box(page, 'The intro')).top;
  await press(page, 'There and back');
  await lands(() => pageAt(page), intro - BAR);
  await page.waitForTimeout(500);
  expect(await pageAt(page), 'nothing carries it on').toBe(Math.round(intro - BAR));
});

test('a tab in the header the page pins moves its strip, and leaves the page to the step asked for before it', async ({ page }) => {
  await visit(page, '/in-view/held');
  const middle = async () => { const { left, right } = await box(page, 'Tab 12'); return (left + right) / 2; };
  await press(page, 'Step and tab');
  const strip = await viewOf(page, 'Tab 12');
  await lands(async () => (await box(page, 'The step')).top, HELD);
  await lands(middle, (strip.left + strip.right) / 2);

  const stood = await settled(page);
  await press(page, 'Tab');
  await page.waitForTimeout(500);
  expect(await pageAt(page), 'the header stands still however the page scrolls').toBe(stood);
});

test('a cell its table has scrolled past is brought into the table, and the page stays', async ({ page }) => {
  await visit(page, '/in-view/held');
  const table = await page.getByText('Cell 13:1', { exact: true })
    .evaluate((said) => { const { top, bottom } = said.closest('[data-eq-table]')!.getBoundingClientRect(); return { top, bottom }; });
  expect((await box(page, 'Cell 13:1')).top, 'the row is built past the table\'s end').toBeGreaterThanOrEqual(table.bottom);
  await press(page, 'Cell');
  await lands(async () => (await box(page, 'Cell 13:1')).bottom, table.bottom);
  expect(await pageAt(page)).toBe(0);
});

test('a line of a list drawn at half its size goes to the list\'s start', async ({ page }) => {
  await visit(page, '/in-view/held');
  await press(page, 'Half');
  await lands(async () => (await box(page, 'Half 30')).top - (await viewOf(page, 'Half 30')).top, 0);
  await lands(async () => (await box(page, 'Half 30')).top, HELD);
});

test('where a view fills the window, a node goes under the floating bar, and only the way a person can scroll', async ({ page }) => {
  await visit(page, '/in-view/filled');
  await press(page, 'Line');
  await lands(async () => (await box(page, 'The line')).top, BAR);

  await press(page, 'Cut');
  await lands(async () => (await box(page, 'The cut end')).bottom, page.viewportSize()!.height);
  const across = await page.getByText('The cut end', { exact: true })
    .evaluate((said) => said.closest('[data-eq-scroll]')!.scrollLeft);
  expect(across, 'its view cuts what is past its right edge, and no one could scroll it back').toBe(0);
});

/** Counts the places the page is drawn at from now on, until the count is read. */
async function watch(page: Page): Promise<() => Promise<number>> {
  await page.evaluate(() => {
    const w = window as any;
    w.seen = new Set<number>();
    const look = () => { w.seen.add(Math.round(scrollY)); w.looking = requestAnimationFrame(look); };
    look();
  });
  // Read two frames on: a page that jumped is where it goes before the frame that sees it there.
  return () => page.evaluate(async () => {
    for (let frame = 0; frame < 2; frame++) await new Promise(requestAnimationFrame);
    cancelAnimationFrame((window as any).looking);
    return (window as any).seen.size as number;
  });
}

test('a bar pinned beside a chapter leaves it the window, below the header of its own column', async ({ page }) => {
  await visit(page, '/in-view/beside');
  await press(page, 'Chapter');
  await lands(async () => (await box(page, 'Chapter 15')).top, HELD);
});

for (const [name, end] of [['Upside down', 'bottom'], ['Mirrored', 'bottom'], ['On its side', 'right']] as const) {
  test(`a list drawn ${name.toLowerCase()} goes to its line, under the list's own header, and the page shows it`, async ({ page }) => {
    await visit(page, '/in-view/turned');
    await press(page, name);
    // The line is 1500 down, and the header of 40 stands before it in the content and over it once it is there.
    await lands(() => page.getByText(`${name} 30`, { exact: true }).evaluate((said) => said.closest('[data-eq-scroll]')!.scrollTop), 1500);
    await settled(page);
    const [line, list] = [await box(page, `${name} 30`), await viewOf(page, `${name} 30`)];
    // Its start is the edge of the list its first line is at on screen.
    expect(Math.abs(list[end] - HEADER - line[end])).toBeLessThanOrEqual(1);
    expect(line.top).toBeGreaterThanOrEqual(-1);
    expect(line.bottom).toBeLessThanOrEqual(await page.evaluate(() => innerHeight) + 1);
  });
}

test('it glides, and goes there at once when the call says so', async ({ page }) => {
  await visit(page);
  const places = async (name: string) => {
    const seen = await watch(page);
    await press(page, name);
    await lands(async () => (await box(page, 'Row 15')).top, BAR);
    return seen();
  };
  expect(await places('Row'), 'the places the page stood at on the way').toBeGreaterThan(3);
  await page.evaluate(() => scrollTo({ top: 0, behavior: 'instant' }));
  expect(await places('Row at once'), 'where it was, and where it is').toBe(2);
});

test('it goes on to its node though what is above it grows on the way, twice', async ({ page }) => {
  await visit(page, '/in-view/grown');
  // Pressed from the page, in the frames of the glide: a driver's own click takes longer than the glide does.
  const stood = await page.evaluate(async () => {
    const button = (name: string) => [...document.querySelectorAll('button')].find((one) => one.textContent === name)!;
    const view = document.querySelector('[data-eq-scroll]')!;
    const past = async (offset: number) => {
      for (let frame = 0; frame < 300 && view.scrollTop <= offset; frame++) await new Promise(requestAnimationFrame);
      return view.scrollTop;
    };
    button('Row').click();
    const first = await past(20);
    button('Grow').click();
    const second = await past(first + 100);
    button('Grow').click();
    return second;
  });
  expect(stood, 'the glide was on its way at both').toBeLessThan(2000);
  await lands(async () => (await box(page, 'Row 40')).top - (await viewOf(page, 'Row 40')).top, 0);
  await page.waitForTimeout(300);
  expect(await page.locator('[data-eq-scroll]').evaluate((view) => Math.round(view.scrollTop))).toBe(100 + 2 * 80 + 40 * 50);
});

test('a person who asked for less motion sees no glide', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await visit(page);
  const seen = await watch(page);
  await press(page, 'Row');
  await lands(async () => (await box(page, 'Row 15')).top, BAR);
  expect(await seen()).toBe(2);
});
