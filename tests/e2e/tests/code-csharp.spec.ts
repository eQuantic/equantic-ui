import { test, expect, type Page } from '@playwright/test';

/**
 * C# in a page, answered by the server over a real connection (#2937).
 *
 * The page has the editor and none of the compiler. What is typed is listed by the project the server holds, an entry taken is
 * written, a call says its overloads, and a name leads to the file that declares it, which is in the editor beside.
 */
/** A note's own text: the file beside has the same words in a comment, and in its text box. */
const note = (page: Page, text: string) => page.getByText(text, { exact: true });

const program = async (page: Page) => {
  await page.goto('/csharp');
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
  const editor = page.getByRole('textbox', { name: 'Program.cs', exact: true });
  await editor.focus();
  await page.keyboard.press('ControlOrMeta+End');
  return editor;
};

// Firefox too: the abort of a question the next key ends is the browser's own (#2937).
test('a word lists what the project has, and an entry taken is written with what it says of itself', async ({ page }) => {
  const asked: { ask: string; text: { change: { lines: string[] } | null } | null }[] = [];
  page.on('request', (request) => {
    if (new URL(request.url()).pathname === '/api/_equantic/code') asked.push(request.postDataJSON());
  });
  await program(page);

  await page.keyboard.type('circle.Rad');
  const radius = page.getByRole('option', { name: /^Radius\b/ });
  // The first question a server is ever asked loads the compiler.
  await expect(radius).toBeVisible({ timeout: 30_000 });
  await expect(note(page, 'How far it reaches from its centre.')).toBeVisible();

  // The server answered, so the page knows which text it holds. Before that each key tells the whole of it.
  const answered = asked.length;

  await page.keyboard.press('Enter');
  await expect(page.getByRole('option')).toHaveCount(0);
  await expect(page.locator('.eq-code-surface').nth(1)).toContainText('circle.Radius');

  const told = () => asked.slice(answered).flatMap((question) => (question.text?.change ? [question.text.change.lines] : []));
  await expect.poll(told, 'what is written is told as the line it changed').toContainEqual(['circle.Radius']);
  expect(told().filter((lines) => lines.length > 1)).toEqual([]);
});

test('an entry that writes more than its name writes the whole of it', async ({ page }) => {
  await program(page);

  // The compiler offers what a class can override on a line that holds nothing else, so the brace that closes is on its own.
  await page.keyboard.type('class Disc {');
  await page.keyboard.press('Enter');
  await page.keyboard.type('override ToS');
  await expect(page.getByRole('option', { name: /^ToString\b/ })).toBeVisible({ timeout: 30_000 });
  await page.keyboard.press('Enter');

  await expect(page.locator('.eq-code-surface').nth(1)).toContainText('base.ToString()');
});

// Firefox too: the lines above are drawn by the browser while the list closes under the caret (#2947).
test('a type its file does not import is written with its using, and one undo takes both back', async ({ page }) => {
  await program(page);
  const code = page.locator('.eq-code-surface').nth(1);
  await expect(code).not.toContainText('using System.Text.Json;');

  await page.keyboard.type('JsonSerializer');
  const entry = page.getByRole('option', { name: /^JsonSerializer, System\.Text\.Json\b/ });
  await expect(entry).toBeVisible({ timeout: 30_000 });
  // The entry says what it is before it is written, so what it writes is known: its whole name, and what is said of it after.
  await expect(page.getByText(/^class System\.Text\.Json\.JsonSerializer\b/)).toBeVisible();
  await page.keyboard.press('Enter');
  await expect(page.getByRole('option')).toHaveCount(0);
  await expect(code).toContainText('using System.Text.Json;');

  // The caret is after the name, wherever its line went, and the file as the server has it knows the type.
  await page.keyboard.type('.Seri');
  await expect(page.getByRole('option', { name: /^Serialize\b/ }).first()).toBeVisible({ timeout: 30_000 });
  await page.keyboard.press('Escape');

  for (let i = 0; i < 12; i++) {
    await page.keyboard.press('ControlOrMeta+z');
    if (!(await code.textContent())!.includes('using System.Text.Json;')) break;
  }
  await expect(code).toContainText('JsonSerializer');
  await expect(code).not.toContainText('using System.Text.Json;');
});

test('a call says what it takes, and a name leads to the file beside that declares it', async ({ page }) => {
  await program(page);

  await page.keyboard.type('circle.Scale(');
  await expect(note(page, ': How many times as far it reaches.')).toBeVisible({ timeout: 30_000 });
  await page.keyboard.press('Escape');

  await page.keyboard.press('ControlOrMeta+Home');
  await page.keyboard.press('ArrowDown');
  await page.keyboard.press('ArrowDown');
  for (let i = 0; i < 'var circle = new Ci'.length; i++) await page.keyboard.press('ArrowRight');
  await page.keyboard.press('F12');
  await expect(page.getByRole('textbox', { name: 'Shapes.cs', exact: true })).toBeFocused();
});
