import { test, expect, type Page } from '@playwright/test';
import { hydration, nextFrames, open } from '../support/pages';

/**
 * An open panel among what opens, closes, scrolls and renders while it is open (#2806): a dialog or a toast opened after it is
 * over it, it fades with the dialog it is in, one that comes back into sight goes under what was opened from it, the wheel
 * keeps moving a cut list, and a panel with nothing to show costs the page nothing.
 *
 * Where a panel stands, and what of the page would cut it, is `panels-over-the-page.spec.ts`.
 */

// The scrollbar of a cut list takes room here, as it does on a machine with a mouse: headless Chromium hides it by default.
test.use({ launchOptions: { ignoreDefaultArgs: ['--hide-scrollbars'] } });

type Scene = 'page' | 'raised' | 'closes' | 'nested' | 'long' | 'message';

async function mount(page: Page, scene: Scene): Promise<void> {
  await open(page, '/');
  await hydration(page);
  await page.evaluate(async (scene) => {
    const load = (name: string) => import(`@equantic/runtime/${name}.js`);
    const { StatefulComponent, Text, SizeValue, Column, Box, BoxStyle, ScrollView, Anchored } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const [{ Menu }, { MenuItem }, { Select }, { Button }, { Popover }, { Dialog }, { DialogAction }, { Toast }] = await Promise.all(
      ['Menu', 'MenuItem', 'Select', 'Button', 'Popover', 'Dialog', 'DialogAction', 'Toast'].map(load));
    const column = (...children: any[]) => {
      const made = new Column(0, 'start', 'start', false, null, null, { width: SizeValue.fill });
      for (const child of children) made.add(child);
      return made;
    };
    const gap = (height: number, width = 20) => new Box(new BoxStyle({ width: SizeValue.fixed(width), height: SizeValue.fixed(height) }));
    const wide = (child: any) => new Box(new BoxStyle({ width: SizeValue.fixed(200) }), child);

    class Probe extends StatefulComponent {
      popover = false;
      dialog = false;
      toast = false;
      ticks = 0;
      message = '';
      button(words: string, act: () => void) {
        return new Button(new Text(words), 'secondary', 'small', () => this.setState(act));
      }
      from(content: any) {
        return new Popover(this.button('Open', () => (this.popover = true)), content, this.popover, () => this.setState(() => (this.popover = false)));
      }
      build() {
        (window as any).probe = this;
        const options = (count: number) => Array.from({ length: count }, (_, at) => `Option ${at}`);
        switch (scene) {
          case 'nested':
            return column(new ScrollView(column(gap(120), this.from(column(wide(new Select(options(4), 0, () => {})), gap(160, 260))), gap(900)),
              'vertical', { width: SizeValue.fill, height: SizeValue.fixed(400) }));
          case 'long':
            return column(gap(60), wide(new Select(options(60), 0, () => {})), new Text(`Tick ${this.ticks}`), gap(300));
          case 'message':
            return column(gap(60), new Anchored(wide(new Text('A field')), column(...(this.message ? [new Text(this.message)] : [])), 'bottomStart', null, 4, true, null));
          case 'closes': {
            const page = column(this.button('Ask', () => (this.dialog = true)));
            const closes = new Menu(new Text('More'), [new MenuItem('Discard'), new MenuItem('Keep')], () => this.setState(() => (this.dialog = false)));
            if (this.dialog) page.add(new Dialog(new Text('Leave?'), closes,
              [new DialogAction(new Text('Stay'), () => this.setState(() => (this.dialog = false)), 'ghost')]));
            return page;
          }
          default: {
            const inside = column(this.button('Ask', () => (this.dialog = true)), this.button('Tell', () => (this.toast = true)), gap(420, 300));
            const at = this.from(inside);
            const page = column(gap(60), scene === 'raised' ? new Box(new BoxStyle({ width: SizeValue.fill, elevation: 1 }), at) : at, gap(300));
            if (this.dialog) page.add(new Dialog(new Text('Delete it?'), new Text('It cannot be undone.'),
              [new DialogAction(new Text('Cancel'), () => this.setState(() => (this.dialog = false)), 'ghost')]));
            if (this.toast) page.add(new Toast(new Text('Saved'), 'neutral'));
            return page;
          }
        }
      }
    }
    const host = document.createElement('div');
    host.id = 'scene';
    host.style.cssText = 'position: absolute; left: 300px; top: 20px; width: 480px; height: 660px; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  }, scene);
  await nextFrames(page);
}

const press = async (page: Page, name: string): Promise<void> => {
  await page.getByRole('button', { name, exact: true }).last().click();
  await nextFrames(page);
};

/** How many points of a box, one every 8, are something else's, the toast's left out: a dialog's box is the whole page. */
const covered = (page: Page, selector: string) => page.evaluate((selector) => {
  const element = [...document.querySelectorAll(selector)].at(-1)!;
  const box = element.getBoundingClientRect();
  let count = 0;
  for (let x = box.left + 8; x < box.right - 4; x += 8)
    for (let y = box.top + 8; y < box.bottom - 4; y += 8) {
      const there = document.elementFromPoint(x, y);
      if (!element.contains(there) && (element.closest('[role=status]') || !there?.closest('[role=status]'))) count++;
    }
  return box.width > 20 && box.height > 20 ? count : null;
}, selector);

for (const [scene, what] of [['page', 'on the page'], ['raised', 'in a raised box']] as const)
  test(`a dialog opened from a popover ${what} is over it, and a toast is over both (#2806)`, async ({ page }) => {
    await mount(page, scene);
    await press(page, 'Open');
    await press(page, 'Tell');
    const toast = '.eq-overlay:has(> *) [role=status]';
    await expect.poll(() => covered(page, toast), 'the toast over the popover').toBe(0);
    await page.evaluate(() => (window as any).probe.setState(() => ((window as any).probe.dialog = true)));
    await expect.poll(() => covered(page, '[role=dialog] > *'), 'the dialog over the popover').toBe(0);
    await press(page, 'Cancel');
    await expect(page.getByRole('dialog', { name: 'Delete it?' })).toHaveCount(0);
  });

test('a menu fades with the dialog its item closes (#2806)', async ({ page }) => {
  await mount(page, 'closes');
  await press(page, 'Ask');
  await press(page, 'More');
  const seen = page.evaluate(() => new Promise<[number, number][]>((done) => {
    const frames: [number, number][] = [];
    const panel = document.querySelector('.eq-overlay .eq-anchor-panel')!;
    const title = [...document.querySelectorAll('.eq-overlay *')].find((element) => element.textContent === 'Leave?' && !element.firstElementChild)!;
    // What is drawn over the page is drawn by its own opacity alone, and the title by that of everything it is in.
    const drawn = (element: Element | null): number => (element ? Number(getComputedStyle(element).opacity) * drawn(element.parentElement) : 1);
    const look = () => {
      if (title.closest('[data-eq-exiting]')) frames.push([drawn(title), Number(getComputedStyle(panel).opacity)]);
      if (panel.isConnected) requestAnimationFrame(look);
      else done(frames);
    };
    look();
  }));
  await page.getByText('Discard').click();
  const frames = await seen;
  expect(frames.length, 'the dialog fades out').toBeGreaterThan(2);
  for (const [dialog, menu] of frames) expect(Math.abs(dialog - menu), `the frames: ${JSON.stringify(frames)}`).toBeLessThan(0.05);
});

test('a list opened in a popover is over it still, once the popover was out of sight (#2806)', async ({ page }) => {
  await mount(page, 'nested');
  await press(page, 'Open');
  await page.locator('#scene').getByRole('combobox').click();
  await expect.poll(() => covered(page, '#scene [role=listbox]')).toBe(0);
  for (const top of [160, 0]) {
    await page.locator('#scene').evaluate((scene, top) => {
      [...scene.querySelectorAll<HTMLElement>('*')].find((box) => getComputedStyle(box).overflowY === 'auto')!.scrollTop = top;
    }, top);
    await nextFrames(page);
  }
  await expect.poll(() => covered(page, '#scene [role=listbox]')).toBe(0);
});

for (const renders of [false, true])
  test(`the wheel moves a cut list all the way${renders ? ' while the page renders' : ''} (#2806)`, async ({ page }) => {
    await mount(page, 'long');
    await page.locator('#scene').getByRole('combobox').click();
    await nextFrames(page);
    const list = (await page.locator('#scene [role=listbox]').boundingBox())!;
    await page.mouse.move(list.x + 50, list.y + 100);
    if (renders) await page.evaluate(() => {
      const probe = (window as any).probe;
      setInterval(() => probe.setState(() => probe.ticks++), 40);
    });
    for (let tick = 0; tick < 4; tick++) {
      await page.mouse.wheel(0, 100);
      await page.waitForTimeout(60);
    }
    await expect.poll(() => page.locator('#scene [role=listbox]').evaluate((list) =>
      Math.round(Math.max(list.scrollTop, list.firstElementChild!.scrollTop)))).toBe(400);
  });

test('a cut list stays as wide as its field, with a scrollbar that takes room (#2806)', async ({ page, browserName }) => {
  test.skip(browserName !== 'chromium', 'only Chromium lets a page say how wide its scrollbars are');
  await mount(page, 'long');
  await page.evaluate(() => {
    const sheet = new CSSStyleSheet();
    sheet.replaceSync('#scene *::-webkit-scrollbar { width: 15px } #scene *::-webkit-scrollbar-thumb { background: gray }');
    document.adoptedStyleSheets.push(sheet);
  });
  await page.locator('#scene').getByRole('combobox').click();
  await nextFrames(page);
  const seen = await page.locator('#scene .eq-anchor-panel').evaluate((panel) => {
    const box = panel.firstElementChild as HTMLElement;
    return { panel: panel.getBoundingClientRect().width, field: panel.parentElement!.getBoundingClientRect().width, bar: box.offsetWidth - box.clientWidth >= 15 };
  });
  expect(seen).toEqual({ panel: 200, field: 200, bar: true });
});

test('a panel with nothing to show asks for no frame, and stands once it has something (#2806)', async ({ page }) => {
  await page.addInitScript(() => {
    const ask = window.requestAnimationFrame.bind(window);
    (window as any).asked = 0;
    window.requestAnimationFrame = (run) => {
      (window as any).asked++;
      return ask(run);
    };
  });
  await mount(page, 'message');
  await page.waitForTimeout(500);
  const asked = () => page.evaluate(() => (window as any).asked as number);
  const before = await asked();
  await page.waitForTimeout(500);
  expect((await asked()) - before, 'the frames asked for at rest').toBe(0);

  await page.evaluate(() => (window as any).probe.setState(() => ((window as any).probe.message = 'Not a number')));
  await expect.poll(() => page.locator('#scene .eq-anchor-panel').evaluate((panel) => {
    const [box, field] = [panel.getBoundingClientRect(), panel.parentElement!.getBoundingClientRect()];
    return { raised: panel.matches(':popover-open'), start: Math.round(box.left - field.left), under: Math.round(box.top - field.bottom) };
  })).toEqual({ raised: true, start: 0, under: 4 });
});
