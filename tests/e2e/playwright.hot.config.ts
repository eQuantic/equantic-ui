import { defineConfig, devices } from '@playwright/test';
import { specsSaying } from './support/specs';

// The cases that start a server of their own and edit the sample's sources. The modules the sample is served from are its one
// `wwwroot/_equantic`, so nothing else of the suite may run while one does: `npx playwright test -c playwright.hot.config.ts`.
export default defineConfig({
  testDir: './tests',
  outputDir: './test-results/hot-reload',
  testMatch: specsSaying('On a server of its own'),
  fullyParallel: false,
  workers: 1,
  forbidOnly: !!process.env.CI,
  reporter: [['list'], ...(process.env.CI ? [['github'] as ['github']] : [])],
  use: { trace: 'retain-on-failure' },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
});
