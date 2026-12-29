import { expect, test, type Page } from '@playwright/test';
import { hydration, mounted, nextFrames, open } from '../support/pages';

/**
 * What a horizontal scroll view holds is as wide as it takes, and all of it can be scrolled to, as on Photon and in Flutter,
 * which lay it out in a room with no end (#2938). As a block it was as wide as the view, so a text in it wrapped at the
 * view's end, and one that keeps one line was cut there, with nothing to scroll to.
 *
 * jsdom lays nothing out, so this is the browser's own answer.
 */
// Firefox too: where a sideways view ends is each engine's own answer (#2938).

type Scene = 'line' | 'box' | 'column' | 'row' | 'word' | 'paragraph' | 'chips' | 'cards' | 'short' | 'stated' | 'gate' | 'nested' | 'heading'
  | 'a run of a line' | 'a run of chips' | 'a run of a box' | 'button' | 'chip' | 'switch' | 'pressable' | 'loop';

/** A view 342 wide: how far it scrolls, where what it holds ends once it is at its end, and each text in it. */
type Seen = { view: number; scrolls: number; height: number; content: number; page: number; texts: { end: number; cut: boolean; lines: number; past: number }[] };

async function show(page: Page, scene: Scene, dir = 'ltr', fillViewport = false): Promise<Seen> {
  await mounted(page, async ([scene, dir, fillViewport]) => {
    const { StatelessComponent, Text, SizeValue, Column, Row, Box, BoxStyle, ScrollView, AdaptiveNode, EdgeInsets, MergeSemantics, Pressable, LoopMotion } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const part = async (name: string) => (await import(`@equantic/runtime/${name}.js`)) as Record<string, any>;
    const [{ AnimatedBuilder }, { Button }, { Chip }, { Switch }] = await Promise.all(['animated-builder-node', 'Button', 'Chip', 'Switch'].map(part));
    const sentence = 'the words of a sentence that is longer than the line it stands in, and longer again than that';
    const word = 'Datenschutzerklärungsformularübersicht';
    const text = (words: string, maxLines = 0) => Object.assign(new Text(words, 'bodyM'), { maxLines });
    const into = (made: any, ...children: any[]) => {
      for (const child of children) made.add(child);
      return made;
    };
    const box = (style: object, child?: any) => new Box(new BoxStyle(style), child);
    const sideways = (child: any) => Object.assign(new ScrollView(child, 'horizontal'), { fillViewport });
    // Each frame of the run draws the child again, by itself: what is read is what the last one drew.
    const run = (draw: (value: number) => any) => sideways(new AnimatedBuilder(1, draw, null, 0));
    const pressed = () => {};
    const chips = () => into(new Row(8), ...['Personal data', 'Terms of the service', 'Payment methods', 'Your order history'].map(
      (words) => box({ padding: EdgeInsets.all(8) }, text(words))));
    const scenes: Record<string, () => any> = {
      line: () => sideways(text(sentence, 1)),
      box: () => sideways(box({}, text(sentence, 1))),
      column: () => sideways(into(new Column(0, 'start', 'start', false, null, null, { width: SizeValue.fill }), text(sentence, 1), text('short', 1))),
      row: () => sideways(into(new Row(), text(sentence, 1), text(sentence, 1))),
      word: () => sideways(text(word + word)),
      paragraph: () => sideways(text(sentence)),
      chips: () => sideways(chips()),
      cards: () => sideways(into(new Row(8), ...[1, 2, 3].map(() => box({ width: SizeValue.fixed(160) }, text(word))))),
      short: () => sideways(box({}, text('short'))),
      stated: () => sideways(box({ width: SizeValue.fixed(500) }, text(sentence))),
      gate: () => sideways(new AdaptiveNode(text(sentence, 1), null, text(sentence, 1))),
      heading: () => sideways(new MergeSemantics(text(sentence, 1), 2)),
      'a run of a line': () => run((value) => text(sentence + value.toFixed(1), 1)),
      'a run of chips': () => run(chips),
      'a run of a box': () => run((value) => box({}, text(`short ${value.toFixed(1)}`))),
      button: () => sideways(new Button(text('Save'), 'primary', 'medium', pressed)),
      chip: () => sideways(new Chip(text('Save'), 'filter', false, pressed)),
      switch: () => sideways(new Switch(true, pressed)),
      pressable: () => sideways(new Pressable(text('Save'), pressed)),
      loop: () => sideways(new LoopMotion(box({ width: SizeValue.fixed(80), height: SizeValue.fixed(20) }), 'fade', 0, 1, 1000)),
      nested: () => into(new Row(), sideways(into(new Row(8), ...[1, 2, 3, 4, 5, 6, 7, 8].map((chip) => box({ width: SizeValue.fixed(70) }, text(`Chip ${chip}`)))))),
    };
    class Probe extends StatelessComponent {
      build() {
        return scenes[scene as string]();
      }
    }
    document.getElementById('scene')?.remove();
    const host = document.createElement('div');
    host.id = 'scene';
    host.dir = dir;
    host.style.cssText = 'position: absolute; left: 20px; top: 20px; width: 342px; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  }, [scene, dir, fillViewport] as const);
  await nextFrames(page);
  if (scene.startsWith('a run')) await page.waitForTimeout(400);
  return page.evaluate((dir) => {
    const host = document.getElementById('scene')!;
    const view = [...host.querySelectorAll<HTMLElement>('*')].find((element) => getComputedStyle(element).overflowX === 'auto')!;
    const scrolls = view.scrollWidth - view.clientWidth;
    view.scrollLeft = dir === 'rtl' ? -scrolls : scrolls;
    const around = view.getBoundingClientRect();
    // What the view holds, inside its room: a wrapper that draws no box (a run's) may stand around it.
    const drawn = (element: Element): Element => {
      const first = element.firstElementChild!;
      return getComputedStyle(first).display === 'contents' ? drawn(first) : first;
    };
    const texts = [...view.querySelectorAll<HTMLElement>('[class*="eq-type-"]')].filter((text) => text.getClientRects().length > 0);
    return {
      view: around.width,
      scrolls,
      height: around.height,
      content: drawn(view.firstElementChild!).getBoundingClientRect().width,
      page: host.scrollWidth,
      texts: texts.map((text) => {
        const at = text.getBoundingClientRect();
        const range = document.createRange();
        range.selectNodeContents(text);
        const rects = [...range.getClientRects()];
        return {
          end: dir === 'rtl' ? around.left - at.left : at.right - around.right,
          cut: text.scrollWidth > text.clientWidth,
          lines: new Set(rects.map((rect) => Math.round(rect.bottom / 4))).size,
          past: Math.max(...rects.map((rect) => rect.right)) - at.right,
        };
      }),
    };
  }, dir);
}

test('a horizontal scroll view scrolls to the end of what it holds, on one line (#2938)', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 800 });
  await open(page, '/');
  await hydration(page);
  for (const dir of ['ltr', 'rtl'])
    for (const scene of ['line', 'box', 'column', 'row', 'word', 'paragraph', 'chips', 'gate', 'heading', 'a run of a line', 'a run of chips'] as const) {
      const seen = await show(page, scene, dir);
      const what = `${scene}, ${dir}`;
      expect(seen.view, `${what}: the view is as wide as its room`).toBe(342);
      expect(seen.scrolls, `${what}: there is more than the view shows`).toBeGreaterThan(100);
      for (const text of seen.texts) {
        expect(text.lines, `${what}: on one line`).toBe(1);
        expect(text.cut, `${what}: with no ellipsis`).toBe(false);
        expect(text.end, `${what}: the scroll reaches its end`).toBeLessThan(1);
      }
    }
});

test('and what it holds keeps the width it states, fills the view, and widens nothing around it (#2938)', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 800 });
  await open(page, '/');
  await hydration(page);

  const cards = await show(page, 'cards');
  expect(cards.scrolls, 'three cards of 160 and two gaps').toBe(3 * 160 + 2 * 8 - 342);
  for (const text of cards.texts) {
    expect(text.lines, 'a long word breaks inside its card').toBeGreaterThan(1);
    expect(text.past).toBeLessThan(1);
  }

  const stated = await show(page, 'stated');
  expect(stated.scrolls, 'a width the content states stands').toBe(500 - 342);
  expect(stated.texts[0]!.lines).toBeGreaterThan(1);

  const short = await show(page, 'short');
  expect([short.scrolls, short.content], 'content narrower than the view fills it').toEqual([0, 342]);

  const again = await show(page, 'a run of a box');
  expect([again.scrolls, again.content], 'and so does content a run draws again').toEqual([0, 342]);

  const nested = await show(page, 'nested');
  expect([nested.page, nested.view], 'the row is no wider for what the view holds').toEqual([342, 342]);
  expect(nested.scrolls, 'eight chips of 70 and seven gaps').toBe(8 * 70 + 7 * 8 - 342);
});

test('and a control in it is as wide as its own content, unless the view is filled (#2938)', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 800 });
  await open(page, '/');
  await hydration(page);

  for (const scene of ['button', 'chip', 'switch', 'pressable', 'loop'] as const) {
    expect((await show(page, scene)).content, scene).toBeLessThan(120);
    expect((await show(page, scene, 'ltr', true)).content, `${scene}, in a view it fills`).toBe(342);
  }
});

test('and a list that scrolls down in one that fills the view does so in the view\'s height (#2938)', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 800 });
  await open(page, '/');
  await hydration(page);
  // A header over a list, and two lists side by side, as the columns of a board.
  const lists = await mounted(page, async () => {
    const { StatelessComponent, SizeValue, Column, Row, Box, BoxStyle, ScrollView, Flexible } = (await import('@equantic/runtime')) as Record<string, any>;
    const box = (width: number, height: number) => new Box(new BoxStyle({ width: SizeValue.fixed(width), height: SizeValue.fixed(height) }));
    const list = () => {
      const rows = new Column();
      for (let row = 0; row < 30; row++) rows.add(box(200, 40));
      return new ScrollView(rows, 'vertical');
    };
    const under = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fixed(500) });
    under.add(box(500, 40));
    under.add(new Flexible(list()));
    const board = new Row(8, 'start', 'stretch');
    for (let column = 0; column < 2; column++) board.add(new Box(new BoxStyle({ width: SizeValue.fixed(300) }), list()));
    const seen: Record<string, number[][]> = {};
    for (const [name, content] of [['under a header', under], ['side by side', board]] as const) {
      class Probe extends StatelessComponent {
        build() {
          return Object.assign(new ScrollView(content, 'horizontal', { height: SizeValue.fixed(200) }), { fillViewport: true });
        }
      }
      const host = document.createElement('div');
      host.style.cssText = 'position: absolute; left: 20px; top: 20px; width: 342px;';
      document.body.appendChild(host);
      new Probe().mount(host);
      seen[name] = [...host.querySelectorAll('*')].filter((element) => getComputedStyle(element).overflowY === 'auto')
        .map((view) => [view.clientHeight, view.scrollHeight - view.clientHeight]);
      host.remove();
    }
    return seen;
  });
  expect(lists).toEqual({ 'under a header': [[160, 1040]], 'side by side': [[200, 1000], [200, 1000]] });
});

test('and all of it can be scrolled to where it fills the view too (#2938)', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 800 });
  await open(page, '/');
  await hydration(page);

  for (const scene of ['line', 'heading', 'a run of a line', 'chips'] as const) {
    const seen = await show(page, scene, 'ltr', true);
    expect(seen.scrolls, scene).toBeGreaterThan(100);
    for (const text of seen.texts) expect([text.lines, text.cut, text.end < 1], scene).toEqual([1, false, true]);
  }
});

test('and a picture that fills it is as wide as the view, and shares take the width of what they hold (#2938)', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 800 });
  await open(page, '/');
  await hydration(page);
  // Narrower than the 300 pixels a browser gives a picture or a frame that states no width.
  const seen = await mounted(page, async () => {
    const { StatelessComponent, Text, SizeValue, Column, Row, Box, BoxStyle, ScrollView, Flexible, Drawing, WebContent, Image, ImageSource } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const part = async (name: string) => (await import(`@equantic/runtime/${name}.js`)) as Record<string, any>;
    const [{ Canvas }, { WebFrame }] = await Promise.all(['canvas-node', 'web-frame-node'].map(part));
    const into = (made: any, ...children: any[]) => {
      for (const child of children) made.add(child);
      return made;
    };
    const canvas = () => new Canvas(() => {}, undefined, SizeValue.fixed(40));
    const shares = (...words: string[]) => into(new Row(), ...words.map((each) => new Flexible(line(each))));
    const long = 'words that take more than the view has';
    // Wider than the view in its file, 960 pixels, which is what it would give a room that asked it.
    const photo = (zoom = 1) => new Image(new ImageSource('/images/workshop.jpg', 960, 717), SizeValue.fill, undefined, 'cover', '', null, undefined, null, zoom);
    const line = (words: string) => Object.assign(new Text(words, 'bodyM'), { maxLines: 1 });
    const scenes: Record<string, () => any> = {
      canvas,
      drawing: () => new Drawing({ minX: 0, minY: 0, width: 24, height: 12, shapes: [] }, SizeValue.fill),
      image: () => photo(),
      'zoomed image': () => photo(1.5),
      frame: () => new WebFrame(WebContent.document('<p>a</p>'), 'A frame', 1, undefined, null, null, null, 40),
      'shares that fit': () => shares('one', 'two'),
      'shares that do not': () => shares(long, 'two'),
      long: () => line(long),
      two: () => line('two'),
    };
    const seen: Record<string, number[]> = {};
    for (const [name, content] of Object.entries(scenes))
      for (const fillViewport of [false, true]) {
        class Probe extends StatelessComponent {
          build() {
            return Object.assign(new ScrollView(content(), 'horizontal'), { fillViewport });
          }
        }
        const host = document.createElement('div');
        host.style.cssText = 'position: absolute; left: 20px; top: 20px; width: 200px;';
        document.body.appendChild(host);
        new Probe().mount(host);
        const view = [...host.querySelectorAll<HTMLElement>('*')].find((element) => getComputedStyle(element).overflowX === 'auto')!;
        await Promise.all([...host.querySelectorAll('img')].map((image) => image.decode()));
        const held = view.querySelector('svg, iframe, span:has(> img), img') ?? view.firstElementChild!.firstElementChild!;
        const words = document.createRange();
        words.selectNodeContents(held);
        const { width, height } = held.getBoundingClientRect();
        seen[`${name}${fillViewport ? ', filled' : ''}`] = [view.scrollWidth - view.clientWidth, width, words.getBoundingClientRect().width, height];
        host.remove();
      }
    return seen;
  });

  for (const scene of ['canvas', 'drawing', 'frame', 'image', 'zoomed image', 'shares that fit'])
    for (const name of [scene, `${scene}, filled`]) expect(seen[name]!.slice(0, 2), name).toEqual([0, 200]);
  // What says how wide an image is takes the file's own shape from it too, so its height is the one its source states.
  for (const name of ['image', 'image, filled', 'zoomed image', 'zoomed image, filled']) expect(seen[name]![3]!, name).toBeCloseTo((200 * 717) / 960, 0);
  // The row is as wide as the two take on one line, as on Photon, and each has its share of that.
  const both = seen['long']![2]! + seen['two']![2]!;
  expect(both).toBeGreaterThan(250);
  for (const name of ['shares that do not', 'shares that do not, filled']) {
    expect(Math.abs(seen[name]![1]! - both), name).toBeLessThan(2);
    expect(Math.abs(seen[name]![0]! + 200 - both), name).toBeLessThan(2);
  }
});

test('and a picture is seen in every container there: as wide as the view in what fills it, and in what hugs no less (#2938)', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 800 });
  await open(page, '/');
  await hydration(page);
  const seen = await mounted(page, async () => {
    const { StatelessComponent, SizeValue, Column, Row, Box, BoxStyle, ScrollView, Flexible, AdaptiveNode, EdgeInsets, MergeSemantics, Pressable, LoopMotion,
      Grid, GridTrack, Hoverable, InView, Stack, Positioned, Anchored, Text, Control } = (await import('@equantic/runtime')) as Record<string, any>;
    const part = async (name: string) => (await import(`@equantic/runtime/${name}.js`)) as Record<string, any>;
    const [{ Canvas }, { AnimatedBuilder }] = await Promise.all(['canvas-node', 'animated-builder-node'].map(part));
    const canvas = () => new Canvas(() => {}, undefined, SizeValue.fixed(40));
    const box = (style: object = {}) => new Box(new BoxStyle(style), canvas());
    const placed = (align: string) => Object.assign(box(), { alignSelf: align });
    const into = (made: any, ...children: any[]) => {
      for (const child of children) made.add(child);
      return made;
    };
    const column = (cross: string, child: any) => into(new Column(0, 'start', cross, false, null, null, { width: SizeValue.fill }), child);
    const stack = (...layers: any[]) => into(new Stack('topStart', { width: SizeValue.fill, height: SizeValue.fixed(60) }), ...layers);
    const nothing = () => {};
    const card = () => new Pressable(box(), nothing);
    const grid = (tracks: any[], ...cells: any[]) => into(new Grid(tracks, 0, null, { width: SizeValue.fill }), ...cells);
    // An adaptive child stands behind two elements that draw no box, and a watched control of several nodes in one behind four.
    const arm = (child: () => any) => new AdaptiveNode(child(), null, child());
    const deep = (child: () => any) => arm(() => new InView(new Control(child()), nothing));
    const containers: Record<string, Record<string, () => any>> = {
      fills: {
        'a box': () => box(),
        'a box that fills': () => box({ width: SizeValue.fill }),
        'a box with padding': () => new Box(new BoxStyle({ padding: EdgeInsets.all(0) }), box()),
        'a column': () => column('stretch', canvas()),
        'a box in a column': () => column('stretch', box()),
        'a column that starts': () => column('start', canvas()),
        'a row': () => into(new Row(), canvas()),
        'the share of a row': () => into(new Row(), new Flexible(canvas())),
        'a stack': () => stack(canvas()),
        'a layer with both edges': () => stack(new Positioned(canvas(), 0, 0, null, 0)),
        'a pressable': () => new Pressable(canvas(), nothing),
        'a pressable in a column': () => column('stretch', new Pressable(canvas(), nothing)),
        'a control around a card, in a column that stretches': () => column('stretch', card()),
        'one watched for there': () => column('stretch', new InView(card(), nothing)),
        'one that opens a panel': () => column('stretch', new Anchored(card(), new Text('Panel', 'bodyM'))),
        'one around another control': () => column('stretch', new Pressable(new Pressable(canvas(), nothing), nothing)),
        'one in the share of a row': () => into(new Row(), new Flexible(card())),
        'one in a grid column that shares': () => grid([GridTrack.flex(1)], card()),
        'a hoverable': () => new Hoverable(canvas(), nothing),
        'a heading': () => new MergeSemantics(canvas(), 2),
        'a loop': () => new LoopMotion(canvas(), 'fade', 0, 1, 1000),
        'a place watched for': () => new InView(canvas(), nothing),
        'an arm': () => new AdaptiveNode(canvas(), null, canvas()),
        'a run': () => new AnimatedBuilder(1, canvas, null, 0),
        'a grid column that shares': () => grid([GridTrack.flex(1)], canvas()),
        'a card in an arm': () => arm(box),
        'a card in an arm, in a column': () => column('stretch', arm(box)),
        'a card in an arm, in the share of a row': () => into(new Row(), new Flexible(arm(box))),
        'a card in a watched control of several nodes': () => new InView(new Control(box()), nothing),
        'a card behind four elements that draw no box': () => deep(box),
        'a control behind four, in a column that stretches': () => column('stretch', deep(card)),
        'a control behind four, in the share of a row': () => into(new Row(), new Flexible(deep(card))),
        'a box in a column that is stretched there': () => column('center', placed('stretch')),
        'a card in an arm that is stretched there': () => column('center', arm(() => placed('stretch'))),
      },
      hugs: {
        'cards of a row': () => into(new Row(8), box({ padding: EdgeInsets.all(8) }), box({ padding: EdgeInsets.all(8) })),
        'a box in a column that starts': () => column('start', box()),
        'a box in a column that centres': () => column('center', box()),
        'a box in a column that ends': () => column('end', box()),
        'a column in one that starts': () => column('start', into(new Column(), canvas())),
        'a control in a row': () => into(new Row(), card()),
        'a control in a box': () => new Box(new BoxStyle({}), card()),
        'a control in a column that starts': () => column('start', card()),
        'a card behind four elements that draw no box, in a row': () => into(new Row(), deep(box)),
        'a card behind four, in a column that starts': () => column('start', deep(box)),
        'a control behind four, in a box': () => new Box(new BoxStyle({}), deep(card)),
        'a card in an arm, at the start of a column that stretches': () => column('stretch', arm(() => placed('start'))),
        'a card in an arm, in the middle of one': () => column('stretch', arm(() => placed('center'))),
        'a card in an arm, at the end of one': () => column('stretch', arm(() => placed('end'))),
        'a control in a share of no weight': () => into(new Row(), new Flexible(card(), 0)),
        'a control over a column as tall as a box lets it be': () =>
          new Box(new BoxStyle({ maxHeight: SizeValue.fixed(100) }),
            new Pressable(into(new Column(0, 'start', 'stretch', false, null, null, { height: SizeValue.fill }), new Pressable(canvas(), nothing)), nothing)),
        'a card in such a column': () =>
          new Box(new BoxStyle({ maxHeight: SizeValue.fixed(100) }),
            new Pressable(into(new Column(0, 'start', 'stretch', false, null, null, { height: SizeValue.fill }), box()), nothing)),
        'a layer that hugs': () => stack(box()),
        'a layer at one edge': () => stack(new Positioned(box(), 0, null, null, 0)),
        'a grid column as wide as what it holds': () => into(new Grid([GridTrack.auto]), canvas()),
        'a card in a grid': () => grid([GridTrack.auto, GridTrack.flex(1)], box(), new Text('Beside it', 'bodyM')),
        'a card a row stretches': () => into(new Row(), Object.assign(box({ padding: EdgeInsets.all(8) }), { alignSelf: 'stretch' })),
        'an item of a row that takes no share': () => into(new Row(), new Flexible(box(), 0)),
        'one that shrinks twice as much': () => into(new Row(), new Flexible(new Box(new BoxStyle({ padding: EdgeInsets.all(8) }), box()), 0, 0, 2)),
        'a view down in a row': () => into(new Row(), new ScrollView(canvas(), 'vertical')),
        'a view across in a card': () => into(new Row(), new Box(new BoxStyle({ padding: EdgeInsets.all(8) }), new ScrollView(canvas(), 'horizontal'))),
        'a grid column beside a label': () => grid([GridTrack.auto, GridTrack.flex(1)], new Text('Beside it', 'bodyM'), canvas()),
        'a cell over a column as wide as what it holds and one that shares': () => grid([GridTrack.auto, GridTrack.flex(1)], Object.assign(canvas(), { gridSpan: 2 })),
        'a place watched for, over the two': () => grid([GridTrack.auto, GridTrack.flex(1)], Object.assign(new InView(canvas(), nothing), { gridSpan: 2 })),
        'a heading around a box that says the most it may be': () => new MergeSemantics(box({ maxWidth: 160 }), 2),
        'an open panel': () => new Anchored(new Text('Open', 'bodyM'), canvas(), 'bottomStart', null, 4, true),
        'what opens a panel, watched for': () => stack(new InView(new Anchored(canvas(), new Text('Panel', 'bodyM')), nothing)),
        'a stack at the end of a column that stretches': () => column('stretch', Object.assign(into(new Stack(), canvas()), { alignSelf: 'end' })),
        'a run over the two': () => grid([GridTrack.auto, GridTrack.flex(1)], Object.assign(new AnimatedBuilder(1, canvas, null, 0), { gridSpan: 2 })),
      },
      control: { 'a control around a card': card, 'a control around an adaptive child': () => new Pressable(arm(canvas), nothing) },
      shares: {
        'two grid columns': () => grid([GridTrack.flex(1), GridTrack.flex(1)], canvas(), new Pressable(canvas(), nothing)),
        'columns as many as fit': () => grid([GridTrack.autoFill(80)], canvas(), canvas()),
        'a fixed grid column and one that shares': () => grid([GridTrack.fixed(100), GridTrack.flex(1)], canvas(), canvas()),
        'two shares of a row': () => into(new Row(), new Flexible(canvas()), new Flexible(box())),
        'two controls around a card, in shares': () => into(new Row(), new Flexible(card()), new Flexible(card())),
        'two in grid columns': () => grid([GridTrack.flex(1), GridTrack.flex(1)], card(), card()),
        'two shares watched for': () => into(new Row(), new InView(new Flexible(canvas()), nothing), new InView(new Flexible(canvas()), nothing)),
      },
    };
    const seen: Record<string, Record<string, number[]>> = {};
    for (const [kind, scenes] of Object.entries(containers))
      for (const [name, content] of Object.entries(scenes))
        for (const fillViewport of [false, true]) {
          class Probe extends StatelessComponent {
            build() {
              return Object.assign(new ScrollView(content(), 'horizontal'), { fillViewport });
            }
          }
          const host = document.createElement('div');
          host.style.cssText = 'position: absolute; left: 20px; top: 20px; width: 200px;';
          document.body.appendChild(host);
          new Probe().mount(host);
          const view = [...host.querySelectorAll<HTMLElement>('*')].find((element) => getComputedStyle(element).overflowX === 'auto')!;
          const read = (as: string) => {
            // An arm the page does not show has no width to read, and any other picture has to have one.
            const shown = [...view.querySelectorAll('svg')].filter((picture) => picture.checkVisibility()).map((picture) => picture.getBoundingClientRect());
            const left = view.getBoundingClientRect().left;
            const past = Math.max(...shown.map((picture) => picture.right - left)) - view.scrollWidth;
            (seen[kind] ??= {})[`${name}${fillViewport ? ', filled' : ''}${as}`] = [kind === 'hugs' ? past : view.scrollWidth - view.clientWidth, ...shown.map((picture) => picture.width)];
          };
          read('');
          // A page as the server writes it says by a gate's class, and not by the declaration, that an arm's element draws no box.
          const boxless = [...view.querySelectorAll<HTMLElement>('div')].filter((element) => getComputedStyle(element).display === 'contents');
          for (const element of boxless) {
            element.className = 'eq-vc-served';
            element.style.display = 'contents';
          }
          if (boxless.length > 0) read(', behind gates');
          host.remove();
        }
    return seen;
  });

  for (const [name, of] of Object.entries(seen['fills']!)) expect(of, name).toEqual([0, 200]);
  // A view that fills its viewport stretches a control over it, and one that does not leaves it as wide as what it holds.
  for (const [name, of] of Object.entries(seen['control']!)) expect(of, name).toEqual(name.includes(', filled') ? [0, 200] : [100, 300]);
  for (const [name, [scrolls, ...widths]] of Object.entries(seen['shares']!)) {
    expect(scrolls, name).toBe(0);
    expect(widths.length, name).toBeGreaterThan(0);
    for (const width of widths) expect(width, name).toBe(100);
  }
  // What takes its width from a picture has none to give it, so the picture keeps the browser's own, is seen, and the view
  // scrolls to its end.
  for (const [name, [past, ...widths]] of Object.entries(seen['hugs']!)) {
    expect(past, name).toBeLessThanOrEqual(1);
    expect(widths.length, name).toBeGreaterThan(0);
    for (const width of widths) expect(width, name).toBeGreaterThanOrEqual(150);
  }
});

test('and a box that fills a filled view and states its least width is the wider of the two, whatever draws it (#2938)', async ({ page }) => {
  await page.setViewportSize({ width: 600, height: 800 });
  await open(page, '/');
  await hydration(page);
  const { seen, start } = await mounted(page, async () => {
    const { StatelessComponent, SizeValue, Column, Row, Box, BoxStyle, ScrollView, AdaptiveNode, EdgeInsets, MergeSemantics, Pressable, Hoverable, InView, Text, Flexible } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const part = async (name: string) => (await import(`@equantic/runtime/${name}.js`)) as Record<string, any>;
    const [{ AnimatedBuilder }, { Measured }] = await Promise.all(['animated-builder-node', 'measured-node'].map(part));
    const nothing = () => {};
    const words = () => new Text(Array.from({ length: 60 }, () => 'words').join(' '), 'bodyM');
    const least = () => new Box(new BoxStyle({ width: SizeValue.fill, minWidth: 300 }), words());
    const into = (made: any, child: any) => {
      made.add(child);
      return made;
    };
    const inside = (child: any) => new Box(new BoxStyle({ width: SizeValue.fill }), Object.assign(new ScrollView(child, 'horizontal'), { fillViewport: true }));
    class Drawn extends StatelessComponent {
      constructor(readonly draw: () => any) {
        super();
      }
      build() {
        return this.draw();
      }
    }
    const scenes: Record<string, () => any> = {
      'the view': least,
      'a component': () => new Drawn(least),
      'a place watched for': () => new InView(least(), nothing),
      'an arm': () => new AdaptiveNode(least(), null, least()),
      'an arm a component draws': () => new Drawn(() => new AdaptiveNode(new Drawn(least), null, new Drawn(least))),
      'a heading': () => new MergeSemantics(least(), 2),
      'a child whose size is reported': () => new Measured(least(), nothing),
      'a hoverable': () => new Hoverable(least(), nothing),
      'a pressable': () => new Pressable(least(), nothing),
      'a run': () => new AnimatedBuilder(1, least, null, 0),
      'a column that fills': () => into(new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill }), least()),
      'a share of a row that fills': () => into(new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill }), new Flexible(least())),
      'a view that scrolls down': () => new ScrollView(least(), 'vertical'),
      'a filled view in a box': () => inside(new Drawn(least)),
      'hugged: a row in a filled view in a box': () => inside(into(new Row(), least())),
      'hugged: a row': () => into(new Row(), least()),
      'hugged: a column': () => into(new Column(), least()),
      'hugged: a box, under a component': () => new Box(new BoxStyle({ padding: EdgeInsets.all(8) }), new Drawn(least)),
      'hugged: a card of a row': () => into(new Row(), new Box(new BoxStyle({ padding: EdgeInsets.all(8) }), least())),
    };
    const seen: Record<string, number[]> = {};
    for (const [name, scene] of Object.entries(scenes))
      for (const fillViewport of [true, false])
        for (const width of [400, 200]) {
          const host = document.createElement('div');
          host.style.cssText = `position: absolute; left: 20px; top: 20px; width: ${width}px; height: 700px;`;
          document.body.appendChild(host);
          new Drawn(() => Object.assign(new ScrollView(scene(), 'horizontal'), { fillViewport })).mount(host);
          const view = [...host.querySelectorAll<HTMLElement>('*')].find((element) => getComputedStyle(element).overflowX === 'auto')!;
          const box = [...view.querySelectorAll<HTMLElement>('.eq-box')].find((element) => getComputedStyle(element).minWidth === '300px')!;
          const text = [...view.querySelectorAll<HTMLElement>('[class*="eq-type-"]')].find((element) => element.checkVisibility())!;
          const lines = Math.round(text.getBoundingClientRect().height / parseFloat(getComputedStyle(text).lineHeight));
          seen[`${name}, ${width}${fillViewport ? '' : ', not filled'}`] = [Math.round(box.getBoundingClientRect().width), lines, view.scrollWidth - view.clientWidth];
          host.remove();
        }
    // What stands after such a box in a row is after all it holds, as the row takes its width from it.
    const host = document.createElement('div');
    host.style.cssText = 'position: absolute; left: 20px; top: 20px; width: 400px;';
    document.body.appendChild(host);
    const item = () => new Box(new BoxStyle({ width: SizeValue.fixed(900), height: SizeValue.fixed(20) }));
    const row = () => into(into(new Row(), new Drawn(() => new Box(new BoxStyle({ width: SizeValue.fill, minWidth: 300 }), item()))), new Text('after', 'bodyM'));
    new Drawn(() => Object.assign(new ScrollView(row(), 'horizontal'), { fillViewport: true })).mount(host);
    const after = host.querySelector('[class*="eq-type-"]')!.getBoundingClientRect();
    const start = Math.round(after.left - host.getBoundingClientRect().left);
    host.remove();
    return { seen, start };
  });

  expect(start, 'the text of a row starts where the content before it ends').toBe(900);
  for (const [name, [wide, lines, scrolls]] of Object.entries(seen)) {
    const room = name.includes(', 400') ? 400 : 200;
    if ((name.includes('not filled') && !name.startsWith('a filled view')) || name.startsWith('hugged')) {
      // As wide as it takes on one line, in a view that does not fill its viewport and in what takes its width from the box.
      expect(lines, name).toBe(1);
      expect(wide, name).toBeGreaterThan(2000);
    } else {
      expect([wide, scrolls], name).toEqual([Math.max(room, 300), Math.max(room, 300) - room]);
      expect(lines, name).toBeGreaterThan(3);
    }
  }
});

test('a control around a canvas, a frame or a grid is as wide as its place, and as tall as the line that stretches it (#2938)', async ({ page }) => {
  await page.setViewportSize({ width: 600, height: 800 });
  await open(page, '/');
  await hydration(page);
  const seen = await mounted(page, async () => {
    const { StatelessComponent, SizeValue, WebContent, Row, Box, BoxStyle, Pressable, Link, Grid, GridTrack, MergeSemantics, Hoverable, Text } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const part = async (name: string) => (await import(`@equantic/runtime/${name}.js`)) as Record<string, any>;
    const [{ Canvas }, { WebFrame }] = await Promise.all(['canvas-node', 'web-frame-node'].map(part));
    const nothing = () => {};
    const grid = () => {
      const made = new Grid([GridTrack.flex(1)], 0, null, { width: SizeValue.fill, height: SizeValue.fill });
      made.add(new Text('a', 'bodyM'));
      return made;
    };
    const scenes: Record<string, () => any> = {
      'a pressable, a canvas': () => new Pressable(new Canvas(nothing), nothing),
      'a pressable, a frame': () => new Pressable(new WebFrame(WebContent.document('<p>a</p>'), 'A frame'), nothing),
      'a pressable, a grid': () => new Pressable(grid(), nothing),
      'a link, a canvas': () => new Link('/x', new Canvas(nothing)),
      'a heading, a canvas': () => new MergeSemantics(new Canvas(nothing), 2),
      'a hoverable, a canvas': () => new Hoverable(new Canvas(nothing), nothing),
    };
    const seen: Record<string, number[]> = {};
    for (const [name, control] of Object.entries(scenes)) {
      class Probe extends StatelessComponent {
        build() {
          const row = new Row(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
          row.add(new Box(new BoxStyle({ width: SizeValue.fixed(50), height: SizeValue.fixed(200) })));
          row.add(control());
          return row;
        }
      }
      const host = document.createElement('div');
      host.style.cssText = 'position: absolute; left: 20px; top: 20px; width: 400px;';
      document.body.appendChild(host);
      new Probe().mount(host);
      const { width, height } = host.firstElementChild!.children[1]!.getBoundingClientRect();
      seen[name] = [width, height];
      host.remove();
    }
    return seen;
  });

  // The place is what the box beside it leaves, and the line is as tall as that box.
  for (const [name, size] of Object.entries(seen)) expect(size, name).toEqual([350, 200]);
});
