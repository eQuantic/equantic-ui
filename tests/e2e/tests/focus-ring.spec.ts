import { test, expect, type Page } from '@playwright/test';
import { hydration, nextFrames, open } from '../support/pages';

/**
 * A control that fills a box that clips shows its focus ring (#2807), in the dashboard's own page, with its stylesheet and
 * its runtime: the boxes are put into the page, and what is read is the picture. A ring outside the control is cut whole
 * there, and a ring on the control's child is under what the child holds, which no computed style says.
 */
// Firefox too: what a box clips of an outline, and what is measured of it, is each engine's own (#2807).

const FOCUS = 'rgb(255, 0, 0)';
const SURFACE = 'rgb(0, 255, 0)';

/** How many pixels of the picture are of the ring's two colours. */
interface Ring {
  focus: number;
  surface: number;
}

/** What a control holds: a filled box, a picture, and a picture under a layer placed over it. */
const CONTENTS: Record<string, string> = {
  'a filled box': '<div style="width:100%;height:100%;background:#888"></div>',
  'a picture': `<img alt="" style="display:block;width:100%;height:100%" src="data:image/svg+xml,${encodeURIComponent(
    '<svg xmlns="http://www.w3.org/2000/svg" width="300" height="200"><rect width="300" height="200" fill="#888"/></svg>',
  )}">`,
  'a picture under a layer':
    '<div style="position:relative;width:100%;height:100%;background:#888"><div style="position:absolute;inset:0;z-index:5;background:#777"></div></div>',
};

const CONTROLS: Record<string, (content: string) => string> = {
  'A Pressable': (content) =>
    `<button class="eq-press eq-pressable" id="control" style="width:100%;height:100%">${content}</button>`,
  'A Link': (content) => `<a class="eq-link" id="control" href="/board" style="height:100%;pointer-events:auto">${content}</a>`,
  // What the browser rings itself: a row of tabs or a table.
  'A stop of its own': (content) =>
    `<div role="tablist" tabindex="0" id="control" style="position:relative;width:100%;height:100%;overflow:hidden">${content}</div>`,
};

/** Puts `control` in a box of 300 by 200 at (100, 100) with `style`, over the page, and Tab on it. */
async function focus(page: Page, control: string, style: string): Promise<void> {
  await page.goto('/gestures');
  await page.waitForLoadState('networkidle');
  await page.evaluate(
    ([html, css, focusColour, surfaceColour]) => {
      document.documentElement.style.setProperty('--eq-color-focus', focusColour);
      document.documentElement.style.setProperty('--eq-color-surface', surfaceColour);
      const host = document.createElement('div');
      host.id = 'host';
      host.style.cssText = 'position:fixed;inset:0;z-index:99999;background:#fff';
      host.innerHTML = `<button id="before" style="position:absolute;top:0;left:0">Before</button>
        <div style="position:absolute;left:100px;top:100px;width:300px;height:200px;${css}">${html}</div>`;
      document.body.append(host);
      document.getElementById('before')!.focus();
    },
    [control, style, FOCUS, SURFACE],
  );
  await page.keyboard.press('Tab');
  expect(await page.evaluate(() => document.activeElement?.id)).toBe('control');
}

/** The ring's pixels in a picture of the box and 10 units around it. */
async function ringOf(page: Page): Promise<Ring> {
  const png = await page.screenshot({ clip: { x: 90, y: 90, width: 320, height: 220 }, animations: 'disabled' });
  return page.evaluate(async (source) => {
    const image = new Image();
    image.src = source;
    await image.decode();
    const canvas = document.createElement('canvas');
    canvas.width = image.width;
    canvas.height = image.height;
    const context = canvas.getContext('2d')!;
    context.drawImage(image, 0, 0);
    const { data } = context.getImageData(0, 0, canvas.width, canvas.height);
    const ring = { focus: 0, surface: 0 };
    for (let i = 0; i < data.length; i += 4) {
      if (data[i] > 240 && data[i + 1] < 15 && data[i + 2] < 15) ring.focus++;
      if (data[i] < 15 && data[i + 1] > 240 && data[i + 2] < 15) ring.surface++;
    }
    return ring;
  }, `data:image/png;base64,${png.toString('base64')}`);
}

for (const [control, made] of Object.entries(CONTROLS)) {
  for (const [content, html] of Object.entries(CONTENTS)) {
    test(`${control} that fills a box that clips shows its whole ring over ${content}`, async ({ page }) => {
      await focus(page, made(html), 'overflow:hidden;border-radius:16px');

      const ring = await ringOf(page);
      // Two lines of two units around 300 by 200 with corners of 16: 2 * (300 + 200 - 4 * 16) * 2 of straight edge each.
      expect(ring.focus).toBeGreaterThan(1744);
      expect(ring.surface).toBeGreaterThan(1700);
    });
  }
}

test('A Pressable with room around it keeps its ring outside, and nothing over what it holds', async ({ page }) => {
  await focus(page, CONTROLS['A Pressable'](CONTENTS['a filled box']), '');

  expect(await page.locator('#control').getAttribute('data-eq-ring')).toBeNull();
  const ring = await ringOf(page);
  // Outside, the two lines go around 304 by 204 and 308 by 208.
  expect(ring.surface).toBeGreaterThan(2000);
  expect(ring.focus).toBeGreaterThan(2000);
});

/** A picture that follows the theme's mode is two images, one of them hidden, in a wrapper that draws no box. */
const FOLLOWING = `<div style="display:contents"><img alt="" style="display:none">${CONTENTS['a picture']}</div>`;

test('A Pressable whose child draws no box shows its ring around what is in it, inside a clip and out of one', async ({ page }) => {
  await focus(page, CONTROLS['A Pressable'](FOLLOWING), 'overflow:hidden;border-radius:16px');
  expect((await ringOf(page)).focus).toBeGreaterThan(1744);

  await page.locator('#host').evaluate((host) => host.remove());
  await focus(page, CONTROLS['A Pressable'](FOLLOWING), '');
  const ring = await ringOf(page);
  expect(ring.surface).toBeGreaterThan(2000);
  expect(ring.focus).toBeGreaterThan(2000);
});

test('A ring around what a Pressable holds makes nothing scroll', async ({ page }) => {
  // At the end of a strip with room at its start, the ring stays around it, cut at the two sides that meet.
  await focus(page, `<div id="strip" tabindex="-1" style="box-sizing:border-box;width:300px;height:200px;padding:20px 0 0 20px;overflow:auto">`
    + `${CONTROLS['A Pressable'](FOLLOWING).replace('style="', 'style="display:block;')}</div>`, '');
  expect(await page.locator('#control').getAttribute('data-eq-ring')).toBe('around');
  expect(await page.locator('#strip').evaluate((strip) => [strip.scrollWidth, strip.scrollHeight])).toEqual([300, 200]);
});

for (const border of [0, 1, 2]) {
  test(`A stop that clips itself, with a border of ${border}, shows its whole ring`, async ({ page }) => {
    // An item sorted by the keyboard, whose child is a box that clips what it holds.
    await focus(page, `<div tabindex="0" id="control" style="box-sizing:border-box;width:100%;height:100%;overflow:hidden;`
      + `border-radius:12px;border:${border}px solid #333">${CONTENTS['a filled box']}</div>`, 'overflow:hidden');

    const ring = await ringOf(page);
    expect(ring.focus).toBeGreaterThan(1744);
    expect(ring.surface).toBeGreaterThan(1700);
  });
}

for (const [holding, inside] of Object.entries({
  'nothing more': '',
  'a tooltip at rest': '<div class="eq-anchorhost eq-hoverreveal"><i>i</i><div class="eq-anchor-panel" style="visibility:hidden">Help</div></div>',
})) {
  test(`A row that holds ${holding}, half under a pinned header, has its ring under it too`, async ({ page }) => {
    await focus(page, `<div id="list" tabindex="-1" style="width:300px;height:200px;overflow:auto"><div id="header" style="position:sticky;top:0;`
      + `z-index:100;height:56px;background:#88f"></div><button class="eq-press eq-pressable" id="control" style="display:block;width:100%;height:60px">`
      + `<div style="width:100%;height:100%;background:#888">${inside}</div></button><div style="height:600px"></div></div>`, '');
    await page.locator('#list').evaluate((list) => (list.scrollTop = 30));

    // The two ends of the row that are seen, and its lower edge: the upper one is under the header.
    const { focus: seen } = await ringOf(page);
    expect(seen).toBeGreaterThan(2 * 300);
    expect(seen).toBeLessThan(2 * (300 + 2 * 34));
  });
}

test('A picture that is a stop of its own shows its ring', async ({ page }) => {
  // An item sorted by the keyboard, whose child is an image.
  await focus(page, CONTENTS['a picture'].replace('<img ', '<img tabindex="0" id="control" '), 'overflow:hidden;border-radius:16px');

  expect((await ringOf(page)).focus).toBeGreaterThan(1700);
});

test('A control drawn larger than it is laid out shows its ring on what the box leaves of it', async ({ page }) => {
  await focus(page, `<div style="width:100%;height:100%;transform:scale(1.5)">${CONTROLS['A Pressable'](CONTENTS['a filled box'])}</div>`,
    'overflow:hidden');

  // Drawn 450 by 300 around the middle of the box, 75 of it is cut at each side and 50 above and below: 50 and 33.33 of its own.
  const inset = await page.locator('#control').evaluate((element) => element.style.getPropertyValue('--eq-ring-inset'));
  expect(inset).toBe('33.33px 50px 33.33px 50px');
  expect((await ringOf(page)).focus).toBeGreaterThan(1744);
});

test('A row that a list scrolls into view is rung where it comes to stand', async ({ page }) => {
  const rows = Array.from({ length: 8 }, (_, i) =>
    `<button class="eq-press eq-pressable" ${i === 7 ? 'id="control"' : 'tabindex="-1"'} style="flex:none;width:100%;height:60px">
      ${CONTENTS['a filled box']}</button>`).join('');
  // Firefox makes a scrolling box a stop of its own.
  await focus(page, `<div tabindex="-1" style="height:200px;overflow:auto;border-radius:16px;outline:none">
    <div style="display:flex;flex-direction:column">${rows}</div></div>`, '');

  // The last row ends the list, whose two lower corners are round.
  const radius = await page.locator('#control').evaluate((element) => element.style.getPropertyValue('--eq-ring-radius'));
  expect(radius).toBe('0px 0px 16px 16px');
  const ring = await ringOf(page);
  expect(ring.focus).toBeGreaterThan(2 * (270 + 50 + 230 + 50));
});

const insetOf = (page: Page): Promise<string> =>
  page.locator('#control').evaluate((element) => element.style.getPropertyValue('--eq-ring-inset'));

test('A row half scrolled out of a list that fills the window has the ring it had whole', async ({ page }) => {
  await focus(page, CONTROLS['A Pressable'](CONTENTS['a filled box']), '');
  // Tab was the last key, so a focus the page gives next shows its ring.
  await page.locator('#host').evaluate((host) => {
    host.innerHTML = `<div tabindex="-1" style="position:absolute;inset:0;overflow:auto">
      <button class="eq-press eq-pressable" id="control" style="width:100%;height:120px"><div style="height:100%;background:#888"></div></button>
      <div style="height:3000px"></div></div>`;
    host.firstElementChild!.scrollTop = 60;
    document.getElementById('control')!.focus({ preventScroll: true });
  });

  expect(await insetOf(page)).toBe('0px 0px 0px 0px');
});

test('A box that clips and is drawn smaller than it is laid out leaves its control the whole ring', async ({ page }) => {
  await focus(page, CONTROLS['A Pressable'](CONTENTS['a filled box']), 'overflow:hidden;border:2px solid #888;transform:scale(0.5)');

  expect(await insetOf(page)).toBe('0px 0px 0px 0px');
});

test('A cell its table brings into view as it takes the focus is rung where it comes to stand', async ({ page }) => {
  await page.addInitScript(() => document.addEventListener('focusin', (event) => {
    // What a table does with its band, heard by the table, which stands under the page.
    const band = (event.target as Element).closest<HTMLElement>('[data-band]');
    if (band) band.style.transform = 'translateX(-200px)';
  }, true));
  await focus(page, `<div data-band style="width:500px;height:100%">
    <div style="width:300px;height:100%;margin-left:200px">${CONTROLS['A Pressable'](CONTENTS['a filled box'])}</div></div>`, 'overflow:clip');

  expect(await insetOf(page)).toBe('0px 0px 0px 0px');
});

test('A menu that opens in a control with its ring inside is over the page, and a press outside reaches its scrim', async ({ page }) => {
  await focus(page, CONTROLS['A stop of its own'](CONTENTS['a filled box']).replace('overflow:hidden', ''), '');
  await page.locator('#host').evaluate((host) => {
    // From one side of the window to the other, over a page that places a layer of its own.
    host.innerHTML = `<div role="tree" tabindex="0" id="control" style="position:absolute;left:0;right:0;top:100px;height:200px">
        <div style="height:100%;background:#888"></div></div>
      <div id="layer" style="position:absolute;left:0;right:0;top:300px;height:200px;z-index:5;background:#ccc"></div>`;
    document.getElementById('control')!.focus();
  });
  expect(await page.locator('#control').getAttribute('data-eq-ring')).toBe('over');

  await page.locator('#control').evaluate((control) => control.insertAdjacentHTML('beforeend',
    `<div style="position:absolute;left:100px;bottom:0"><div class="eq-anchor-scrim" id="scrim"></div>
      <div class="eq-anchor-panel" id="panel" style="top:0;width:120px;height:80px;background:#fff"></div></div>`));

  expect(await page.evaluate(() => [[150, 340], [500, 340]].map(([x, y]) => document.elementFromPoint(x, y)?.id))).toEqual(['panel', 'scrim']);
});

for (const asks of [false, true])
  test(`A control as wide as the box that clips its panel's anchor has its ring outside, over the page${asks ? ', given the focus as the panel opens' : ''}`, async ({ page }) => {
    await open(page, '/');
    await hydration(page);
    await page.evaluate(async (asks) => {
      const { StatefulComponent, Text, SizeValue, Column, Box, BoxStyle, Pressable, Anchored, getPhotonTheme } =
        (await import('@equantic/runtime')) as Record<string, any>;
      const { Focus, FocusScope } = (await import(`@equantic/runtime/${'focus-nodes'}.js`)) as Record<string, any>;
      class Card extends StatefulComponent {
        open = false;
        build() {
          const filled = (height: number, words: string) => new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fixed(height), background: getPhotonTheme().surface }), new Text(words));
          const opener = new Pressable(filled(40, 'Open'), () => this.setState(() => (this.open = true)));
          const inside = new Pressable(filled(40, 'Inside'), () => {});
          const panel = new Box(new BoxStyle({ width: SizeValue.fixed(300), height: SizeValue.fixed(80), background: getPhotonTheme().surface }),
            asks ? new FocusScope(new Focus(inside, null, true)) : inside);
          return new Box(new BoxStyle({ width: SizeValue.fixed(300), height: SizeValue.fixed(40), clip: true }),
            new Anchored(opener, panel, 'bottomStart', null, 20, this.open));
        }
      }
      const host = document.createElement('div');
      host.id = 'scene';
      host.style.cssText = 'position: absolute; left: 100px; top: 100px; width: 300px; height: 300px; z-index: 9; background: white;';
      document.body.appendChild(host);
      new Card().mount(host);
    }, asks);
    await page.locator('#scene').getByRole('button', { name: 'Open' }).focus();
    await page.keyboard.press('Enter');
    const inside = page.locator('#scene').getByRole('button', { name: 'Inside' });
    await expect(inside).toBeVisible();
    await nextFrames(page);
    if (!asks) await page.keyboard.press('Tab');
    await expect(inside).toBeFocused();
    await nextFrames(page);

    expect(await inside.evaluate((control) => ({
      over: control.closest('.eq-anchor-panel')!.matches(':popover-open'),
      ring: control.getAttribute('data-eq-ring'),
      drawn: getComputedStyle(control.firstElementChild!).boxShadow.includes('4px'),
    }))).toEqual({ over: true, ring: null, drawn: true });
  });

test('A list that is a stop of its own keeps its ring while it scrolls', async ({ page }) => {
  await focus(page, `<div tabindex="0" id="control" style="height:100%;overflow:auto">
    <div style="height:900px;background:#888"></div></div>`, 'overflow:hidden;border-radius:16px');
  await page.locator('#control').evaluate((element) => element.scrollTo(0, 300));

  // Its one line of the ring, whole, which the list does not carry away with what it holds.
  expect((await ringOf(page)).focus).toBeGreaterThan(1700);
});

test('A stop whose styles say how its focus looks keeps what they say', async ({ page }) => {
  await focus(page, '<div tabindex="0" id="control" style="height:100%;outline:none"></div>', 'overflow:hidden');

  expect(await ringOf(page)).toEqual({ focus: 0, surface: 0 });
});
