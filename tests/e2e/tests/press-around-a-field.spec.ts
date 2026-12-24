import { test, expect } from '@playwright/test';
import { hydration } from '../support/pages';

/**
 * A pressable around a field (#2819): a row whose cell is edited in place, a list's item with an amount to type. HTML lets no
 * field stand in a `button`, and Chromium presses the button at every space typed in one, so the pressable is a `span` that
 * says it is a button. Mounted here by the runtime the page is served with, as a page reached by a link is.
 */
test('typing in a field inside a pressable presses nothing (#2819)', async ({ page }) => {
  await page.goto('/');
  await hydration(page);
  await page.evaluate(async () => {
    const { StatefulComponent, Pressable, TextEntry } = (await import('@equantic/runtime' as string)) as Record<string, any>;
    (window as any).presses = 0;
    class Cell extends StatefulComponent {
      city = '';
      build() {
        const field = new TextEntry(this.city, (typed: string) => this.setState(() => (this.city = typed)), 'City');
        return new Pressable(field, () => (window as any).presses++);
      }
    }
    const host = document.createElement('div');
    host.id = 'cell-probe';
    host.style.cssText = 'position: fixed; left: 20px; top: 80px; width: 240px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Cell().mount(host);
  });
  const presses = () => page.evaluate(() => (window as any).presses as number);

  const field = page.locator('#cell-probe input');
  await field.click();
  await expect(field).toBeFocused();
  const byTheClick = await presses();
  await page.keyboard.type('Rio de Janeiro');
  await expect(field).toHaveValue('Rio de Janeiro');
  expect(await presses(), 'no space of the words pressed the row').toBe(byTheClick);
});
