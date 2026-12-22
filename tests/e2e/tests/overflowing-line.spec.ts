import { expect, test, type Page } from '@playwright/test';

/**
 * A centred line whose child is wider than it starts at its start, as Photon lays it out (#2596). Both web lowerings
 * wrote `justify-content: center`, which CSS centres past both edges, so the child's start stood left of the line, where
 * no scroller goes.
 *
 * jsdom lays nothing out, so this is the browser's own answer, on the dashboard's first page, whose centred lines are
 * written by the lowering: once as the server wrote the page, with no script (the C# lowering), and once hydrated. The
 * line's own children are put aside for one of a known width, so where it stands is the line's doing.
 */
async function whereAChildStarts(page: Page): Promise<{ fits: number; middle: number; overflows: number }> {
  return page.evaluate(() => {
    // The widest centred row the page draws. A layer of a stack is centred too, inside the stack's grid, and is no line.
    const line = [...document.querySelectorAll<HTMLElement>('div')]
      .filter((candidate) => {
        const style = getComputedStyle(candidate);
        return style.display === 'flex' && style.flexDirection === 'row' && style.justifyContent.includes('center')
          && getComputedStyle(candidate.parentElement!).display !== 'grid' && candidate.clientWidth >= 40;
      })
      .sort((a, b) => b.clientWidth - a.clientWidth)[0];
    if (!line) throw new Error('no centred row on the page');
    const style = getComputedStyle(line);
    const [before, after] = [parseFloat(style.paddingLeft), parseFloat(style.paddingRight)];
    const room = line.clientWidth - before - after;
    const child = document.createElement('div');
    child.style.flex = 'none';
    child.style.height = '1px';
    // The line keeps the width it was drawn at, or one that hugs its content would follow the child.
    Object.assign(line.style, { width: `${line.getBoundingClientRect().width}px`, boxSizing: 'border-box', flex: 'none' });
    Object.assign(line.style, { minWidth: '0', maxWidth: 'none' });
    line.replaceChildren(child);
    const start = (width: number) => {
      child.style.width = `${width}px`;
      return child.getBoundingClientRect().left - line.getBoundingClientRect().left - line.clientLeft - before;
    };
    return { fits: start(room / 2), middle: room / 4, overflows: start(room * 2) };
  });
}

test('a centred line whose child overflows it starts at its start (#2596)', async ({ browser, baseURL }) => {
  for (const javaScriptEnabled of [false, true]) {
    const context = await browser.newContext({ baseURL, javaScriptEnabled });
    const page = await context.newPage();
    await page.goto('/');
    if (javaScriptEnabled) await page.waitForFunction(() => '__EQ_HYDRATION__' in window);

    const { fits, middle, overflows } = await whereAChildStarts(page);
    const how = javaScriptEnabled ? 'hydrated' : 'as the server wrote it';
    expect(fits, `${how}: a child that fits stands in the middle`).toBeCloseTo(middle, 0);
    expect(overflows, `${how}: a child that overflows starts at the start`).toBeCloseTo(0, 0);
    await context.close();
  }
});
