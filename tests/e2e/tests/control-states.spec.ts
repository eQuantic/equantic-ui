import { test, expect, type Locator, type Page } from '@playwright/test';
import { hydration, nextFrames, notAdopted, open } from '../support/pages';

/**
 * What a control's state reaches, driven in a browser on the sample's /control-states: a state's own size and corners
 * (#2569), which no unit test can see glide, and a control of several nodes, whose parts follow it under a real pointer
 * and a real keyboard (#2602).
 */

async function drawn(page: Page) {
  await open(page, '/control-states');
  expect(notAdopted('/control-states', await hydration(page))).toBeNull();
  await nextFrames(page);
}

/** An element's rectangle on the page. */
const rect = (element: Locator) => element.evaluate((node) => {
  const { x, y, width, height } = node.getBoundingClientRect();
  return { x, y, width, height, cx: x + width / 2, cy: y + height / 2 };
});

/** The element with its transitions stopped half way through, read while they stand there. */
const halfWay = (element: Locator) => element.evaluate((node) => {
  getComputedStyle(node).width;
  const animations = node.getAnimations();
  for (const animation of animations) {
    animation.pause();
    animation.currentTime = Number(animation.effect!.getComputedTiming().duration) / 2;
  }
  const box = node.getBoundingClientRect();
  const read = {
    moving: animations.length,
    width: box.width,
    cx: box.x + box.width / 2,
    cy: box.y + box.height / 2,
    radius: Number.parseFloat(getComputedStyle(node).borderTopLeftRadius),
  };
  for (const animation of animations) animation.play();
  return read;
});

const style = (element: Locator, name: 'color' | 'borderTopColor' | 'borderTopLeftRadius' | 'boxShadow') =>
  element.evaluate((node, property) => getComputedStyle(node)[property], name);

test('a pressed handle grows about its own centre, gliding, and moves nothing around it', async ({ page }) => {
  await drawn(page);
  const control = page.getByRole('switch', { name: 'Sync' });
  const slot = control.locator('.eq-slot');
  const handle = slot.locator('> .eq-box');
  const rest = await rect(handle);
  const track = await rect(control);
  const room = await rect(slot);
  expect(rest.width).toBe(16);

  await page.mouse.move(rest.cx, rest.cy);
  await page.mouse.down();
  const half = await halfWay(handle);
  expect(half.moving).toBeGreaterThan(0);
  expect(half.width).toBeGreaterThan(16);
  expect(half.width).toBeLessThan(28);
  expect(half.cx).toBeCloseTo(rest.cx, 1);
  expect(half.cy).toBeCloseTo(rest.cy, 1);

  await expect.poll(async () => (await rect(handle)).width).toBe(28);
  const pressed = await rect(handle);
  expect(pressed.cx).toBeCloseTo(rest.cx, 1);
  expect(pressed.cy).toBeCloseTo(rest.cy, 1);
  expect(await rect(control)).toEqual(track);
  expect(await rect(slot)).toEqual(room);

  await page.mouse.up();
  const pictured = page.getByRole('switch', { name: 'Pictured pressed' }).locator('.eq-slot > .eq-box');
  expect((await rect(pictured)).width).toBe(28);
});

test('a full corner glides to a small one as it is drawn', async ({ page }) => {
  await drawn(page);
  const box = page.getByRole('button', { name: 'Morph', exact: true }).locator('> .eq-box');
  expect(await style(box, 'borderTopLeftRadius')).toBe('20px');

  const at = await rect(box);
  await page.mouse.move(at.cx, at.cy);
  await page.mouse.down();
  const half = await halfWay(box);
  expect(half.moving).toBeGreaterThan(0);
  // A corner written 999 would still be past the box's half here: interpolated as drawn, it is between the two.
  expect(half.radius).toBeGreaterThan(8);
  expect(half.radius).toBeLessThan(20);
  await expect.poll(() => style(box, 'borderTopLeftRadius')).toBe('8px');
  await page.mouse.up();
});

test('the ring of a surface a state sizes is drawn round the box in its slot', async ({ page }) => {
  await drawn(page);
  // The sample has no control whose own surface a state sizes: the sheet's rules are asked of that markup itself.
  await page.evaluate(() => {
    const main = document.querySelector('.eq-pressable')!.parentElement!;
    main.insertAdjacentHTML('afterbegin', '<button id="sized" class="eq-pressable" aria-label="Sized">'
      + '<div class="eq-slot" style="width:40px;height:40px"><div class="eq-box" style="width:28px;height:28px"></div></div></button>');
  });
  const control = page.locator('#sized');
  await control.focus();
  await page.keyboard.press('Shift+Tab');
  await page.keyboard.press('Tab');
  await expect(control).toBeFocused();

  await expect.poll(() => style(control.locator('.eq-slot > .eq-box'), 'boxShadow')).not.toBe('none');
  expect(await style(control.locator('.eq-slot'), 'boxShadow')).toBe('none');
});

/** The first field of the screen: the box with the entry, and the box of the label above it. */
async function field(page: Page) {
  const entry = page.getByRole('textbox', { name: 'Email' }).first();
  const box = page.locator('[data-field-box]');
  await entry.evaluate((node) => {
    let at = node.parentElement!;
    while (getComputedStyle(at).borderTopWidth !== '1px') at = at.parentElement!;
    at.setAttribute('data-field-box', '');
  });
  const label = page.getByText('Email', { exact: true }).first().locator('xpath=ancestor::div[contains(@class,"eq-box")][1]');
  return { entry, box, label };
}

test('a part follows the control it is part of: hovered and focused with it', async ({ page }) => {
  await drawn(page);
  const { entry, box, label } = await field(page);
  const border = await style(box, 'borderTopColor');
  const ink = await style(label, 'color');

  await label.hover();
  await expect.poll(() => style(box, 'borderTopColor'), 'the pointer on the label hovers the field').not.toBe(border);
  await page.mouse.move(0, 0);
  await expect.poll(() => style(box, 'borderTopColor')).toBe(border);

  await entry.focus();
  await expect.poll(() => style(label, 'color'), 'the entry focused is the field focused').not.toBe(ink);
  const focused = await style(label, 'color');

  // A control of its own inside the field: its focus is not the field's.
  await page.keyboard.press('Tab');
  await page.keyboard.press('Tab');
  await expect(page.getByRole('button', { name: 'Look up' }).first()).toBeFocused();
  await expect.poll(() => style(label, 'color')).toBe(ink);

  const pictured = page.getByText('Email', { exact: true }).nth(1).locator('xpath=ancestor::div[contains(@class,"eq-box")][1]');
  expect(await style(pictured, 'color'), 'a pictured focus').toBe(focused);
});

test('a disabled control shows no state', async ({ page }) => {
  await drawn(page);
  await page.getByRole('button', { name: 'Lock the field' }).click();
  await expect(page.getByRole('button', { name: 'Unlock the field' })).toBeVisible();
  const { box, label } = await field(page);
  const border = await style(box, 'borderTopColor');

  await label.hover();
  await nextFrames(page);
  await page.waitForTimeout(300);

  expect(await style(box, 'borderTopColor')).toBe(border);
});
