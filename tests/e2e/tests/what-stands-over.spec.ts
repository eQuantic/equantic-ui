import { test, expect, type Page } from '@playwright/test';
import { hydration } from '../support/pages';

/**
 * What takes a carried item, or files, in a page (#2834): what a press at the same point would reach. What only a browser
 * does is asked here: which elements it finds under the pointer, the copy that follows it and a layout's empty boxes left
 * out, and which one it sends a file to. The tree is mounted by the runtime the page is served with, in the dashboard's page,
 * over the boxes `dom/what-stands-over.spec.ts` gives jsdom.
 */
type Holder = 'zone' | 'list' | 'files';
type Over =
  | 'nothing' | 'a box' | 'a box that draws nothing' | 'a button that draws nothing' | 'an anchored panel' | 'a holder of another group'
  | 'an opaque listener' | 'its own box' | 'its own panel';

async function mount(page: Page, holder: Holder, over: Over): Promise<void> {
  await page.goto('/');
  await hydration(page);
  await page.evaluate(async ([kind, on]) => {
    const parts = ['@equantic/runtime', ...['zone-nodes', 'sortable-nodes', 'listener-node'].map((name) => `@equantic/runtime/${name}.js`)];
    const v = Object.assign({}, ...(await Promise.all(parts.map((part) => import(part))))) as Record<string, any>;
    const heard: string[] = ((window as any).heard = []);
    const empty = (width: number, height: number) => new v.Box(new v.BoxStyle({ width, height }));
    const filled = (width: number, height: number) => new v.Box(new v.BoxStyle({ width, height, background: v.getPhotonTheme().surface }));
    const panel = () => new v.Anchored(empty(200, 1), filled(200, 100), 'bottomStart', null, 0, true);
    const holding = (child: unknown, id: string, group: string) => {
      const took = (drop: any) => void heard.push(`${id} took ${Array.isArray(drop) ? drop[0].name : drop.item}`);
      const onHovered = (drop: unknown) => void heard.push(drop === null ? `${id} left` : `${id} hovered`);
      if (kind === 'zone') return new v.DropZone(child, id, took, null, { group, onHovered });
      if (kind === 'list') return Object.assign(new v.Sortable(child, id, took), { group, onHovered });
      return Object.assign(new v.DropTarget(child, took), { onDragOverChanged: (is: boolean) => void heard.push(`${id} ${is ? 'hovered' : 'left'}`) });
    };
    const overs: Record<string, () => unknown> = {
      'a box': () => filled(200, 100),
      'a box that draws nothing': () => empty(200, 100),
      'a button that draws nothing': () => new v.Pressable(empty(200, 100), () => undefined),
      'an anchored panel': panel,
      'a holder of another group': () => holding(filled(200, 100), 'other', 'else'),
      'an opaque listener': () => Object.assign(new v.Listener(empty(200, 100)), { behavior: 'opaque' }),
      'its own box': () => filled(200, 100),
      'its own listener': () => new v.Listener(filled(200, 100)),
      'its own panel': panel,
    };
    const lower = (node: unknown) => new v.Positioned(node, 200, null, null, 100);
    class Page extends v.StatefulComponent {
      build() {
        const held = new v.Stack('topStart', { width: 400, height: 400 });
        // The item is a box that paints, as every card is, so its copy holds one too.
        const card = filled(100, 48);
        const item = kind === 'zone' ? new v.DragItem(card, 'dentist') : kind === 'list' ? new v.SortableItem(card, 'dentist') : card;
        held.add(new v.Positioned(item, 0, null, null, 0));
        if (on.startsWith('its own')) held.add(lower(overs[on]()));
        const all = new v.Stack('topStart', { width: 400, height: 400 });
        all.add(holding(held, 'page', 'week'));
        if (overs[on] && !on.startsWith('its own')) all.add(lower(overs[on]()));
        return all;
      }
    }
    const host = document.createElement('div');
    host.id = 'probe';
    host.style.cssText = 'position: fixed; left: 300px; top: 80px; width: 400px; height: 400px; z-index: 1200; background: white;';
    document.body.appendChild(host);
    new Page().mount(host);
  }, [holder, over]);
}

const heard = (page: Page) => page.evaluate(() => (window as any).heard as string[]);

/** Carries the item, or a file, to a point of the page and lets it go there. */
async function carry(page: Page, holder: Holder, x: number, y: number): Promise<void> {
  if (holder !== 'files') {
    await page.mouse.move(310, 90);
    await page.mouse.down();
    await page.mouse.move(320, 100, { steps: 3 });
    await page.mouse.move(300 + x, 80 + y, { steps: 5 });
    await page.mouse.up();
    return;
  }
  // A page may not start a drag of files: the events the browser sends are sent where it would, at the element in front.
  await page.evaluate(([left, top]) => {
    const at = document.elementFromPoint(left, top)!;
    const dataTransfer = new DataTransfer();
    dataTransfer.items.add(new File(['x'], 'dentist'));
    for (const type of ['dragenter', 'dragover', 'drop'])
      at.dispatchEvent(new DragEvent(type, { bubbles: true, cancelable: true, clientX: left, clientY: top, dataTransfer }));
  }, [300 + x, 80 + y]);
}

for (const holder of ['zone', 'list', 'files'] as Holder[]) {
  // A target for files has no group and hears its own panel, which the page's tree holds: it is the browser's own event.
  const covering: Over[] = ['a box', 'a button that draws nothing', 'an anchored panel', 'an opaque listener'];
  if (holder !== 'files') covering.push('a holder of another group', 'its own panel');

  for (const over of covering)
    test(`${over} standing over it keeps the drop from it (${holder})`, async ({ page }) => {
      await mount(page, holder, over);

      await carry(page, holder, 200, 250);

      const said = await heard(page);
      expect(said.filter((word) => word.startsWith('page took'))).toEqual([]);
      if (holder !== 'files') expect(said[said.length - 1]).toBe('page left');
    });

  // A file goes to the element the browser finds in front, and the layer a stack puts around an empty box is one (#2865).
  const through: Over[] = ['nothing', 'its own box', 'its own listener'];
  if (holder !== 'files') through.push('a box that draws nothing');
  for (const over of through)
    test(`${over} keeps nothing from it (${holder})`, async ({ page }) => {
      await mount(page, holder, over);

      await carry(page, holder, 200, 250);

      expect(await heard(page)).toContain('page took dentist');
    });
}
