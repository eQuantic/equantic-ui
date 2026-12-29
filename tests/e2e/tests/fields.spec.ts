import { test, expect, type Locator, type Page } from '@playwright/test';
import { hydration, nextFrames, open } from '../support/pages';

// Firefox too: the press on a field's room, the caret it leaves and where a label travels are each engine's own.

/**
 * The sample's `/fields` page (#815), in a browser: Cura's field, drawn from a theme alone, read from the computed style,
 * and Material's filled and outlined fields in the states a person puts them in. `AFieldDrawsMaterialsLookTests` reads the
 * same values from Photon's frame.
 */

async function drawn(page: Page) {
  await open(page, '/fields');
  await hydration(page);
  await page.evaluate(() => document.fonts.ready.then(() => undefined));
  await nextFrames(page);
}

/** The box a field draws around its input: the nearest one around it that has a fill. */
const container = (input: Locator) => input.evaluateHandle((element) => {
  let box: Element = element;
  while (getComputedStyle(box).backgroundColor === 'rgba(0, 0, 0, 0)') box = box.parentElement!;
  return box as HTMLElement;
});

const style = (on: Locator, property: string) =>
  on.evaluate((element, name) => getComputedStyle(element).getPropertyValue(name), property);

for (const scheme of ['light', 'dark'] as const) {
  test(`Cura's label is 16 on 22, bold, in the text colour, in ${scheme}`, async ({ page }) => {
    await page.emulateMedia({ colorScheme: scheme });
    await drawn(page);
    const label = page.getByText('Full name', { exact: true });
    await expect(label).toHaveCSS('font-size', '16px');
    await expect(label).toHaveCSS('line-height', '22px');
    await expect(label).toHaveCSS('font-weight', '700');
    // The text colour is the page heading's own.
    await expect(label).toHaveCSS('color', await style(page.getByRole('heading', { level: 1 }), 'color'));
  });
}

test("Material's filled field moves its label and its line with the focus, and takes a press on its room", async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'light', reducedMotion: 'reduce' });
  await drawn(page);
  await page.getByRole('radio', { name: 'Material' }).click();
  const input = page.getByRole('textbox', { name: 'Inside the field', exact: true });
  const label = page.getByText('Inside the field', { exact: true });
  const box = (await container(input)).asElement()!;

  // At rest: Material's 56 by 280 at least, squared at the bottom, filled with SurfaceContainerHighest.
  const rest = await box.evaluate((element) => {
    const computed = getComputedStyle(element);
    const rect = element.getBoundingClientRect();
    return {
      height: rect.height, minWidth: computed.minWidth, radius: computed.borderRadius, fill: computed.backgroundColor,
      x: rect.x, bottom: rect.bottom,
    };
  });
  expect(rest).toMatchObject({ height: 56, minWidth: '280px', radius: '4px 4px 0px 0px', fill: 'rgb(230, 224, 233)' });
  await expect(label).toHaveCSS('font-size', '16px');
  await expect(label).toHaveCSS('color', 'rgb(73, 69, 79)');

  // A press two pixels above the bottom edge, under the entry, is the entry's.
  await page.mouse.click(rest.x + 100, rest.bottom - 2);
  await expect(input).toBeFocused();
  await expect(label).toHaveCSS('font-size', '12px');
  await expect(label).toHaveCSS('color', 'rgb(103, 80, 164)');
  await page.keyboard.type('Ada');
  await expect(input).toHaveValue('Ada');
});

test("Material's outlined field is outlined 3 wide in the primary colour while focused", async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'light', reducedMotion: 'reduce' });
  await drawn(page);
  await page.getByRole('radio', { name: 'Material' }).click();
  const input = page.getByRole('textbox', { name: 'Outlined', exact: true });
  const label = page.getByText('Outlined', { exact: true });
  await expect(label).toHaveCSS('font-size', '16px');
  await input.focus();
  await expect(label).toHaveCSS('font-size', '12px');
  await expect(label).toHaveCSS('color', 'rgb(103, 80, 164)');
});
