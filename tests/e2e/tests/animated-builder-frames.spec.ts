import { test, expect } from '@playwright/test';
import { hydration, open } from '../support/pages';

/**
 * What a frame of an `AnimatedBuilder` leaves on the screen (#2751). The layout page's meter draws one value twice, as a
 * text and as the bar of a canvas that fills its room, which is painted once its box is laid out. So every frame says by
 * itself whether it left all of what the builder answered: a text at 40% beside a bar still at 25% wrote one of them.
 */

interface Shown {
  /** The percentage the text says. */
  readonly says: number;
  /** How much of the track the bar covers, in percent. Negative when the canvas has no picture. */
  readonly covers: number;
}

test('a canvas that fills its room is painted at every value an animated builder draws', async ({ page }) => {
  await open(page, '/layout');
  await hydration(page);
  await page.getByRole('button', { name: 'Fill more' }).scrollIntoViewIfNeeded();
  await expect(page.getByText(/^Filled \d+%$/)).toHaveText('Filled 25%');

  const frames: Shown[] = await page.evaluate(async () => {
    const press = [...document.querySelectorAll('button')].find((button) => button.textContent === 'Fill more')!;
    const read = (): { says: number; covers: number } => {
      const canvas = document.querySelector('svg[aria-label="Meter"]')!;
      const [track, bar] = [...canvas.children].map((shape) => (shape as SVGGraphicsElement).getBBox().width);
      const told = [...document.querySelectorAll('*')].find((element) =>
        element.children.length === 0 && /^Filled \d+%$/.test(element.textContent ?? ''));
      return {
        says: parseInt(told?.textContent?.replace('Filled ', '') ?? '', 10),
        covers: track > 0 ? (bar / track) * 100 : -1,
      };
    };
    const seen: { says: number; covers: number }[] = [];
    press.click();
    const until = performance.now() + 5_000;
    while (performance.now() < until && seen[seen.length - 1]?.says !== 50) {
      await new Promise((resolve) => requestAnimationFrame(resolve));
      seen.push(read());
    }
    return seen;
  });

  expect(frames[frames.length - 1]?.says).toBe(50);
  const between = frames.filter((frame) => frame.says > 25 && frame.says < 50);
  expect(between.length, 'the run is drawn over frames of its own').toBeGreaterThan(2);
  // The text cuts the value to a whole percent, and the bar is the value itself.
  const apart = frames.filter(({ says, covers }) => covers < says - 0.1 || covers > says + 1.1);
  expect(apart, 'the frames whose bar is not at the percentage beside it').toEqual([]);
});
