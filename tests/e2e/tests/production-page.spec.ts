import { test, expect } from '@playwright/test';
import { hydration, open } from '../support/pages';

/**
 * A page in Production asks for nothing of the dev loop (#240). The boot opened the hot reload's stream on every page, and the
 * server maps it only where it streams rebuilds, so every shipped app logged a 404 on every load.
 * `hot-reload-code.spec.ts` holds the other half: the same page in Development does open it.
 */
test('a page in Production asks for no rebuild, and runs a runtime with no dev loop', async ({ page }) => {
  const asked: string[] = [];
  page.on('request', (request) => asked.push(new URL(request.url()).pathname));

  await open(page, '/');
  expect((await hydration(page)).hydrated).toBe(true);
  // The boot asks for the stream before it mounts the page, so a page that hydrated has asked.

  expect(asked.filter((path) => path.endsWith('.js')).length, 'the page loaded its modules').toBeGreaterThan(1);
  expect(asked.filter((path) => path.startsWith('/_equantic/hmr'))).toEqual([]);
  expect(asked.filter((path) => path.endsWith('runtime.dev.js'))).toEqual([]);
});
