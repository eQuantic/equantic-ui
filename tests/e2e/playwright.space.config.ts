import { defineConfig, devices } from '@playwright/test';

// The cases that run against the hydration site, which holds the pages they read, not the dashboard: the spacing scale's
// (#2448), what a page keeps beside its server's data (#2922), a search that stops the Server Action before it (#3013), a
// capability the site answers itself (#2967) and a link to a part of the page it is on (#3145).
// `E2E_SPACE_PORT=5231 npx playwright test -c playwright.space.config.ts`.
const port = process.env.E2E_SPACE_PORT ?? '5231';

export default defineConfig({
  testDir: './tests',
  testMatch: /(space-scope|held-objects|customer-search|own-capability|part-of-a-page|node-in-view)\.spec\.ts/,
  fullyParallel: false,
  workers: 1,
  reporter: [['list']],
  use: { baseURL: `http://localhost:${port}` },
  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'] } },
    // Each engine moves to a part of a page in its own order: Firefox scrolls before it fires `popstate`, Chromium after (#3145).
    { name: 'firefox', testMatch: /part-of-a-page\.spec\.ts/, use: { ...devices['Desktop Firefox'] } },
  ],
  webServer: {
    command: `dotnet run --project ../HydrationSite --no-launch-profile --urls http://localhost:${port}`,
    env: { ASPNETCORE_ENVIRONMENT: 'Production' },
    url: `http://localhost:${port}/spacing`,
    reuseExistingServer: !process.env.CI,
    timeout: 240000,
    stdout: 'pipe',
    stderr: 'pipe',
  },
});
