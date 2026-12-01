// Scratch, never committed: this machine has no Playwright Chromium, so the run uses the installed Chrome.
import base from './playwright.config';
import { defineConfig } from '@playwright/test';

export default defineConfig({
  ...base,
  reporter: [['list']],
  use: { ...base.use, channel: 'chrome', video: 'off', trace: 'off' },
});
