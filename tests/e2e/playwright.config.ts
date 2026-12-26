import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { defineConfig, devices } from '@playwright/test';

// Another port when a second checkout runs its own server beside this one's: `E2E_PORT=5210 npm test`.
const port = process.env.E2E_PORT ?? '5200';

const config = defineConfig({
  testDir: './tests',
  // These read pages of the hydration site, not the dashboard: playwright.space.config.ts runs them (#2448, #2922, #3013).
  testIgnore: /(space-scope|held-objects|customer-search)\.spec\.ts/,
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
    // the last tile stays inside the edge is asked of Firefox too (#2066). So is what each engine paints between a box
    // that resizes above what is read and the offset that follows it (#2067). What Tab stops at is asked of both (#2124),
    // and so is whether a layer that opens with a motion takes the focus: each computes its own transitions (#2913).
    {
      name: 'firefox',
      testMatch: /(azulejo|field-guide-collapse|sliver-grid|sliver-to-box-adapter|tab-stops|layer-motion)\.spec\.ts/,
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

// Firefox is asked the specs its project names, and every one that says so itself, on a line of its own that starts with
// `// Firefox too:` and gives the reason: a list here is one line that every change with such a spec would edit.
const firefox = config.projects!.find((project) => project.name === 'firefox')!;
const saysSo = readdirSync(join(__dirname, 'tests')).filter((name) =>
  /^\/\/ Firefox too: \S/m.test(readFileSync(join(__dirname, 'tests', name), 'utf8')));
firefox.testMatch = [firefox.testMatch as RegExp, ...saysSo.map((name) => `**/${name}`)];

export default config;
