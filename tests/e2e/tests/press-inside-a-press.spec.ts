import { test, expect, type Locator, type Page } from '@playwright/test';
import { hydration } from '../support/pages';

/**
 * Whose press a click is, in a page (#2747): the innermost control's under it. What only a browser does is asked here: which
 * element it sends the click of a disabled control to, that it follows a link by itself, puts the caret in a field, clicks a
 * control at Enter, and says which elements are pressed while the button is down. The tree is mounted by the runtime the page
 * is served with, in the dashboard's page.
 */
// Firefox too: which element hears a press on a disabled control, and which ones are pressed with it, is each engine's own (#2747).
type Around = 'a row' | 'a column' | 'a box' | 'only it, a pressable' | 'an item that may not take the keyboard' | 'a link';
type Control =
  | 'a button' | 'a disabled button' | 'a disabled button of the library' | 'an open panel' | 'a link in a disabled item' | 'a button with nothing to run'
  | 'a link' | 'a link in a sentence' | 'a field' | 'a disabled field' | 'a dialog that stays' | 'a dialog that closes' | 'a sheet that closes' | 'a disabled button with a tooltip'
  | 'a link with a tooltip' | 'a field in an open panel' | 'a code editor' | 'a spreadsheet';

async function mount(page: Page, around: Around, control: Control): Promise<void> {
  await page.goto('/');
  await hydration(page);
  await page.evaluate(async ([outer, inner]) => {
    const v = (await import('@equantic/runtime' as string)) as Record<string, any>;
    const { Button } = (await import('@equantic/runtime/Button.js' as string)) as Record<string, any>;
    const { Dialog } = (await import('@equantic/runtime/Dialog.js' as string)) as Record<string, any>;
    const { BottomSheet } = (await import('@equantic/runtime/BottomSheet.js' as string)) as Record<string, any>;
    const { DialogAction } = (await import('@equantic/runtime/DialogAction.js' as string)) as Record<string, any>;
    const { Tooltip } = (await import('@equantic/runtime/Tooltip.js' as string)) as Record<string, any>;
    const { CodeEditor } = (await import('@equantic/runtime/CodeEditor.js' as string)) as Record<string, any>;
    const { Spreadsheet } = (await import('@equantic/runtime/Spreadsheet.js' as string)) as Record<string, any>;
    const { SheetController } = (await import('@equantic/runtime/eQuantic.UI.Sheet.js' as string)) as Record<string, any>;
    const heard: string[] = ((window as any).heard = []);
    const row = () => void heard.push('row');
    const pin = (run: (() => void) | null, rest: object = {}) => Object.assign(new v.Pressable(new v.Text('Pin'), run, 'Pin'), rest);
    const save = () => new DialogAction(new v.Text('Save'), () => heard.push('Pin'));
    const controls: Record<string, () => unknown> = {
      'a button': () => pin(() => heard.push('Pin')),
      'a disabled button': () => pin(() => heard.push('Pin'), { disabled: true }),
      // What it draws is a box, a target by itself inside the `<button disabled>`.
      'a disabled button of the library': () => Object.assign(new Button(new v.Text('Pin'), 'primary', 'medium', () => heard.push('Pin')), { disabled: true }),
      'a button with nothing to run': () => pin(null),
      'a link in a disabled item': () =>
        Object.assign(new v.Pressable(new v.Row(8).with(new v.Text('Draft')).with(new v.Link('/board', new v.Text('Pin'))), () => heard.push('Pin')), { disabled: true }),
      'an open panel': () => new v.Anchored(new v.Text('Pin'), new v.Text('Choose one'), 'bottomStart', null, 4, true),
      'a field in an open panel': () => new v.Anchored(new v.Text('Pin'), new v.TextEntry('', () => {}, 'City'), 'bottomStart', null, 4, true),
      'a dialog that stays': () => new Dialog(new v.Text('Title'), new v.Text('Words'), [save()]),
      'a dialog that closes': () => new Dialog(new v.Text('Title'), new v.Text('Words'), [save()], true, () => heard.push('closed')),
      'a sheet that closes': () => new BottomSheet(new v.Text('Words'), () => heard.push('closed')),
      'a disabled button with a tooltip': () => new Tooltip(pin(() => heard.push('Pin'), { disabled: true }), new v.Text('Nothing to pin')),
      'a link with a tooltip': () => new Tooltip(new v.Link('/board', new v.Text('Pin')), new v.Text('Opens the board')),
      'a link': () => new v.Link('/board', new v.Text('Pin')),
      'a link in a sentence': () =>
        Object.assign(new v.Text(''), { spans: [new v.TextRun('See the '), Object.assign(new v.TextRun('Pin'), { destination: '/board' })] }),
      'a field': () => new v.TextEntry('', () => {}, 'City'),
      'a disabled field': () => new v.TextEntry('Pin', () => {}, 'City', null, true),
      'a code editor': () =>
        new v.Box(new v.BoxStyle({ width: 160 }), Object.assign(new CodeEditor('total = 1;', 'csharp'), { height: v.SizeValue.fixed(60) })),
      'a spreadsheet': () =>
        new v.Box(new v.BoxStyle({ width: 160 }), Object.assign(new Spreadsheet(new SheetController(20, 5)), { height: v.SizeValue.fixed(120) })),
    };
    // Beside other content, so that nothing around the control lends itself to it.
    const content = new v.Row(8).with(new v.Text('Report.pdf')).with(controls[inner]());
    const surface = new v.Box(new v.BoxStyle({ pressed: { opacity: 0.25 } }), content);
    const arounds: Record<string, () => unknown> = {
      'a row': () => new v.Pressable(surface, row),
      // It paints nothing, so no pointer lands on it.
      'a column': () => new v.Column(8).with(content),
      'a box': () => new v.Box(new v.BoxStyle({}), controls[inner]()),
      'only it, a pressable': () => new v.Pressable(new v.Box(new v.BoxStyle({}), controls[inner]()), row),
      'an item that may not take the keyboard': () => Object.assign(new v.Pressable(surface, row), { role: 'menuItem', canRequestFocus: false }),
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

for (const control of ['a disabled button', 'a disabled button of the library'] as const) {
  test(`${control} in a row leaves the press to the row, wherever on it the pointer lands`, async ({ page }) => {
    await mount(page, 'a row', control);
    const button = page.locator('#probe button[disabled]');
    const box = (await button.boundingBox())!;

    await press(page, 'Pin');
    await page.mouse.click(box.x + 2, box.y + box.height / 2);
    expect(await heard(page)).toEqual(['row', 'row']);
  });
}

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

for (const control of ['a disabled button', 'a disabled button of the library', 'a button with nothing to run'] as const) {
  test(`${control} in a link leaves the press to the link, which is followed`, async ({ page }) => {
    await mount(page, 'a link', control);

    await press(page, 'Pin');
    await expect.poll(() => at(page)).toBe('/board');
    expect(await heard(page)).toEqual([]);
  });
}

for (const control of ['a link', 'a link in a sentence', 'a link in a disabled item'] as const) {
  test(`${control} in a row is followed, and the row is not pressed`, async ({ page }) => {
    await mount(page, 'a row', control);

    await press(page, 'Pin');
    await expect.poll(() => at(page)).toBe('/board');
    expect(await heard(page)).toEqual([]);
  });
}

test('a link that is all a pressable holds is followed, and the pressable is pressed, however it is asked', async ({ page }) => {
  const enter = () => page.keyboard.press('Enter');
  const ways: Record<string, () => Promise<void>> = {
    'the pointer': () => press(page, 'Pin'),
    'Enter on the link': () => page.locator('#probe a').focus().then(enter),
    'Enter on the pressable, which Tab reaches first': () => page.locator('#probe .eq-pressable').focus().then(enter),
    // What a screen reader does with the element it reads: it clicks it, and counts no click.
    'a reader on the pressable': () => page.locator('#probe .eq-pressable').evaluate((pressable: HTMLElement) => pressable.click()),
  };
  for (const [how, ask] of Object.entries(ways)) {
    await mount(page, 'only it, a pressable', 'a link');
    await ask();
    await expect.poll(() => at(page), how).toBe('/board');
    expect(await heard(page), how).toEqual(['row']);
  }
});

test('a press in a panel open inside a link follows no link, and one beside it does', async ({ page }) => {
  await mount(page, 'a link', 'an open panel');

  await press(page, 'Choose one');
  await page.waitForTimeout(300);
  expect(at(page)).toBe('/');

  await press(page, 'Report.pdf');
  await expect.poll(() => at(page)).toBe('/board');
});

for (const around of ['a row', 'a link', 'a column', 'a box'] as const) {
  for (const panel of ['a dialog that closes', 'a sheet that closes'] as const) {
    test(`${panel}, declared in ${around}, is closed by a press on its scrim, and by none on its words`, async ({ page }) => {
      await mount(page, around, panel);
      const words = page.getByText('Words', { exact: true });
      await expect(words).toBeVisible();

      await words.click({ force: true });
      await page.waitForTimeout(300);
      expect(await heard(page), 'on the words').toEqual([]);

      await page.mouse.click(5, 5);
      await expect.poll(() => heard(page), 'on the scrim').toEqual(['closed']);
      expect(at(page)).toBe('/');
    });
  }
}

for (const around of ['a row', 'a link'] as const) {
  test(`a dialog that stays, declared in ${around}, takes the press on its scrim`, async ({ page }) => {
    await mount(page, around, 'a dialog that stays');
    await expect(page.getByText('Words', { exact: true })).toBeVisible();

    // Over the page, and over the words of what declares it, which the scrim covers.
    const covered = (await page.locator('#probe').getByText('Report.pdf', { exact: true }).boundingBox())!;
    await page.mouse.click(5, 5);
    await page.mouse.click(covered.x + 4, covered.y + covered.height / 2);
    await page.waitForTimeout(300);
    expect(await heard(page)).toEqual([]);
    expect(at(page)).toBe('/');
  });

  test(`a disabled button in ${around} still shows the tooltip that says why, and its press is what is around it's`, async ({ page }) => {
    await mount(page, around, 'a disabled button with a tooltip');
    const box = (await page.locator('#probe [disabled], #probe [aria-disabled="true"]').first().boundingBox())!;

    await page.mouse.move(box.x + box.width / 2, box.y + box.height / 2);
    await expect(page.locator('#probe').getByText('Nothing to pin', { exact: true })).toHaveCSS('visibility', 'visible');
    await page.mouse.down();
    await page.mouse.up();
    if (around === 'a row') expect(await heard(page)).toEqual(['row']);
    else await expect.poll(() => at(page)).toBe('/board');
  });
}

test('a link with a tooltip that is all a pressable holds is followed, and the pressable is pressed', async ({ page }) => {
  await mount(page, 'only it, a pressable', 'a link with a tooltip');

  await press(page, 'Pin');
  await expect.poll(() => at(page)).toBe('/board');
  expect(await heard(page)).toEqual(['row']);
});

test('the link that was pressed is the one followed, though the press around it draws another in its place', async ({ page }) => {
  await page.goto('/');
  await hydration(page);
  await page.evaluate(async () => {
    const v = (await import('@equantic/runtime' as string)) as Record<string, any>;
    (window as any).stays = true;
    class Page extends v.StatefulComponent {
      destination = '/board';
      build() {
        // The words change too, so what the click landed on is out of the page by the time the router hears it.
        const words = this.destination === '/board' ? new v.Text('Pin') : new v.Box(new v.BoxStyle({}), new v.Text('Another'));
        return new v.Pressable(new v.Box(new v.BoxStyle({}), new v.Link(this.destination, words)), () => this.setState(() => (this.destination = '/nowhere')));
      }
    }
    const host = document.createElement('div');
    host.id = 'probe';
    host.style.cssText = 'position: fixed; left: 20px; top: 80px; z-index: 9; background: white; padding: 8px;';
    document.body.appendChild(host);
    new Page().mount(host);
  });

  await press(page, 'Pin');
  await expect.poll(() => at(page)).toBe('/board');
  expect(await page.evaluate(() => (window as any).stays), 'the page was not loaded again').toBe(true);
});

test('the middle button on a field in a panel open inside a link opens no tab', async ({ page, context, browserName }) => {
  await mount(page, 'a link', 'a field in an open panel');
  // A browser opens the tab of a middle click nobody refused, once every listener has heard it.
  await page.evaluate(() => addEventListener('auxclick', (click) => (((window as any).refused ??= []) as boolean[]).push(click.defaultPrevented)));
  const refused = () => page.evaluate(() => (window as any).refused);
  const pages = context.pages().length;

  await page.locator('#probe input').click({ button: 'middle' });
  expect(await refused()).toEqual([true]);
  expect(context.pages().length).toBe(pages);

  // The tab itself is waited for in Chromium alone: Firefox makes a process for it, which took half a minute on a busy machine.
  const opened = browserName === 'chromium' ? context.waitForEvent('page') : null;
  await page.locator('#probe').getByText('Report.pdf', { exact: true }).click({ button: 'middle' });
  expect(await refused(), 'the link itself is not refused').toEqual([true, false]);
  if (opened) await expect(await opened).toHaveURL(/\/board$/);
});

test('a box a page puts in a link is ticked, a file asked for, and the link is not followed', async ({ page, browserName }) => {
  await mount(page, 'a link', 'a button');
  await page.locator('#probe a').evaluate((link) => link.insertAdjacentHTML('beforeend', '<input type="checkbox"><input type="file">'));

  await page.locator('#probe input[type="checkbox"]').click();
  await expect(page.locator('#probe input[type="checkbox"]')).toBeChecked();
  expect(at(page)).toBe('/');
  // Firefox opens the chooser and follows the link around it as well, by itself: preventing the one would prevent both.
  test.skip(browserName === 'firefox', 'the browser follows the link around a chooser by itself');
  const asked = page.waitForEvent('filechooser');
  await page.locator('#probe input[type="file"]').click();
  await asked;
  expect(at(page)).toBe('/');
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

for (const control of ['a button', 'a link', 'a link in a sentence', 'a field', 'an open panel', 'a code editor', 'a spreadsheet'] as const) {
  test(`a row has its pressed look under its own press, and none under the press of ${control} in it`, async ({ page, browserName }) => {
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

    const inside: Partial<Record<Control, Locator>> = {
      'a field': page.locator('#probe input'),
      'an open panel': page.locator('#probe').getByText('Choose one', { exact: true }),
      'a code editor': page.locator('#probe [data-eq-code]'),
      'a spreadsheet': page.locator('#probe [data-eq-sheet]'),
    };
    const inner = inside[control] ?? page.locator('#probe').getByText('Pin', { exact: true });
    await down(inner);
    // Chromium marks what is under a press whose default was refused, as a surface and a panel refuse it. Firefox marks nothing.
    if (browserName === 'chromium' || !['an open panel', 'a code editor', 'a spreadsheet'].includes(control))
      expect(await inner.evaluate((pressed) => pressed.matches(':active'))).toBe(true);
    await expect(surface).toHaveCSS('opacity', '1');
  });
}
