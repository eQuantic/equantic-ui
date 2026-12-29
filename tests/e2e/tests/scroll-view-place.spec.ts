import { test, expect, type Page } from '@playwright/test';
import { hydration, nextFrames, open } from '../support/pages';

/**
 * A scroll view stands where it stands, whatever is done around it (#2853): a list that reorders its items moves the elements
 * of the views in them, and a browser that moves an element forgets how far it was scrolled. Chromium's `moveBefore` keeps
 * the offsets, Firefox's forgets them, and Safari has none, so an element is taken out and put in again there. Each case runs
 * with the browser's own move and with that one, which is how Safari's is held in the browsers this suite asks.
 *
 * And it stands where it is asked to, whatever is in it (#2854): what a `LayoutBuilder` builds comes a pass after the view
 * is written, and a custom layout has its size once its delegate ran, so the view waits for what it holds.
 *
 * What the runtime does with each is `kept-scroll.spec.ts` and `scroll-view-owed.spec.ts`, which play the browser's part.
 */
// Firefox too: what a move forgets of a scroller is each engine's own (#2853).

type Scene = 'lists' | 'inside' | 'across' | 'around' | 'grows' | 'opens' | 'asked' | 'nested' | 'placed' | 'ends';

async function mount(page: Page, scene: Scene, direction: 'ltr' | 'rtl' = 'ltr'): Promise<void> {
  await open(page, '/');
  await hydration(page);
  await page.evaluate(async ([scene, direction]) => {
    const { StatefulComponent, Text, SizeValue, Column, Box, BoxStyle, ScrollView, ScrollRequest, BoxConstraints, Point, Size, LayoutId } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const [{ ListView }, { LayoutBuilder }, { CustomMultiChildLayout, MultiChildLayoutDelegate }] = await Promise.all(
      ['ListView', 'layout-builder-node', 'custom-layout-nodes'].map((name) => import(`@equantic/runtime/${name}.js`)));
    const column = (...children: any[]) => {
      const made = new Column(0, 'start', 'start', false, null, null, { width: SizeValue.fill });
      for (const child of children) made.add(child);
      return made;
    };
    const sized = (width: number, height: number) => new Box(new BoxStyle({ width: SizeValue.fixed(width), height: SizeValue.fixed(height) }));
    const items: Record<string, (id: string) => any> = {
      lists: (id) => new ListView(500, 40, (at: number) => new Text(`${id} ${at}`), SizeValue.fill, SizeValue.fixed(180)),
      inside: (id) => new Box(new BoxStyle({ width: SizeValue.fill }),
        column(new Text(id), new ScrollView(sized(100, 4000), 'vertical', { width: SizeValue.fill, height: SizeValue.fixed(150) }))),
      across: (id) => new Box(new BoxStyle({ width: SizeValue.fill }),
        column(new Text(id), new ScrollView(sized(4000, 40), 'horizontal', { width: SizeValue.fill, height: SizeValue.fixed(60) }))),
    };
    /** Its one child, as tall as it is. */
    class Alone extends MultiChildLayoutDelegate {
      layout(room: any) {
        const child = this.layoutChild(0, new BoxConstraints(0, room.maxWidth));
        this.positionChild(0, new Point(0, 0));
        return new Size(room.maxWidth, child.height);
      }
    }
    const view = (child: any, config: object) =>
      column(new ScrollView(child, 'vertical', { width: SizeValue.fill, height: SizeValue.fixed(200), ...config }));
    const one: Record<string, (height: number) => any> = {
      opens: (height) => view(new LayoutBuilder(() => sized(100, height)), { offset: 500 }),
      asked: (height) => view(new LayoutBuilder(() => sized(100, height)), { request: Object.assign(new ScrollRequest(1), { offset: 500 }) }),
      nested: (height) => view(new LayoutBuilder(() => column(sized(100, 300), new LayoutBuilder(() => sized(100, height)))), { offset: 500 }),
      placed: (height) => {
        const layout = new CustomMultiChildLayout(new Alone());
        layout.add(new LayoutId(0, sized(100, height)));
        return view(layout, { offset: 500 });
      },
      // A page that scrolls, over an item that scrolls and one that is another with every height: the height is its key.
      around: (height) => {
        const item = (key: string, child: any) => Object.assign(new Box(new BoxStyle({ width: SizeValue.fill }), child), { key });
        const first = item('kept', new ScrollView(sized(100, 4000), 'vertical', { width: SizeValue.fill, height: SizeValue.fixed(150) }));
        const second = item(`long-${height}`, sized(100, height));
        const tail = item('tail', sized(100, 20));
        return view(height === 2400 ? column(first, second, tail) : column(tail, second, first), {});
      },
      // A custom layout that grows in the pass that asks for its new end.
      grows: (height) => {
        const layout = new CustomMultiChildLayout(new Alone());
        layout.add(new LayoutId(0, sized(100, height)));
        return view(layout, { request: Object.assign(new ScrollRequest(height), { offset: height - 200 }) });
      },
      ends: (height) => view(new LayoutBuilder(() => sized(100, height - 2000)), { offset: 500 }),
    };
    class Probe extends StatefulComponent {
      order = ['a', 'b', 'c'];
      height = 2400;
      build() {
        (window as any).probe = this;
        if (one[scene]) return one[scene](this.height);
        return column(...this.order.map((id) => Object.assign(items[scene](id), { key: id })));
      }
    }
    const host = document.createElement('div');
    host.id = 'scene';
    host.dir = direction;
    host.style.cssText = 'position: absolute; left: 300px; top: 20px; width: 480px; height: 660px; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  }, [scene, direction] as const);
  await nextFrames(page);
}

/** Where each view stands, from the first down, and the words it shows whole or in part. */
const views = (page: Page) => page.evaluate(() => [...document.querySelectorAll('#scene [data-eq-scroll]')].map((view) => {
  const box = view.getBoundingClientRect();
  const shown = [...view.querySelectorAll('*')].filter((word) => {
    const at = word.getBoundingClientRect();
    return word.childElementCount === 0 && word.textContent !== '' && at.bottom > box.top && at.top < box.bottom;
  });
  return { left: view.scrollLeft, top: view.scrollTop, shows: shown.map((word) => word.textContent) };
}));

const reorder = async (page: Page, order: string[]) => {
  await page.evaluate((order) => {
    const probe = (window as any).probe;
    probe.setState(() => (probe.order = order));
  }, order);
  await nextFrames(page);
};

for (const [move, taken] of [['as the browser moves an element', false], ['by taking it out and putting it in', true]] as const)
  for (const [scene, direction, what] of [
    ['lists', 'ltr', 'lists that build the rows in view'],
    ['inside', 'ltr', 'views inside the items'],
    ['across', 'ltr', 'views that scroll sideways'],
    ['across', 'rtl', 'views that scroll sideways where the page reads right to left'],
  ] as const)
    test(`a reorder leaves ${what} where they stand, ${move} (#2853)`, async ({ page }) => {
      if (taken) await page.addInitScript(() => delete (Element.prototype as any).moveBefore);
      await mount(page, scene, direction);
      const across = scene === 'across';
      await page.evaluate(([across, sign]) => {
        document.querySelectorAll('#scene [data-eq-scroll]').forEach((view, at) => {
          if (across) view.scrollLeft = sign * (1000 + 100 * at);
          else view.scrollTop = 1000 + 100 * at;
        });
      }, [across, direction === 'rtl' ? -1 : 1] as const);
      await nextFrames(page);
      const [a, b, c] = await views(page);
      expect([a, b, c].map((view) => Math.abs(across ? view.left : view.top)), 'the reader scrolled each').toEqual([1000, 1100, 1200]);
      if (scene === 'lists') expect(a.shows.length, 'a list shows the rows of where it is').toBeGreaterThan(4);

      await reorder(page, ['c', 'a', 'b']);
      expect(await views(page), 'the last one first').toEqual([c, a, b]);
      await reorder(page, ['b', 'a', 'c']);
      expect(await views(page), 'and then the other way round').toEqual([b, a, c]);
    });

/** Builds the page again, with something changed. */
const change = async (page: Page, height: number) => {
  await page.evaluate((height) => {
    const probe = (window as any).probe;
    probe.setState(() => (probe.height = height));
  }, height);
  await nextFrames(page);
};

for (const [scene, what] of [
  ['opens', 'a view opens at its offset over what a builder builds'],
  ['asked', 'a view goes where its first request asks over what a builder builds'],
  ['nested', 'a view waits for a builder inside a builder'],
  ['placed', 'a view waits for a custom layout to have its size'],
] as const)
  test(`${what} (#2854)`, async ({ page }) => {
    await mount(page, scene);
    await expect.poll(async () => (await views(page))[0].top).toBe(500);

    // The builder is measured with nothing in it at every build, and the view around it stays where the reader took it.
    await page.evaluate(() => (document.querySelector('#scene [data-eq-scroll]')!.scrollTop = 900));
    await nextFrames(page);
    await change(page, 2600);
    expect((await views(page))[0].top, 'built again').toBe(900);
    await page.evaluate(() => (document.getElementById('scene')!.style.width = '360px'));
    await nextFrames(page);
    expect((await views(page))[0].top, 'and in another room').toBe(900);
  });

test('a view asked past the end of what it holds stands at the end, and does not follow it (#2854)', async ({ page }) => {
  await mount(page, 'ends');
  await expect.poll(async () => (await views(page))[0].top).toBe(200);
  await change(page, 4400);
  expect((await views(page))[0].top).toBe(200);
});

test('a view around a list that replaces most of what it holds stays where it stands (#2853)', async ({ page }) => {
  await mount(page, 'around');
  await page.evaluate(() => {
    const [outer, inner] = document.querySelectorAll('#scene [data-eq-scroll]');
    inner.scrollTop = 300;
    outer.scrollTop = 1500;
  });
  await nextFrames(page);
  await change(page, 2600);
  expect((await views(page)).map((view) => view.top), 'the page, and the item that moved to its end').toEqual([1500, 300]);
});

test('a view asked to the end of a custom layout that grows in the same pass goes to its new end (#2854)', async ({ page }) => {
  await mount(page, 'grows');
  await expect.poll(async () => (await views(page))[0].top).toBe(2200);
  await change(page, 4400);
  expect((await views(page))[0].top).toBe(4200);
});

/** Two scrollers of the app's own beside a keyed list, drawn by the runtime's reconciler and sized as an app's CSS would. */
type Drawn = { shown: boolean; lines: number[]; order: string };

const draw = async (page: Page, next: Drawn) => {
  await page.evaluate(async (next) => {
    const { getReconciler } = (await import('@equantic/runtime')) as Record<string, any>;
    const node = (tag: string, id: string, children: any[] = [], attributes: object = {}) =>
      ({ tag, key: id, attributes: { id, ...attributes }, events: {}, children });
    const text = (textContent: string) => ({ tag: '#text', attributes: {}, events: {}, children: [], textContent });
    const lines = (of: string, which: number[]) => which.map((line) => node('p', `${of}-${line}`, [text(`${of} ${line}`)]));
    const tree = node('main', 'own', [
      node('section', 'arm', [node('div', 'pane', lines('pane', Array.from({ length: 40 }, (_, at) => at)))], next.shown ? {} : { hidden: '' }),
      node('div', 'log', lines('log', next.lines)),
      node('ul', 'list', [...next.order].map((id) => node('li', id, [text(id)]))),
    ]);
    const shown = (window as any).own ?? null;
    getReconciler().reconcile(document.getElementById('scene') ?? document.body, shown, tree, 0);
    (window as any).own = tree;
    for (const id of ['pane', 'log']) document.getElementById(id)!.style.cssText = 'overflow: auto; width: 300px; height: 150px; font: 16px/50px monospace;';
    for (const line of document.querySelectorAll<HTMLElement>('#own p')) line.style.margin = '0';
  }, next);
  await nextFrames(page);
};

const own = async (page: Page): Promise<Drawn> => {
  await open(page, '/');
  await hydration(page);
  await page.evaluate(() => {
    const host = document.createElement('div');
    host.id = 'scene';
    host.style.cssText = 'position: absolute; left: 300px; top: 20px; width: 480px; height: 660px; background: white;';
    document.body.appendChild(host);
  });
  const first = { shown: true, lines: Array.from({ length: 40 }, (_, at) => at), order: 'abc' };
  await draw(page, first);
  return first;
};
const stands = (page: Page, id: string) => page.evaluate((id) => document.getElementById(id)!.scrollTop, id);
const scrollTo = async (page: Page, id: string, top: number) => {
  await page.evaluate(([id, top]) => void (document.getElementById(id as string)!.scrollTop = top as number), [id, top] as const);
  await nextFrames(page);
};

test('a scroller shown again as a list is reordered stands where it stood (#2853)', async ({ page }) => {
  const first = await own(page);
  await scrollTo(page, 'pane', 300);
  await draw(page, { ...first, shown: false });
  expect(await stands(page, 'pane'), 'with no box, it says it is at its start').toBe(0);
  await draw(page, { ...first, order: 'cab' });
  expect(await stands(page, 'pane')).toBe(300);
});

test('a reorder leaves a scroller where the browser keeps the lines a reader looks at (#2853)', async ({ page }) => {
  const first = await own(page);
  await scrollTo(page, 'log', 200);
  // What each browser does with a line that comes above what is in view is its own: Safari anchors nothing.
  await draw(page, { ...first, lines: [100, ...first.lines] });
  const alone = await stands(page, 'log');
  await scrollTo(page, 'log', 200);
  await draw(page, { ...first, lines: [101, 100, ...first.lines], order: 'cab' });
  expect(await stands(page, 'log')).toBe(alone);
});
