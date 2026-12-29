import { test, expect, type Page } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { mounted, settled } from '../support/pages';

// Firefox too: a negative sticky top, sticky inside sticky and a calc() as a color-mix percentage are each engine's to lay out (#1558).

/** The page's own scroll view, which stands in the layout's: every scroll view carries the marker. */
const VIEW = '[data-eq-scroll] [data-eq-scroll]';

/**
 * The field guide's collapsing bar and pinned section headers, measured in a real browser (#1558, tasks 4.3, 5.5 and 5.6),
 * on the sample's `/field-guide`, in chromium and in firefox.
 *
 * The design leans on three CSS claims no unit test can settle, because they are the layout engine's:
 *
 * 1. A NEGATIVE `top` on a sticky element: the bar is `maxExtent` tall in flow and sticks at `Offset - CollapseExtent`, so a
 *    bar 200 tall that collapses by 144 sticks at -144.
 * 2. Sticky NESTED in sticky: the toolbar is a pinned header inside the bar's, so it stays at the viewport's start while the
 *    bar goes up, and goes with the bar's end.
 * 3. `calc(var(--eq-collapse) * 100%)` as a `color-mix` percentage, which is how the collapsed look blends a colour.
 *
 * What each offset must read is `fixtures/field-guide-collapse.json`, written once: Photon reads the same file over the same
 * screen (`TheFieldGuideCollapseTableTests`), so the two targets are held to one set of numbers and not to two that agree.
 *
 * Every top is read against the scroll view's own rectangle, the viewport's start. The offsets are set by scrolling the view
 * as a reader does, and each case waits for the runtime's fraction (`--eq-collapse`, written once a frame) to settle before it
 * reads anything that follows it, so a frame that came late is waited for and a wrong number is reported, not timed out on.
 */

type Row = {
  offset: number;
  fraction: number;
  barTop: number;
  toolbarTop: number;
  titleScale: number;
  backgroundOpacity: number;
  pinned: { family: string; top: number };
};

type Table = {
  barHeight: number;
  toolbarHeight: number;
  collapseExtent: number;
  offsets: Row[];
  pushedOff: { offset: number; header: { family: string; top: number }; next: { family: string; top: number } };
  collapsedBackgroundTop: { pin: number; parallax: number; none: number };
};

const table: Table = JSON.parse(readFileSync(join(__dirname, '..', 'fixtures', 'field-guide-collapse.json'), 'utf8'));

type Rect = { top: number; height: number; left: number; width: number };

/** What one scroll offset reads, every length from the scroll view's start. */
type Reading = {
  scrollTop: number;
  fraction: number;
  view: Rect;
  bar: Rect;
  toolbar: Rect;
  headers: Record<string, Rect>;
  titleTransform: string;
  backgroundOpacity: number;
  backgroundTop: number;
  shadows: string;
};

/** The scale of a computed `matrix(a, b, c, d, e, f)`: `a`, which is the scale when nothing rotates or skews. */
const scaleOf = (transform: string): number => {
  if (transform === 'none') return 1;
  const match = /^matrix\(([^)]*)\)$/.exec(transform);
  if (!match) throw new Error(`not a 2D matrix: ${transform}`);
  return Number(match[1].split(',')[0]);
};

/**
 * Collects what the page reports as wrong while it is used: an exception, a console error or a rejected promise would be
 * what the runtime's development overlay shows, and a measurement taken on a page that threw proves nothing.
 */
function watch(page: Page): string[] {
  const problems: string[] = [];
  page.on('pageerror', (error) => problems.push(`error: ${error.message}`));
  page.on('console', (message) => {
    if (message.type() === 'error') problems.push(`console: ${message.text()}`);
  });
  return problems;
}

async function open(page: Page): Promise<void> {
  await page.goto('/field-guide');
  await settled(page);
}

/** Scrolls the guide's own view, the surface the bar and the headers pin to. */
async function scrollTo(page: Page, offset: number): Promise<void> {
  await page.locator(VIEW).evaluate((view, top) => {
    view.scrollTop = top;
  }, offset);
}

/**
 * Scrolls to the row's offset and waits until the view has settled there, then reads. Settled is three things: the scroll is
 * where it was sent, the runtime's fraction is the table's, and every header the caller will read is BUILT. The last matters
 * after a long jump: the view builds the sections in reach when the scroll event lands, a frame after the jump, so a header
 * the previous offset left unbuilt is not in the document yet, and reading at once would measure its absence.
 */
async function measure(page: Page, row: { offset: number; fraction: number }, headers: string[] = []): Promise<Reading> {
  await scrollTo(page, row.offset);
  let reading!: Reading;
  await expect
    .poll(
      async () => {
        reading = await read(page);
        const missing = headers.filter((family) => !(family in reading.headers));
        return missing.length === 0 && Math.abs(reading.scrollTop - row.offset) < 0.5 && Math.abs(reading.fraction - row.fraction) < 0.001;
      },
      { message: `the view settled at ${row.offset}, with ${headers.join(', ') || 'no header'} built and the fraction ${row.fraction}` },
    )
    .toBe(true);
  return reading;
}

/**
 * Reads the guide as the browser has laid it out. The elements are found by what the realizer writes: the bar is the header
 * that collapses (`data-eq-collapse`), the toolbar the header pinned inside it, the title the box around the page's one level-1
 * heading, and the background the box the bar's stack draws first.
 */
function read(page: Page): Promise<Reading> {
  return page.locator(VIEW).evaluate((view): Reading => {
    const viewRect = view.getBoundingClientRect();
    const rect = (element: Element): Rect => {
      const box = element.getBoundingClientRect();
      return { top: box.top - viewRect.top, height: box.height, left: box.left - viewRect.left, width: box.width };
    };
    const bar = view.querySelector<HTMLElement>('[data-eq-collapse]')!;
    const toolbar = bar.querySelector('[data-eq-pinned]')!;
    const barBox = bar.firstElementChild!;
    // The bar's box holds a stack: the background's wrapper and the column of the toolbar and the title. The wrapper holds the
    // box that cuts the background at the bar's edges, and that one the box that states the background's collapsed look,
    // which is the one that fades and moves.
    const background = barBox.firstElementChild!.firstElementChild!.firstElementChild!.firstElementChild!;
    const title = bar.querySelector('h1')!.parentElement!;
    // The chain is the tree `SliverAppBar.Build` writes, and nothing the realizer marks: a change of that tree must fail here,
    // naming the chain, and not read the toolbar's column or the title's box as the background.
    if (background.contains(title) || background.querySelector('[data-eq-pinned]') || background.getBoundingClientRect().height !== bar.getBoundingClientRect().height)
      throw new Error('the bar\'s first box is not the background: the bar\'s tree is not the one this chain reads');
    const headers: Record<string, Rect> = {};
    for (const heading of view.querySelectorAll('h2')) headers[heading.textContent ?? ''] = rect(heading.closest('[data-eq-pinned]')!);
    return {
      scrollTop: view.scrollTop,
      fraction: Number(bar.style.getPropertyValue('--eq-collapse')),
      view: rect(view),
      bar: rect(bar),
      toolbar: rect(toolbar),
      headers,
      titleTransform: getComputedStyle(title).transform,
      backgroundOpacity: Number(getComputedStyle(background).opacity),
      backgroundTop: rect(background).top,
      shadows: getComputedStyle(barBox).boxShadow,
    };
  });
}

const near = (value: number, expected: number, what: string) =>
  expect(value, what).toBeCloseTo(expected, 0);

test.describe('the field guide, measured in the browser', () => {
  test('the bar goes up by its collapse and stops, and the toolbar stays at the viewport\'s start at every offset', async ({ page }) => {
    const problems = watch(page);
    await open(page);

    for (const row of table.offsets) {
      const reading = await measure(page, row);
      const at = `scrolled to ${row.offset}`;

      // Claim 1: a negative sticky `top`. The bar is in flow at the start, goes up with the content by the offset, and sticks at
      // -144: sticky read as the arithmetic says it does.
      near(reading.bar.top, row.barTop, `the bar's top, ${at}`);
      near(reading.bar.height, table.barHeight, `the bar's height, ${at}`);
      near(reading.bar.width, reading.view.width, `the bar spans the view, ${at}`);

      // Claim 2: sticky nested in sticky. The toolbar is inside the bar that is going up, and it is at the viewport's start.
      near(reading.toolbar.top, row.toolbarTop, `the toolbar's top, ${at}`);
      near(reading.toolbar.height, table.toolbarHeight, `the toolbar's height, ${at}`);
      near(reading.toolbar.width, reading.view.width, `the toolbar spans the view, ${at}`);
    }
    expect(problems).toEqual([]);
  });

  test('a section header pins under the toolbar, and the next one pushes it off at its section\'s end', async ({ page }) => {
    const problems = watch(page);
    await open(page);

    for (const row of table.offsets) {
      const reading = await measure(page, row, [row.pinned.family]);
      const at = `scrolled to ${row.offset}`;

      near(reading.headers[row.pinned.family]?.top ?? Number.NaN, row.pinned.top, `${row.pinned.family}'s header, ${at}`);
      // The one that is pinned is never above the line the bar's minimum leaves (the toolbar's 56) unless it is being pushed.
      if (row.offset >= table.collapseExtent) expect(row.pinned.top).toBe(table.toolbarHeight);
    }

    // The end of Mammals' section: its header is held above the line it pins at by the section's end, and the next family's
    // header is right under it, which is what a section pushing the one before it off looks like.
    const pushed = table.pushedOff;
    const reading = await measure(page, { offset: pushed.offset, fraction: 1 }, [pushed.header.family, pushed.next.family]);
    near(reading.headers[pushed.header.family]?.top ?? Number.NaN, pushed.header.top, `${pushed.header.family}'s header, pushed off`);
    expect(pushed.header.top, 'the pushed header is above the line it pins at').toBeLessThan(table.toolbarHeight);
    near(reading.headers[pushed.next.family]?.top ?? Number.NaN, pushed.next.top, `${pushed.next.family}'s header, pushing`);
    near(
      reading.headers[pushed.next.family].top - reading.headers[pushed.header.family].top,
      reading.headers[pushed.header.family].height,
      'the next header is right under the one it pushes',
    );
    expect(problems).toEqual([]);
  });

  test('a section header pushed off goes under the toolbar it was pinned below, all across it', async ({ page }) => {
    const problems = watch(page);
    await open(page);

    // Mammals' header is pushed up to 32, so its first 24 points stand in the toolbar's band (0 to 56), where the bar is
    // what a reader sees and presses. Both were drawn at one number, and the later in the document won (#2337).
    const pushed = table.pushedOff;
    await measure(page, { offset: pushed.offset, fraction: 1 }, [pushed.header.family, pushed.next.family]);
    const y = (pushed.header.top + table.toolbarHeight) / 2;
    const topmost = await page.locator(VIEW).evaluate((view, at) => {
      const box = view.getBoundingClientRect();
      const toolbar = view.querySelector('[data-eq-collapse] [data-eq-pinned]')!;
      const header = Array.from(view.querySelectorAll('h2')).find((h) => h.textContent === at.family)!.closest('[data-eq-pinned]')!;
      const band = header.getBoundingClientRect();
      return {
        overlaps: band.top < box.top + at.y && band.bottom > box.top + at.y,
        inTheBar: [0.02, 0.1, 0.3, 0.5, 0.7, 0.9, 0.98].map((x) => {
          const hit = document.elementFromPoint(box.left + view.clientWidth * x, box.top + at.y);
          return toolbar.closest('[data-eq-collapse]')!.contains(hit);
        }),
      };
    }, { y, family: pushed.header.family });

    expect(topmost.overlaps, 'the pushed header stands in the band that is read').toBe(true);
    expect(topmost.inTheBar, 'the topmost element across the band is the bar').toEqual(Array(7).fill(true));
    expect(problems).toEqual([]);
  });

  test('a menu open inside a pushed section header is over the toolbar, and its header stays under it', async ({ page }) => {
    const problems = watch(page);
    await open(page);
    const pushed = table.pushedOff;
    await measure(page, { offset: pushed.offset, fraction: 1 }, [pushed.header.family, pushed.next.family]);

    // Written by hand, with the classes the lowering gives a menu that opens upward, and placed as the runtime places
    // every open panel when the window changes size: in the browser's top layer (#2806). A header is a stacking context,
    // so in the page a menu written inside one that is under the bar would be under it too.
    await page.locator(VIEW).evaluate((view, family) => {
      const header = Array.from(view.querySelectorAll('h2')).find((h) => h.textContent === family)!.closest('[data-eq-pinned]')!;
      const host = document.createElement('div');
      host.id = 'pushed-menu';
      host.className = 'eq-anchorhost eq-box';
      host.innerHTML = '<div class="eq-box" data-control></div><div class="eq-anchor-panel eq-anchor-t-start"><div class="eq-box" data-layer></div></div>';
      Object.assign(host.querySelector<HTMLElement>('[data-control]')!.style, { width: '80px', height: '16px' });
      Object.assign(host.querySelector<HTMLElement>('[data-layer]')!.style, { width: '80px', height: '60px' });
      header.appendChild(host);
      window.dispatchEvent(new Event('resize'));
    }, pushed.header.family);

    // Read where the pushed header stands in the bar's band: beside the menu, the bar is over the header.
    const read = () => page.locator(VIEW).evaluate((view, at) => {
      const box = view.getBoundingClientRect();
      const bar = view.querySelector('[data-eq-collapse]')!;
      const layer = document.querySelector('#pushed-menu [data-layer]')!.getBoundingClientRect();
      const y = box.top + at;
      const on = (x: number) => {
        const hit = document.elementFromPoint(x, y);
        if (hit?.closest('#pushed-menu [data-layer]')) return 'the menu';
        return bar.contains(hit) ? 'the bar' : hit?.outerHTML.slice(0, 80);
      };
      return {
        inTheMenu: layer.top < y && y < layer.bottom,
        onTheMenu: on(layer.left + 40),
        besideIt: on(box.left + view.clientWidth * 0.9),
      };
    }, (pushed.header.top + table.toolbarHeight) / 2);
    await expect.poll(read).toEqual({ inTheMenu: true, onTheMenu: 'the menu', besideIt: 'the bar' });
    expect(problems).toEqual([]);
  });

  test('a tooltip of a pushed section header is over the toolbar, and under it once Escape hides it', async ({ page }) => {
    const problems = watch(page);
    await open(page);
    const pushed = table.pushedOff;
    await measure(page, { offset: pushed.offset, fraction: 1 }, [pushed.header.family, pushed.next.family]);

    // Written by hand, as the menu above, with the classes the lowering gives a tooltip that opens upward: at rest its
    // panel carries an atomic class that hides it, written here as a class of no more weight.
    const point = await page.locator(VIEW).evaluate((view, family) => {
      const header = Array.from(view.querySelectorAll('h2')).find((h) => h.textContent === family)!.closest('[data-eq-pinned]')!;
      const host = document.createElement('div');
      host.id = 'pushed-tooltip';
      host.className = 'eq-anchorhost eq-hoverreveal eq-box';
      host.innerHTML = `<button class="eq-box" data-control></button><div class="eq-anchor-panel eq-anchor-t-start" data-panel><div class="eq-box" data-layer></div></div>`;
      const control = host.querySelector<HTMLElement>('[data-control]')!;
      host.querySelector<HTMLElement>('[data-panel]')!.classList.add('hidden-at-rest');
      const sheet = new CSSStyleSheet();
      sheet.replaceSync('.hidden-at-rest { visibility: hidden }');
      document.adoptedStyleSheets.push(sheet);
      Object.assign(control.style, { width: '80px', height: '16px' });
      Object.assign(host.querySelector<HTMLElement>('[data-layer]')!.style, { width: '80px', height: '60px' });
      header.appendChild(host);
      // In the panel, and in the bar's band: the panel stands on the control, which is under the bar.
      const place = control.getBoundingClientRect();
      return { x: place.left + 40, y: view.getBoundingClientRect().top + 44, top: place.top };
    }, pushed.header.family);
    expect(point.y, 'the point is in the panel').toBeLessThan(point.top);
    expect(point.y, 'the point is in the panel').toBeGreaterThan(point.top - 60);

    const control = page.locator('#pushed-tooltip [data-control]');
    const topmost = () => page.evaluate(({ x, y }) => {
      const hit = document.elementFromPoint(x, y);
      if (hit?.closest('#pushed-tooltip [data-layer]')) return 'the tooltip';
      return hit?.closest('[data-eq-collapse]') ? 'the bar' : hit?.outerHTML.slice(0, 80);
    }, point);

    await expect.poll(topmost, 'at rest').toBe('the bar');
    await control.evaluate((element: HTMLElement) => element.focus({ preventScroll: true }));
    await expect.poll(topmost, 'shown').toBe('the tooltip');
    await page.keyboard.press('Escape');
    // The control keeps the focus, and the bar is what a reader sees there all the same.
    await expect.poll(topmost, 'dismissed').toBe('the bar');
    await expect(control).toBeFocused();
    expect(problems).toEqual([]);
  });

  test('the title scales from 1.5 to 1 and the background fades from 1 to 0 with the collapse', async ({ page }) => {
    const problems = watch(page);
    await open(page);

    for (const row of table.offsets) {
      const reading = await measure(page, row);
      const at = `scrolled to ${row.offset}`;

      expect(scaleOf(reading.titleTransform), `the title's computed scale, ${at}`).toBeCloseTo(row.titleScale, 3);
      expect(reading.backgroundOpacity, `the background's computed opacity, ${at}`).toBeCloseTo(row.backgroundOpacity, 3);
    }
    expect(problems).toEqual([]);
  });

  test('a colour blends by the fraction: calc(var() * 100%) is a color-mix percentage', async ({ page }) => {
    const problems = watch(page);
    await open(page);

    // The bar's collapsed elevation is a shadow whose colour the lowering writes as `color-mix(in srgb, <colour> calc(var(--eq-collapse) * 100%), transparent)`.
    // If a browser refused the percentage, the declaration would be dropped and the shadow would be missing at every offset. The
    // blend is premultiplied: the colour keeps its channels and its alpha is the fraction of the colour's own.
    const alphaOf = (shadows: string): number => {
      // The last shadow of the list is the elevation's: the first is the ring's, transparent, which the box always carries.
      const match = /color\(srgb [^/]*\/ ([\d.]+)\) [^,]*$/.exec(shadows);
      if (!match) throw new Error(`no shadow colour in: ${shadows}`);
      return Number(match[1]);
    };
    const full = alphaOf((await measure(page, { offset: 2000, fraction: 1 })).shadows);
    expect(full, 'the elevation is drawn once the bar has collapsed').toBeGreaterThan(0.05);

    for (const row of table.offsets.slice(0, 3)) {
      const reading = await measure(page, row);
      expect(alphaOf(reading.shadows), `the shadow's alpha, scrolled to ${row.offset}`).toBeCloseTo(full * row.fraction, 2);
    }
    expect(problems).toEqual([]);
  });
});

test.describe('the flexible space\'s background, by CollapseMode', () => {
  /**
   * The sample draws one mode, the default (parallax). The other two are driven through the product's own lowering and not
   * through a stylesheet written here: the page's import map names the runtime's modules, so the test imports the transpiled
   * `SliverAppBar`, `FlexibleSpaceBar` and `CustomScrollView` the page itself runs, builds the same tree the sample builds with
   * the mode it asks for, and mounts it with the runtime's own `StatefulComponent.mount`, in the page's own stylesheet.
   * What it reads is the browser's layout of what the runtime lowered. The parallax mount is the control: it must read what the
   * real screen reads, or the harness would be measuring itself.
   */
  async function probed(
    page: Page,
    mode: 'pin' | 'parallax' | 'none',
    row: { offset: number; fraction: number } = table.offsets.at(-1)!,
  ): Promise<{ barTop: number; backgroundTop: number; opacity: number; barTakes: number[] }> {
    await mounted(
      page,
      async ({ mode, offset }) => {
        const runtime = await import('@equantic/runtime');
        const { CustomScrollView } = await import('@equantic/runtime/CustomScrollView.js');
        const { SliverAppBar } = await import('@equantic/runtime/SliverAppBar.js');
        const { FlexibleSpaceBar } = await import('@equantic/runtime/FlexibleSpaceBar.js');
        const { SliverList } = await import('@equantic/runtime/SliverList.js');
        const { StatefulComponent, Box, BoxStyle, Text, SizeValue } = runtime as Record<string, any>;

        class Guide extends StatefulComponent {
          build() {
            return new CustomScrollView(
              [
                new SliverAppBar(
                  new Text('Field guide'),
                  null,
                  null,
                  new FlexibleSpaceBar(new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill }), null), mode),
                  200,
                  true,
                ),
                new SliverList(100, (row: number) => new Text(`Species ${row}`, 'bodyM'), 56),
              ],
              { width: SizeValue.fill, height: SizeValue.fixed(560) },
            );
          }
        }
        const host = document.createElement('div');
        host.id = 'collapse-mode-probe';
        host.style.cssText = 'position: fixed; left: 0; top: 0; width: 720px; z-index: 99999; background: white;';
        document.body.appendChild(host);
        new Guide().mount(host);
        await new Promise((resolve) => setTimeout(resolve, 300));
        (host.querySelector('[data-eq-scroll]') as HTMLElement).scrollTop = offset;
      },
      { mode, offset: row.offset },
    );
    const probe = page.locator('#collapse-mode-probe');
    const bar = probe.locator('[data-eq-collapse]');
    await expect
      .poll(() => bar.evaluate((element) => Number((element as HTMLElement).style.getPropertyValue('--eq-collapse'))), {
        message: `the fraction of the ${mode} bar, scrolled to ${row.offset}`,
      })
      .toBeCloseTo(row.fraction, 3);
    return probe.locator('[data-eq-scroll]').evaluate((view) => {
      const viewTop = view.getBoundingClientRect().top;
      const bar = view.querySelector('[data-eq-collapse]')!;
      // The bar's box, its stack, the stack's first child (the background's wrapper), the box that cuts it at the bar's edges
      // and the box that states the look.
      const background = bar.firstElementChild!.firstElementChild!.firstElementChild!.firstElementChild!.firstElementChild!;
      if (background.querySelector('h1, [data-eq-pinned]')) throw new Error('the bar\'s first box is not the background: the bar\'s tree is not the one this chain reads');
      // The points down the view whose press would be the bar's, the background's among them.
      const { left, height } = view.getBoundingClientRect();
      const barTakes: number[] = [];
      for (let y = 1; y < height; y += 2) if (bar.contains(document.elementFromPoint(left + 400, viewTop + y))) barTakes.push(y);
      return {
        barTop: bar.getBoundingClientRect().top - viewTop,
        backgroundTop: background.getBoundingClientRect().top - viewTop,
        opacity: Number(getComputedStyle(background).opacity),
        barTakes,
      };
    });
  }

  for (const mode of ['pin', 'parallax', 'none'] as const) {
    test(`a row under the bar takes its press while a ${mode} background moves behind it`, async ({ page }) => {
      const problems = watch(page);
      await open(page);

      // Halfway through the collapse the background is half transparent, and past it nothing of it shows: at neither may the
      // bar take a press under its own end.
      for (const row of [table.offsets.find((each) => each.fraction === 0.5)!, table.offsets.at(-1)!]) {
        const drawn = await probed(page, mode, row);
        expect(drawn.barTop, `the bar's top, scrolled to ${row.offset}`).toBeCloseTo(row.barTop, 1);
        expect(drawn.barTakes.length, 'the bar takes the presses inside it').toBeGreaterThan(20);
        expect(Math.max(...drawn.barTakes), `the last point the bar takes, scrolled to ${row.offset}`).toBeLessThan(
          drawn.barTop + table.barHeight,
        );
        await page.locator('#collapse-mode-probe').evaluate((host) => host.remove());
      }
      expect(problems).toEqual([]);
    });
  }

  test('fully collapsed, the background is drawn at -C under Pin, -C/4 under Parallax and 0 under None', async ({ page }) => {
    const problems = watch(page);
    await open(page);

    // The control: what the sample's own screen (parallax) draws is what the mount of the same mode draws.
    const real = await measure(page, table.offsets.at(-1)!);
    expect(real.backgroundTop, 'the sample draws parallax').toBeCloseTo(table.collapsedBackgroundTop.parallax, 1);

    for (const mode of ['pin', 'parallax', 'none'] as const) {
      const drawn = await probed(page, mode);
      expect(drawn.barTop, `the ${mode} bar is collapsed and stuck at -C`).toBeCloseTo(-table.collapseExtent, 1);
      expect(drawn.backgroundTop, `the ${mode} background's drawn top, from the viewport's start`).toBeCloseTo(
        table.collapsedBackgroundTop[mode],
        1,
      );
      // Every mode fades the background to nothing once the bar has collapsed.
      expect(drawn.opacity, `the ${mode} background's opacity`).toBeCloseTo(0, 3);
      await page.locator('#collapse-mode-probe').evaluate((host) => host.remove());
    }
    expect(problems).toEqual([]);
  });
});
