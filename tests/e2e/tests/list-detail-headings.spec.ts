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
