import { test, expect, type Page } from '@playwright/test';
import { hydration } from '../support/pages';

/**
 * Loops in a real browser (#713): the dashboard's /layout page draws a live dot whose ring pulses and a typing line
 * whose three dots fade in turn (LiveIndicators.cs). The browser's compositor runs them, so what a loop is worth at a
 * moment is asked of the browser itself: its animations are paused at a time and the computed style is read.
 */

/** What Photon's simulation gives `Curve.Decelerate` at each fraction of the period. */
const DECELERATE: ReadonlyArray<readonly [number, number]> = [[0, 0], [0.1, 0.44633], [0.25, 0.69055], [0.5, 0.88988], [0.9, 0.99651]];

const PULSE_MS = 1600;
const TYPING_MS = 900;

async function open(page: Page) {
  await page.goto('/layout');
  await hydration(page);
  await expect(page.locator('.eq-loop')).toHaveCount(5);
}

/** Every loop of the page at `time`, in document order: the ring's fade, the ring's scale, then the three dots. */
function loopsAt(page: Page, time: number) {
  return page.locator('.eq-loop').evaluateAll((loops, at) => loops.map((loop) => {
    for (const animation of loop.getAnimations()) {
      animation.pause();
      animation.currentTime = at;
    }
    const style = getComputedStyle(loop);
    const box = loop.getBoundingClientRect();
    return {
      scale: style.transform === 'none' ? 1 : new DOMMatrix(style.transform).a,
      opacity: Number(style.opacity),
      x: box.x + box.width / 2,
      y: box.y + box.height / 2,
    };
  }), time);
}

test('a ring pulses about the centre of its dot, on the curve Photon draws it on', async ({ page }) => {
  await open(page);
  const [, rest] = await loopsAt(page, 0);

  for (const [fraction, value] of DECELERATE) {
    const [fade, scale] = await loopsAt(page, PULSE_MS * fraction);
    expect(scale.scale).toBeCloseTo(1 + 1.6 * value, 3);
    expect(fade.opacity).toBeCloseTo(0.6 * (1 - value), 3);
    expect(scale.x).toBeCloseTo(rest.x, 2);
    expect(scale.y).toBeCloseTo(rest.y, 2);
  }
});

test('three dots fade in turn, a third of a period apart, and come back', async ({ page }) => {
  await open(page);

  const opacities = async (time: number) => (await loopsAt(page, time)).slice(2).map((dot) => Number(dot.opacity.toFixed(3)));
  expect(await opacities(0)).toEqual([0.3, 0.533, 0.767]);
  expect(await opacities(TYPING_MS / 3)).toEqual([0.533, 0.767, 1]);
  expect(await opacities(TYPING_MS)).toEqual([1, 0.767, 0.533]);
  expect(await opacities(2 * TYPING_MS)).toEqual([0.3, 0.533, 0.767]);
});

/**
 * A loop's animation is declared by an atomic class, which the page's sheet writes after the shell's: the rule that
 * stills it has to win over a class of its own weight that comes later, and only a cascade says whether it does.
 */
test('Reduce Motion stills every loop the moment it is asked for, and hides the ring', async ({ page }) => {
  const read = () => page.locator('.eq-loop').evaluateAll((loops) => loops.map((loop) => {
    const style = getComputedStyle(loop);
    return { moves: loop.getAnimations().length > 0, drawn: style.visibility === 'visible', opacity: style.opacity, transform: style.transform };
  }));
  await open(page);
  expect((await read()).map((loop) => loop.moves)).toEqual([true, true, true, true, true]);

  await page.emulateMedia({ reducedMotion: 'reduce' });

  const still = { moves: false, opacity: '1', transform: 'none' };
  expect(await read()).toEqual([
    { ...still, drawn: false }, { ...still, drawn: false },
    { ...still, drawn: true }, { ...still, drawn: true }, { ...still, drawn: true },
  ]);

  await page.emulateMedia({ reducedMotion: 'no-preference' });
  expect((await read()).map((loop) => loop.moves && loop.drawn)).toEqual([true, true, true, true, true]);
});
