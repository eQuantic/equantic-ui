import { test, expect } from '@playwright/test';
import { spawn, type ChildProcess } from 'node:child_process';
import { readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';

// On a server of its own: it runs the sample in Development and edits its sources, whose modules the suite's server serves too.

/**
 * A hot reload of a page that shows a code surface (#2196). The code surface's lowering rides its node's class, which is a
 * module of the runtime's set, and a module evaluated again under another URL would build another strategy and throw
 * "already has a lowering". The set's folder is named by the hash of the set's files, which an app's build never changes,
 * so every module of it has one URL before and after the reload.
 *
 * The suite runs its own server in Development, where the sample rebuilds on a save, on a port of its own: the rest of
 * the suite pins Production. It edits the sample's `CodeScreen.cs` and puts it back, and the modules built from it too:
 * both servers serve them from the sample's one `wwwroot/_equantic`, so an edit left there fails `every-route` on /code
 * (#2294).
 */

const port = process.env.E2E_HOT_PORT ?? '5232';
const origin = `http://localhost:${port}`;
const sample = resolve(__dirname, '../../../samples/DefaultUIDashboard');
const screen = join(sample, 'Screens/CodeScreen.cs');
const modules = join(sample, 'wwwroot/_equantic');
const hint = 'Rest the pointer on a name';
const edited = 'Rest the pointer on a name (reloaded)';

let server: ChildProcess | undefined;
let original = '';
/** Everything the server wrote, which says when a rebuild starts and when it ends. */
let said = '';

// The server builds the sample and the rebuild after a save takes seconds: the hooks and the case get minutes.
test.describe.configure({ mode: 'serial', timeout: 480_000 });

test.beforeAll(async () => {
  // A hook has the default timeout whatever the describe says, and `dotnet run` builds the sample first when it is stale.
  test.setTimeout(240_000);
  original = readFileSync(screen, 'utf8');
  server = spawn(
    'dotnet',
    ['run', '--project', sample, '--no-launch-profile', '--urls', origin],
    { env: { ...process.env, ASPNETCORE_ENVIRONMENT: 'Development' }, stdio: ['ignore', 'pipe', 'ignore'] },
  );
  server.stdout?.setEncoding('utf8').on('data', (text: string) => (said += text));
  const until = Date.now() + 180_000;
  for (;;) {
    try {
      if ((await fetch(`${origin}/code`)).ok) break;
    } catch {
      // not listening yet
    }
    if (Date.now() > until) throw new Error('the sample did not start');
    await new Promise((done) => setTimeout(done, 1000));
  }
});

test.afterAll(async () => {
  test.setTimeout(180_000);
  try {
    if (original && readFileSync(screen, 'utf8') !== original) await restore();
  } finally {
    server?.kill();
  }
});

/** The modules on disk that hold the edit. */
const editedModules = () =>
  readdirSync(modules, { recursive: true, encoding: 'utf8' }).filter(
    (file) => file.endsWith('.js') && readFileSync(join(modules, file), 'utf8').includes(edited),
  );

/**
 * Puts the source back and waits for the server to build it, the one way the modules follow. A rebuild of the edit may
 * still be running, so what counts is one that started after the source was back, and the edit gone from the disk.
 */
async function restore(): Promise<void> {
  const before = said.length;
  writeFileSync(screen, original);
  const until = Date.now() + 120_000;
  while (!/a source changed, rebuilding[\s\S]*rebuilt in/.test(said.slice(before)) || editedModules().length > 0) {
    if (Date.now() > until) {
      throw new Error(`The sample's modules still hold the edit, and the specs after this one read them: build ` +
        `samples/DefaultUIDashboard again. ${editedModules().join(', ')}\n${said.slice(before)}`);
    }
    await new Promise((done) => setTimeout(done, 250));
  }
}

const setModules = (page: import('@playwright/test').Page) =>
  page.evaluate(() =>
    performance
      .getEntriesByType('resource')
      .map((entry) => new URL(entry.name).pathname)
      .filter((path) => path.startsWith('/_equantic/runtime/'))
      .sort(),
  );

test('a code surface reloads under the same URLs, and hydrates', async ({ page }) => {
  const errors: string[] = [];
  page.on('pageerror', (error) => errors.push(error.message));
  // The stream a page in Production never asks for (production-page.spec.ts, #240) is asked for here, by the same path.
  const stream = page.waitForRequest((request) => new URL(request.url()).pathname === '/_equantic/hmr');
  await page.goto(`${origin}/code`);
  await stream;
  await expect(page.locator('#app')).toContainText(hint);
  await page.waitForFunction(() => (window as unknown as { __EQ_HYDRATION__?: { hydrated: boolean } }).__EQ_HYDRATION__?.hydrated === true);
  const before = await setModules(page);
  expect(before.length).toBeGreaterThan(1);

  writeFileSync(screen, original.replace(hint, edited));
  await expect(page.locator('#app')).toContainText(edited, { timeout: 120_000 });
  // A rebuild that changed the page's markup is not in the server's, so the page draws over it rather than hydrating it:
  // either way the page is routed and drawn, and the record says which.
  await page.waitForFunction(() => {
    const record = (window as unknown as { __EQ_HYDRATION__?: { routed: string; hydrated: boolean; drewOver: string[] } }).__EQ_HYDRATION__;
    return record?.routed === 'CodeScreen' && (record.hydrated || record.drewOver.length > 0);
  });
  const after = await setModules(page);

  expect(after, 'every module of the runtime\'s set has the URL it had before the save').toEqual(before);
  expect(errors, 'no error was thrown, "already has a lowering" among them').toEqual([]);
});

/**
 * A page downloads the semantics its modules name and no other (#3046), so a save can write the page's first call of one
 * whose module the browser never asked for. The page here holds no decimal until the save, and what it then says is the
 * decimal's answer: a double would say 0.30000000000000004.
 */
test('a save that writes the page\'s first decimal brings the decimal, and nothing it held moves', async ({ page }) => {
  await restore();
  const errors: string[] = [];
  page.on('pageerror', (error) => errors.push(error.message));
  await page.goto(`${origin}/code`);
  await expect(page.locator('#app')).toContainText(hint);
  await page.waitForFunction(() => (window as unknown as { __EQ_HYDRATION__?: { hydrated: boolean } }).__EQ_HYDRATION__?.hydrated === true);
  const before = await setModules(page);
  const isDecimal = (path: string) => path.endsWith('/semantics.decimal.js');
  expect(before.filter(isDecimal), 'the page has no decimal yet').toEqual([]);

  writeFileSync(screen, original.replace(`"${hint}`, `(decimal.Parse("0.1") + decimal.Parse("0.2")) + " ${edited}`));
  await expect(page.locator('#app')).toContainText(`0.3 ${edited}`, { timeout: 120_000 });
  const after = await setModules(page);

  expect(after.filter(isDecimal), 'the save brought the decimal').toHaveLength(1);
  expect(after, 'what the page held keeps the URL it had').toEqual(expect.arrayContaining(before));
  expect(errors, 'the page went on').toEqual([]);
});
