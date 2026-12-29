import { test, expect, type Page } from '@playwright/test';
import { hydration, nextFrames, open } from '../support/pages';

// Firefox too: the browser's top layer, which what shows past the edge rests on, is each engine's own to draw (#1024).

/**
 * What a code editor offers and explains shows whole past the editor's own edge (#1024): its list and its card are placed in
 * the window, no box around the editor cuts them, and nothing the page draws later covers them. They stay at the word they
 * belong to in a scroll, and leave with its line.
 *
 * Each case mounts an editor of three lines in one scene, types or points as a person does, and asks the browser what is
 * under a point of what shows. Where each is placed is the C# suite's (`OffersPastTheEdgeTests`), which both targets share.
 */
type Scene = 'free' | 'clipped' | 'scroller' | 'dialog' | 'small' | 'raised' | 'foot';

const SCENES = [
  ['free', 'on the page'],
  ['clipped', 'in a box that clips'],
  ['scroller', 'in a scroller'],
  ['dialog', 'in a scroller of a dialog'],
  ['small', 'in a clipping box drawn at half its size'],
  ['raised', 'in a raised box, over the one that comes after it'],
] as const;

async function mount(page: Page, scene: Scene): Promise<void> {
  await open(page, '/');
  await hydration(page);
  await page.evaluate(async (scene) => {
    const load = (name: string) => import(`@equantic/runtime/${name}.js`);
    const { StatefulComponent, Text, SizeValue, Column, Box, BoxStyle, ScrollView, EdgeInsets } =
      (await import('@equantic/runtime')) as Record<string, any>;
    // The engine is one module of the runtime's set, and the editor another.
    const [{ CodeEditor }, { CodeWordCompletionProvider, CodeHover }, { Overlay }] = await Promise.all(
      ['CodeEditor', 'eQuantic.UI.Code', 'overlay-nodes'].map(load));

    class Probe extends StatefulComponent {
      build() {
        const words = Array.from({ length: 12 }, (_, at) => `Item${String(at).padStart(2, '0')}`);
        const editor = new CodeEditor(`\n${words.join('\n')}`, 'csharp', { height: SizeValue.fixed(60) });
        editor.completions = [new CodeWordCompletionProvider()];
        editor.hoverProviders = [{
          hoverAsync: (document: any, position: any) =>
            Promise.resolve(new CodeHover(document.wordAt(position), 'What it is, in one line.\n\nAnd what it is for, in another.')),
        }];
        const column = (...children: any[]) => {
          const made = new Column(0, 'start', 'start', false, null, null, { width: SizeValue.fill });
          for (const child of children) made.add(child);
          return made;
        };
        const gap = (height: number) => new Box(new BoxStyle({ width: SizeValue.fixed(20), height: SizeValue.fixed(height) }));
        const card = (style: object = {}) => new Box(new BoxStyle({ width: SizeValue.fixed(240), ...style }), editor);
        const view = (height: number) =>
          new ScrollView(column(gap(20), card(), gap(600)), 'vertical', { width: SizeValue.fill, height: SizeValue.fixed(height) });
        const after = new Box(new BoxStyle({ width: SizeValue.fixed(300), height: SizeValue.fixed(300), elevation: 1 }), new Text('After'));
        switch (scene) {
          case 'clipped': return column(gap(100), card({ clip: true }), after);
          case 'scroller': return column(gap(100), view(120), after);
          case 'small': return column(gap(100), card({ clip: true, transform: { scaleX: 0.5, scaleY: 0.5 } }), after);
          case 'raised': return column(gap(100), card({ elevation: 1 }), after);
          case 'dialog': return column(after, new Overlay(new Box(new BoxStyle({ width: SizeValue.fixed(400), height: SizeValue.fixed(340), padding: EdgeInsets.all(20) }), column(gap(100), view(120)))));
          default: return column(gap(100), card());
        }
      }
    }
    const host = document.createElement('div');
    host.id = 'scene';
    host.style.cssText = `position: absolute; left: 300px; top: ${scene === 'foot' ? window.innerHeight - 180 : 60}px; width: 480px; z-index: 9; background: white;`;
    document.body.appendChild(host);
    new Probe().mount(host);
  }, scene);
  await nextFrames(page);
}

const surface = (page: Page) => page.locator('#scene [data-eq-code]');
const list = (page: Page) => surface(page).getByRole('listbox');
const card = (page: Page) => surface(page).locator('.eq-code-note');

/** Types the start of a word on the editor's first line, which opens the list of the words it holds. */
async function type(page: Page): Promise<void> {
  const box = (await surface(page).boundingBox())!;
  await page.mouse.click(box.x + box.width * 0.6, box.y + 6);
  await page.keyboard.type('It');
  await expect(list(page)).toBeVisible();
}

/** Rests the pointer on the word typed, which explains it. */
async function explain(page: Page): Promise<void> {
  await type(page);
  await page.keyboard.press('Escape');
  await expect(list(page)).toHaveCount(0);
  const caret = (await surface(page).locator('.eq-code-caret').boundingBox())!;
  await page.mouse.move(caret.x - caret.height * 0.4, caret.y + caret.height / 2, { steps: 3 });
  await expect(card(page)).toBeVisible();
}

/** Where `what` stands from the caret's line, how many points of its box, one every 6, are something else's, and whether all
 * of it is in the window. */
const standing = (page: Page, what: string) => page.evaluate((what) => {
  const shown = document.querySelector<HTMLElement>(`#scene ${what}, [data-eq-sheet] ${what}`);
  if (!shown) return null;
  const surface = shown.parentElement!;
  const box = shown.firstElementChild!.getBoundingClientRect();
  // The editor is 60 tall, and the surface in it as tall as its code.
  let editor = surface;
  while (editor.offsetHeight > 60 && editor.parentElement) editor = editor.parentElement;
  const edge = editor.getBoundingClientRect();
  const line = (surface.querySelector('.eq-code-caret') ?? surface).getBoundingClientRect();
  let covered = 0;
  for (let x = box.left + 6; x < box.right - 4; x += 6)
    for (let y = box.top + 6; y < box.bottom - 4; y += 6)
      if (!shown.contains(document.elementFromPoint(x, y))) covered++;
  const scale = surface.getBoundingClientRect().width / surface.offsetWidth;
  return {
    covered,
    past: box.bottom > edge.bottom || box.top < edge.top,
    under: Math.round((box.top - line.bottom) / scale),
    over: Math.round((line.top - box.bottom) / scale),
    start: Math.round((box.left - line.left) / scale),
    tall: Math.round(box.height / scale),
    inWindow: box.top >= 0 && box.left >= 0 && box.right <= window.innerWidth && box.bottom <= window.innerHeight,
  };
}, what);

const LIST = '[role="listbox"]';
const CARD = '.eq-code-note';

for (const [scene, where] of SCENES) {
  test(`the list of an editor ${where} is whole, at its word (#1024)`, async ({ page }) => {
    await mount(page, scene);
    await type(page);
    await expect.poll(() => standing(page, LIST)).toMatchObject({ covered: 0, past: true, inWindow: true });
    const at = (await standing(page, LIST))!;
    expect(at.under, 'just under the line').toBeGreaterThanOrEqual(-1);
    expect(at.under, 'just under the line').toBeLessThanOrEqual(8);
    expect(Math.abs(at.start), 'at the word').toBeLessThanOrEqual(60);
    expect(at.tall, 'a page of rows').toBeGreaterThan(150);
  });

  test(`the card of an editor ${where} is whole, over its word (#1024)`, async ({ page }) => {
    await mount(page, scene);
    await explain(page);
    await expect.poll(() => standing(page, CARD)).toMatchObject({ covered: 0, past: true, inWindow: true });
    const at = (await standing(page, CARD))!;
    expect(at.over, 'just over the line').toBeGreaterThanOrEqual(-1);
    expect(at.over, 'just over the line').toBeLessThanOrEqual(8);
  });
}

test('at the foot of the window the list stands over its word (#1024)', async ({ page }) => {
  await mount(page, 'foot');
  await type(page);
  await expect.poll(() => standing(page, LIST)).toMatchObject({ covered: 0, past: true, inWindow: true });
  expect((await standing(page, LIST))!.over).toBeGreaterThanOrEqual(-1);
});

test('a row past the edge takes its press, and the editor keeps the keyboard (#1024)', async ({ page }) => {
  await mount(page, 'clipped');
  await type(page);
  await list(page).getByRole('option').nth(8).click();
  await expect(list(page)).toHaveCount(0);
  await expect(surface(page).getByRole('textbox')).toBeFocused();
  await page.keyboard.type('!');
  await expect(surface(page).getByRole('textbox')).toHaveValue(/^Item08!\n/);
});

test('the list follows its word in a scroll, and leaves with its line (#1024)', async ({ page }) => {
  await mount(page, 'scroller');
  await type(page);
  await expect.poll(() => standing(page, LIST)).toMatchObject({ covered: 0 });
  const stood = await standing(page, LIST);
  const scrollTo = (top: number) => page.locator('#scene').evaluate((scene, top) => {
    let view = scene.querySelector<HTMLElement>('[data-eq-code]')!.parentElement!;
    while (!(view.scrollHeight - view.clientHeight > 300 && /auto|scroll/.test(getComputedStyle(view).overflowY))) view = view.parentElement!;
    view.scrollTop = top;
  }, top);
  await scrollTo(10);
  await nextFrames(page);
  expect(await standing(page, LIST), 'scrolled by 10').toEqual(stood);
  await scrollTo(300);
  await expect(list(page), 'its line left the view').toHaveCount(0);
  await scrollTo(0);
  await expect.poll(() => standing(page, LIST), 'its line came back').toEqual(stood);

  await page.evaluate(() => {
    document.body.style.minHeight = '3000px';
    window.scrollTo(0, 40);
  });
  await nextFrames(page);
  expect(await standing(page, LIST), 'the page scrolled').toEqual(stood);
});

test('Escape closes the list of an editor in a dialog, and gives nothing else up (#1024)', async ({ page }) => {
  await mount(page, 'dialog');
  await type(page);
  await page.keyboard.press('Escape');
  await expect(list(page)).toHaveCount(0);
  await expect(surface(page).getByRole('textbox')).toBeFocused();
});

test('a browser with no top layer keeps the list in the editor (#1024)', async ({ page }) => {
  await page.addInitScript(() => delete (HTMLElement.prototype as Partial<HTMLElement>).showPopover);
  await mount(page, 'free');
  await type(page);
  await nextFrames(page);
  expect(await list(page).evaluate((list) => list.hasAttribute('popover') || list.style.length > 0)).toBe(false);
});

test('the list of a formula in the last rows of a sheet is whole (#1024)', async ({ page }) => {
  await page.setViewportSize({ width: 1280, height: 640 });
  await open(page, '/sheet');
  await hydration(page);
  const sheet = (await page.locator('[data-eq-sheet]').boundingBox())!;
  await page.mouse.click(sheet.x + sheet.width / 2, Math.min(sheet.y + sheet.height, 640) - 90);
  await page.keyboard.type('=S');
  await expect.poll(() => standing(page, LIST)).toMatchObject({ covered: 0, inWindow: true });
});
