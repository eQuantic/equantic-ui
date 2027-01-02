import { defineConfig, devices } from '@playwright/test';
import { specsSaying } from './support/specs';

// Another port when a second checkout runs its own server beside this one's: `E2E_PORT=5210 npm test`.
const port = process.env.E2E_PORT ?? '5200';

export default defineConfig({
  testDir: './tests',
  // A run empties its folder as it starts, so each configuration has one: a shared one kept the last run's traces alone.
  outputDir: './test-results/dashboard',
  // A spec that says it needs another server is run by that server's configuration (support/specs.ts).
  testIgnore: specsSaying('On the hydration site', 'On a server of its own'),
  // The files run side by side and the cases of one file in order. Every case reads the one server below, in a context of its own,
  // so nothing they do meets but the machine's time: four files at once take a runner of four cores 9 minutes, and one at a time 20
  // (#286). A laptop is left one at a time.
  fullyParallel: false,
  workers: process.env.CI ? 4 : 1,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 2 : 0,
  reporter: [
    ['list'],
    ['html', { open: 'never' }],
    // Names a case that failed, and one that passed only when run again, on the run's own page.
    ...(process.env.CI ? [['github'] as ['github']] : []),
  ],
  use: {
    baseURL: `http://localhost:${port}`,
    trace: 'on-first-retry',
    screenshot: 'only-on-failure',
    video: 'retain-on-failure',
  },
  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'] } },
    {
      name: 'firefox',
      testMatch: specsSaying('Firefox too'),
      // A headless Firefox on a runner with no mouse reports no pointer that hovers, so no rule under
      // `@media (hover: hover)` applies in it. A desktop has one: fine and hovering (Gecko's bits 2 and 4).
      use: {
        ...devices['Desktop Firefox'],
        launchOptions: {
          firefoxUserPrefs: { 'ui.primaryPointerCapabilities': 6, 'ui.allPointerCapabilities': 6 },
        },
      },
    },
    { name: 'webkit', testMatch: specsSaying('WebKit too'), use: { ...devices['Desktop Safari'] } },
  ],
  webServer: {
    command: `dotnet run --project ../../samples/DefaultUIDashboard --no-launch-profile --urls http://localhost:${port}`,
    env: {
      // Hot reload's SSE stream keeps the network busy forever — e2e pins PRODUCTION behavior.
      ASPNETCORE_ENVIRONMENT: 'Production',
      // frame-messages.spec.ts (#2078): the frames screen at localhost frames the app at 127.0.0.1, which
      // talks only to the frame host this allows; 127.0.0.1 may frame the pages without being one.
      Eq__FrameHost__AllowedOrigins__0: `http://localhost:${port}`,
      Eq__ContentSecurityPolicy__FrameAncestors__0: `http://127.0.0.1:${port}`,
    },
    url: `http://localhost:${port}`,
    reuseExistingServer: !process.env.CI,
    timeout: 120000,
    stdout: 'pipe', // Capture server output
    stderr: 'pipe',
  },
});
