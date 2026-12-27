// Firefox too: how an engine shares a grid's room and stretches an item is its own arithmetic (#2829).
import { expect, test, type Page } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

/**
 * A `Grid`'s item is as wide as the columns it spans and as tall as its row unless it states a size, and what a grid of a
 * known size has left is shared by its automatic columns and by its rows (#2829), measured in a real browser on the
 * sample's `/cells`: as the server wrote the page, with no script (the C# lowering), and hydrated (its TypeScript twin).
 * jsdom lays nothing out, so no unit test can say where a box is.
 *
 * What each case must read is `fixtures/grid-cells.json`, written once: Photon lays the same screen out against the same
 * table (`AGridsItemFillsItsCellTests`).
 */
const table: { cases: Record<string, string[]> } = JSON.parse(
  readFileSync(join(__dirname, '..', 'fixtures', 'grid-cells.json'), 'utf8'),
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
  test(`a grid's item fills its cell unless it states a size, ${javaScriptEnabled ? 'hydrated' : 'as the server wrote it'} (#2829)`, async ({ browser, baseURL }) => {
    const context = await browser.newContext({ baseURL, javaScriptEnabled });
    const page = await context.newPage();
    await page.goto('/cells');
    if (javaScriptEnabled) await page.waitForFunction(() => '__EQ_HYDRATION__' in window);

    expect(await painted(page, Object.keys(table.cases))).toEqual(table.cases);
    await context.close();
  });
}
