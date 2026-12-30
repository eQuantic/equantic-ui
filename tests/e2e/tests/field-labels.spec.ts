import { test, expect, type Page } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';
import { hydration, open } from '../support/pages';
import { decode } from '../support/png';

// On the hydration site: FieldLabelsPage, a field in each place its label can sit.
// Firefox too: where a transform puts a label is each engine's own layout.

/**
 * Where a field's label sits in a browser (#815), in each placement, empty and holding text, at the
 * standard text size and at one and a half, as TheFieldsLabelSitsWhereItIsPlacedTests reads it from Photon's frame. A field
 * in any placement is named by its title and described by its helper, and axe finds nothing in the page.
 */

type Cell = { container: { top: number; bottom: number }; label: { top: number; bottom: number } };

/**
 * Where the field titled `title` draws its label and its container: the box its border is on, as wide as the field,
 * which a cut-out field paints beside its control rather than around it.
 */
async function cell(page: Page, title: string): Promise<Cell> {
  const input = page.getByRole('textbox', { name: title, exact: true });
  const label = page.getByText(title, { exact: true });
  const container = await input.evaluate((element) => {
    let field: Element = element;
    while (!field.textContent!.includes('We never share it')) field = field.parentElement!;
    const width = field.getBoundingClientRect().width;
    const box = [...field.querySelectorAll('*')].find((part) => {
      const rect = part.getBoundingClientRect();
      return parseFloat(getComputedStyle(part).borderTopWidth) > 0 && Math.abs(rect.width - width) < 0.5 && rect.height > 4;
    })!;
    const rect = box.getBoundingClientRect();
    return { top: rect.top, bottom: rect.bottom };
  });
  const drawn = (await label.boundingBox())!;
  return { container, label: { top: drawn.y, bottom: drawn.y + drawn.height } };
}

const middle = (rect: { top: number; bottom: number }) => (rect.top + rect.bottom) / 2;

for (const factor of [1, 1.5]) {
  test(`each label sits where it is placed, at ${factor} of the text size`, async ({ page }) => {
    await open(page, '/field-labels');
    await hydration(page);
    await page.evaluate((size) => (document.documentElement.style.fontSize = size), `${16 * factor}px`);
    await page.evaluate(() => document.fonts.ready.then(() => undefined));
    // The label glides to its place when its size changes, so each place is waited for.
    for (const title of ['Above, empty', 'Above, filled']) {
      const above = await cell(page, title);
      expect(above.label.bottom).toBeLessThanOrEqual(above.container.top + 0.5);
    }
    for (const title of ['Inside, empty', 'Cut out, empty']) {
      await expect
        .poll(async () => {
          const rest = await cell(page, title);
          return Math.abs(middle(rest.label) - middle(rest.container));
        })
        .toBeLessThanOrEqual(1.5 * factor);
    }
    await expect
      .poll(async () => {
        const inside = await cell(page, 'Inside, filled');
        // Under the top padding and the border.
        return inside.label.top - inside.container.top;
      })
      .toBeLessThanOrEqual(8 + 1 + 4 * factor);
    const inside = await cell(page, 'Inside, filled');
    expect(inside.label.top - inside.container.top).toBeGreaterThanOrEqual(7);
    expect(middle(inside.label)).toBeLessThan(middle(inside.container) - 4);
    await expect
      .poll(async () => {
        const cut = await cell(page, 'Cut out, filled');
        return Math.abs(middle(cut.label) - cut.container.top);
      })
      .toBeLessThanOrEqual(2 * factor);
  });
}

test('a cut-out field’s border is whole but where its label sits', async ({ page }) => {
  await open(page, '/field-labels');
  await hydration(page);
  await page.evaluate(() => document.fonts.ready.then(() => undefined));
  const { container } = await cell(page, 'Cut out, filled');
  const field = (await page.getByRole('textbox', { name: 'Cut out, filled', exact: true }).boundingBox())!;
  // The bottom border, one device row of it, between the two corners.
  const row = decode(await page.screenshot({
    clip: { x: Math.round(field.x), y: Math.round(container.bottom) - 1, width: Math.round(field.width), height: 1 },
    animations: 'disabled',
  }));
  const colours = new Set<string>();
  for (let x = 0; x < row.width; x++) colours.add([...row.rgba.slice(x * 4, x * 4 + 3)].join(','));
  expect([...colours]).toHaveLength(1);
});

test('with scripts off, a field the server draws with a value shows its label raised', async ({ browser, baseURL }) => {
  const context = await browser.newContext({ baseURL, javaScriptEnabled: false });
  const page = await context.newPage();
  await open(page, '/field-labels');
  const empty = await cell(page, 'Inside, empty');
  expect(Math.abs(middle(empty.label) - middle(empty.container))).toBeLessThanOrEqual(1.5);
  const inside = await cell(page, 'Inside, filled');
  expect(middle(inside.label)).toBeLessThan(middle(inside.container) - 4);
  const cut = await cell(page, 'Cut out, filled');
  expect(Math.abs(middle(cut.label) - cut.container.top)).toBeLessThanOrEqual(2);
  await context.close();
});

test('a field says the same wherever its label sits, and axe finds nothing', async ({ page }) => {
  await open(page, '/field-labels');
  await hydration(page);
  for (const title of ['Above, empty', 'Above, filled', 'Inside, empty', 'Inside, filled', 'Cut out, empty', 'Cut out, filled']) {
    const input = page.getByRole('textbox', { name: title, exact: true });
    await expect(input).toHaveAccessibleName(title);
    await expect(input).toHaveAccessibleDescription('We never share it');
    await expect(input).toHaveValue(title.endsWith('filled') ? 'Ada' : '');
  }
  const found = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa']).analyze();
  expect(found.violations.map((violation) => `${violation.id}: ${violation.help}`)).toEqual([]);
});
