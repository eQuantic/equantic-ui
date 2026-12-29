import { test, expect, type Page } from '@playwright/test';

// On the hydration site: /consent/asked and /consent/drawn, since the site registers its own class for the consent.

/**
 * A site that registers its own class for a capability of the SDK's is answered by it in the browser, whichever page the
 * visit opens first (#2967). `tests/HydrationSite` registers `HouseConsent`, which says "Denied" where the browser's own
 * class says "Unknown" to a new visitor and draws the banner. The first registration of a visit stays, so the two pages
 * are opened in both orders: the one that asks for the consent, and the one that only draws the SDK's banner, whose module
 * brings the browser's class with it.
 */

const hydrated = (page: Page) =>
  page.waitForFunction(() => (window as unknown as { __EQ_HYDRATION__?: { hydrated: boolean } }).__EQ_HYDRATION__?.hydrated === true);

const banner = (page: Page) => page.getByRole('button', { name: /accept/i });

test('the page that asks, then the one that draws the banner', async ({ page }) => {
  await page.goto('/consent/asked');
  await hydrated(page);
  await expect(page.getByText('Consent: Denied')).toBeVisible();

  await page.getByText('The banner', { exact: true }).click();
  await expect(page.getByText("The banner's page")).toBeVisible();
  await expect(banner(page)).toHaveCount(0);
});

test('the page that draws the banner, then the one that asks', async ({ page }) => {
  await page.goto('/consent/drawn');
  await hydrated(page);
  await expect(banner(page)).toHaveCount(0);

  await page.getByText('The answer', { exact: true }).click();
  await expect(page.getByText('Consent: Denied')).toBeVisible();
});
