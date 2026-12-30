import { test, expect, type Page } from '@playwright/test';
import { hydration, mounted, nextFrames, open } from '../support/pages';

/**
 * An open panel among what opens, closes, scrolls and renders while it is open (#2806): a dialog or a toast opened after it is
 * over it, it comes in and fades with the layer or the panel it is in, one that comes back into sight goes under what was opened from it, the wheel
 * keeps moving a cut list, what takes the element of a dialog or of a panel is drawn as if neither had been there, and a panel
 * with nothing to show costs the page nothing.
 *
 * Where a panel stands, and what of the page would cut it, is `panels-over-the-page.spec.ts`.
 */
// Firefox too: the top layer an open panel stands in is drawn and laid out by each engine itself (#2806).

// The scrollbar of a cut list takes room here, as it does on a machine with a mouse: headless Chromium hides it by default.
test.use({ launchOptions: { ignoreDefaultArgs: ['--hide-scrollbars'] } });

type Scene = 'page' | 'raised' | 'closes' | 'nested' | 'long' | 'message' | 'followed' | 'mounted' | 'fades' | 'short' | 'wide' | 'glides' | 'carried' | 'under' | 'two' | 'noted' | 'held' | 'waits' | 'arms';

async function mount(page: Page, scene: Scene): Promise<void> {
  await open(page, '/');
  await hydration(page);
  await mounted(page, async (scene) => {
    const load = (name: string) => import(`@equantic/runtime/${name}.js`);
    const { StatefulComponent, Text, SizeValue, Column, Row, Box, BoxStyle, ScrollView, Anchored, AdaptiveNode, EdgeInsets, TransitionSpec, getPhotonTheme } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const [{ Menu }, { MenuItem }, { Select }, { Button }, { Popover }, { Dialog }, { DialogAction }, { Toast }, { Tooltip }, { Overlay }, { Sortable, SortableItem }] = await Promise.all(
      ['Menu', 'MenuItem', 'Select', 'Button', 'Popover', 'Dialog', 'DialogAction', 'Toast', 'Tooltip', 'overlay-nodes', 'sortable-nodes'].map(load));
    const column = (...children: any[]) => {
      const made = new Column(0, 'start', 'start', false, null, null, { width: SizeValue.fill });
      for (const child of children) made.add(child);
      return made;
    };
    const gap = (height: number, width = 20) => new Box(new BoxStyle({ width: SizeValue.fixed(width), height: SizeValue.fixed(height) }));
    const wide = (child: any) => new Box(new BoxStyle({ width: SizeValue.fixed(200) }), child);
    const card = (width: number, height: number, child: any) =>
      new Box(new BoxStyle({ width: SizeValue.fixed(width), height: SizeValue.fixed(height), background: getPhotonTheme().surface }), child);
    const boxed = (words: string) => new Box(new BoxStyle({}), new Text(words));

    class Probe extends StatefulComponent {
      popover = false;
      dialog = false;
      toast = false;
      ticks = 0;
      message = '';
      says = 'Saved';
      row = false;
      stays = false;
      count = 6;
      button(words: string, act: () => void) {
        return new Button(new Text(words), 'secondary', 'small', () => this.setState(act));
      }
      from(content: any) {
        return new Popover(this.button('Open', () => (this.popover = true)), content, this.popover, this.stays ? null : () => this.setState(() => (this.popover = false)));
      }
      build() {
        (window as any).probe = this;
        const options = (count: number) => Array.from({ length: count }, (_, at) => `Option ${at}`);
        const asks = () => new Dialog(new Text('Delete it?'), new Text('It cannot be undone.'),
          [new DialogAction(new Text('Cancel'), () => this.setState(() => (this.dialog = false)), 'ghost')]);
        switch (scene) {
          // Rested on, each button shows its hint, which is an open panel, so what it opens is raised over it.
          case 'followed': {
            const hinted = (button: any) => new Tooltip(button, new Text('What it does'));
            const page = column(gap(60), hinted(this.button('Ask', () => (this.dialog = true))), hinted(this.button('Tell', () => (this.toast = true))), gap(40));
            if (this.dialog) page.add(asks());
            if (this.toast) page.add(new Toast(new Text('Saved'), 'neutral'));
            page.add(boxed('The list'));
            return page;
          }
          // The dialog stands before the toast that is up already, and takes its element.
          case 'under': {
            const at = this.from(column(this.button('Ask', () => (this.dialog = true)), gap(420, 300)));
            const page = column(gap(60), new Box(new BoxStyle({ width: SizeValue.fill, elevation: 1 }), at), gap(40));
            if (this.dialog) page.add(asks());
            if (this.toast) page.add(new Toast(new Text('Saved'), 'neutral'));
            return page;
          }
          // The dialog a popover of another one opens, written before that one.
          case 'two': {
            const holds = new Dialog(new Text('Leave?'), this.from(this.button('Ask', () => (this.dialog = true))),
              [new DialogAction(new Text('Leave'), () => this.setState(() => (this.toast = false)))], () => this.setState(() => (this.toast = false)), true);
            return column(this.button('Go', () => (this.toast = true)), this.dialog ? asks() : gap(20), ...(this.toast ? [holds] : []));
          }
          // A dialog with a field's message in it, always open, written before another one.
          case 'waits': {
            const says = (words: string, content: any) => new Dialog(new Text(words), content, [new DialogAction(new Text(`Close ${words}`), () => {}, 'ghost')]);
            const field = new Anchored(wide(new Text('A field')), card(200, 60, new Text('Not a number')), 'bottomStart', null, 4, true, null);
            return column(...(this.dialog ? [says('First', column(field, gap(30)))] : []), ...(this.popover ? [says('Later', gap(120, 300))] : []));
          }
          // The popover is another element in each arm, and the dialog it opened stands after both.
          case 'arms': {
            const at = () => this.from(column(this.button('Ask', () => (this.dialog = true)), gap(420, 300)));
            return column(gap(60), new AdaptiveNode(column(new Text('Narrow'), at()), null, at()), ...(this.dialog ? [asks()] : []));
          }
          case 'mounted': {
            const at = this.from(column(this.button('Ask', () => (this.dialog = true)), gap(420, 300)));
            const inside = card(500, 300, column(gap(100), this.button('Done', () => (this.dialog = false))));
            return column(gap(60), new Box(new BoxStyle({ width: SizeValue.fill, elevation: 1 }), at),
              new Overlay(inside, true, 'Palette', false, this.dialog, new TransitionSpec(3, 120)));
          }
          case 'fades': {
            const at = this.from(column(this.button('Done', () => (this.dialog = false))));
            const inside = card(300, 200, column(at, gap(100), new Text('Leave?')));
            return column(this.button('Ask', () => (this.dialog = true)), new Overlay(inside, true, 'Palette', false, this.dialog, new TransitionSpec(3, 400)));
          }
          // A field's message, always open, in what opens and closes with a glide.
          case 'noted':
          case 'held': {
            const note = new Anchored(wide(new Text('A field')), wide(new Text('Not a number')), 'bottomStart', null, 4, true, null);
            const inside = card(300, 260, new Box(new BoxStyle({ padding: EdgeInsets.all(40) }),
              column(note, gap(60), new Text('Leave?'), this.button('Done', () => (this.dialog = false)))));
            const [asks, glide] = [this.button('Ask', () => (this.dialog = true)), new TransitionSpec(3, 400)];
            return scene === 'noted'
              ? column(asks, new Overlay(inside, true, 'Palette', false, this.dialog, glide))
              : column(new Anchored(asks, inside, 'bottomStart', null, 4, this.dialog, null, false, false, 'none', -1, false, null, glide));
          }
          case 'short': {
            const row = new Row(0, 'center', 'start', false, null, null, { width: SizeValue.fill });
            row.add(new Anchored(this.button('Open', () => (this.popover = true)), wide(column(...options(this.count).map((option) => new Text(option)))),
              'bottomCenter', null, 4, this.popover, () => this.setState(() => (this.popover = false))));
            return column(gap(60), row);
          }
          case 'wide': {
            const row = new Row(0, 'start', 'start', false, null, null, {});
            row.add(wide(new Select(options(3), 0, () => {})));
            row.add(gap(60, 700));
            return column(gap(60), this.from(row));
          }
          case 'glides':
            return this.ticks
              ? column(gap(60), column(boxed('One'), boxed('Two'), boxed('Three')))
              : column(gap(60), new Anchored(new Text('A field'), wide(new Text('A panel')), 'bottomStart', null, 4, this.popover, null,
                  false, false, 'none', -1, false, null, new TransitionSpec(3, 120)));
          case 'carried': {
            const item = (id: string, note: boolean) => new SortableItem(card(240, 60, note
              ? new Anchored(new Text(id), wide(new Text(`A note, ${this.ticks}`)), 'bottomStart', null, 4, true, null)
              : new Text(id)), id);
            return column(gap(60), new Sortable(column(item('First', true), item('Second', false), item('Third', false)), 'list', () => {}));
          }
          case 'nested':
            return column(new ScrollView(column(gap(120), this.from(column(wide(new Select(options(4), 0, () => {})), gap(160, 260))), gap(900)),
              'vertical', { width: SizeValue.fill, height: SizeValue.fixed(400) }));
          case 'long':
            return column(gap(60), wide(new Select(options(60), 0, () => {})), new Text(`Tick ${this.ticks}`), gap(300));
          case 'message':
            return column(gap(60), new Anchored(wide(new Text('A field')), column(...(this.message ? [this.dialog ? card(420, 300, new Text(this.message)) : new Text(this.message)] : [])), 'bottomStart', null, 4, true, null),
              ...(this.dialog ? [asks()] : []));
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
            const page = column(gap(60), ...(this.row ? [boxed('A row')] : []), scene === 'raised' ? new Box(new BoxStyle({ width: SizeValue.fill, elevation: 1 }), at) : at, gap(300));
            if (this.dialog) page.add(asks());
            if (this.toast) page.add(new Toast(new Text(this.says), 'neutral'));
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

/** Changes what the scene's component holds, as an app does. */
const change = async (page: Page, values: Record<string, unknown>): Promise<void> => {
  await page.evaluate((values) => {
    const probe = (window as any).probe;
    probe.setState(() => Object.assign(probe, values));
  }, values);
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
  test(`a dialog opened from a popover ${what} is over it, and so is a toast (#2806)`, async ({ page }) => {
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

for (const [what, values] of [
  ['a row arrives above the popover, whose element and its own are other ones then', [{ row: true }]],
  ['the popover takes no press outside, and takes it again', [{ stays: true }, { stays: false }]],
] as const)
  test(`a dialog opened from a popover is over it still once ${what} (#2806)`, async ({ page }) => {
    await mount(page, 'raised');
    await press(page, 'Open');
    await press(page, 'Ask');
    await expect.poll(() => covered(page, '[role=dialog] > *'), 'as it opens').toBe(0);
    for (const value of values) {
      await change(page, value);
      expect(await covered(page, '[role=dialog] > *'), JSON.stringify(value)).toBe(0);
    }
  });

test('a dialog opened from a popover is over the one the page shows in a window of another width (#2806)', async ({ page }) => {
  await page.setViewportSize({ width: 1200, height: 720 });
  await mount(page, 'arms');
  await press(page, 'Open');
  await press(page, 'Ask');
  await expect.poll(() => covered(page, '[role=dialog] > *'), 'as it opens').toBe(0);
  await page.setViewportSize({ width: 700, height: 720 });
  await change(page, { ticks: 1 });
  await expect(page.locator('#scene').getByText('Narrow')).toBeVisible();
  await expect(page.locator('#scene .eq-anchor-panel:popover-open')).not.toHaveCount(0);
  expect(await covered(page, '[role=dialog] > *'), 'in a narrow window').toBe(0);
});

test('a toast that takes the place of another one is over the popover opened between them (#2806)', async ({ page }) => {
  await mount(page, 'page');
  await change(page, { toast: true });
  await press(page, 'Open');
  await change(page, { says: 'Not sent' });
  await expect.poll(() => covered(page, '.eq-overlay:has(> *) [role=status]')).toBe(0);
});

test('a dialog that opens with a message of the page is over it (#2806)', async ({ page }) => {
  await mount(page, 'message');
  await change(page, { message: 'Not a number', dialog: true });
  await expect(page.locator('#scene .eq-anchor-panel:popover-open')).toHaveCount(1);
  expect(await covered(page, '[role=dialog] > *'), 'in one render').toBe(0);
  // And one that opens under it later, which the dialog goes over again, with the keyboard and its entrance as they were.
  await expect.poll(() => page.locator('.eq-overlay').evaluate((layer) => layer.getAnimations({ subtree: true }).length)).toBe(0);
  await change(page, { message: '' });
  await page.evaluate(() => document.addEventListener('focusout', () => ((window as any).lost = true)));
  await change(page, { message: 'Not one either' });
  expect(await covered(page, '[role=dialog] > *'), 'in a later one').toBe(0);
  expect(await page.evaluate(() => [
    (window as any).lost,
    !!document.activeElement?.closest('.eq-overlay'),
    document.querySelector('.eq-overlay')!.getAnimations({ subtree: true }).length,
  ])).toEqual([undefined, true, 0]);
});

test('a message in a dialog that waits under another is under that one too, and over its own once it is alone (#2806)', async ({ page }) => {
  await mount(page, 'waits');
  await change(page, { popover: true });
  await change(page, { dialog: true });
  await expect(page.locator('#scene .eq-anchor-panel:popover-open')).toHaveCount(1);
  await expect.poll(() => covered(page, '[role=dialog] > *'), 'the later dialog').toBe(0);
  await change(page, { popover: false });
  await expect(page.getByRole('dialog', { name: 'Later' })).toHaveCount(0);
  await expect.poll(() => covered(page, '#scene .eq-anchor-panel'), 'the message').toBe(0);
});

test('a layer that opens again as it fades out is under the message it holds (#2806)', async ({ page }) => {
  await mount(page, 'noted');
  await press(page, 'Ask');
  const drawn = () => page.locator('.eq-overlay').evaluate((layer) => getComputedStyle(layer).opacity);
  await expect.poll(drawn).toBe('1');
  // Inside the fade, whatever the machine is busy with.
  await page.evaluate(() => new Promise<void>((done) => {
    const probe = (window as any).probe;
    probe.setState(() => (probe.dialog = false));
    setTimeout(() => done(probe.setState(() => (probe.dialog = true))), 100);
  }));
  await nextFrames(page);
  await expect.poll(drawn).toBe('1');
  expect(await covered(page, '#scene .eq-anchor-panel')).toBe(0);
});

for (const [scene, what, holder, opens, closes] of [
  ['closes', 'a menu fades with the dialog its item closes', '.eq-overlay', 'More', 'Discard'],
  ['fades', 'a menu fades with a layer that stays mounted, which its item closes', '.eq-overlay', 'Open', 'Done'],
  ['noted', 'a message that is always open fades with a layer that stays mounted', '.eq-overlay', null, 'Done'],
  ['held', 'a message that is always open fades with the panel it is in', '.eq-anchor-panel', null, 'Done'],
] as const)
  test(`${what} (#2806)`, async ({ page }) => {
    await mount(page, scene);
    await press(page, 'Ask');
    // The layer is in whole before the panel opens in it.
    await expect.poll(() => page.locator(holder).first().evaluate((layer) => getComputedStyle(layer).opacity)).toBe('1');
    if (opens) await press(page, opens);
    const seen = page.evaluate((holder) => new Promise<[number, number][]>((done) => {
      const frames: [number, number][] = [];
      const panel = document.querySelector(`${holder} .eq-anchor-panel`)!;
      const title = [...document.querySelectorAll(`${holder} *`)].find((element) => element.textContent === 'Leave?' && !element.firstElementChild)!;
      // What is drawn over the page is drawn by its own strength alone, and the title by that of everything it is in.
      const own = (element: Element) => {
        const look = getComputedStyle(element);
        return Number(look.opacity) * Number(/opacity\((.*)\)/.exec(look.filter)?.[1] ?? 1);
      };
      const drawn = (element: Element | null): number => (element ? own(element) * drawn(element.matches(':popover-open') ? null : element.parentElement) : 1);
      const look = () => {
        const [behind, above] = [drawn(title), drawn(panel.firstElementChild)];
        if (behind < 1) frames.push([behind, above]);
        if (panel.isConnected && getComputedStyle(panel).visibility === 'visible') requestAnimationFrame(look);
        else done(frames);
      };
      look();
    }), holder);
    await page.getByText(closes).click();
    const frames = await seen;
    // How far it is seen to fade and not in how many frames: a loaded machine draws two of them, and one on the way says whether
    // the menu went with it.
    expect(Math.min(...frames.map(([layer]) => layer)), 'the layer is seen fading out').toBeLessThan(0.9);
    for (const [layer, menu] of frames) expect(Math.abs(layer - menu), `the frames: ${JSON.stringify(frames)}`).toBeLessThan(0.05);
  });

for (const [scene, what] of [['noted', 'a layer that stays mounted'], ['held', 'a panel']] as const)
  test(`a message that is always open is under its field as ${what} glides in around it, each time (#2806)`, async ({ page }) => {
    await mount(page, scene);
    const note = page.locator('#scene .eq-anchor-panel', { hasText: 'Not a number' }).last();
    for (const _ of ['once', 'again']) {
      await expect(note).toBeHidden();
      await press(page, 'Ask');
      await expect.poll(() => note.evaluate((panel) => {
        const [box, field] = [panel.getBoundingClientRect(), panel.parentElement!.getBoundingClientRect()];
        return { raised: panel.matches(':popover-open'), start: Math.round(box.left - field.left), under: Math.round(box.top - field.bottom), wide: box.width };
      })).toEqual({ raised: true, start: 0, under: 4, wide: 200 });
      await press(page, 'Done');
    }
  });

for (const [opens, field] of [['Ask', 'dialog'], ['Tell', 'toast']] as const)
  test(`what follows a ${field} opened over a hint is where it was once that closes (#2806)`, async ({ page }) => {
    await mount(page, 'followed');
    const list = () => page.evaluate(() => {
      const box = [...document.querySelectorAll<HTMLElement>('#scene *')].find((element) => element.textContent === 'The list')!;
      const { left, top, width } = box.getBoundingClientRect();
      return [getComputedStyle(box).position, box.matches(':popover-open'), left, top, width];
    });
    const before = await list();
    const button = page.locator('#scene').getByRole('button', { name: opens });
    await button.hover();
    await expect(page.locator('#scene .eq-anchor-panel:popover-open')).toHaveCount(1);
    await button.click();
    await expect(page.locator('.eq-overlay:popover-open')).toHaveCount(1);
    await change(page, { [field]: false });
    await expect(page.locator('.eq-overlay')).toHaveCount(0);
    expect(await list()).toEqual(before);
  });

test('a dialog that stands before a toast is over the popover it was opened from (#2806)', async ({ page }) => {
  await mount(page, 'under');
  await change(page, { toast: true });
  await press(page, 'Open');
  await press(page, 'Ask');
  await expect.poll(() => covered(page, '[role=dialog] > *')).toBe(0);
});

test('of two open dialogs the one on top has the focus (#2806)', async ({ page }) => {
  await mount(page, 'two');
  await press(page, 'Go');
  await press(page, 'Open');
  await press(page, 'Ask');
  await expect(page.locator('.eq-overlay')).toHaveCount(2);
  const named = () => page.evaluate(() => {
    const name = (element: Element | null) => element?.closest('.eq-overlay')?.textContent?.slice(0, 6);
    return [name(document.elementFromPoint(innerWidth / 2, innerHeight - 5)), name(document.activeElement)];
  });
  await expect.poll(named).toEqual(['Leave?', 'Leave?']);
  await change(page, { toast: false, popover: false });
  await expect.poll(named, 'once that one closed').toEqual(['Delete', 'Delete']);
});

test('a layer that stays mounted is over the popover it is opened from, each time (#2806)', async ({ page }) => {
  await mount(page, 'mounted');
  await press(page, 'Open');
  for (const _ of ['once', 'again']) {
    await press(page, 'Ask');
    await expect.poll(() => covered(page, '.eq-overlay > *')).toBe(0);
    await press(page, 'Done');
    await expect(page.locator('.eq-overlay')).toBeHidden();
  }
});

test('a panel stays under its anchor on a page no taller than the window, where a scrollbar takes room (#2806)', async ({ page, browserName }) => {
  test.skip(browserName !== 'chromium', 'only Chromium lets a page say how wide its scrollbars are');
  await page.setViewportSize({ width: 900, height: 600 });
  await mount(page, 'short');
  await page.evaluate(() => {
    const sheet = new CSSStyleSheet();
    sheet.replaceSync('::-webkit-scrollbar { width: 15px } ::-webkit-scrollbar-thumb { background: gray }'
      + ' body > :not(#scene) { display: none !important } #scene { position: relative !important; left: 0 !important; margin: 0 auto; height: 300px !important }');
    document.adoptedStyleSheets.push(sheet);
  });
  await press(page, 'Open');
  const off = () => page.locator('#scene .eq-anchor-panel').evaluate((panel) => {
    const [box, anchor] = [panel.getBoundingClientRect(), panel.parentElement!.getBoundingClientRect()];
    return { off: box.left + box.right - anchor.left - anchor.right, raised: panel.matches(':popover-open'), scrolls: document.documentElement.scrollHeight > innerHeight };
  });
  const under = { off: 0, raised: true, scrolls: false };
  expect(await off(), 'as it opens').toEqual(under);
  for (const count of [5, 4]) {
    await change(page, { count });
    expect(await off(), `with ${count} rows`).toEqual(under);
  }
  await page.setViewportSize({ width: 880, height: 600 });
  await nextFrames(page);
  expect(await off(), 'in a narrower window').toEqual(under);
});

test('a list leaves with its field as the popover it is in scrolls across (#2806)', async ({ page }) => {
  await mount(page, 'wide');
  await press(page, 'Open');
  await page.locator('#scene').getByRole('combobox').click();
  await expect.poll(() => covered(page, '#scene [role=listbox]')).toBe(0);
  const drawn = () => page.locator('#scene [role=listbox]').evaluate((list) => {
    const { left, top, width, height } = list.getBoundingClientRect();
    return list.contains(document.elementFromPoint(left + width / 2, top + height / 2));
  });
  const scroll = async (across: number) => {
    await page.locator('#scene .eq-anchor-panel').first().evaluate((popover, across) => { popover.scrollLeft = across; }, across);
    await nextFrames(page);
  };
  await scroll(260);
  expect(await drawn(), 'past the edge of the popover').toBe(false);
  await scroll(0);
  expect(await drawn(), 'back with its field').toBe(true);
});

test('what takes the place of a closed panel that glides is drawn (#2806)', async ({ page }) => {
  await mount(page, 'glides');
  await change(page, { ticks: 1 });
  for (const words of ['One', 'Two', 'Three']) await expect(page.locator('#scene').getByText(words, { exact: true })).toBeVisible();
});

test('the copy of a carried item shows its panel where the item has it (#2806)', async ({ page }) => {
  await mount(page, 'carried');
  const at = () => page.evaluate(() => [...document.querySelectorAll('.eq-anchor-panel')].map((panel) => {
    const [box, anchor] = [panel.getBoundingClientRect(), panel.parentElement!.getBoundingClientRect()];
    return [Math.round(box.left - anchor.left), Math.round(box.top - anchor.bottom), box.width > 20 && box.height > 10];
  }));
  const place = [0, 4, true];
  await expect.poll(at).toEqual([place]);
  const item = (await page.locator('#scene').getByText('First', { exact: true }).boundingBox())!;
  await page.mouse.move(item.x + 5, item.y + 5);
  await page.mouse.down();
  await page.mouse.move(item.x + 40, item.y + 40, { steps: 4 });
  await page.mouse.move(item.x + 120, item.y + 160, { steps: 8 });
  // The lean of a copy that is moving eases back to none.
  await expect.poll(at).toEqual([place, place]);
  await change(page, { ticks: 1 });
  expect(await at(), 'once the page rendered').toEqual([place, place]);
  await page.mouse.up();
  await expect.poll(at).toEqual([place]);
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
