import { expect, test, type Page } from '@playwright/test';
import { hydration, mounted, nextFrames, open } from '../support/pages';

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
    const rects = [...range.getClientRects()].filter((rect) => rect.width > 0);
    const [at, around] = [text.getBoundingClientRect(), text.parentElement!.getBoundingClientRect()];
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
      plain.textContent = word + word;
    }, WORD);
    for (const id of ['heading', 'linked', 'plain']) holds(await drawn(page, `#${id}`), `${how}, ${id}`);
    await context.close();
  }
});

test('and a padded box as wide as its words stops at the column it stands in, as the server wrote it (#2930)', async ({ browser, baseURL }) => {
  for (const javaScriptEnabled of [false, true]) {
    const context = await browser.newContext({ baseURL, javaScriptEnabled, viewport: { width: 390, height: 800 } });
    const page = await context.newPage();
    await open(page, '/colors');
    if (javaScriptEnabled) await hydration(page);
    const how = javaScriptEnabled ? 'hydrated' : 'as the server wrote it';
    const text = page.getByText('Settled today', { exact: true });
    const widths = await text.evaluate((text, word) => {
      const box = text.parentElement!;
      const words = box.clientWidth;
      text.id = 'boxed';
      text.textContent = word + word;
      return { words, box: box.clientWidth, column: box.parentElement!.clientWidth };
    }, WORD);
    expect(widths.words, `${how}: the box is as wide as its words`).toBeLessThan(widths.column);
    expect(widths.box, `${how}: and no wider than its column`).toBe(widths.column);
    holds(await drawn(page, '#boxed'), how);
    await context.close();
  }
});

type Scene = 'stretched' | 'start' | 'heading' | 'linked' | 'clamped' | 'line' | 'row' | 'beside' | 'fits' | 'words' | 'cell' | 'scrolled' | 'scrolledShare'
  | 'aligned' | (typeof CONTAINERS)[number] | (typeof WHOLE)[number] | (typeof WIDE)[number][0] | (typeof STILL)[number][0] | 'panel' | 'cornerPanel' | 'pinned' | 'covering' | 'carried';

/** Containers as wide as what they hold, each in a column of 342 that starts its children, or in what that line says. */
const CONTAINERS = ['column', 'padded', 'pressed', 'stacked', 'centred', 'placed', 'alone', 'wrapped', 'share', 'fixed', 'track',
  'window', 'pressedShare', 'stackedShare', 'wrappedShare', 'filledShare', 'leastShare', 'stretchedShare', 'pressedRow', 'tall', 'tallRow', 'tallAtTheEnd',
  'focused', 'focusedScope', 'measured', 'navigated'] as const;

/** Where a width is asked of the words, or a box has little of its stack left: a short word stays on its line. */
const WHOLE = ['words', 'badges', 'auto', 'autos', 'nested', 'nestedFill', 'nestedBox', 'nestedWrap', 'cells', 'mark', 'markStart', 'edge',
  'windowBeside', 'filledMark', 'corner', 'cornerBeside', 'cornerDeep',
  'equal', 'equalAlone', 'equalBeside', 'equalPlaced', 'equalPressed', 'equalScrolled', 'equalStarted', 'equalPanel'] as const;

/** Boxes of a width of their own that stand in a line past the part they are given, and where each starts. */
const STILL = [['cappedPicture', 24], ['cappedColumn', 32], ['shownPicture', 0]] as const;

/** Containers of a box 500 wide, and how far each reaches: as wide as it, and what stands beside it after its end. */
const WIDE = [['wide', 516], ['wideStack', 500], ['widePlaced', 516], ['wideItem', 556], ['widePicture', 540]] as const;

async function mount(page: Page, scene: Scene): Promise<void> {
  await mounted(page, async ([scene, word]) => {
    const { StatelessComponent, Text, TextRun, SizeValue, Column, Row, Box, BoxStyle, Flexible, EdgeInsets, Pressable, Stack, Positioned, Grid, GridTrack, ScrollView, Anchored, Image, Pinned, Navigable } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const [{ DataTable }, { DataColumn }, { DataRow }, { Overlay }, { Sortable, SortableItem }, { Focus, FocusScope }, { Measured }] = await Promise.all(['DataTable', 'DataColumn', 'DataRow', 'overlay-nodes', 'sortable-nodes', 'focus-nodes', 'measured-node'].map(
      async (name) => (await import(`@equantic/runtime/${name}.js`)) as Record<string, any>));
    const text = (words: string, more: object = {}) => Object.assign(new Text(words, 'display'), more);
    const into = (made: any, ...children: any[]) => {
      for (const child of children) made.add(child);
      return made;
    };
    const column = (cross: string, ...children: any[]) => into(new Column(0, 'start', cross, false, null, null, { width: SizeValue.fill }), ...children);
    const block = (width: number) => new Box(new BoxStyle({ width: SizeValue.fixed(width), height: SizeValue.fixed(20) }));
    const padded = (child: any) => new Box(new BoxStyle({ padding: EdgeInsets.all(8) }), child);
    const hugging = (...children: any[]) => into(new Column(0, 'start', 'start'), ...children);
    const equal = (...names: string[]) => into(new Row(0, 'start', 'stretch'), ...names.map((name) => new Flexible(into(new Stack(), text(name)))));
    const capped = (child: any) => new Box(new BoxStyle({ maxWidth: SizeValue.fixed(100) }), child);
    const sentence = 'the words of a sentence that is longer than the line it stands in';
    const across = () => new Stack('topStart', { width: SizeValue.fill, height: 200 });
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
      words: () => into(new Row(), text('Total'), text(sentence)),
      column: () => column('start', into(new Column(), text(word)), block(20)),
      padded: () => column('start', padded(text(word)), block(20)),
      pressed: () => column('start', new Pressable(padded(text(word))), block(20)),
      stacked: () => column('start', into(new Stack(), text(word)), block(20)),
      centred: () => column('start', into(new Stack('center'), text(word)), block(20)),
      // A layer that says how tall it is, and no more.
      tall: () => into(new Stack('center', { width: SizeValue.fill }), new Box(new BoxStyle({ height: SizeValue.fixed(40) }), text(word))),
      tallRow: () => column('start', new Pressable(into(new Stack('center'), into(new Row(0, 'start', 'center', false, null, null, { height: SizeValue.fixed(48) }), padded(text(word)))))),
      tallAtTheEnd: () => into(new Stack('centerEnd', { width: SizeValue.fill }), new Box(new BoxStyle({ height: SizeValue.fixed(40) }), text(word))),
      placed: () => into(across(), new Positioned(padded(text(word)), 0, null, null, 0)),
      alone: () => into(new Row(), padded(text(word))),
      wrapped: () => into(new Row(8, 'start', 'start', true), padded(text(word)), block(40)),
      share: () => into(new Row(), block(40), new Flexible(column('start', padded(text(word))))),
      fixed: () => into(new Row(), block(40), new Box(new BoxStyle({ width: SizeValue.fixed(280) }), new Pressable(padded(text(word))))),
      track: () => into(new Grid([GridTrack.flex(), GridTrack.fixed(40)]), column('start', padded(text(word))), block(40)),
      badges: () => into(new Row(), padded(text('Total')), padded(text(sentence))),
      auto: () => into(new Grid([GridTrack.auto, GridTrack.auto]), padded(text('Total')), padded(text(sentence))),
      autos: () => into(new Grid([GridTrack.auto, GridTrack.auto, GridTrack.auto]), ...[1, 2, 3].map(() => text('Bruttoinlandsprodukt'))),
      scrolled: () => column('start', new ScrollView(padded(text(word)), 'horizontal', { height: 80 }), block(20)),
      scrolledShare: () => into(new Row(), block(40), into(new Row(), block(16), new Flexible(new ScrollView(padded(text(word)), 'horizontal', { height: 80 })))),
      // A room settled by the window, and by a share of a line.
      window: () => column('start', new Box(new BoxStyle({ width: SizeValue.windowMinus(innerWidth - 270) }), into(new Row(), block(40), new Flexible(hugging(padded(text(word)))))), block(20)),
      pressedShare: () => into(new Row(), block(40), new Flexible(hugging(new Pressable(padded(text(word)))))),
      stackedShare: () => into(new Row(), block(40), new Flexible(hugging(into(new Stack('center'), padded(text(word)))))),
      wrappedShare: () => into(new Row(), block(40), new Flexible(into(new Row(8, 'start', 'start', true), padded(text(word)), block(40)))),
      filledShare: () => column('start', new Box(new BoxStyle({ width: SizeValue.fill }), into(new Row(), block(40), new Flexible(hugging(padded(text(word))))))),
      // A share that says the least it may be is a share.
      leastShare: () => into(new Row(), block(40), new Box(new BoxStyle({ width: SizeValue.fill, minWidth: 60 }), hugging(padded(text(word))))),
      stretchedShare: () => column('start', Object.assign(into(new Row(), block(40), new Flexible(hugging(padded(text(word))))), { alignSelf: 'stretch' })),
      pressedRow: () => column('stretch', new Pressable(into(new Row(), block(40), new Flexible(hugging(padded(text(word))))))),
      // What stands around a child and says nothing of how it is drawn.
      focused: () => column('start', new Focus(padded(text(word))), block(20)),
      focusedScope: () => column('start', new FocusScope(padded(text(word))), block(20)),
      measured: () => column('start', new Measured(padded(text(word)), () => undefined), block(20)),
      navigated: () => column('start', new Navigable(() => undefined, [padded(text(word))], '', 'tree'), block(20)),
      // A line inside a line: what is short in the outer one is taken from all that stands in it.
      nested: () => into(new Row(8), text(sentence), into(new Row(8), block(16), new Flexible(text('Total')))),
      nestedFill: () => into(new Row(), text(sentence), into(new Column(), new Box(new BoxStyle({ width: SizeValue.fill, padding: EdgeInsets.all(8) }), text('Total')))),
      nestedBox: () => into(new Row(), text(sentence), padded(into(new Row(), new Flexible(text('Total')), block(16)))),
      nestedWrap: () => into(new Row(8), text(sentence), into(new Row(8, 'start', 'start', true), text('Total'))),
      cells: () => into(new Grid([1, 2, 3, 4].map(() => GridTrack.auto), 8), ...['Notebook', 'Quantity', 'Portugal', 'Reference'].map(
        (name) => into(new Row(4), block(16), new Flexible(new Text(name, 'bodyM'))))),
      // Out of the flow a box has what is left past its edge: on a stack as wide as the icon it marks, and near the far edge.
      mark: () => column('start', into(new Stack(), block(24), new Positioned(padded(text('Beta')), -4, -8, null, null))),
      markStart: () => column('start', into(new Stack(), block(24), new Positioned(text('Settings'), 26, null, null, 0))),
      edge: () => into(across(), new Positioned(padded(text('December')), 0, null, null, 300)),
      // A mark its stack aligns, which no Positioned holds.
      aligned: () => column('start', into(new Stack('topEnd', { width: 24, height: 24 }), block(24), new Box(new BoxStyle({ padding: EdgeInsets.all(2) }), new Text('99+', 'bodyM')))),
      // The corner of a stack of a width in pixels, which may be the icon's.
      corner: () => column('start', into(new Stack('topStart', { width: 24, height: 24 }), new Positioned(padded(text('99+')), 0, 0))),
      cornerBeside: () => into(new Row(), into(new Stack('topStart', { width: 40, height: 40 }), new Positioned(text('Beta'), 0, null, null, 0)), text(sentence)),
      cornerDeep: () => column('start', new Box(new BoxStyle({ width: SizeValue.fixed(40) }), into(new Stack('topStart', { width: SizeValue.fill, height: 24 }), new Positioned(text('Beta'), 0, 0)))),
      // Equal parts of a row as wide as what it holds: each is as wide as the row's words make it, with the page free beside it.
      equal: () => column('start', equal('OK', 'Settings')),
      equalAlone: () => into(new Row(0, 'start', 'stretch'), equal('OK', 'Settings')),
      equalBeside: () => into(new Row(), text('Name'), equal('OK', 'Total')),
      equalPlaced: () => into(across(), new Positioned(equal('OK', 'Settings'), 0, null, null, 0)),
      equalPressed: () => column('stretch', padded(new Pressable(equal('OK', 'Settings')))),
      equalScrolled: () => new ScrollView(equal('OK', 'Settings', 'Datenschutz'), 'horizontal', { height: 80 }),
      equalStarted: () => column('stretch', Object.assign(equal('OK', 'Settings'), { alignSelf: 'start' })),
      // A width of the window in a line gives way to what is beside it, down to its words.
      windowBeside: () => into(new Row(), block(300), new Box(new BoxStyle({ width: SizeValue.windowMinus(innerWidth - 342) }), new Pressable(padded(text('Total'))))),
      // A stack that fills one as wide as the icon it marks.
      filledMark: () => column('start', padded(into(new Stack('topStart', { width: SizeValue.fill }), block(24), new Positioned(text('Beta'), 0, 0, null, null)))),
      cappedPicture: () => into(new Row(8), block(16), capped(into(new Stack('center'), block(200), text('OK'))), text('Name')),
      cappedColumn: () => into(new Row(8), block(16), capped(hugging(padded(block(200)))), text('Name')),
      shownPicture: () => into(new Grid([GridTrack.fixed(120), GridTrack.auto]), into(new Stack('center'), block(200)), text('Name')),
      pinned: () => column('start', new Pinned(hugging(padded(text(word))), 0, { float: true })),
      wide: () => column('start', padded(block(500)), block(20)),
      wideStack: () => column('start', into(new Stack(), block(500)), block(20)),
      widePlaced: () => into(across(), new Positioned(padded(block(500)), 0, null, null, 0)),
      panel: () => into(new Row(8), new Anchored(block(24), hugging(padded(text(word))), 'bottomStart', null, 4, true), text(sentence)),
      equalPanel: () => into(new Row(8), new Anchored(block(24), equal('OK', 'Settings'), 'bottomStart', null, 4, true), block(40)),
      // Opened from a width in pixels, a panel is a room of its own, and so is the corner of a stack in it.
      cornerPanel: () => new Box(new BoxStyle({ width: SizeValue.fixed(120) }), new Anchored(block(24),
        into(new Stack('topStart', { width: SizeValue.windowMinus(innerWidth - 300), height: 200 }), new Positioned(padded(text(word)), 0, null, null, 0)), 'bottomStart', null, 4, true)),
      covering: () => into(new Row(), text(sentence), new Overlay(hugging(padded(text(word))))),
      carried: () => new Sortable(column('start', new SortableItem(equal('OK', 'Settings'), 'one')), 'list', () => undefined),
      wideItem: () => into(new Row(), padded(block(500)), block(40)),
      widePicture: () => into(new Row(), block(40), new Flexible(hugging(new Image('/favicon.ico', 500, 20)))),
      cell: () => new DataTable([new DataColumn('Name', GridTrack.flex()), new DataColumn('Total', GridTrack.fixed(72), 'end')],
        [new DataRow('one', [new Text('Ana', 'bodyM'), new Text('$12,480.00', 'bodyM')])]),
    };
    class Probe extends StatelessComponent {
      build() {
        return scenes[scene as string]();
      }
    }
    document.getElementById('scene')?.remove();
    const host = document.createElement('div');
    host.id = 'scene';
    // The SDK's own, as the root of a page is: in markup of the app's own a text is drawn as its words ask.
    host.className = 'eq-scene';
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

/** The widest thing the scene drew, against the room it stands in. */
const reach = (page: Page): Promise<number> =>
  page.locator('#scene').evaluate((scene) => {
    const room = scene.getBoundingClientRect();
    return Math.max(...[...scene.querySelectorAll('*')].map((element) => element.getBoundingClientRect().right)) - room.left;
  });

test('a container as wide as what it holds stops at its room, and the word breaks in it (#2930)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  for (const scene of CONTAINERS) {
    await mount(page, scene);
    holds(await drawn(page, TEXT), scene);
    expect(await reach(page), `${scene}: nothing passes the room`).toBeLessThanOrEqual(342.5);
  }
});

test('a container of something wider than the room is as wide as it (#2930)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  for (const [scene, reached] of WIDE) {
    await mount(page, scene);
    expect(await reach(page), scene).toBe(reached);
  }

  for (const scene of ['scrolled', 'scrolledShare'] as const) {
    await mount(page, scene);
    const scrolled = await drawn(page, TEXT);
    expect(scrolled.lines, `${scene}: a word a view scrolls to is on one line`).toBe(1);
    expect(scrolled.width, `${scene}: and wider than the view`).toBeGreaterThan(342);
  }
});

test('a short word is whole where its room is asked of the words, and where a box has little of its stack left (#2930)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  for (const scene of WHOLE) {
    await mount(page, scene);
    const words = await page.locator(TEXT).evaluateAll((texts) => texts.filter((text) => !text.textContent!.includes(' ')).map((text) => {
      const range = document.createRange();
      range.selectNodeContents(text);
      return `${text.textContent} ${new Set([...range.getClientRects()].map((rect) => Math.round(rect.bottom / 4))).size}`;
    }));
    expect(words.length, `${scene}: it holds a word`).toBeGreaterThan(0);
    for (const word of words) expect(word, scene).toMatch(/ 1$/);
  }
});

test('a mark that its stack aligns breaks at the width of the stack, as on Photon (#2930)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  await mount(page, 'aligned');
  const mark = await drawn(page, TEXT);
  expect(mark.lines).toBe(2);
  expect(mark.past, 'inside its text').toBeLessThan(1);
  expect(mark.width, 'inside the stack').toBeLessThanOrEqual(20);
});

test('the copy of a carried item breaks no word its item keeps whole (#2930)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  await mount(page, 'carried');
  const item = (await page.locator('#scene [data-eq-sort-item]').boundingBox())!;
  await page.mouse.move(item.x + 5, item.y + 5);
  await page.mouse.down();
  await page.mouse.move(item.x + 25, item.y + 25, { steps: 4 });

  const copy = page.locator('body > [aria-hidden="true"]', { hasText: 'Settings' });
  await expect(copy).toBeVisible();
  expect(await copy.locator('[class*="eq-type-"]').evaluateAll((texts) => texts.map((text) => {
    const range = document.createRange();
    range.selectNodeContents(text);
    return `${text.textContent} ${range.getClientRects().length}`;
  }))).toEqual(['OK 1', 'Settings 1']);
  await page.mouse.up();
});

test('a box of a width of its own, wider than its part of a line, starts where the part does (#2930)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  for (const [scene, start] of STILL) {
    await mount(page, scene);
    const box = await page.locator('#scene').evaluate((scene) => {
      const boxes = [...scene.querySelectorAll('*')].map((element) => element.getBoundingClientRect());
      const box = boxes.findLast(({ width, height }) => width === 200 && height === 20)!;
      return box.left - scene.getBoundingClientRect().left;
    });
    expect(box, scene).toBe(start);
  }
});

test('a text in markup of the app\'s own is drawn as its words ask (#2930)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  const drawn = await mounted(page, async () => {
    const { StatelessComponent, Text } = (await import('@equantic/runtime')) as Record<string, any>;
    const markups = {
      line: '<div style="display: flex; gap: 8px"><div></div><div></div></div>',
      table: '<table><tbody><tr><td></td><td></td></tr></tbody></table>',
      narrow: '<div style="width: min-content"><div></div><div></div></div>',
    };
    return Object.entries(markups).map(([name, markup]) => {
      const host = document.createElement('div');
      host.className = 'eq-scene';
      host.style.cssText = 'position: absolute; left: 20px; top: 20px; width: 342px';
      host.innerHTML = markup;
      document.body.appendChild(host);
      const cells = [...host.querySelectorAll('td, div:empty')];
      ['Settings', 'the words of a sentence that is longer than the line it stands in'].forEach((words, at) => {
        class Probe extends StatelessComponent {
          build() {
            return new Text(words, 'bodyM');
          }
        }
        new Probe().mount(cells[at]);
      });
      const text = host.querySelector('[class*="eq-type-"]')!;
      const lines = Math.round(text.clientHeight / parseFloat(getComputedStyle(text).lineHeight));
      host.remove();
      return `${name}: ${text.textContent} on ${lines}`;
    });
  });
  expect(drawn).toEqual(['line: Settings on 1', 'table: Settings on 1', 'narrow: Settings on 1']);
});

test('what covers the page has the whole window, whatever line opened it, and a word breaks in it (#2930)', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 800 });
  await open(page, '/');
  await hydration(page);
  for (const scene of ['pinned', 'covering'] as const) {
    await mount(page, scene);
    const word = page.locator(TEXT, { hasText: WORD });
    await word.evaluate((text) => (text.id = 'over'));
    holds(await drawn(page, '#over'), scene);
    const right = await word.evaluate((text) => text.parentElement!.getBoundingClientRect().right);
    expect(right, `${scene}: nothing passes the window`).toBeLessThanOrEqual(await page.evaluate(() => document.documentElement.clientWidth));
  }
});

test('a panel is a room of its own, whatever line its anchor stands in (#2930)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  for (const scene of ['panel', 'cornerPanel'] as const) {
    await mount(page, scene);
    const panel = await page.locator('#scene .eq-anchor-panel').evaluate((panel) => {
      const text = panel.querySelector('[class*="eq-type-"]')!;
      return { width: panel.getBoundingClientRect().width, inside: panel.scrollWidth <= panel.clientWidth, lines: text.clientHeight / parseFloat(getComputedStyle(text).lineHeight) };
    });
    expect(panel.width, `${scene}: no wider than a panel may be`).toBeLessThanOrEqual(420);
    expect(panel.inside, `${scene}: and nothing in it passes it`).toBe(true);
    expect(Math.round(panel.lines), `${scene}: the word is broken`).toBeGreaterThan(1);
  }
});
