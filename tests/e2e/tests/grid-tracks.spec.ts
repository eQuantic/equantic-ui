import { expect, test, type Page } from '@playwright/test';
import { hydration } from '../support/pages';

/**
 * A flexible grid track holds its share of the grid whatever a child in it asks for, as Photon draws it (#2554). Both
 * web lowerings wrote a `GridTrack.Flex()` as a bare `Nfr`, which CSS reads as `minmax(auto, Nfr)`: a track never
 * narrower than the content in it, so a child wider than its share widened its column and shrank the others.
 *
 * jsdom lays nothing out, so this is the browser's own answer, on the dashboard's first page, whose grids are written
 * by the lowering: once as the server wrote the page, with no script (the C# lowering), and once hydrated. An item as
 * wide as the whole grid, with the minimum width an image or a long word has, goes into the first column of a grid of
 * equal flexible columns, and every column keeps its share.
 */
async function columnsWithAWideChild(page: Page): Promise<{ before: number[]; after: number[] }> {
  return page.evaluate(() => {
    const widths = (grid: Element) =>
      getComputedStyle(grid).gridTemplateColumns.split(' ').map((track) => Math.round(parseFloat(track)));
    // The template a grid's own rule writes, as the lowering wrote it, not as the browser resolved it.
    const rules = [...document.styleSheets].flatMap((sheet) => [...sheet.cssRules]).filter(
      (rule): rule is CSSStyleRule => rule instanceof CSSStyleRule && rule.style.gridTemplateColumns !== '',
    );
    const written = (grid: Element) =>
      rules.find((rule) => grid.matches(rule.selectorText))?.style.gridTemplateColumns ?? grid.getAttribute('style') ?? '';
    // The widest grid of two or more flexible columns of one weight drawn on the page, the page's equal flexible columns.
    const grid = [...document.querySelectorAll('div')]
      .filter((candidate) => {
        if (getComputedStyle(candidate).display !== 'grid' || candidate.clientWidth < 200) return false;
        const tracks = written(candidate).match(/\d*\.?\d+fr/g) ?? [];
        return tracks.length >= 2 && !written(candidate).includes('repeat') && tracks.every((track) => track === tracks[0])
          && tracks.length === widths(candidate).length;
      })
      .sort((a, b) => b.clientWidth - a.clientWidth)[0];
    if (!grid) throw new Error('no grid of equal flexible columns on the page');
    const before = widths(grid);
    // An item of the grid itself, in its first column, with the automatic minimum width an item has unless it says
    // otherwise: what an image or a long word asks of its column.
    const wide = document.createElement('div');
    wide.style.width = `${grid.clientWidth}px`;
    wide.style.height = '1px';
    wide.style.gridColumn = '1';
    wide.style.minWidth = 'auto';
    grid.appendChild(wide);
    return { before, after: widths(grid) };
  });
}

test('a flexible column holds its share of the grid, whatever a child in it asks for (#2554)', async ({ browser, baseURL }) => {
  for (const javaScriptEnabled of [false, true]) {
    const context = await browser.newContext({ baseURL, javaScriptEnabled });
    const page = await context.newPage();
    await page.goto('/');
    if (javaScriptEnabled) await hydration(page);

    const { before, after } = await columnsWithAWideChild(page);
    const how = javaScriptEnabled ? 'hydrated' : 'as the server wrote it';
    expect(after, `${how}: the columns keep the shares they had, ${before.join(', ')}`).toEqual(before);
    await context.close();
  }
});
