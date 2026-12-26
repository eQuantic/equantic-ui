import { expect, test, type Page } from '@playwright/test';
import { hydration, limitFor, nextFrames, open } from '../support/pages';

/**
 * A screen has one level-1 heading, whichever shape of a `ListDetail` the window shows (#2675).
 *
 * The web writes both shapes and a media query hides one, which jsdom does not apply: the markup always holds the titles of the
 * two. What a reader hears is the browser's to say, so this reads the headings of the accessibility tree, in which what is not
 * displayed has no part.
 */
async function headings(page: Page, level?: number): Promise<string[]> {
  await page.evaluate(async (level) => {
    const { StatefulComponent, Text } = (await import('@equantic/runtime')) as Record<string, any>;
    const { ListDetail } = (await import('@equantic/runtime/ListDetail.js' as string)) as Record<string, any>;
    class Probe extends StatefulComponent {
      build() {
        return new ListDetail(
          () => new Text('The list'), () => new Text('The message'), () => {},
          () => new Text('Inbox'), () => new Text('Message'), null, null, 360, 840, ...(level ? [level] : []));
      }
    }
    document.getElementById('headings-probe')?.remove();
    const host = document.createElement('div');
    host.id = 'headings-probe';
    host.style.cssText = 'position: fixed; inset: 0; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  }, level);
  await nextFrames(page);
  const read: string[] = [];
  for (const rank of [1, 2, 3, 4, 5, 6]) {
    const found = await page.locator('#headings-probe').getByRole('heading', { level: rank }).allInnerTexts();
    read.push(...found.map((text) => `${rank} ${text}`));
  }
  return read;
}

/**
 * A level is the element's tag, so the title of the open item needs another element once the list beside it takes a title,
 * and the browser drops the focus of what is moved into it. The person on the link in the title stays on it, and a dialog
 * they opened from there gives the focus back to it, whatever the list loaded meanwhile.
 */
test('a title that goes one level under keeps the link in it, and the focus on it (#2675)', async ({ page }) => {
  await page.setViewportSize({ width: 1280, height: 900 });
  await open(page, '/');
  await hydration(page);
  await page.evaluate(async () => {
    const { $eq, Column, Pressable, Stack, StatefulComponent, Text, TextRun } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const { ListDetail } = (await import('@equantic/runtime/ListDetail.js' as string)) as Record<string, any>;
    const { Dialog } = (await import('@equantic/runtime/Dialog.js' as string)) as Record<string, any>;
    const { DialogAction } = (await import('@equantic/runtime/DialogAction.js' as string)) as Record<string, any>;
    class Probe extends StatefulComponent {
      folder: string | null = null;
      finding = false;
      build() {
        const link = () => new Text('', null, null, 0, null, false, false, null, 0, false, false,
          [$eq.withPatch(new TextRun('Message'), { destination: '/m/1' })]);
        const list = () => {
          const rows = new Column(0);
          if (this.folder !== null) for (const row of ['First', 'Second']) rows.add(new Pressable(new Text(row), () => {}, { label: row }));
          return rows;
        };
        const root = new Stack();
        root.add(new ListDetail(list, () => new Text('The message'), () => {},
          () => (this.folder === null ? null : new Text(this.folder)), link));
        if (this.finding) root.add(new Dialog(new Text('Find'), new Text('Nothing yet'), [new DialogAction(new Text('Close'), () => {})]));
        return root;
      }
    }
    const host = document.createElement('div');
    host.id = 'headings-probe';
    host.style.cssText = 'position: fixed; inset: 0; z-index: 9; background: white;';
    document.body.appendChild(host);
    const probe = new Probe() as any;
    probe.mount(host);
    (window as any).nameList = (folder: string | null) => probe.setState(() => (probe.folder = folder));
    (window as any).showFind = (finding: boolean) => probe.setState(() => (probe.finding = finding));
  });
  await nextFrames(page);
  const title = (level: number) =>
    page.locator('#headings-probe').getByRole('heading', { level, name: 'Message' }).getByRole('link');
  await title(1).focus();
  await expect(title(1)).toBeFocused();

  await page.evaluate(() => (window as any).nameList('Inbox'));
  await nextFrames(page);
  await expect(title(2)).toBeFocused();

  await page.evaluate(() => (window as any).nameList(null));
  await nextFrames(page);
  await expect(title(1)).toBeFocused();

  await page.evaluate(() => (window as any).showFind(true));
  await expect(page.locator('#headings-probe').getByRole('button', { name: 'Close' })).toBeFocused();
  await page.evaluate(() => (window as any).nameList('Inbox'));
  await nextFrames(page);
  await page.evaluate(() => (window as any).showFind(false));
  await expect(title(2)).toBeFocused();
});

test('a list-detail has one level-1 heading in a narrow window and in a wide one (#2675)', async ({ page }) => {
  test.setTimeout(limitFor(2));
  for (const [width, first, second] of [[390, ['1 Message'], ['2 Message']],
    [1280, ['1 Inbox', '2 Message'], ['2 Inbox', '3 Message']]] as [number, string[], string[]][]) {
    await page.setViewportSize({ width, height: 900 });
    await open(page, '/');
    await hydration(page);
    expect(await headings(page), `${width} wide`).toEqual(first);
    expect(await headings(page, 2), `${width} wide, under a bar that names the screen`).toEqual(second);
  }
});
