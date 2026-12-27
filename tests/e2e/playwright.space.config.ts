import { defineConfig, devices } from '@playwright/test';

// The cases that run against the hydration site, which holds the pages they read, not the dashboard: the spacing scale's
// (#2448), a section's colours (#2310, #2311), what a page keeps beside its server's data (#2922), a search that stops the
// Server Action before it (#3013) and a capability the site answers itself (#2967).
// `E2E_SPACE_PORT=5231 npx playwright test -c playwright.space.config.ts`.
const port = process.env.E2E_SPACE_PORT ?? '5231';

export default defineConfig({
  testDir: './tests',
  testMatch: /(space-scope|colour-scope|held-objects|customer-search|own-capability)\.spec\.ts/,
  fullyParallel: false,
  workers: 1,
  reporter: [['list']],
  use: { baseURL: `http://localhost:${port}` },
  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'] } },
    // The colours rest on claims each engine decides: a variable that holds `currentcolor`, `::selection` in a scope.
    // A Linux runner has no pointer, and Firefox then answers `hover: none`: 6 is a fine pointer that hovers.
    { name: 'firefox', testMatch: /colour-scope\.spec\.ts/, use: { ...devices['Desktop Firefox'],
      launchOptions: { firefoxUserPrefs: { 'ui.primaryPointerCapabilities': 6, 'ui.allPointerCapabilities': 6 } } } },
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
