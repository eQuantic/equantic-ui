import { expect, test, type Page } from '@playwright/test';
import { hydration, nextFrames, open } from '../support/pages';

/**
 * A control a `Table`'s builder draws in a cell stays the control it is (#2293). A grid stretches what it holds across the column
 * and down to the tallest cell of the row, which a text does not show. A checkbox shows it: it was pressed across its whole
 * column, and sat in the middle of a row an open editor had made tall, while the words beside it stayed at the top.
 *
 * jsdom lays nothing out, so this is the browser's own answer, over a table of the runtime's own modules mounted in the page.
 */
async function mountTable(page: Page): Promise<void> {
  await open(page, '/');
  await hydration(page);
  await page.evaluate(async () => {
    const load = (name: string) => import(`@equantic/runtime/${name}.js`);
    const { StatefulComponent, Text, SizeValue, Box, BoxStyle, Pressable } = (await import('@equantic/runtime')) as Record<string, any>;
    const [{ Table }, { Checkbox }] = await Promise.all(['Table', 'Checkbox'].map(load));

    class Probe extends StatefulComponent {
      _picked: boolean[] = [false, false];
      build() {
        const toggle = (row: number) => () => this.setState(() => { this._picked[row] = !this._picked[row]; });
        return new Table(['Pick', 'Name', 'Edit'], [['', '', ''], ['', '', '']],
          (column: number) => (column === 1 ? new Pressable(new Text('Name'), () => {}) : new Text(`Heading ${column}`)),
          (row: number, column: number) =>
            column === 0 ? new Checkbox(this._picked[row], toggle(row), null, null, false, `Pick ${row}`)
              : column === 1 ? new Text(`Row ${row}`)
                // The first row holds something tall, as a cell with its editor open does.
                : new Box(new BoxStyle({ width: SizeValue.fixed(20), height: SizeValue.fixed(row === 0 ? 90 : 20) })));
      }
    }
    const host = document.createElement('div');
    host.id = 'table-probe';
    host.style.cssText = 'position: fixed; left: 20px; top: 80px; width: 620px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  });
  await nextFrames(page);
}

test('a control in a cell is pressed where it is drawn, and stays at the top of a row that grows (#2293)', async ({ page }) => {
  await mountTable(page);
  const probe = page.locator('#table-probe');
  const boxes = await Promise.all([0, 1].map(async (row) => {
    const pick = (await probe.getByRole('checkbox', { name: `Pick ${row}` }).boundingBox())!;
    const name = (await probe.getByText(`Row ${row}`, { exact: true }).boundingBox())!;
    return { pick, name };
  }));
  const [tall, short] = boxes;

  // The words are the grid's items, so the first row's say how tall it is and where its top is.
  expect(tall.name.height, 'the first row is a tall one').toBeGreaterThanOrEqual(90);
  expect(tall.pick.width, 'a checkbox is as wide as it draws').toBeLessThan(40);
  expect([tall.pick.width, tall.pick.height], 'the same in both rows').toEqual([short.pick.width, short.pick.height]);
  expect(Math.round(tall.pick.y - tall.name.y), 'at the top of its row, as in the short one').toBe(Math.round(short.pick.y - short.name.y));

  // A press beside it, in its own cell, is a press on the row.
  await page.mouse.click(short.pick.x + 100, short.pick.y + short.pick.height / 2);
  await expect(probe.getByRole('checkbox', { name: 'Pick 1' })).not.toBeChecked();
  await probe.getByRole('checkbox', { name: 'Pick 1' }).click();
  await expect(probe.getByRole('checkbox', { name: 'Pick 1' })).toBeChecked();

  // A heading that is pressed is held as a cell is.
  expect((await probe.getByRole('button', { name: 'Name' }).boundingBox())!.width).toBeLessThan(100);
});
