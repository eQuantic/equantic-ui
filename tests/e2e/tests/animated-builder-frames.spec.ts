import { test, expect } from '@playwright/test';
import { hydration, open } from '../support/pages';

/**
 * What a frame of an `AnimatedBuilder` leaves on the screen (#2751). The layout page's ring draws one value twice, as a
 * text and as the sweep of a canvas, so every frame says by itself whether it drew all of what the builder answered: a
 * text at 60% beside a sweep still at 25% is a frame that wrote the one and left the other.
 */

interface Shown {
  /** The percentage the text says. */
  readonly says: number;
  /** How much of the ring is in the sweep's colour, in percent, read from the canvas's own pixels. */
  readonly sweeps: number;
}

test('a canvas in an animated builder is painted at every value the builder draws', async ({ page }) => {
  await open(page, '/layout');
  await hydration(page);
  const ring = page.locator('canvas').filter({ visible: true }).first();
  const advance = page.getByRole('button', { name: 'Advance' });
  await advance.scrollIntoViewIfNeeded();
  const says = page.getByText(/^\d+%$/).first();
  await expect(says).toHaveText('25%');

  const text = await says.elementHandle();
  const canvas = await ring.elementHandle();
  const button = await advance.elementHandle();
  const frames: Shown[] = await page.evaluate(
    async ([told, drawn, press]) => {
      const surface = drawn as HTMLCanvasElement;
      const read = (): { says: number; sweeps: number } => {
        const pixels = surface.getContext('2d')!.getImageData(0, 0, surface.width, surface.height);
        // Half way between the ring's two edges, clockwise from twelve o'clock, which is where the sweep starts.
        const radius = (surface.width * 41) / 96;
        const at = (turn: number): number[] => {
          const angle = turn * 2 * Math.PI - Math.PI / 2;
          const x = Math.round(surface.width / 2 + radius * Math.cos(angle));
          const y = Math.round(surface.height / 2 + radius * Math.sin(angle));
          return [...pixels.data.slice((y * surface.width + x) * 4, (y * surface.width + x) * 4 + 4)];
        };
        const [sweep, track] = [at(0.01), at(0.99)];
        const far = (a: number[], b: number[]): number => a.reduce((sum, value, i) => sum + Math.abs(value - b[i]), 0);
        let inSweep = 0;
        for (let i = 0; i < 200; i++) if (far(at((i + 0.5) / 200), sweep) < far(at((i + 0.5) / 200), track)) inSweep++;
        return { says: parseInt(told!.textContent ?? '', 10), sweeps: inSweep / 2 };
      };
      const seen: { says: number; sweeps: number }[] = [];
      (press as HTMLElement).click();
      const until = performance.now() + 5_000;
      while (performance.now() < until && seen[seen.length - 1]?.says !== 50) {
        await new Promise((resolve) => requestAnimationFrame(resolve));
        seen.push(read());
      }
      return seen;
    },
    [text, canvas, button] as const,
  );

  expect(frames[frames.length - 1].says).toBe(50);
  const between = frames.filter((frame) => frame.says > 25 && frame.says < 50);
  expect(between.length, 'the run is drawn over frames of its own').toBeGreaterThan(2);
  // The text cuts the value to a whole percent, and a sample of the ring is half of one, at either of the sweep's ends.
  const apart = frames.filter((frame) => Math.abs(frame.sweeps - (frame.says + 0.5)) > 1.5);
  expect(apart, 'the frames whose sweep is not at the percentage beside it').toEqual([]);
});
