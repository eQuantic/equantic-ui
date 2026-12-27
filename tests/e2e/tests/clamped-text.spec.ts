// Firefox too: how far a clip reaches past its box is a number each engine takes or refuses.
import { expect, test, type Page } from '@playwright/test';
import { hydration, mounted, nextFrames, open } from '../support/pages';
import { decode } from '../support/png';

/**
 * A text of a stated number of lines draws the ink of its lines whole, and nothing of a line after them (#3139). Its box is
 * as tall as its lines, and a line tighter than its font leaves the tails of the last one and the accents of the first
 * outside it, where the clip took them.
 *
 * What is drawn is asked of the pixels, against the same words in a text of no limit, in each engine: a clip is a number a
 * style can state and an engine can refuse, as Chromium refuses a `calc()` in this one.
 */
interface Drawn {
  height: number;
  /** How far the ink passes the box, above and below, in pixels; negative inside it. */
  above: number;
  below: number;
}

async function drawn(page: Page, words: string, maxLines: number, line: number): Promise<Drawn> {
  await mounted(page, async ({ words, maxLines, line }) => {
    const { StatelessComponent, Text, TypeStyle, TypeScaling } = (await import('@equantic/runtime')) as Record<string, any>;
    class Heading extends StatelessComponent {
      build() {
        return new Text(words, 'display', null, maxLines, 'start', new TypeStyle(56, Math.fround(line), 'regular', 0, TypeScaling.fixed));
      }
    }
    document.getElementById('scene')?.remove();
    const host = document.createElement('div');
    host.id = 'scene';
    host.style.cssText = 'position:fixed;left:0;top:0;width:600px;height:500px;padding:100px;box-sizing:border-box;z-index:99999;background:#fff;color:#000';
    document.body.appendChild(host);
    new Heading().mount(host);
  }, { words, maxLines, line });
  await nextFrames(page);
  const box = await page.locator('#scene .eq-type-display').evaluate((text) => {
    const { top, bottom } = text.getBoundingClientRect();
    return { top, bottom };
  });
  const { width: across, height: down, rgba } = decode(await page.screenshot({ clip: { x: 0, y: 0, width: 600, height: 500 } }));
  const inked: number[] = [];
  for (let y = 0; y < down; y++) for (let x = 0; x < across; x++) if (rgba[(y * across + x) * 4] < 128 && inked.at(-1) !== y) inked.push(y);
  const [first, last] = [inked[0] ?? -1, inked.at(-1) ?? -1];
  expect(first, 'the words are drawn').toBeGreaterThan(0);
  return { height: box.bottom - box.top, above: box.top - first, below: last + 1 - box.bottom };
}

// The heading the defect was measured on is 56 on 59.4. The theme's own display and heading stand near the third.
for (const line of [59.4, 62, 66])
  test(`a text of 56 on ${line} that fits its lines keeps its tails and its accents`, async ({ page }) => {
    await open(page, '/');
    await hydration(page);
    const several = 'Épj\ngjpq';
    const free = await drawn(page, several, 0, line);
    expect(free.below, 'the font passes the line, or this proves nothing').toBeGreaterThan(line < 60 ? 1 : -9);

    for (const limit of [2, 8]) {
      const cut = await drawn(page, several, limit, line);
      expect(cut.height, `${limit} lines: as tall as its lines`).toBeCloseTo(free.height, 1);
      expect(free.below - cut.below, `${limit} lines: the tails of the last one`).toBeLessThanOrEqual(1);
      expect(free.above - cut.above, `${limit} lines: the accents of the first`).toBeLessThanOrEqual(line < 60 ? 5 : line < 66 ? 2 : 1);
    }

    const alone = await drawn(page, 'Égjpq', 0, line);
    expect(await drawn(page, 'Égjpq', 1, line), 'one line draws all of it').toEqual(alone);
  });

for (const line of [56, 59.4, 66, 78])
  test(`a text of 56 on ${line} cut at its last line draws nothing of the next`, async ({ page }) => {
    await open(page, '/');
    await hydration(page);
    const cut = await drawn(page, 'xxx\nxxx\nHdlk', 2, line);
    expect(cut.height, 'as tall as its two lines').toBeCloseTo(2 * line, 0);
    expect(cut.below, 'nothing passes a last line with no tail').toBeLessThanOrEqual(0);
  });
