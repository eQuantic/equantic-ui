import { test, expect, type Page } from '@playwright/test';
import { hydration, mounted } from '../support/pages';

// Firefox too: the browser's own drag of a picture, and which part of a drawing a press reaches, are each engine's own.

/**
 * What draws takes the pointer where it is drawn (#2871), and what is around it still answers as it did: a gesture that
 * begins on a picture is the gesture's and not the browser's own drag of it, a shape that only decorates a drawing gives
 * its press to the shape under it, and a hint stays open between the parts of what it is about. The trees are mounted by
 * the runtime the page is served with, in the dashboard's page.
 */
type Scene = 'a swiped row' | 'a sorted card' | 'a dismissed card' | 'a listener' | 'a map under a river' | 'a hint about two parts';

async function mount(page: Page, scene: Scene): Promise<void> {
  await page.goto('/');
  await hydration(page);
  await mounted(page, async (on) => {
    const modules = ['SwipeableRow', 'sortable-nodes', 'listener-node', 'Tooltip'];
    const parts = await Promise.all(['@equantic/runtime', ...modules.map((name) => `@equantic/runtime/${name}.js`)].map((part) => import(part)));
    const v = Object.assign({}, ...parts) as Record<string, any>;
    const heard: string[] = ((window as any).heard = []);
    const say = (what: string) => () => void heard.push(what);
    const box = (style: object, child?: unknown) => new v.Box(new v.BoxStyle({ background: v.getPhotonTheme().surface, ...style }), child);
    const dot = 'data:image/gif;base64,R0lGODlhAQABAIAAAAAAAP///ywAAAAAAQABAAACAUwAOw==';
    const pictured = (words: string) => new v.Row(8, {}).with(new v.Image(dot, 60, 40)).with(new v.Text(words));
    const solid = (r: number, g: number, b: number) => v.VectorPaint.solid({ r, g, b, a: 255 });
    const region = (path: string, name: string) =>
      Object.assign(new v.VectorShape(path, solid(200, 210, 220)), { label: name, onPressed: say(name) });
    const scenes: Record<string, () => unknown> = {
      'a swiped row': () => box({ width: 400 }, new v.SwipeableRow(pictured('Swipe'), new v.Text('Delete'),
        new v.Icon(v.IconGlyph.fromIcons('trash')), say('deleted'), null, { onOpenChanged: (open: boolean) => void heard.push(open ? 'opened' : 'closed') })),
      'a sorted card': () => {
        const cards = new v.Column(8, 'start', 'start', false, null, null, {});
        for (const name of ['a', 'b', 'c']) cards.add(new v.SortableItem(box({ padding: v.EdgeInsets.all(8) }, pictured(name)), name));
        return new v.Sortable(cards, 'cards', (drop: { index: number }) => void heard.push(`dropped at ${drop.index}`));
      },
      'a dismissed card': () => new v.DragDismiss(box({}, pictured('Drag')), say('dismissed')),
      'a listener': () => new v.Listener(pictured('Hear'),
        { behavior: 'opaque', onPointerDown: say('down'), onPointerUp: say('up'), onPointerCancel: say('cancelled') }),
      'a map under a river': () => new v.Column(0, 'start', 'start', false, null, null, {}).with(new v.Drawing(new v.VectorDrawing(0, 0, 300, 200, [
        region('M0 0 H150 V200 H0 Z', 'west'), region('M150 0 H300 V200 H150 Z', 'east'),
        new v.VectorShape('M0 60 L300 60', v.VectorPaint.none, solid(0, 90, 220), 10),
      ]), 300)),
      'a hint about two parts': () => new v.Stack('topStart', { width: 400, height: 200 }).with(box({ width: 400, height: 200 }))
        .with(new v.Positioned(new v.Tooltip(new v.Row(24, {}).with(new v.Icon(v.IconGlyph.fromIcons('check'), 24)).with(new v.Text('Saved')), new v.Text('A minute ago')), 80, null, null, 0)),
    };
    class Shown extends v.StatefulComponent {
      build() {
        return scenes[on]();
      }
    }
    const host = document.createElement('div');
    host.id = 'probe';
    host.style.cssText = 'position: fixed; left: 300px; top: 80px; width: 400px; height: 400px; z-index: 1200; background: white;';
    document.body.appendChild(host);
    new Shown().mount(host);
  }, scene);
}

const heard = (page: Page): Promise<string[]> => page.evaluate(() => [...((window as any).heard as string[])]);

for (const [scene, by, said] of [
  ['a swiped row', [-140, 0], ['opened']], ['a sorted card', [0, 90], ['dropped at 1']],
  ['a dismissed card', [0, 200], ['dismissed']], ['a listener', [60, 0], ['down', 'up']],
] as [Scene, [number, number], string[]][])
  test(`${scene} follows a mouse that takes it by its picture`, async ({ page }) => {
    await mount(page, scene);
    const picture = (await page.locator('#probe img').first().boundingBox())!;
    const [x, y] = [picture.x + 30, picture.y + 20];

    await page.mouse.move(x, y);
    await page.mouse.down();
    for (let i = 1; i <= 20; i++) await page.mouse.move(x + (by[0] * i) / 20, y + (by[1] * i) / 20);
    await page.mouse.up();
    await expect.poll(() => heard(page)).toEqual(said);
  });

test('a press on a river drawn over a map is the region under it', async ({ page }) => {
  await mount(page, 'a map under a river');

  await page.mouse.click(300 + 60, 80 + 60);
  await page.mouse.click(300 + 240, 80 + 60);
  expect(await heard(page)).toEqual(['west', 'east']);
});

test('a hint stays open while the pointer goes from one part of what it is about to the other', async ({ page }) => {
  await mount(page, 'a hint about two parts');
  const hint = page.locator('#probe [role=tooltip]');
  const row = (await page.locator('#probe .eq-hoverreveal > *').first().boundingBox())!;

  for (const x of [row.x + 12, row.x + 36, row.x + 60]) {
    await page.mouse.move(x, row.y + 12);
    await expect(hint, `the pointer ${x - row.x} along`).toBeVisible();
    await page.waitForTimeout(250);
    await expect(hint, `and at rest ${x - row.x} along`).toBeVisible();
  }
});
