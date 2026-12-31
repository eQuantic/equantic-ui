import { expect, test, type Page } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { hydration, mounted, nextFrames, open, settled } from '../support/pages';

// Firefox too: how a stretched item of a grid takes a height of 100% is each engine's own answer (#2590).

/**
 * A `Flexible`'s share is a slot its child fills on both axes unless the child states a size (#2590), measured in a real
 * browser on the sample's `/shares`: as the server wrote the page, with no script (the C# lowering), and hydrated (its
 * TypeScript twin). jsdom lays nothing out, so no unit test can say where a box is.
 *
 * What each case must read is `fixtures/flexible-shares.json`, written once: Photon lays the same screen out against the same
 * table (`AFlexiblesChildFillsItsShareTests`).
 */
const table: { cases: Record<string, string[]> } = JSON.parse(
  readFileSync(join(__dirname, '..', 'fixtures', 'flexible-shares.json'), 'utf8'),
);

/** The painted boxes of every case, each as left, top, width and height from its frame's corner. */
function painted(page: Page, names: string[]): Promise<Record<string, string[]>> {
  return page.evaluate((names) => {
    const round = (value: number) => Math.round(value * 10) / 10;
    const read: Record<string, string[]> = {};
    for (const name of names) {
      const label = [...document.querySelectorAll('span, p, div')].find(
        (element) => element.childElementCount === 0 && element.textContent === name,
      );
      const frame = label?.nextElementSibling;
      if (!label || !frame) throw new Error(`no frame is labelled ${name}`);
      // The painted boxes are filled with the colour the label is written in, the theme's primary text.
      const ink = getComputedStyle(label).color;
      const corner = frame.getBoundingClientRect();
      const boxes: string[] = [];
      const walk = (element: Element) => {
        for (const child of element.children) {
          if (getComputedStyle(child).backgroundColor !== ink) {
            walk(child);
            continue;
          }
          const box = child.getBoundingClientRect();
          boxes.push([box.left - corner.left, box.top - corner.top, box.width, box.height].map(round).join(' '));
        }
      };
      walk(frame);
      read[name] = boxes;
    }
    return read;
  }, names);
}

for (const javaScriptEnabled of [false, true]) {
  test(`a share's child fills it unless it states a size, ${javaScriptEnabled ? 'hydrated' : 'as the server wrote it'} (#2590)`, async ({ browser, baseURL }) => {
    const context = await browser.newContext({ baseURL, javaScriptEnabled });
    const page = await context.newPage();
    await open(page, '/shares');
    if (javaScriptEnabled) await settled(page);

    expect(await painted(page, Object.keys(table.cases))).toEqual(table.cases);
    await context.close();
  });
}

// A share's element is what the line reorders, by the key its Flexible carries (#2566), and the slot its child is placed in.
test('keyed shares of a line that reorders move whole, and one that draws again alone stays where it is placed (#2590)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  await mounted(page, async () => {
    const { StatefulComponent, Text, SizeValue, Row, Box, BoxStyle, Flexible, Group, Pressable } = (await import('@equantic/runtime')) as Record<string, any>;
    /** A button that counts its presses, as large as the box it holds. */
    class Counting extends StatefulComponent {
      count = 0;
      constructor(public name: string, public size: object) {
        super();
      }
      build() {
        const box = new Box(new BoxStyle(this.size), new Text(`${this.count}`, 'label'));
        return new Pressable(box, () => this.setState(() => this.count++), this.name);
      }
    }
    class Line extends StatefulComponent {
      order = ['a', 'b', 'c'];
      build() {
        const line = new Row(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill, height: SizeValue.fixed(80) });
        for (const name of this.order) {
          const counting = new Counting(name, name === 'b' ? { width: SizeValue.fixed(60), height: SizeValue.fixed(24) } : {});
          // One of the two that fill stands in a wrapper, which takes its size.
          line.add(new Flexible(name === 'c' ? new Group(counting, { label: 'group' }) : counting, name === 'a' ? 2 : 1, 0, 1, { key: name }));
        }
        return line;
      }
    }
    const host = document.createElement('div');
    host.id = 'line';
    host.style.cssText = 'position: absolute; left: 0; top: 0; width: 400px; z-index: 99;';
    document.body.appendChild(host);
    const line = new Line();
    line.mount(host);
    (window as any).rotate = () => line.setState(() => (line.order = [...line.order.slice(1), line.order[0]]));
    (window as any).buttons = new Map([...host.querySelectorAll('button')].map((button) => [button.getAttribute('aria-label'), button]));
  });
  /** Each button from the start of the line: its name, its count, where it is, and whether it is the one the line began with. */
  const read = () =>
    page.evaluate(() =>
      [...document.querySelectorAll<HTMLElement>('#line button')].map((button) => {
        const { x, y, width, height } = button.getBoundingClientRect();
        const name = button.getAttribute('aria-label');
        return `${name} ${button.textContent}: ${[x, y, width, height].map(Math.round).join(' ')}${(window as any).buttons.get(name) === button ? '' : ' new'}`;
      }),
    );
  const press = async (name: string) => {
    await page.locator(`#line button[aria-label="${name}"]`).click();
    await nextFrames(page);
  };

  await press('a');
  await press('b');
  await press('b');
  expect(await read()).toEqual(['a 1: 0 0 200 80', 'b 2: 200 0 60 24', 'c 0: 300 0 100 80']);

  await page.evaluate(() => (window as any).rotate());
  await nextFrames(page);
  expect(await read()).toEqual(['b 2: 0 0 60 24', 'c 0: 100 0 100 80', 'a 1: 200 0 200 80']);
  expect(await page.evaluate(() => document.activeElement?.getAttribute('aria-label'))).toBe('b');

  for (const name of ['a', 'b', 'c']) await press(name);
  expect(await read()).toEqual(['b 3: 0 0 60 24', 'c 1: 100 0 100 80', 'a 2: 200 0 200 80']);
});
