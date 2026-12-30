import { expect, test, type Page } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { open, settled } from '../support/pages';

// Firefox too: how an item of a line is capped by a percentage of the line is each engine's own answer (#2697).

/**
 * A `ScrollView` that states no height is as tall as its parent decides, where the parent decides, and otherwise as its
 * content, never past the room it has (#2697), measured in a real browser on the sample's `/view-heights`: as the server
 * wrote the page, with no script (the C# lowering), and hydrated (its TypeScript twin).
 *
 * What each case must read is `fixtures/view-heights.json`, written once: Photon lays the same screen out against the same
 * table (`AScrollViewsHeightIsItsParentsOrItsContentsTests`).
 */
const table: { cases: Record<string, string[]> } = JSON.parse(
  readFileSync(join(__dirname, '..', 'fixtures', 'view-heights.json'), 'utf8'),
);

/** The scroll views of every case, each as its top and its height from its frame's corner, and the list rows it built. */
function views(page: Page, names: string[]): Promise<Record<string, { views: string[]; rows: number; scrolls: boolean }>> {
  return page.evaluate((names) => {
    const round = (value: number) => Math.round(value * 10) / 10;
    const read: Record<string, { views: string[]; rows: number; scrolls: boolean }> = {};
    for (const name of names) {
      const label = [...document.querySelectorAll('span, p, div')].find(
        (element) => element.childElementCount === 0 && element.textContent === name,
      );
      const frame = label?.nextElementSibling;
      if (!label || !frame) throw new Error(`no frame is labelled ${name}`);
      const top = frame.getBoundingClientRect().top;
      const inside = [...frame.querySelectorAll('*')];
      const found = inside.filter((element) => {
        const { overflowX, overflowY } = getComputedStyle(element);
        return overflowX === 'auto' || overflowY === 'auto';
      });
      read[name] = {
        views: found.map((view) => {
          const box = view.getBoundingClientRect();
          return `${round(box.top - top)} ${round(box.height)}`;
        }),
        rows: inside.filter((element) => element.childElementCount === 0 && /^Row \d+$/.test(element.textContent ?? '')).length,
        scrolls: found.some((view) => view.scrollHeight > view.clientHeight),
      };
    }
    return read;
  }, names);
}

for (const javaScriptEnabled of [false, true]) {
  test(`a scroll view with no height is its parent's or its content's, ${javaScriptEnabled ? 'hydrated' : 'as the server wrote it'} (#2697)`, async ({ browser, baseURL }) => {
    const context = await browser.newContext({ baseURL, javaScriptEnabled });
    const page = await context.newPage();
    await open(page, '/view-heights');
    if (javaScriptEnabled) await settled(page);

    const read = await views(page, Object.keys(table.cases));

    expect(Object.fromEntries(Object.entries(read).map(([name, { views }]) => [name, views]))).toEqual(table.cases);
    for (const [name, { rows, scrolls }] of Object.entries(read)) {
      // What the view has no room for is reached by scrolling, and what it has room for leaves nothing to scroll.
      if (!name.includes('sideways')) expect(scrolls, `${name} scrolls`).toBe(name.endsWith(', tall'));
      if (!name.includes('a list')) continue;
      // A list of a thousand rows builds the few its room shows, and one of two builds both.
      if (name.endsWith(', short')) expect(rows, name).toBe(2);
      else expect(rows, name).toBeGreaterThan(3);
      expect(rows, name).toBeLessThan(30);
    }
    await context.close();
  });
}
