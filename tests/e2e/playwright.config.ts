import { defineConfig, devices } from '@playwright/test';

// Another port when a second checkout runs its own server beside this one's: `E2E_PORT=5210 npm test`.
const port = process.env.E2E_PORT ?? '5200';

export default defineConfig({
  testDir: './tests',
  // The spacing scale's case reads a page of the hydration site, not the dashboard: playwright.space.config.ts runs it (#2448).
  testIgnore: /space-scope\.spec\.ts/,
  fullyParallel: false, // Run tests sequentially for better control
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 2 : 0,
  workers: 1, // Single worker to avoid port conflicts
  reporter: [
    ['list'],
    ['html', { open: 'never' }]
  ],
  use: {
    baseURL: `http://localhost:${port}`,
    trace: 'on-first-retry',
    screenshot: 'only-on-failure',
    video: 'retain-on-failure',
  },
  projects: [
    {
      name: 'chromium',
      use: { ...devices['Desktop Chrome'] },
    },
    // The azulejo's comparison with the goldens is Firefox's (CI holds Chrome to them with a script), and its mask
    // held in a page's state is proved in both engines (#1938). The field guide's collapsing bar rests on three CSS claims
    // the layout engines decide (a negative sticky top, sticky inside sticky, a calc() as a color-mix percentage), so the
    // numbers it reads are Firefox's as well (#1558).
    // The grid sliver's flexible tracks in a scroller of a fractional width are each engine's own rounding, so whether
    // the last tile stays inside the edge is asked of Firefox too (#2066). What Tab stops at is asked of both (#2124), and
    // so is every case of the focus: the walk's order is the engine's own, and the two stop at different scrollers (#2823).
    // Whether a layer that opens with a motion takes the focus is each one's too, by the transitions it computes (#2913),
    // and so is how tall a textarea of so many rows is drawn (#2836).
    {
      name: 'firefox',
      testMatch: /(azulejo|field-guide-collapse|field-lines|focus|sliver-grid|tab-stops|layer-motion)\.spec\.ts/,
      use: { ...devices['Desktop Firefox'] },
    },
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
