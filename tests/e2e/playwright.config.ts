import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { defineConfig, devices } from '@playwright/test';

// Another port when a second checkout runs its own server beside this one's: `E2E_PORT=5210 npm test`.
const port = process.env.E2E_PORT ?? '5200';

const config = defineConfig({
  testDir: './tests',
  // These read pages of the hydration site, not the dashboard: playwright.space.config.ts runs them (#2448, #2922, #3013, #2967, #3145).
  testIgnore: /(space-scope|held-objects|customer-search|own-capability|part-of-a-page)\.spec\.ts/,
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
    // the last tile stays inside the edge is asked of Firefox too (#2066). What Tab stops at is asked of both (#2124),
    // and so is whether a layer that opens with a motion takes the focus: each computes its own transitions (#2913).
    // A control of several nodes is a host that generates no box, and a sized state is a slot around one: what each engine
    // matches and glides there is read in both (#2569, #2602).
    {
      name: 'firefox',
      testMatch: /(azulejo|brushes|code-wide-letters|control-states|field-guide-collapse|sliver-grid|tab-stops|layer-motion)\.spec\.ts/,
      // A headless Firefox on a runner with no mouse reports no pointer that hovers, so no rule under
      // `@media (hover: hover)` applies in it. A desktop has one: fine and hovering (Gecko's bits 2 and 4).
      use: {
        ...devices['Desktop Firefox'],
        launchOptions: {
          firefoxUserPrefs: { 'ui.primaryPointerCapabilities': 6, 'ui.allPointerCapabilities': 6 },
        },
      },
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
