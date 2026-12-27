import { defineConfig, devices } from '@playwright/test';
import { specsSaying } from './support/specs';

// The cases that read pages of tests/HydrationSite, not the dashboard: each says so in its spec (support/specs.ts).
// `E2E_SPACE_PORT=5231 npx playwright test -c playwright.space.config.ts`.
const port = process.env.E2E_SPACE_PORT ?? '5231';

export default defineConfig({
  testDir: './tests',
  outputDir: './test-results/hydration-site',
  testMatch: specsSaying('On the hydration site'),
  fullyParallel: false,
  workers: 1,
  forbidOnly: !!process.env.CI,
  reporter: [['list'], ...(process.env.CI ? [['github'] as ['github']] : [])],
  use: { baseURL: `http://localhost:${port}`, trace: 'retain-on-failure' },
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
