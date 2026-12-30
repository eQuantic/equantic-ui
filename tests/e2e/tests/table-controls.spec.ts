import { expect, test, type Page } from '@playwright/test';
import { hydration, nextFrames, open } from '../support/pages';

/**
 * A control a `Table`'s builder draws in a cell stays the control it is (#2293). A grid stretches what it holds across the column,
 * which a text does not show. A checkbox shows it: it was pressed across its whole column. Both stand in the middle of a row an
 * open editor made tall (#3172).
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

/**
 * What two texts draw follows their own element: a browser paints the lines past a cut in whatever height is left under them, and a
 * gradient runs over the whole height. In a row another cell makes tall, each stays as tall as its own lines, in the row's middle.
 */
test('a text of two lines and one with a gradient keep their own height in a tall row (#2293)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  const { row, texts } = await page.evaluate(async () => {
    const { StatefulComponent, Text, SizeValue, Box, BoxStyle, Brush, GradientLine, GradientStop, Color, ColorToken } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const { Table } = await import('@equantic/runtime/Table.js' as string);
    const stop = (red: number, blue: number) => GradientStop.fromColorToken(new ColorToken(Color.fromRgb(red, 0, blue)));
    const words = 'one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen sixteen';

    class Probe extends StatefulComponent {
      build() {
        const fill = Brush.linear(GradientLine.fromGradientDirection('toBottom'), [stop(255, 0), stop(0, 255)]);
        return new Table(['a', 'b', 'c', 'd'], [['', '', '', '']], null, (_: number, column: number) =>
          column === 0 ? new Text(words, null, null, 2)
            : column === 1 ? new Text('Total', null, null, null, null, false, false, null, 0, false, false, null, fill)
              : column === 2 ? new Text('one line')
                : new Box(new BoxStyle({ width: SizeValue.fixed(20), height: SizeValue.fixed(160) })));
      }
    }
    const host = document.createElement('div');
    host.style.cssText = 'position: fixed; left: 20px; top: 80px; width: 480px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
    await new Promise((done) => requestAnimationFrame(() => requestAnimationFrame(done)));
    const spans = [...host.querySelectorAll('span')].slice(-3);
    return {
      row: spans[0].parentElement!.getBoundingClientRect().height,
      texts: spans.map((span) => ({ height: span.getBoundingClientRect().height, line: parseFloat(getComputedStyle(span).lineHeight) })),
    };
  });
  const [twoLines, filled, line] = texts;
  expect(row, 'the row is a tall one, and a text is its grid\'s item').toBeGreaterThanOrEqual(160);
  expect(twoLines.height, 'two lines, and no room under them for a third').toBeCloseTo(2 * twoLines.line, 0);
  expect(filled.height, 'the gradient runs over the line it fills').toBeCloseTo(filled.line, 0);
  expect(line.height, 'a line of text is as tall as its line').toBeCloseTo(line.line, 0);
});

test('a control in a cell is pressed where it is drawn, and stands in the middle of a row that grows (#2293, #3172)', async ({ page }) => {
  await mountTable(page);
  const probe = page.locator('#table-probe');
  const boxes = await Promise.all([0, 1].map(async (row) => {
    const pick = (await probe.getByRole('checkbox', { name: `Pick ${row}` }).boundingBox())!;
    // The words are the grid's items, so what holds them is the row's cells.
    const words = probe.getByText(`Row ${row}`, { exact: true });
    const name = (await words.boundingBox())!;
    const cells = (await words.locator('..').boundingBox())!;
    return { pick, name, cells };
  }));
  const [tall, short] = boxes;

  expect(tall.cells.height, 'the first row is a tall one').toBeGreaterThanOrEqual(90);
  expect(tall.pick.width, 'a checkbox is as wide as it draws').toBeLessThan(40);
  expect([tall.pick.width, tall.pick.height], 'the same in both rows').toEqual([short.pick.width, short.pick.height]);
  const middle = (box: { y: number; height: number }) => box.y + box.height / 2;
  for (const { pick, name, cells } of boxes)
    for (const box of [pick, name]) expect(Math.abs(middle(box) - middle(cells)), 'in the middle of its row').toBeLessThan(0.6);

  // A press beside it, in its own cell, is a press on the row.
  await page.mouse.click(short.pick.x + 100, short.pick.y + short.pick.height / 2);
  await expect(probe.getByRole('checkbox', { name: 'Pick 1' })).not.toBeChecked();
  await probe.getByRole('checkbox', { name: 'Pick 1' }).click();
  await expect(probe.getByRole('checkbox', { name: 'Pick 1' })).toBeChecked();

  // A heading that is pressed is held as a cell is.
  expect((await probe.getByRole('button', { name: 'Name' }).boundingBox())!.width).toBeLessThan(100);
});
