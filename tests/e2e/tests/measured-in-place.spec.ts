import { test, expect, type Page } from '@playwright/test';
import { hydration, nextFrames, open } from '../support/pages';

/**
 * A page stays where its reader is while the room of a `LayoutBuilder` or of a custom layout in it is measured (#3420). Both are
 * measured with their box emptied, so what stands after it moves up for the time of the measure, and a view near its end had less
 * to scroll over than where it stood: the browser cut its offset, and every build of the form near its end moved the page.
 *
 * Every control is pressed with a pointer that goes down and up where the control was, which is how the press was lost: the
 * field being left built the form between the two.
 *
 * What the runtime gives the browser to hold on to is `held-places.spec.ts`.
 */
// Firefox too: it alone says a view scrolled when its offset is given back instead of kept (#3420).
// WebKit too: it cuts the page's own scroll at its end, where the other two bring it back with the lines they anchor (#3420).

type Scene = 'form' | 'placed' | 'nested' | 'crossed' | 'page' | 'across';

async function mount(page: Page, scene: Scene, direction: 'ltr' | 'rtl' = 'ltr'): Promise<void> {
  await page.setViewportSize({ width: 1000, height: 720 });
  await open(page, '/');
  await hydration(page);
  await page.evaluate(async ([scene, direction]) => {
    const { StatefulComponent, Text, TextEntry, Pressable, SizeValue, Column, Row, Box, BoxStyle, ScrollView, BoxConstraints, Point, Size, LayoutId } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const [{ LayoutBuilder }, { CustomMultiChildLayout, MultiChildLayoutDelegate }, { Focus }] = await Promise.all(
      ['layout-builder-node', 'custom-layout-nodes', 'focus-nodes'].map((name) => import(`@equantic/runtime/${name}.js`)));
    const stacked = (...children: any[]) => {
      const made = new Column(0, 'start', 'start', false, null, null, { width: SizeValue.fill });
      for (const child of children) made.add(child);
      return made;
    };
    const sized = (width: number, height: number, child: any = null) =>
      new Box(new BoxStyle({ width: SizeValue.fixed(width), height: SizeValue.fixed(height) }), child);
    /** Its one child, as tall as it is. */
    class Alone extends MultiChildLayoutDelegate {
      layout(room: any) {
        const child = this.layoutChild(0, new BoxConstraints(0, room.maxWidth));
        this.positionChild(0, new Point(0, 0));
        return new Size(room.maxWidth, child.height);
      }
    }
    class Form extends StatefulComponent {
      count = 0;
      name = '';
      scrolls = 0;
      view(child: any, height: number | null, axis = 'vertical') {
        const tall = height === null ? {} : { height: SizeValue.fixed(height) };
        return new ScrollView(child, axis, { width: SizeValue.fill, ...tall, onScrolled: () => this.scrolls++ });
      }
      measured() {
        if (scene !== 'placed') return new LayoutBuilder((room: any) => sized(200, 332.4, new Text(`room ${Math.round(room.maxWidth)}`)));
        const layout = new CustomMultiChildLayout(new Alone());
        layout.add(new LayoutId(0, sized(200, 332.4)));
        return layout;
      }
      build() {
        (window as any).form = this;
        const button = (label: string) => new Pressable(sized(80, 40, new Text(`${label} ${this.count}`)), () => this.add(), label);
        const line = (height: number | null, ...last: any[]) => {
          const row = new Row(0, 'start', 'start');
          for (const part of [new LayoutBuilder(() => sized(500, height === null ? 332.4 : 40)), sized(900, 40), ...last]) row.add(part);
          return this.view(row, height, 'horizontal');
        };
        if (scene === 'across') return line(60, button('Add'));
        if (scene === 'crossed') return this.view(stacked(sized(100, 100), line(null), sized(100, 780), button('Add')), 644);
        const field = new TextEntry(this.name, (typed: string) => this.setState(() => (this.name = typed)), 'Name');
        const left = new Focus(field, null, false, () => this.setState(() => {}));
        const form = stacked(sized(100, 100), this.measured(), button('Below'), sized(100, 740), left, button('Add'));
        if (scene === 'page') return form;
        if (scene !== 'nested') return this.view(form, 644);
        return this.view(stacked(sized(100, 300), this.view(form, 500), sized(100, 60)), 400);
      }
      add() {
        this.setState(() => this.count++);
      }
    }
    const host = document.createElement('div');
    host.id = 'scene';
    host.dir = direction;
    host.style.cssText = 'position: absolute; left: 300px; top: 20px; width: 375px; z-index: 1000; background: white;';
    document.body.appendChild(host);
    new Form().mount(host);
  }, [scene, direction] as const);
  await nextFrames(page);
}

/** Where each view stands, from the start it reads from, or the page itself. */
const stands = (page: Page, scene: Scene): Promise<number[]> => page.evaluate((scene) => {
  const views = scene === 'page' ? [document.scrollingElement!] : [...document.querySelectorAll('#scene [data-eq-scroll]')];
  return views.map((view) => Math.round(Math.abs(view.scrollLeft) + view.scrollTop));
}, scene);

/** Takes every view to its end, or the page itself, or `back` from it, and answers where each stands. */
const toTheEnd = async (page: Page, scene: Scene, back = 0): Promise<number[]> => {
  await page.evaluate(([scene, back]) => {
    const views = scene === 'page' ? [document.scrollingElement!] : [...document.querySelectorAll('#scene [data-eq-scroll]')];
    for (const view of views) {
      view.scrollTop = view.scrollHeight - view.clientHeight - back;
      view.scrollLeft = (getComputedStyle(view).direction === 'rtl' ? -1 : 1) * view.scrollWidth;
    }
  }, [scene, back] as const);
  await nextFrames(page);
  await page.evaluate(() => ((window as any).form.scrolls = 0));
  return stands(page, scene);
};

/** Presses where the control is now, with a pointer that stays there between going down and coming up. */
const press = async (page: Page, name: string): Promise<void> => {
  const box = (await page.locator(`#scene [aria-label="${name}"]`).boundingBox())!;
  await page.mouse.move(box.x + box.width / 2, box.y + box.height / 2);
  await page.mouse.down();
  await nextFrames(page);
  await page.mouse.up();
  await nextFrames(page);
};

const counted = (page: Page) => page.evaluate(() => (window as any).form.count as number);

for (const [scene, direction, what] of [
  ['form', 'ltr', 'a view that holds a builder'],
  ['placed', 'ltr', 'a view that holds a custom layout'],
  ['nested', 'ltr', 'a view inside another one'],
  ['crossed', 'ltr', 'a view that scrolls sideways, and the one it is in,'],
  ['page', 'ltr', 'the page itself'],
  ['across', 'ltr', 'a view that scrolls sideways'],
  ['across', 'rtl', 'a view that scrolls sideways where the page reads right to left'],
] as const)
  test(`${what} stays at its end when what it holds is built again (#3420)`, async ({ page }) => {
    await mount(page, scene, direction);
    const end = await toTheEnd(page, scene);
    expect(Math.min(...end.map(Math.abs)), 'far enough from the start to be cut').toBeGreaterThan(300);

    for (const count of [1, 2]) {
      await press(page, 'Add');
      expect(await counted(page), 'the press reached the control').toBe(count);
      expect(await stands(page, scene), 'nothing moved').toEqual(end);
    }
    expect(await page.evaluate(() => (window as any).form.scrolls), 'and no view said it had').toBe(0);
  });

for (const [scene, what] of [['form', 'a view'], ['page', 'the page itself']] as const)
  test(`${what} stays near its end with the measured box in sight (#3420)`, async ({ page }) => {
    await mount(page, scene);
    // Less than the box is tall, so that without it there is less to scroll over than this.
    const near = await toTheEnd(page, scene, 250);
    await press(page, 'Below');
    expect(await counted(page)).toBe(1);
    expect(await stands(page, scene)).toEqual(near);
  });

for (const scene of ['form', 'nested', 'page'] as const)
  test(`the first press after typing reaches its control, in ${scene === 'page' ? 'the page itself' : `the ${scene} view`} (#3420)`, async ({ page }) => {
    await mount(page, scene);
    const end = await toTheEnd(page, scene);
    await press(page, 'Name');
    await page.keyboard.type('Ana');
    await nextFrames(page);
    expect(await page.evaluate(() => (window as any).form.name)).toBe('Ana');
    expect(await stands(page, scene), 'typing moved nothing').toEqual(end);

    await press(page, 'Add');
    expect(await counted(page), 'one press is enough').toBe(1);
    expect(await stands(page, scene)).toEqual(end);
  });

test('a box whose room really changed is built for it while the view is at its end (#3420)', async ({ page }) => {
  await mount(page, 'form');
  const end = await toTheEnd(page, 'form');
  await expect(page.locator('#scene').getByText('room 375')).toHaveCount(1);
  await page.evaluate(() => (document.getElementById('scene')!.style.width = '360px'));
  await expect(page.locator('#scene').getByText('room 360')).toHaveCount(1);
  expect(await stands(page, 'form')).toEqual(end);
});
