import { test, expect, type Page } from '@playwright/test';
import { hydration } from '../support/pages';

// Firefox too: which element a press reaches under `pointer-events: none`, and what a selection does past the end of its words, is each engine's own.

/**
 * What draws is under the pointer where it is drawn, and what draws nothing is not (#2865, #2871). Only a browser says
 * which element a press reaches: a layer over a button lets a press beside its words through and keeps the one on them, and
 * a control's own words are the control's. The tree is mounted by the runtime the page is served with, in the dashboard's page.
 */
type Layer =
  | 'a row at the top' | 'a column on four edges' | 'a bare row' | 'a bare column' | 'a picture' | 'an icon' | 'a paragraph with a link' | 'a row with a link'
  | 'a button' | 'a disabled button in a card' | 'a canvas in a button' | 'a layer the page is used through'
  | 'a word past the edge of its button' | 'a word over a button in a card' | 'the same card in a layer the page is used through'
  | 'a modal overlay' | 'a header painted once scrolled'
  | 'a painted box' | 'a field' | 'a canvas that listens' | 'an opaque listener' | 'a scroll view' | 'an empty box';

/** A button of 400 by 400 that a file can be dropped on, or a listener or a list of that size, and the layer over it. */
async function mount(page: Page, layer: Layer, listening = false, turning = false): Promise<void> {
  await page.goto('/');
  await hydration(page);
  await page.evaluate(async ([on, heard, turns]) => {
    const parts = ['@equantic/runtime', ...['canvas-node', 'listener-node', 'overlay-nodes'].map((name) => `@equantic/runtime/${name}.js`)];
    const v = Object.assign({}, ...(await Promise.all(parts.map((part) => import(part))))) as Record<string, any>;
    const pressed: string[] = ((window as any).pressed = []);
    const press = (child: unknown, name: string, disabled = false) => Object.assign(new v.Pressable(child, () => void pressed.push(name)), { disabled });
    const filled = (width: number, height: number, child?: unknown) =>
      new v.Box(new v.BoxStyle({ width, height, background: v.getPhotonTheme().surface }), child);
    const words = () => new v.Text('Closed');
    const row = () => new v.Row(0, { width: v.SizeValue.fill }).with(words());
    const column = () => new v.Column(0, 'start', 'start', false, null, null, { width: v.SizeValue.fill }).with(words());
    const stack = (...layers: unknown[]) => {
      const all = new v.Stack();
      for (const layer of layers) all.add(layer);
      return all;
    };
    const card = () => press(stack(filled(200, 100), press(filled(100, 48), 'inner'), new v.Positioned(words(), 0, null, null, 0)), 'card');
    const layers: Record<string, () => unknown> = {
      'a row at the top': () => new v.Positioned(row(), 0, 0, null, 0),
      'a column on four edges': () => new v.Positioned(column(), 0, 0, 0, 0),
      'a bare row': row,
      'a bare column': column,
      'a picture': () => new v.Row(0, { width: v.SizeValue.fill }).with(new v.Canvas(() => undefined, 50, 24)),
      'an icon': () => new v.Row(0, { width: v.SizeValue.fill }).with(new v.Icon(v.IconGlyph.fromIcons('check'), 24)),
      'a paragraph with a link': () => new v.Positioned(new v.Link('#there', words()), 0, null, null, 0),
      'a row with a link': () => new v.Row(0, { width: v.SizeValue.fill }).with(new v.Link('#there', words())),
      'a button': () => new v.Positioned(press(new v.Row(0, {}).with(words()), 'front'), 0, null, null, 0),
      'a disabled button in a card': () =>
        new v.Positioned(press(filled(200, 100, press(new v.Row(0, {}).with(words()), 'inner', true)), 'card'), 0, null, null, 0),
      'a canvas in a button': () => new v.Positioned(press(new v.Row(0, {}).with(new v.Canvas(() => undefined, 50, 24)), 'front'), 0, null, null, 0),
      'a layer the page is used through': () => new v.Overlay(stack(new v.Positioned(words(), 80, null, null, 300)), false),
      'a word past the edge of its button': () =>
        new v.Positioned(press(stack(filled(100, 48), new v.Positioned(words(), 48, null, null, 0)), 'front'), 0, null, null, 0),
      'a word over a button in a card': () => new v.Positioned(card(), 0, null, null, 0),
      'the same card in a layer the page is used through': () => new v.Overlay(stack(new v.Positioned(card(), 80, null, null, 300)), false),
      'a modal overlay': () => new v.Overlay(stack(new v.Positioned(filled(100, 48), 80, null, null, 300))),
      'a header painted once scrolled': () =>
        new v.Pinned(row(), 80, { float: true, scrolledStyle: new v.StyleDiff({ background: v.getPhotonTheme().surface }) }),
      'a painted box': () => new v.Positioned(filled(100, 48), 0, null, null, 0),
      'a field': () => new v.Positioned(new v.Box(new v.BoxStyle({ width: 100 }), new v.TextEntry('')), 0, null, null, 0),
      'a canvas that listens': () => new v.Positioned(new v.Canvas(() => undefined, 100, 48, { onPointerDown: () => void pressed.push('canvas') }), 0, null, null, 0),
      'an opaque listener': () => new v.Positioned(
        new v.Listener(new v.Box(new v.BoxStyle({ width: 100, height: 48 })), { behavior: 'opaque', onPointerDown: () => void pressed.push('listener') }), 0, null, null, 0),
      'a scroll view': () => new v.Positioned(new v.ScrollView(filled(100, 400), 'vertical', { height: 48 }), 0, null, null, 0),
      'an empty box': () => new v.Box(new v.BoxStyle({ width: v.SizeValue.fill, height: v.SizeValue.fill })),
    };
    class Page extends v.StatefulComponent {
      build() {
        const all = new v.Stack('topStart', { width: 400, height: 400 });
        all.add(turns ? new v.ScrollView(filled(400, 2000), 'vertical', { height: 400 }) : heard
          ? new v.Listener(filled(400, 400), { onPointerDown: () => void pressed.push('behind') })
          : new v.DropTarget(press(filled(400, 400), 'behind'), (files: { name: string }[]) => void pressed.push(`${files[0].name} dropped`)));
        all.add(layers[on as string]());
        return all;
      }
    }
    const host = document.createElement('div');
    host.id = 'probe';
    host.style.cssText = 'position: fixed; left: 300px; top: 80px; width: 400px; height: 400px; z-index: 1200; background: white;';
    document.body.appendChild(host);
    new Page().mount(host);
  }, [layer, listening, turning] as const);
}

/** What a click at a point of the probe pressed. */
async function click(page: Page, x: number, y: number): Promise<string[]> {
  await page.evaluate(() => ((window as any).pressed.length = 0));
  await page.mouse.click(300 + x, 80 + y);
  return page.evaluate(() => [...((window as any).pressed as string[])]);
}

for (const layer of ['a row at the top', 'a column on four edges', 'a bare row', 'a bare column', 'a picture', 'an icon'] as Layer[])
  test(`${layer} keeps the press on what it draws, and lets the one beside it through`, async ({ page }) => {
    await mount(page, layer);

    expect(await click(page, 200, 12), 'beside what it draws').toEqual(['behind']);
    expect(await click(page, 200, 300), 'under it').toEqual(['behind']);
    expect(await click(page, 12, 12), 'on what it draws').toEqual([]);
  });

for (const layer of ['a bare row', 'a picture', 'an icon'] as Layer[])
  test(`a listener behind ${layer} hears the pointer beside what it draws, and not on it`, async ({ page }) => {
    await mount(page, layer, true);

    expect(await click(page, 200, 12), 'beside what it draws').toEqual(['behind']);
    expect(await click(page, 12, 12), 'on what it draws').toEqual([]);
  });

for (const [layer, heard] of [['a painted box', []], ['a field', []], ['a canvas that listens', ['canvas']], ['an opaque listener', ['listener']]] as [Layer, string[]][])
  test(`${layer} in a layer takes the press`, async ({ page }) => {
    await mount(page, layer);

    expect(await click(page, 12, 12)).toEqual(heard);
    expect(await click(page, 200, 300), 'and the press beside it goes through').toEqual(['behind']);
  });

test('a list under the empty part of a column turns with the wheel', async ({ page }) => {
  await mount(page, 'a column on four edges', false, true);

  await page.mouse.move(500, 300);
  await page.mouse.wheel(0, 120);
  await expect.poll(() => page.evaluate(() => [...document.querySelectorAll('#probe *')].some((element) => element.scrollTop > 0))).toBe(true);
});

test('a scroll view in a layer turns with the wheel, and keeps the press', async ({ page }) => {
  await mount(page, 'a scroll view');

  await page.mouse.move(312, 92);
  await page.mouse.wheel(0, 120);
  await expect.poll(() => page.evaluate(() => [...document.querySelectorAll('#probe *')].some((element) => element.scrollTop > 0))).toBe(true);
  expect(await click(page, 12, 12)).toEqual([]);
});

/** Lets a file go at a point of the probe. A page may not start a drag of files: the events go where the browser would send them, to the element in front. */
async function drop(page: Page, x: number, y: number): Promise<string[]> {
  return page.evaluate(([left, top]) => {
    const pressed = (window as any).pressed as string[];
    pressed.length = 0;
    const at = document.elementFromPoint(left, top)!;
    const dataTransfer = new DataTransfer();
    dataTransfer.items.add(new File(['x'], 'plan'));
    for (const type of ['dragenter', 'dragover', 'drop'])
      at.dispatchEvent(new DragEvent(type, { bubbles: true, cancelable: true, clientX: left, clientY: top, dataTransfer }));
    return [...pressed];
  }, [300 + x, 80 + y]);
}

test('a file let go beside what a layer draws lands on the target under it, and on what it draws does not', async ({ page }) => {
  await mount(page, 'an empty box');
  expect(await drop(page, 200, 200)).toEqual(['plan dropped']);

  await mount(page, 'a bare row');
  expect(await drop(page, 200, 12), 'beside the words').toEqual(['plan dropped']);
  expect(await drop(page, 12, 12), 'on the words').toEqual([]);
});

test('the words of a link over a button follow the link', async ({ page }) => {
  await mount(page, 'a paragraph with a link');

  expect(await click(page, 12, 12)).toEqual([]);
  expect(new URL(page.url()).hash).toBe('#there');
});

test('a link the browser dragged out of a layer leaves the next press beside it alone', async ({ page }) => {
  await mount(page, 'a row with a link');

  await page.mouse.move(312, 92);
  await page.mouse.down();
  await page.mouse.move(352, 212, { steps: 10 });
  await page.mouse.up();
  expect(await click(page, 200, 12)).toEqual(['behind']);
});

test("a button's own words and pictures press the button", async ({ page }) => {
  await mount(page, 'a button');
  expect(await click(page, 12, 12)).toEqual(['front']);

  await mount(page, 'a canvas in a button');
  expect(await click(page, 12, 12)).toEqual(['front']);
});

test("a button's words press it past its edge, and a card's press the card over a button it holds", async ({ page }) => {
  await mount(page, 'a word past the edge of its button');
  expect(await click(page, 12, 60)).toEqual(['front']);

  for (const layer of ['a word over a button in a card', 'the same card in a layer the page is used through'] as Layer[]) {
    await mount(page, layer);
    expect(await click(page, 12, 12), `on the word: ${layer}`).toEqual(['card']);
    expect(await click(page, 80, 40), `beside it: ${layer}`).toEqual(['inner', 'card']);
  }
});

test("a disabled button's words give the press to the card around it", async ({ page }) => {
  await mount(page, 'a disabled button in a card');

  expect(await click(page, 12, 12)).toEqual(['card']);
});

test('the words of a layer the page is used through stay out of its way', async ({ page }) => {
  await mount(page, 'a layer the page is used through');

  await expect(page.getByText('Closed', { exact: true })).toBeVisible();
  expect(await click(page, 12, 12)).toEqual(['behind']);
});

test('a modal overlay keeps the page from being pressed, whatever it holds', async ({ page }) => {
  await mount(page, 'a modal overlay');

  expect(await click(page, 200, 300)).toEqual([]);
});

test('a header lets the page through until it scrolls, and from there on is in its way', async ({ page }) => {
  await mount(page, 'a header painted once scrolled');
  expect(await click(page, 200, 12), 'at the top').toEqual(['behind']);

  await page.evaluate(() => {
    document.body.style.minHeight = '3000px';
    window.scrollTo(0, 400);
  });
  await expect.poll(() => page.evaluate(() => getComputedStyle(document.querySelector('#probe [data-eq-pinned]')!).pointerEvents)).toBe('auto');
  expect(await click(page, 200, 12), 'scrolled').toEqual([]);
});

for (const [where, x, y] of [['past their end', 200, 12], ['past their foot', 100, 200]] as const)
  test(`the words of a layer stay selected as the mouse goes ${where}, over what lies behind`, async ({ page }) => {
    await mount(page, 'a bare row');

    await page.mouse.move(302, 92);
    await page.mouse.down();
    await page.mouse.move(300 + x, 80 + y, { steps: 5 });
    expect(await page.evaluate(() => getSelection()!.toString())).toBe('Closed');
    await page.mouse.up();
    expect(await click(page, 200, 12), 'and then the press beside them goes through again').toEqual(['behind']);
  });
