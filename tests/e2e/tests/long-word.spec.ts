import { expect, test, type Page } from '@playwright/test';
import { hydration, mounted, nextFrames, open, settled } from '../support/pages';

/**
 * A word wider than its text breaks inside it, as it does on Photon and in Flutter (#2912). It ran out of the box, over what
 * stood beside it and past the page, since CSS breaks no word unless told to. The height the browser gives the text is then
 * the height of the lines it drew, so what stands below starts under them.
 *
 * jsdom lays nothing out, so this is the browser's own answer: on what the server wrote, with no script, and on what the
 * browser's lowering writes.
 */
// Firefox too: where a word breaks is each engine's own answer (#2912).

const WORD = 'Datenschutzerklärungsformularübersicht';

/** What a text drew: how many lines, how far they pass its start and its end, and how far it passes what holds it. */
type Drawn = { lines: number; before: number; past: number; out: number; height: number; line: number; below: number; width: number };

const drawn = (page: Page, selector: string): Promise<Drawn> =>
  page.evaluate((selector) => {
    const text = document.querySelector<HTMLElement>(selector)!;
    const range = document.createRange();
    range.selectNodeContents(text);
    const [at, around] = [text.getBoundingClientRect(), text.parentElement!.getBoundingClientRect()];
    // A text that keeps so many lines draws no other, and the range answers for the ones it leaves out too.
    const keeps = getComputedStyle(text).webkitLineClamp !== 'none';
    const rects = [...range.getClientRects()].filter((rect) => rect.width > 0 && !(keeps && rect.top >= at.bottom - 1));
    return {
      lines: new Set(rects.map((rect) => Math.round(rect.bottom / 4))).size,
      before: at.left - Math.min(...rects.map((rect) => rect.left)),
      past: Math.max(...rects.map((rect) => rect.right)) - at.right,
      out: at.right - around.right,
      height: at.height,
      line: parseFloat(getComputedStyle(text).lineHeight),
      below: (text.nextElementSibling?.getBoundingClientRect().top ?? Infinity) - Math.max(...rects.map((rect) => rect.top)),
      width: at.width,
    };
  }, selector);

/** The word is broken: over more than one line, all of it inside its text, the text inside what holds it, and as tall as they are. */
function holds(text: Drawn, what: string, lines = 2): void {
  expect(text.lines, `${what}: the word takes more than one line`).toBeGreaterThanOrEqual(lines);
  expect(text.before, `${what}: starts inside its text`).toBeLessThan(1);
  expect(text.past, `${what}: ends inside its text`).toBeLessThan(1);
  expect(text.out, `${what}: the text is inside what holds it`).toBeLessThan(1);
  expect(text.height, `${what}: the text is as tall as its lines`).toBeCloseTo(text.lines * text.line, 0);
  expect(text.below, `${what}: what stands below starts under the last line`).toBeGreaterThan(text.line / 2);
}

test('a word wider than its text breaks inside it, as the server wrote it (#2912)', async ({ browser, baseURL }) => {
  for (const javaScriptEnabled of [false, true]) {
    const context = await browser.newContext({ baseURL, javaScriptEnabled, viewport: { width: 390, height: 800 } });
    const page = await context.newPage();
    await open(page, '/markdown');
    if (javaScriptEnabled) await hydration(page);
    const how = javaScriptEnabled ? 'hydrated' : 'as the server wrote it';
    await page.evaluate((word) => {
      const heading = document.querySelector<HTMLElement>(':is(h1, h2, h3)[class*="eq-type-"]')!;
      const linked = [...document.querySelectorAll<HTMLElement>('[class*="eq-type-"]')].find((text) => text.querySelector(':scope > a'))!;
      const plain = [...document.querySelectorAll<HTMLElement>('span[class*="eq-type-"]')].find(
        (text) => !text.firstElementChild && text.clientWidth > 0 && getComputedStyle(text).whiteSpace === 'normal'
          && getComputedStyle(text.parentElement!).flexDirection === 'column')!;
      heading.id = 'heading';
      heading.textContent = word + word;
      linked.id = 'linked';
      linked.querySelector('a')!.textContent = word + word;
      plain.id = 'plain';
      // The page's subtitle, which keeps two lines: four words are more than that in every font.
      plain.textContent = word.repeat(4);
    }, WORD);
    for (const id of ['heading', 'linked', 'plain']) holds(await drawn(page, `#${id}`), `${how}, ${id}`);
    await context.close();
  }
});

type Scene =
  | 'stretched' | 'start' | 'heading' | 'linked' | 'clamped' | 'line' | 'row' | 'beside' | 'fits' | 'words' | 'cell' | 'typed' | 'grows';

async function mount(page: Page, scene: Scene): Promise<void> {
  await mounted(page, async ([scene, word]) => {
    const { StatelessComponent, Text, TextRun, SizeValue, Column, Row, Box, BoxStyle, StyleDiff, TypeStyle, Flexible, GridTrack } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const [{ DataTable }, { DataColumn }, { DataRow }] = await Promise.all(['DataTable', 'DataColumn', 'DataRow'].map(
      async (name) => (await import(`@equantic/runtime/${name}.js`)) as Record<string, any>));
    const text = (words: string, more: object = {}) => Object.assign(new Text(words, 'display'), more);
    const into = (made: any, ...children: any[]) => {
      for (const child of children) made.add(child);
      return made;
    };
    const column = (cross: string, ...children: any[]) => into(new Column(0, 'start', cross, false, null, null, { width: SizeValue.fill }), ...children);
    const block = (width: number) => new Box(new BoxStyle({ width: SizeValue.fixed(width), height: SizeValue.fixed(20) }));
    const state = (room: number, width: number, hovered?: number) => new Box(new BoxStyle({ width: SizeValue.fixed(room) }), new Box(new BoxStyle({
      width: SizeValue.fixed(width), height: SizeValue.fixed(40),
      hover: new StyleDiff({ type: new TypeStyle(15, 20, 'semiBold'), width: hovered }),
    }), text('word')));
    const scenes: Record<string, () => any> = {
      stretched: () => column('stretch', text(word), block(20)),
      start: () => column('start', text(word), block(20)),
      heading: () => column('stretch', text(word, { headingLevel: 2 }), block(20)),
      linked: () => column('start', new Text('', 'display', null, 0, null, false, false, null, 0, false, false,
        [new TextRun('See '), Object.assign(new TextRun(word), { destination: '/terms' }), new TextRun(' first')]), block(20)),
      clamped: () => column('start', text(`${word} and what comes after it, over several lines`, { maxLines: 2 }), block(20)),
      line: () => column('start', text(word, { maxLines: 1 }), block(20)),
      row: () => into(new Row(), text(word)),
      beside: () => into(new Row(), block(40), new Flexible(text(word))),
      fits: () => column('start', text('Datenschutz'), block(20)),
      words: () => into(new Row(), text('Total'), text('the words of a sentence that is longer than the line it stands in')),
      cell: () => new DataTable([new DataColumn('Name', GridTrack.flex()), new DataColumn('Total', GridTrack.fixed(72), 'end')],
        [new DataRow('one', [new Text('Ana', 'bodyM'), new Text('$12,480.00', 'bodyM')])]),
      // A box whose hover changes its type, wider than its room, and one whose hover widens it.
      typed: () => state(200, 300),
      grows: () => state(200, 120, 160),
    };
    class Probe extends StatelessComponent {
      build() {
        return scenes[scene as string]();
      }
    }
    document.getElementById('scene')?.remove();
    const host = document.createElement('div');
    host.id = 'scene';
    host.style.cssText = 'position: absolute; left: 20px; top: 20px; width: 342px; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  }, [scene, WORD]);
  await nextFrames(page);
}

const TEXT = '#scene [class*="eq-type-"]';

test('a word wider than its text breaks inside it, wherever the text stands (#2912)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  for (const scene of ['stretched', 'start', 'heading', 'linked', 'row', 'beside'] as const) {
    await mount(page, scene);
    holds(await drawn(page, TEXT), scene);
  }
  await mount(page, 'clamped');
  const clamped = await drawn(page, TEXT);
  expect(clamped.past, 'a text of two lines keeps the word inside it').toBeLessThan(1);
  expect(clamped.height, 'and is two lines tall').toBeCloseTo(2 * clamped.line, 0);
});

test('an amount wider than its cell breaks in it, and none of it is cut (#2912)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  await mount(page, 'cell');
  const amount = await page.locator('#scene').getByText('$12,480.00').evaluate((text) => {
    const range = document.createRange();
    range.selectNodeContents(text);
    const rects = [...range.getClientRects()];
    let cell = text.parentElement!;
    while (getComputedStyle(cell.parentElement!).display !== 'grid') cell = cell.parentElement!;
    const at = cell.getBoundingClientRect();
    return {
      width: at.width,
      lines: new Set(rects.map((rect) => Math.round(rect.bottom / 4))).size,
      room: [Math.min(...rects.map((rect) => rect.left)) - at.left, at.right - Math.max(...rects.map((rect) => rect.right)),
        Math.min(...rects.map((rect) => rect.top)) - at.top, at.bottom - Math.max(...rects.map((rect) => rect.bottom))],
    };
  });
  expect([amount.width, amount.lines]).toEqual([72, 2]);
  for (const room of amount.room) expect(room).toBeGreaterThanOrEqual(0);
});

test('a word that fits is whole, and a text that keeps one line ends at its box in its ellipsis (#2912)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  await mount(page, 'fits');
  const fits = await drawn(page, TEXT);
  expect(fits.lines).toBe(1);
  expect(fits.width, 'as wide as its word').toBeLessThan(300);

  await mount(page, 'line');
  const line = await page.locator(TEXT).evaluate((text) => ({ height: text.clientHeight, width: text.clientWidth, cut: text.scrollWidth > text.clientWidth, line: parseFloat(getComputedStyle(text).lineHeight) }));
  expect(line.height, 'one line').toBeCloseTo(line.line, 0);
  expect(line.cut, 'cut by its ellipsis').toBe(true);
  expect(line.width, 'at the end of what holds it').toBe(342);

  await mount(page, 'words');
  expect((await drawn(page, TEXT)).lines, 'a short word beside a long sentence is whole').toBe(1);
});

test('a box whose state changes its type is no text, and keeps the width it states (#2912)', async ({ page }) => {
  await open(page, '/');
  await settled(page);
  const box = page.locator('#scene .eq-box[class*="eq-type-"]');
  const width = () => box.evaluate((element) => element.getBoundingClientRect().width);
  for (const [scene, rest, hovered] of [['typed', 300, 300], ['grows', 120, 160]] as const) {
    await mount(page, scene);
    await page.mouse.move(0, 0);
    await expect.poll(width, `${scene}, at rest`).toBe(rest);
    await box.hover({ position: { x: 10, y: 10 } });
    await expect(box, `${scene}: the pointer is over it`).toHaveCSS('font-size', '15px');
    await expect.poll(width, `${scene}, hovered`).toBe(hovered);
  }
});
