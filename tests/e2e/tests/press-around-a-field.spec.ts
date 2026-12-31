import { test, expect, type Page } from '@playwright/test';
import { hydration, mounted } from '../support/pages';

/**
 * A pressable around a field (#2819): a row whose cell is edited in place, a list's item with an amount to type. HTML lets no
 * field stand in a `button`, and Chromium presses the button at every space typed in one, so the pressable is a `span` that
 * says it is a button, and the runtime presses it at the keys a browser presses a `button` at (#2844). Mounted here by the
 * runtime the page is served with, as a page reached by a link is, and hydrated over that same markup, as a served one is.
 */
// Firefox too: what the keys of a pressable around a field do is each engine's own (#2844).
async function row(page: Page, drawn: 'mounted' | 'hydrated'): Promise<void> {
  await page.goto('/');
  await hydration(page);
  await mounted(page, async (how) => {
    const { StatefulComponent, Pressable, TextEntry } = (await import('@equantic/runtime' as string)) as Record<string, any>;
    (window as any).presses = 0;
    class Cell extends StatefulComponent {
      city = '';
      build() {
        const field = new TextEntry(this.city, (typed: string) => this.setState(() => (this.city = typed)), 'City');
        return new Pressable(field, () => (window as any).presses++);
      }
    }
    const place = () => {
      const host = document.createElement('div');
      host.style.cssText = 'position: fixed; left: 20px; top: 80px; width: 240px; z-index: 9; background: white;';
      document.body.appendChild(host);
      return host;
    };
    let host = place();
    new Cell().mount(host);
    if (how === 'hydrated') {
      const markup = host.innerHTML;
      host.remove();
      host = place();
      host.innerHTML = markup;
      const { success } = new Cell().hydrate(host);
      if (!success) throw new Error('the markup did not hydrate');
    }
    host.id = 'cell-probe';
  }, drawn);
}

const presses = (page: Page) => page.evaluate(() => (window as any).presses as number);

for (const drawn of ['mounted', 'hydrated'] as const) {
  test(`typing in a field inside a pressable presses nothing, ${drawn} (#2819)`, async ({ page }) => {
    await row(page, drawn);
    const field = page.locator('#cell-probe input');
    await field.click();
    await expect(field).toBeFocused();
    expect(await presses(page), 'the click is the field\'s, and not the row\'s (#2747)').toBe(0);
    await page.keyboard.type('Rio de Janeiro');
    await page.keyboard.press('Enter');
    await expect(field).toHaveValue('Rio de Janeiro');
    expect(await presses(page), 'no key of the field pressed the row').toBe(0);
  });

  test(`Enter and Space press the pressable around it, and scroll nothing, ${drawn} (#2844)`, async ({ page }) => {
    await row(page, drawn);
    await page.evaluate(() => (document.body.style.minHeight = '400vh'));
    const control = page.locator('#cell-probe [role="button"]');
    const field = page.locator('#cell-probe input');
    await field.focus();
    await page.keyboard.press('Shift+Tab');
    await expect(control).toBeFocused();
    const top = await page.evaluate(() => window.scrollY);

    await page.keyboard.press('Enter');
    expect(await presses(page)).toBe(1);
    await page.keyboard.press('Space');
    expect(await presses(page)).toBe(2);
    await page.waitForTimeout(300);
    expect(await page.evaluate(() => window.scrollY), 'Space scrolled no page').toBe(top);
  });
}
