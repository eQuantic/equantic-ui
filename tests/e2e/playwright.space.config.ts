import { defineConfig, devices } from '@playwright/test';

// The cases that run against the hydration site, which holds the pages they read, and not the dashboard: the spacing
// scale's (#2448) and the capability a site answers itself (#2967):
// `E2E_SPACE_PORT=5231 npx playwright test -c playwright.space.config.ts`.
const port = process.env.E2E_SPACE_PORT ?? '5231';

export default defineConfig({
  testDir: './tests',
  testMatch: /(space-scope|own-capability)\.spec\.ts/,
  fullyParallel: false,
  workers: 1,
  reporter: [['list']],
  use: { baseURL: `http://localhost:${port}` },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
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
