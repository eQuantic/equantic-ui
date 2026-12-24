import { test, expect, type Locator, type Page } from '@playwright/test';

/**
 * A field of several lines (#2836): the dashboard's `/fields/lines` screen, which Photon lays out too, compiled from the same
 * file (`FieldLinesHostTests`).
 *
 * What is held here is what only a browser answers: what Enter writes, how tall a `<textarea>` is drawn, and where its first
 * line stands beside what the field draws around it.
 */

const ROUTE = '/fields/lines';

const field = (page: Page, name: string) => page.getByRole('textbox', { name, exact: true });

/** The field's box, which is what draws its border, the text's own box, and the height of a line of it. */
async function places(entry: Locator) {
  return entry.evaluate((element) => {
    let box: Element | null = element;
    while (box && parseFloat(getComputedStyle(box).borderTopWidth) === 0) box = box.parentElement;
    if (!box) throw new Error('the field draws no border');
    const [outer, inner] = [box.getBoundingClientRect(), element.getBoundingClientRect()];
    return {
      top: outer.top,
      height: outer.height,
      textTop: inner.top - outer.top,
      textHeight: inner.height,
      line: parseFloat(getComputedStyle(element).lineHeight),
    };
  });
}

/** How far below the top of `entry`'s box the middle of `beside` stands. */
async function middle(entry: Locator, beside: Locator): Promise<number> {
  const box = (await beside.boundingBox())!;
  return box.y + box.height / 2 - (await places(entry)).top;
}

test.beforeEach(async ({ page }) => {
  await page.setViewportSize({ width: 1280, height: 1000 });
  await page.goto(ROUTE);
  await page.waitForLoadState('networkidle');
});

test('the box grows by its lines and by nothing else', async ({ page }) => {
  const one = await places(field(page, 'Subject'));
  for (const [name, lines] of [['Message', 4], ['Reply', 3], ['Notes', 2]] as const) {
    const several = await places(field(page, name));
    expect(several.height, `${name} is a field of one line and ${lines - 1} lines more`).toBeCloseTo(one.height + (lines - 1) * one.line, 0);
    expect(several.textHeight, `${name} shows ${lines} lines of text`).toBeCloseTo(lines * one.line, 0);
  }
});

test('the first line stands where a field of one line has its text, with what is beside it', async ({ page }) => {
  const message = field(page, 'Message');
  const one = await places(field(page, 'Subject'));
  const first = one.height / 2;
  const { textTop, line } = await places(message);
  expect(textTop + line / 2, 'the first line of the text').toBeCloseTo(first, 0);
  expect(await middle(message, page.getByText('To all:', { exact: true })), 'the prefix').toBeCloseTo(first, 0);
  expect(await middle(message, page.getByRole('button', { name: 'Clear the message' })), 'the trailing button').toBeCloseTo(first, 0);
});

test('Enter writes a line, and the box and the first line keep their place while it is typed in', async ({ page }) => {
  const message = field(page, 'Message');
  const lines = page.getByRole('group', { name: 'Lines', exact: true });
  const before = await places(message);
  await message.click();
  await page.keyboard.type('One');
  await page.keyboard.press('Enter');
  await page.keyboard.type('two');
  await expect(message).toHaveValue('One\ntwo');
  await expect(lines).toHaveText('The message has 2 lines.');
  expect(await places(message), 'the thicker border of the focus moves nothing').toEqual(before);

  for (let line = 3; line <= 9; line++) {
    await page.keyboard.press('Enter');
    await page.keyboard.type(`line ${line}`);
  }
  await expect(lines).toHaveText('The message has 9 lines.');
  expect(await places(message), 'what goes past the lines scrolls').toEqual(before);
  expect(await message.evaluate((element) => element.scrollTop), 'the caret stays in view').toBeGreaterThan(0);

  await page.getByRole('button', { name: 'Clear the message' }).click();
  await expect(message).toHaveValue('');
  await expect(lines).toHaveText('The message has 1 line.');
});

test('a field of a form keeps the lines typed in it', async ({ page }) => {
  const notes = field(page, 'Notes');
  await notes.click();
  await page.keyboard.press('Enter');
  await page.keyboard.type('Second line');
  await expect(notes).toHaveValue('\nSecond line');
  await expect(notes).toBeFocused();
});

test("a value that starts with an empty line keeps it in the server's page", async ({ browser, baseURL }) => {
  const context = await browser.newContext({ javaScriptEnabled: false, baseURL });
  try {
    const page = await context.newPage();
    await page.goto(ROUTE);
    // No script of the page runs, so the value is the one the parser read from the server's text.
    await expect(field(page, 'Reply')).toHaveValue('\n> Can it ship on Monday?');
  } finally {
    await context.close();
  }
});
