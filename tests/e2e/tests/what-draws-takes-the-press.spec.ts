import { test, expect, type Page } from '@playwright/test';
import { hydration } from '../support/pages';

/**
 * What draws is under the pointer where it is drawn, and what draws nothing is not (#2865, #2871). Only a browser says
 * which element a press reaches: a layer over a button lets a press beside its words through and keeps the one on them, and
 * a control's own words are the control's. The tree is mounted by the runtime the page is served with, in the dashboard's page.
 */
type Layer =
  | 'a row at the top' | 'a column on four edges' | 'a bare row' | 'a bare column' | 'a picture' | 'an icon' | 'a paragraph with a link'
  | 'a button' | 'a disabled button in a card' | 'a canvas in a button' | 'a layer the page is used through';

async function mount(page: Page, layer: Layer): Promise<void> {
  await page.goto('/');
  await hydration(page);
  await page.evaluate(async (on) => {
    const parts = ['@equantic/runtime', '@equantic/runtime/canvas-node.js'];
    const v = Object.assign({}, ...(await Promise.all(parts.map((part) => import(part))))) as Record<string, any>;
    const pressed: string[] = ((window as any).pressed = []);
    const press = (child: unknown, name: string, disabled = false) => Object.assign(new v.Pressable(child, () => void pressed.push(name)), { disabled });
    const filled = (width: number, height: number, child?: unknown) =>
      new v.Box(new v.BoxStyle({ width, height, background: v.getPhotonTheme().surface }), child);
    const words = () => new v.Text('Closed');
    const row = () => new v.Row(0, { width: v.SizeValue.fill }).with(words());
    const column = () => new v.Column(0, 'start', 'start', false, null, null, { width: v.SizeValue.fill }).with(words());
    const layers: Record<string, () => unknown> = {
      'a row at the top': () => new v.Positioned(row(), 0, 0, null, 0),
      'a column on four edges': () => new v.Positioned(column(), 0, 0, 0, 0),
      'a bare row': row,
      'a bare column': column,
      'a picture': () => new v.Row(0, { width: v.SizeValue.fill }).with(new v.Canvas(() => undefined, 50, 24)),
      'an icon': () => new v.Row(0, { width: v.SizeValue.fill }).with(new v.Icon(v.IconGlyph.fromIcons('check'), 24)),
      'a paragraph with a link': () => new v.Positioned(new v.Link('#there', words()), 0, null, null, 0),
      'a button': () => new v.Positioned(press(new v.Row(0, {}).with(words()), 'front'), 0, null, null, 0),
      'a disabled button in a card': () =>
        new v.Positioned(press(filled(200, 100, press(new v.Row(0, {}).with(words()), 'inner', true)), 'card'), 0, null, null, 0),
      'a canvas in a button': () => new v.Positioned(press(new v.Row(0, {}).with(new v.Canvas(() => undefined, 50, 24)), 'front'), 0, null, null, 0),
      'a layer the page is used through': () => new v.Overlay(new v.Positioned(words(), 80, null, null, 300), false),
    };
    class Page extends v.StatefulComponent {
      build() {
        const all = new v.Stack('topStart', { width: 400, height: 400 });
        all.add(press(filled(400, 400), 'behind'));
        all.add(layers[on]());
        return all;
      }
    }
    const host = document.createElement('div');
    host.id = 'probe';
    host.style.cssText = 'position: fixed; left: 300px; top: 80px; width: 400px; height: 400px; z-index: 1200; background: white;';
    document.body.appendChild(host);
    new Page().mount(host);
  }, layer);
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

test('the words of a link over a button follow the link', async ({ page }) => {
  await mount(page, 'a paragraph with a link');

  expect(await click(page, 12, 12)).toEqual([]);
  expect(new URL(page.url()).hash).toBe('#there');
});

test("a button's own words and pictures press the button", async ({ page }) => {
  await mount(page, 'a button');
  expect(await click(page, 12, 12)).toEqual(['front']);

  await mount(page, 'a canvas in a button');
  expect(await click(page, 12, 12)).toEqual(['front']);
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
