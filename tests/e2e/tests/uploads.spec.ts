import { createHash } from 'node:crypto';
import { test, expect, type Page } from '@playwright/test';
import { hydration } from '../support/pages';
import { slowLine } from '../support/slow-line';

/**
 * Files sent to the server in parts (#1215), on the sample's /uploads page: the FileUpload component
 * asks the browser's picker for a file, sends it in parts of 8 MB over the upload endpoint, and hands
 * what arrived to the page's Server Action, which reads it as a stream and answers its length and its
 * SHA-256. The answer is the proof that the server holds the bytes that were chosen, every part in its
 * place.
 */

/** Bytes no two parts share, so a part sent twice or out of place changes the hash. */
function model(length: number): Buffer {
  const bytes = Buffer.alloc(length);
  let state = 0x2545f491;
  for (let i = 0; i < length; i++) {
    state ^= state << 13;
    state ^= state >>> 17;
    state ^= state << 5;
    bytes[i] = state & 0xff;
  }
  return bytes;
}

/** Presses the area's button, or another that opens a picker, and answers it with these files. */
async function choose(page: Page, files: { name: string; mimeType: string; buffer: Buffer }[], opener = 'Choose files') {
  const button = page.getByRole('button', { name: opener, exact: true });
  await expect(button).toBeEnabled({ timeout: 20_000 });
  const chooser = page.waitForEvent('filechooser');
  await button.click();
  await (await chooser).setFiles(files);
}

test.describe('Uploads', () => {
  // An exception or a rejected promise nothing handled fails the test that left it, whatever the page
  // showed: in development the runtime puts each one in its error overlay.
  const uncaught = new WeakMap<Page, string[]>();
  test.beforeEach(({ page }) => {
    const errors: string[] = [];
    uncaught.set(page, errors);
    page.on('pageerror', (error) => errors.push(error.message));
  });
  test.afterEach(({ page }) => {
    expect(uncaught.get(page), 'errors nothing in the page handled').toEqual([]);
  });

  test('a file of three parts reaches the Server Action whole', async ({ page }) => {
    const parts: string[] = [];
    page.on('request', (request) => {
      if (request.url().includes('/api/_equantic/uploads')) parts.push(`${request.method()} ${request.headers()['upload-offset'] ?? ''}`.trim());
    });
    await page.goto('/uploads');
    await hydration(page);
    const bytes = model(20 * 1024 * 1024 + 123);
    const sha256 = createHash('sha256').update(bytes).digest('hex');

    await choose(page, [{ name: 'bracket.stl', mimeType: 'model/stl', buffer: bytes }]);

    await expect(page.getByText(`bracket.stl: ${bytes.length} bytes, SHA-256 ${sha256}`)).toBeVisible({
      timeout: 60_000,
    });
    await expect(page.getByText('Uploaded', { exact: true })).toBeVisible();
    await expect(page.getByText('bracket.stl uploaded.')).toBeVisible();
    // Created once, then three parts at the offsets each one ended at.
    expect(parts).toEqual(['POST', 'PATCH 0', `PATCH ${8 * 1024 * 1024}`, `PATCH ${16 * 1024 * 1024}`]);
    // The page forgets an upload that completed, so the same file starts afresh next time.
    expect(await page.evaluate(() => Object.keys(localStorage).filter((key) => key.startsWith('eq-upload:')))).toEqual([]);
  });

  test('a file the policy does not accept is refused in its row, before anything is sent', async ({ page }) => {
    const sent: string[] = [];
    page.on('request', (request) => {
      if (request.url().includes('/api/_equantic/uploads')) sent.push(request.method());
    });
    await page.goto('/uploads');
    await hydration(page);

    await choose(page, [{ name: 'setup.exe', mimeType: 'application/octet-stream', buffer: Buffer.from([1, 2, 3]) }]);

    // The SDK's words, the formats named as the area's hint names them (#2026).
    await expect(page.getByText('Only STL, OBJ, 3MF, TXT files are accepted here.', { exact: true })).toBeVisible();
    await expect(
      page.getByText('setup.exe was not uploaded: Only STL, OBJ, 3MF, TXT files are accepted here.'),
    ).toBeVisible();
    expect(sent).toEqual([]);
  });

  test("the server's own refusal reaches the row in its words", async ({ page }) => {
    // A browser that skipped the page's own check: the server refuses the same file, in the same words. The
    // creation's address may name the page's culture in its query (#2026), so the route matches either.
    await page.route(/\/api\/_equantic\/uploads(\?.*)?$/, (route) =>
      route.fulfill({ status: 413, body: 'The file is larger than the 64 MB accepted here.' }),
    );
    await page.goto('/uploads');
    await hydration(page);

    await choose(page, [{ name: 'notes.txt', mimeType: 'text/plain', buffer: Buffer.from('hello') }]);

    await expect(page.getByText('The file is larger than the 64 MB accepted here.', { exact: true })).toBeVisible({
      timeout: 20_000,
    });
  });

  test('a cancelled upload leaves the server, which is still taking the part the cancel cut', async ({ page, baseURL }) => {
    // What the server answers to a removal is the server's own: the line only makes the part arrive after
    // the browser gave it up, as a real one does (#3387).
    const line = await slowLine(Number(new URL(baseURL as string).port), 1024 * 1024);
    try {
      const removals: number[] = [];
      let upload = '';
      page.on('response', (response) => {
        const method = response.request().method();
        if (!response.url().includes('/api/_equantic/uploads')) return;
        if (method === 'POST') upload = response.headers().location;
        if (method === 'DELETE') removals.push(response.status());
      });
      await page.goto(`http://localhost:${line.port}/uploads`);
      await hydration(page);
      await choose(page, [{ name: 'bracket.stl', mimeType: 'model/stl', buffer: model(20 * 1024 * 1024) }]);
      // Past the first megabyte the server is reading the part, and holds the upload while it does.
      await expect.poll(() => line.carried, { timeout: 20_000 }).toBeGreaterThan(1024 * 1024);

      await page.getByRole('button', { name: 'Cancel', exact: true }).click();
      await expect.poll(() => removals.at(-1), { timeout: 30_000 }).toBe(204);
      // Busy at the first ask, or the line was no slow one and this proves nothing.
      expect(removals[0]).toBe(423);
      const held = await page.evaluate(
        async (url) => (await fetch(url, { method: 'HEAD', headers: { 'Tus-Resumable': '1.0.0' } })).status,
        upload,
      );
      expect(held).toBe(404);
    } finally {
      await line.close();
    }
  });

  test("a page awaits an upload's end, and hands what arrived to its Server Action", async ({ page }) => {
    await page.goto('/uploads');
    await hydration(page);
    const bytes = model(9 * 1024 * 1024);
    const sha256 = createHash('sha256').update(bytes).digest('hex');
    await choose(page, [{ name: 'part.obj', mimeType: 'model/obj', buffer: bytes }], 'Send one file');
    await expect(page.getByText(`part.obj: ${bytes.length} bytes, SHA-256 ${sha256}`)).toBeVisible({ timeout: 60_000 });

    // One the policy refuses has ended before the page waits for it.
    await choose(page, [{ name: 'setup.exe', mimeType: 'application/octet-stream', buffer: Buffer.from([1]) }], 'Send one file');
    await expect(page.getByText('setup.exe was not sent.')).toBeVisible();
  });
});
