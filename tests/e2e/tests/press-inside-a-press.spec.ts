import { test, expect, type Locator, type Page } from '@playwright/test';
import { hydration } from '../support/pages';

/**
 * Whose press a click is, in a page (#2747): the innermost control's under it. What only a browser does is asked here: which
 * element it sends the click of a disabled control to, that it follows a link by itself, puts the caret in a field, clicks a
 * control at Enter, and says which elements are pressed while the button is down. The tree is mounted by the runtime the page
 * is served with, in the dashboard's page.
 */
type Around = 'a row' | 'only it, a pressable' | 'an item that may not take the keyboard' | 'a link';
type Control = 'a button' | 'a disabled button' | 'a button with nothing to run' | 'a link' | 'a link in a sentence' | 'a field' | 'a disabled field';

async function mount(page: Page, around: Around, control: Control): Promise<void> {
  await page.goto('/');
  await hydration(page);
  await page.evaluate(async ([outer, inner]) => {
    const v = (await import('@equantic/runtime' as string)) as Record<string, any>;
    const heard: string[] = ((window as any).heard = []);
    const row = () => void heard.push('row');
    const pin = (run: (() => void) | null, rest: object = {}) => new v.Pressable(new v.Text('Pin'), run, { label: 'Pin', ...rest });
    const controls: Record<string, () => unknown> = {
      'a button': () => pin(() => heard.push('Pin')),
      'a disabled button': () => pin(() => heard.push('Pin'), { disabled: true }),
      'a button with nothing to run': () => pin(null),
      'a link': () => new v.Link('/board', new v.Text('Pin')),
      'a link in a sentence': () =>
        Object.assign(new v.Text(''), { spans: [new v.TextRun('See the '), new v.TextRun('Pin', null, false, { destination: '/board' })] }),
      'a field': () => new v.TextEntry('', () => {}, 'City'),
      'a disabled field': () => new v.TextEntry('Pin', () => {}, 'City', null, true),
    };
    // Beside other content, so that nothing around the control lends itself to it.
    const content = new v.Row(8).with(new v.Text('Report.pdf')).with(controls[inner]());
    const surface = new v.Box(new v.BoxStyle({ pressed: { opacity: 0.25 } }), content);
    const arounds: Record<string, () => unknown> = {
      'a row': () => new v.Pressable(surface, row),
      'only it, a pressable': () => new v.Pressable(new v.Box(new v.BoxStyle({}), controls[inner]()), row),
      'an item that may not take the keyboard': () => new v.Pressable(surface, row, { role: 'menuItem', canRequestFocus: false }),
      'a link': () => new v.Link('/board', surface),
    };
    class Page extends v.StatefulComponent {
      build() {
        return arounds[outer]();
      }
    }
    const host = document.createElement('div');
    host.id = 'probe';
    host.style.cssText = 'position: fixed; left: 20px; top: 80px; width: 300px; z-index: 9; background: white; padding: 8px;';
    document.body.appendChild(host);
    new Page().mount(host);
  }, [around, control]);
}

const heard = (page: Page) => page.evaluate(() => (window as any).heard as string[]);
const at = (page: Page) => new URL(page.url()).pathname;
/** Pressed where the pointer lands, whatever takes it there: a disabled control is no target a page may click. */
const press = (page: Page, words: string) => page.locator('#probe').getByText(words, { exact: true }).click({ force: true });

test('a button in a row is pressed alone, by the pointer and by the keyboard', async ({ page }) => {
  await mount(page, 'a row', 'a button');

  await press(page, 'Pin');
  expect(await heard(page)).toEqual(['Pin']);
  await press(page, 'Report.pdf');
  expect(await heard(page)).toEqual(['Pin', 'row']);

  const pin = page.locator('#probe').getByRole('button', { name: 'Pin', exact: true });
  await pin.focus();
  await page.keyboard.press('Enter');
  await page.keyboard.press('Space');
  expect(await heard(page)).toEqual(['Pin', 'row', 'Pin', 'Pin']);
});

test('a disabled button in a row leaves the press to the row', async ({ page }) => {
  await mount(page, 'a row', 'a disabled button');

  await press(page, 'Pin');
  expect(await heard(page)).toEqual(['row']);
});

test('a button with nothing to run leaves the press to the row', async ({ page }) => {
  await mount(page, 'a row', 'a button with nothing to run');

  await press(page, 'Pin');
  expect(await heard(page)).toEqual(['row']);
});

test('a button in a link is pressed, and the link is not followed until it is pressed beside it', async ({ page }) => {
  await mount(page, 'a link', 'a button');

  await press(page, 'Pin');
  await page.waitForTimeout(300);
  expect(await heard(page)).toEqual(['Pin']);
  expect(at(page)).toBe('/');

  await press(page, 'Report.pdf');
  await expect.poll(() => at(page)).toBe('/board');
});

for (const control of ['a disabled button', 'a button with nothing to run'] as const) {
  test(`${control} in a link leaves the press to the link, which is followed`, async ({ page }) => {
    await mount(page, 'a link', control);

    await press(page, 'Pin');
    await expect.poll(() => at(page)).toBe('/board');
    expect(await heard(page)).toEqual([]);
  });
}

for (const control of ['a link', 'a link in a sentence'] as const) {
  test(`${control} in a row is followed, and the row is not pressed`, async ({ page }) => {
    await mount(page, 'a row', control);

    await press(page, 'Pin');
    await expect.poll(() => at(page)).toBe('/board');
    expect(await heard(page)).toEqual([]);
  });
}

test('a link that is all a pressable holds is followed, and the pressable is pressed, by the pointer and by Enter', async ({ page }) => {
  for (const how of ['the pointer', 'Enter']) {
    await mount(page, 'only it, a pressable', 'a link');
    if (how === 'Enter') {
      await page.locator('#probe a').focus();
      await page.keyboard.press('Enter');
    } else {
      await press(page, 'Pin');
    }
    await expect.poll(() => at(page), how).toBe('/board');
    expect(await heard(page), how).toEqual(['row']);
  }
});

test('a disabled field leaves the press to what is around it, the row or the link', async ({ page }) => {
  const field = page.locator('#probe input');
  await mount(page, 'a row', 'a disabled field');
  await field.click({ force: true });
  expect(await heard(page)).toEqual(['row']);

  await mount(page, 'a link', 'a disabled field');
  await field.click({ force: true });
  await expect.poll(() => at(page)).toBe('/board');
});

for (const around of ['a row', 'an item that may not take the keyboard', 'a link'] as const) {
  test(`a field in ${around} takes the caret, and nothing around it is pressed`, async ({ page }) => {
    await mount(page, around, 'a field');
    const field = page.locator('#probe input');

    await field.click();
    await expect(field).toBeFocused();
    await page.keyboard.type('Porto');
    await expect(field).toHaveValue('Porto');
    expect(await heard(page)).toEqual([]);
    expect(at(page)).toBe('/');
  });
}

for (const control of ['a button', 'a link', 'a link in a sentence', 'a field'] as const) {
  test(`a row has its pressed look under its own press, and none under the press of ${control} in it`, async ({ page }) => {
    await mount(page, 'a row', control);
    const surface = page.locator('#probe .eq-pressable > *').first();
    const down = async (on: Locator) => {
      const box = (await on.boundingBox())!;
      await page.mouse.move(box.x + box.width / 2, box.y + box.height / 2);
      await page.mouse.down();
    };

    await down(page.getByText('Report.pdf', { exact: true }));
    await expect(surface).toHaveCSS('opacity', '0.25');
    await page.mouse.up();
    await expect(surface).toHaveCSS('opacity', '1');

    const inner = control === 'a field' ? page.locator('#probe input') : page.locator('#probe').getByText('Pin', { exact: true });
    await down(inner);
    expect(await inner.evaluate((pressed) => pressed.matches(':active'))).toBe(true);
    await expect(surface).toHaveCSS('opacity', '1');
  });
}
