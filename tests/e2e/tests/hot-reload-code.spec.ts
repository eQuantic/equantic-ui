import { test, expect } from '@playwright/test';
import { spawn, type ChildProcess } from 'node:child_process';
import { readFileSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';

/**
 * A hot reload of a page that shows a code surface (#2196). The code surface's lowering rides its node's class, which is a
 * module of the runtime's set, and a module evaluated again under another URL would build another strategy and throw
 * "already has a lowering". The set's folder is named by the hash of the set's files, which an app's build never changes,
 * so every module of it has one URL before and after the reload.
 *
 * The suite runs its own server in Development, where the sample rebuilds on a save, on a port of its own: the rest of
 * the suite pins Production. It edits the sample's `CodeScreen.cs` and puts it back.
 */

const port = process.env.E2E_HOT_PORT ?? '5232';
const origin = `http://localhost:${port}`;
const screen = resolve(__dirname, '../../../samples/DefaultUIDashboard/Screens/CodeScreen.cs');
const hint = 'Rest the pointer on a name';
const edited = 'Rest the pointer on a name (reloaded)';

let server: ChildProcess | undefined;
let original = '';

// The server builds the sample and the rebuild after a save takes seconds: the hooks and the case get minutes.
test.describe.configure({ mode: 'serial', timeout: 480_000 });

test.beforeAll(async () => {
  // A hook has the default timeout whatever the describe says, and `dotnet run` builds the sample first when it is stale.
  test.setTimeout(240_000);
  original = readFileSync(screen, 'utf8');
  server = spawn(
    'dotnet',
    ['run', '--project', resolve(__dirname, '../../../samples/DefaultUIDashboard'), '--no-launch-profile', '--urls', origin],
    { env: { ...process.env, ASPNETCORE_ENVIRONMENT: 'Development' }, stdio: 'ignore' },
  );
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

test.afterAll(() => {
  if (original) writeFileSync(screen, original);
  server?.kill();
});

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
  await page.goto(`${origin}/code`);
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
