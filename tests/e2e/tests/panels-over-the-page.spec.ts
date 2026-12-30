import { test, expect, type Page } from '@playwright/test';
import { hydration, mounted, nextFrames, open } from '../support/pages';

/**
 * An open panel stands over the page (#2806): no scroller around its anchor cuts it, nor a box that clips, whatever stands
 * between the two, and nothing the page draws after it covers it. It follows its anchor and leaves with it, and its box
 * shows the shadow it was given (#2738).
 *
 * Each case mounts one scene of real components in a page the runtime runs, and asks the browser what a person would press:
 * what is under a point of the panel. What the panels' own arithmetic does is `anchor-panels.spec.ts`, beside the runtime.
 */
// Firefox too: the top layer an open panel stands in is drawn and laid out by each engine itself (#2806).
type Scene = 'free' | 'down' | 'end' | 'across' | 'turned' | 'raised' | 'dialog' | 'small';
type Control = 'menu' | 'list' | 'hint' | 'glide';

/** What the page shows, and where each scene has its control. */
async function mount(page: Page, scene: Scene, control: Control): Promise<void> {
  await open(page, '/');
  await hydration(page);
  await mounted(page, async ([scene, control]) => {
    const load = (name: string) => import(`@equantic/runtime/${name}.js`);
    const { StatefulComponent, Text, SizeValue, Column, Row, Box, BoxStyle, ScrollView, Pressable, EdgeInsets, Anchored, TransitionSpec, getPhotonTheme } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const [{ Menu }, { MenuItem }, { Select }, { Tooltip }, { Button }, { Overlay }] = await Promise.all(
      ['Menu', 'MenuItem', 'Select', 'Tooltip', 'Button', 'overlay-nodes'].map(load));
    const names = ['Rename', 'Duplicate', 'Move', 'Archive', 'Delete'];
    const log = ((window as any).presses = [] as string[]);

    class Probe extends StatefulComponent {
      picked = 0;
      control() {
        const button = new Button(new Text('Open'), 'secondary', 'small', () => log.push('open'));
        if (control === 'menu') return new Menu(new Text('Open'), names.map((name) => new MenuItem(name)), (index: number) => log.push(names[index]));
        if (control === 'hint') {
          // Taller than what each scene leaves it, as a hint that lists its shortcuts is.
          const lines = new Column(0, 'start', 'start', false, null, null, {});
          for (let line = 1; line <= 10; line++) lines.add(new Text(`What it does, line ${line}`));
          return new Tooltip(button, lines, null, 'bottomStart');
        }
        if (control === 'glide') {
          // It stays in the page while it is closed, as a wide menu that glides does.
          const glide = new TransitionSpec(1, 120);
          const wide = new Box(new BoxStyle({ width: SizeValue.fixed(700), height: SizeValue.fixed(300), background: getPhotonTheme().surface }));
          const opens = new Button(new Text('Open'), 'secondary', 'small', () => this.setState(() => (this.picked = 1)));
          return new Anchored(opens, wide, 'bottomStart', null, 4, this.picked === 1, () => this.setState(() => (this.picked = 0)), false, false, 'none', -1, false, null, glide);
        }
        const list = new Select(names, this.picked, (index: number) => this.setState(() => (this.picked = index)));
        return new Box(new BoxStyle({ width: SizeValue.fixed(160) }), list);
      }
      space(height: number, act: string) {
        return new Pressable(new Box(new BoxStyle({ width: SizeValue.fixed(300), height: SizeValue.fixed(height) }), new Text(act)), () => log.push(act));
      }
      build() {
        const column = (...children: any[]) => {
          const made = new Column(0, 'start', 'start', false, null, null, { width: SizeValue.fill });
          for (const child of children) made.add(child);
          return made;
        };
        const gap = (height: number) => new Box(new BoxStyle({ width: SizeValue.fixed(20), height: SizeValue.fixed(height) }));
        const view = (content: any, height: number, axis = 'vertical') =>
          new ScrollView(content, axis, { width: SizeValue.fill, height: SizeValue.fixed(height) });
        const after = this.space(400, 'After');
        switch (scene) {
          case 'down': return column(view(column(gap(20), this.control(), gap(600)), 200), after);
          case 'end': return column(view(column(gap(600), this.control(), gap(20)), 200), after);
          case 'across': {
            const row = new Row(0, 'start', 'start', false, null, null, {});
            row.add(this.control());
            row.add(this.space(20, 'Beside'));
            row.add(this.space(20, 'Far'));
            return column(view(row, 60, 'horizontal'), after);
          }
          case 'turned': return column(
            new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fixed(60), clip: true }),
              new Box(new BoxStyle({ width: SizeValue.fill, transform: { translateX: 10 } }), this.control())), after);
          case 'small': return column(gap(20), new Box(new BoxStyle({ width: SizeValue.fixed(320), transform: { scaleX: 0.5, scaleY: 0.5 } }), this.control()), after);
          // Each raised box is a layer over the page, and the later one is over the first with all it holds.
          case 'raised': return column(new Box(new BoxStyle({ elevation: 1 }), this.control()), new Box(new BoxStyle({ elevation: 1 }), this.space(300, 'Raised')));
          case 'dialog': return column(after, new Overlay(new Box(new BoxStyle({ width: SizeValue.fixed(400), height: SizeValue.fixed(240), padding: EdgeInsets.all(20) }),
            view(column(gap(20), this.control(), gap(600)), 200))));
          default: return column(this.control(), after);
        }
      }
    }
    const host = document.createElement('div');
    host.id = 'scene';
    host.style.cssText = 'position: absolute; left: 300px; top: 100px; width: 480px; height: 700px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  }, [scene, control] as const);
  await nextFrames(page);
  if (scene === 'end') await scrollTo(page, 10_000);
}

const field = (page: Page, control: Control) =>
  control === 'list' ? page.locator('#scene').getByRole('combobox') : page.locator('#scene').getByRole('button', { name: 'Open' });

/** Opens the scene's panel, as a person does. */
async function show(page: Page, control: Control): Promise<void> {
  if (control === 'hint') await field(page, control).hover();
  else await field(page, control).click();
  await expect.poll(() => panelOf(page)).not.toBeNull();
}

/** Scrolls the scene's own scroller. */
async function scrollTo(page: Page, offset: number, axis: 'scrollTop' | 'scrollLeft' = 'scrollTop'): Promise<void> {
  await page.locator('#scene').evaluate((scene, [offset, axis]) => {
    const view = [...scene.querySelectorAll<HTMLElement>('*')].find((box) =>
      !box.closest('.eq-anchor-panel') && /auto|scroll/.test(getComputedStyle(box)[axis === 'scrollTop' ? 'overflowY' : 'overflowX']));
    view![axis as 'scrollTop'] = offset as number;
  }, [offset, axis] as const);
  await nextFrames(page);
}

/** Where the panel that shows stands from its anchor, and how many points of its box, one every 8, are something else's. */
const panelOf = (page: Page) => page.evaluate(() => {
  const panel = [...document.querySelectorAll<HTMLElement>('#scene .eq-anchor-panel')]
    .find((candidate) => { const look = getComputedStyle(candidate); return look.visibility === 'visible' && look.opacity === '1'; });
  if (!panel) return null;
  const box = panel.firstElementChild!.getBoundingClientRect();
  const anchor = panel.parentElement!.getBoundingClientRect();
  const from = (at: number) => Math.round(at) + 0;
  let covered = 0;
  for (let x = box.left + 8; x < box.right - 4; x += 8)
    for (let y = box.top + 8; y < box.bottom - 4; y += 8)
      if (!panel.contains(document.elementFromPoint(x, y))) covered++;
  return { covered, start: from(box.left - anchor.left), under: from(box.top - anchor.bottom), tall: box.height > 20 };
});

/** What the page heard. */
const presses = (page: Page) => page.evaluate(() => (window as unknown as { presses: string[] }).presses);

const PLACE = { covered: 0, start: 0, under: 4, tall: true };

for (const control of ['menu', 'list', 'hint'] as const)
  for (const [scene, what] of [
    ['free', 'on the page'],
    ['down', 'in a scroller'],
    ['end', 'at the end of a scroller'],
    ['across', 'in a row that scrolls sideways'],
    ['turned', 'in a box that clips around one with a transform'],
    ['raised', 'in a raised box, over the one that comes after it'],
    ['dialog', 'in a scroller of a dialog'],
    ['small', 'in a box drawn at half its size'],
  ] as const)
    test(`a ${control} opened ${what} is whole, at its place (#2806)`, async ({ page }) => {
      await mount(page, scene, control);
      await show(page, control);
      await expect.poll(() => panelOf(page)).toEqual(PLACE);
    });

for (const [control, what] of [['hint', 'a hint'], ['glide', 'a panel that glides']] as const)
  test(`${what} is no part of what its scroller scrolls while it is closed, and its control stays under the pointer as it opens (#2806)`, async ({ page }) => {
    await mount(page, 'end', control);
    const view = () => page.locator('#scene').evaluate((scene) => {
      const box = [...scene.querySelectorAll<HTMLElement>('*')].find((one) => /auto|scroll/.test(getComputedStyle(one).overflowY) && !one.closest('.eq-anchor-panel'))!;
      return { across: box.scrollWidth - box.clientWidth, tall: box.scrollHeight, holds: box.firstElementChild!.getBoundingClientRect().height };
    });
    const closed = await view();
    expect(closed).toEqual({ across: 0, tall: Math.round(closed.holds), holds: closed.holds });

    const before = await field(page, control).boundingBox();
    await show(page, control);
    expect(await field(page, control).boundingBox()).toEqual(before);
    expect(await view()).toEqual(closed);

    await (control === 'hint' ? page.mouse.move(5, 5) : page.keyboard.press('Escape'));
    await expect.poll(() => panelOf(page)).toBeNull();
    await page.waitForTimeout(300);
    expect(await view(), 'closed again').toEqual(closed);
  });

test('an item of a menu that leaves its scroller takes its press, and the menu closes (#2806)', async ({ page }) => {
  await mount(page, 'across', 'menu');
  await show(page, 'menu');
  await page.locator('#scene').getByText('Delete').click();
  expect(await presses(page)).toEqual(['Delete']);
  await expect.poll(() => panelOf(page)).toBeNull();
});

test('a panel follows its anchor in a scroll, and leaves with it (#2806)', async ({ page }) => {
  await mount(page, 'down', 'list');
  await show(page, 'list');
  for (const [top, stands] of [[10, true], [19, true], [300, false], [0, true]] as const) {
    await scrollTo(page, top);
    if (stands) expect(await panelOf(page), `scrolled by ${top}`).toEqual(PLACE);
    else {
      const seen = await page.locator('#scene .eq-anchor-panel').evaluate((panel) => {
        const box = panel.getBoundingClientRect();
        return panel.contains(document.elementFromPoint(box.left + 12, box.top + 12)) && box.bottom > 0;
      });
      expect(seen, 'its field left the view, and it with it').toBe(false);
    }
  }
  // Still open: the field says so, and the keyboard is where it was.
  await expect(field(page, 'list')).toHaveAttribute('aria-expanded', 'true');
  await expect(field(page, 'list')).toBeFocused();
});

test('a panel follows its anchor across, and in a scroll of the page itself (#2806)', async ({ page }) => {
  await mount(page, 'across', 'menu');
  await show(page, 'menu');
  await scrollTo(page, 30, 'scrollLeft');
  expect(await panelOf(page), 'scrolled across').toEqual(PLACE);

  await page.evaluate(() => {
    document.body.style.minHeight = '3000px';
    window.scrollTo(0, 40);
  });
  await nextFrames(page);
  expect(await panelOf(page), 'the page scrolled').toEqual(PLACE);
});

test('Escape and a press outside close a panel in a scroller, and the press does no more (#2806)', async ({ page }) => {
  await mount(page, 'turned', 'menu');
  await show(page, 'menu');
  await page.keyboard.press('Escape');
  await expect.poll(() => panelOf(page)).toBeNull();
  await expect(field(page, 'menu')).toBeFocused();

  await show(page, 'menu');
  const after = (await page.locator('#scene').getByText('After').boundingBox())!;
  await page.mouse.click(after.x + 250, after.y + 200);
  await expect.poll(() => panelOf(page)).toBeNull();
  expect(await presses(page), 'the press closed the menu and pressed nothing').toEqual([]);
});

test('Tab goes on from the anchor to what comes after it, as if the panel stood in the page (#2806)', async ({ page }) => {
  await mount(page, 'across', 'menu');
  await show(page, 'menu');
  await expect(field(page, 'menu'), 'opening took the keyboard nowhere').toBeFocused();
  const order: string[] = [];
  for (let i = 0; i < 3; i++) {
    await page.keyboard.press('Tab');
    order.push(await page.evaluate(() => document.activeElement!.getAttribute('aria-label') ?? document.activeElement!.textContent!));
  }
  expect(order, 'what closes the menu stands beside its anchor').toEqual(['Dismiss', 'Beside', 'Far']);
});

test('a hint fades in where it stands, and out (#2806)', async ({ page }) => {
  await mount(page, 'across', 'hint');
  const panel = page.locator('#scene .eq-anchor-panel');
  const shades = panel.evaluate((panel) => new Promise<number[]>((done) => {
    const seen: number[] = [];
    // By the clock, not by frames: it looks before the pointer sets off, which a loaded machine may bring here late.
    const until = performance.now() + 15_000;
    const look = () => {
      seen.push(Number(getComputedStyle(panel).opacity));
      if (performance.now() > until || (seen.length > 5 && seen[seen.length - 1] === 1)) done(seen);
      else requestAnimationFrame(look);
    };
    look();
  }));
  await field(page, 'hint').hover();
  const seen = await shades;
  expect(seen.at(-1)).toBe(1);
  expect(seen.some((shade) => shade > 0 && shade < 1), `it fades: ${seen}`).toBe(true);
  await page.mouse.move(5, 5);
  await expect(panel).toHaveCSS('visibility', 'hidden');
});

/** How many pixels on each side of the open panel's box change when its shadow is taken away. */
async function shadowOf(page: Page): Promise<Record<string, number>> {
  const box = (await page.locator('#scene .eq-anchor-panel > *').boundingBox())!;
  const reach = 6;
  const sides = {
    over: { x: box.x + 12, y: box.y - reach, width: box.width - 24, height: reach - 1 },
    under: { x: box.x + 12, y: box.y + box.height + 1, width: box.width - 24, height: reach - 1 },
    before: { x: box.x - reach, y: box.y + 12, width: reach - 1, height: box.height - 24 },
    after: { x: box.x + box.width + 1, y: box.y + 12, width: reach - 1, height: box.height - 24 },
  };
  const pictures = async () => Object.fromEntries(await Promise.all(Object.entries(sides).map(async ([side, clip]) =>
    [side, (await page.screenshot({ clip })).toString('base64')] as const)));
  const drawn = await pictures();
  await page.locator('#scene .eq-anchor-panel > *').evaluate((box: HTMLElement) => (box.style.boxShadow = 'none'));
  const bare = await pictures();
  return page.evaluate(async ([drawn, bare]) => {
    const pixels = async (picture: string) => {
      const image = await createImageBitmap(new Blob([Uint8Array.from(atob(picture), (byte) => byte.charCodeAt(0))]));
      const canvas = new OffscreenCanvas(image.width, image.height).getContext('2d')!;
      canvas.drawImage(image, 0, 0);
      return canvas.getImageData(0, 0, image.width, image.height).data;
    };
    const changed: Record<string, number> = {};
    for (const side of Object.keys(drawn)) {
      const [a, b] = [await pixels(drawn[side]), await pixels(bare[side])];
      changed[side] = 0;
      for (let i = 0; i < a.length; i += 4) if (a[i] !== b[i] || a[i + 1] !== b[i + 1] || a[i + 2] !== b[i + 2]) changed[side]++;
    }
    return changed;
  }, [drawn, bare] as const);
}

for (const [height, what] of [[720, 'whole'], [230, 'cut to its room']] as const)
  test(`a menu ${what} shows its box's shadow on every side (#2738)`, async ({ page }) => {
    await page.setViewportSize({ width: 1280, height });
    await mount(page, 'free', 'menu');
    await show(page, 'menu');
    const scrolls = await page.locator('#scene .eq-anchor-panel > *').evaluate((box) => box.scrollHeight - box.clientHeight);
    expect(scrolls > 1, 'the box scrolls only where it is cut').toBe(height === 230);
    for (const [side, pixels] of Object.entries(await shadowOf(page)))
      expect(pixels, `the pixels of the shadow ${side} it`).toBeGreaterThan(100);
  });
