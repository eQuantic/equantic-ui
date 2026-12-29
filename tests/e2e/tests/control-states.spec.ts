import { test, expect, type Locator, type Page } from '@playwright/test';
import { hydration, nextFrames, notAdopted, open } from '../support/pages';

// Firefox too: a control of several nodes is a host that generates no box, and a sized state is a slot around one. What an engine
// matches and glides there is its own (#2569, #2602).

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

/** How long a glide lasts while a case reads it, in milliseconds: many times what a machine takes from a change to the read after it. */
const UNHURRIED = 60_000;

/**
 * What `act` sets gliding on `elements`, stopped half way through, or at another `share` of its time, and read while it stands
 * there, and then ended where it goes.
 *
 * The glides last a minute from before the change until they are read: the sample's take a tenth of a second, and on a busy machine
 * one ran to its end before the browser answered the next question. An element that declares no glide is given none.
 */
async function halfWay(elements: Locator, act: () => Promise<unknown>, share = 0.5) {
  await elements.evaluateAll((nodes, long) => {
    for (const node of nodes as HTMLElement[]) {
      const declared = getComputedStyle(node).transitionDuration.split(',').map(Number.parseFloat);
      node.style.setProperty('transition-duration', declared.map((lasts) => (lasts > 0 ? `${long}ms` : '0s')).join(', '), 'important');
    }
  }, UNHURRIED);
  await act();
  const read = await elements.evaluateAll(async (nodes, at) => {
    // The first one's glide is the change's own, and what glides with it has begun by then.
    for (let frame = 0; frame < 60 && nodes[0].getAnimations().length === 0; frame++) {
      await new Promise((next) => requestAnimationFrame(next));
    }
    const glides = nodes.map((node) => node.getAnimations());
    const lasting = (glide: Animation) => Number(glide.effect!.getComputedTiming().duration);
    for (const glide of glides.flat()) {
      glide.pause();
      glide.currentTime = lasting(glide) * at;
    }
    const drawn = nodes.map((node, index) => {
      const box = node.getBoundingClientRect();
      return {
        moving: glides[index].length,
        lasts: Math.max(0, ...glides[index].map(lasting)),
        width: box.width,
        cx: box.x + box.width / 2,
        cy: box.y + box.height / 2,
        y: box.y,
        radius: Number.parseFloat(getComputedStyle(node).borderTopLeftRadius),
        fontSize: Number.parseFloat(getComputedStyle(node).fontSize),
      };
    });
    for (const glide of glides.flat()) glide.finish();
    for (const node of nodes as HTMLElement[]) node.style.removeProperty('transition-duration');
    return drawn;
  }, share);
  expect(read[0].moving, 'the change glides').toBeGreaterThan(0);
  // A lowering that wrote the element's own style over the minute would hand the case back to the machine's speed.
  for (const each of read) if (each.moving > 0) expect(each.lasts).toBe(UNHURRIED);
  return read;
}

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
  const [half] = await halfWay(handle, () => page.mouse.down());
  expect(half.width).toBeGreaterThan(16);
  expect(half.width).toBeLessThan(28);
  // Within half a pixel: WebKit on Linux reads a gliding centre at 259.77 for 260, and one grown from a corner is 3 off.
  expect(half.cx).toBeCloseTo(rest.cx, 0);
  expect(half.cy).toBeCloseTo(rest.cy, 0);

  await expect.poll(async () => (await rect(handle)).width).toBe(28);
  const pressed = await rect(handle);
  expect(pressed.cx).toBeCloseTo(rest.cx, 1);
  expect(pressed.cy).toBeCloseTo(rest.cy, 1);
  expect(await rect(control)).toEqual(track);
  expect(await rect(slot)).toEqual(room);

  await page.mouse.up();
  const pictured = page.getByRole('switch', { name: 'Pictured pressed' }).locator('.eq-slot > .eq-box');
  // The click turned it off too: its resting size glides on the slot and its pressed one on the handle, whose sum stays 28
  // but for the fraction each engine lays a length out in.
  expect((await rect(pictured)).width).toBeCloseTo(28, 1);
});

// The resting size glides on the slot (#2569), and the box in it with it: from code, where nothing is pressed, and out of
// a press, where the box leaves the pressed size over a slot that is still growing, the two adding up as Photon's do.
test('a switch turned on glides its handle to the new size, from code and out of a press', async ({ page }) => {
  await drawn(page);
  const control = page.getByRole('switch', { name: 'Sync' });
  const handle = control.locator('.eq-slot > .eq-box');
  // The slot, whose glide is the resting size's, and the handle in it.
  const sized = control.locator('.eq-slot, .eq-slot > .eq-box');
  const toggle = () => control.evaluate((node) => (node as HTMLElement).click());

  const [slot, box] = await halfWay(sized, toggle);
  expect(slot.width).toBeGreaterThan(16);
  expect(slot.width).toBeLessThan(24);
  expect(box.width).toBeCloseTo(slot.width, 1);
  await expect.poll(async () => (await rect(handle)).width).toBe(24);

  await toggle();
  await expect.poll(async () => (await rect(handle)).width).toBe(16);

  const at = await rect(handle);
  await page.mouse.move(at.cx, at.cy);
  await page.mouse.down();
  await expect.poll(async () => (await rect(handle)).width).toBe(28);
  const [released, leaving] = await halfWay(sized, () => page.mouse.up());
  expect(released.width).toBeGreaterThan(16);
  expect(released.width).toBeLessThan(24);
  // The resting size the slot is at, and what is left of what the press added: never under the size it ends at.
  expect(leaving.width).toBeCloseTo(28 - (released.width - 16) / 2, 0);
  await expect.poll(async () => (await rect(handle)).width).toBe(24);
});

// The cross-pin with Photon (#2569): the same numbers StateShapeNativeTests asserts on the same two switches.
test('the handle and its siblings stand where Photon draws them', async ({ page }) => {
  await drawn(page);
  const first = page.getByRole('switch', { name: 'Sync' });
  const second = page.getByRole('switch', { name: 'Pictured pressed' });
  const track = first.locator('> .eq-box');
  const origin = await rect(track);
  const from = async (element: Locator) => {
    const at = await rect(element);
    return { x: at.x - origin.x, y: at.y - origin.y, width: at.width, height: at.height };
  };
  const handle = first.locator('.eq-slot > .eq-box');
  const sibling = second.locator('> .eq-box');
  const picture = second.locator('.eq-slot > .eq-box');

  expect(await from(track)).toEqual({ x: 0, y: 0, width: 52, height: 32 });
  expect(await from(handle)).toEqual({ x: 8, y: 8, width: 16, height: 16 });
  expect(await from(sibling)).toEqual({ x: 68, y: 0, width: 52, height: 32 });
  expect(await from(picture), 'pictured pressed').toEqual({ x: 70, y: 2, width: 28, height: 28 });

  const at = await rect(handle);
  await page.mouse.move(at.cx, at.cy);
  await page.mouse.down();
  await expect.poll(() => from(handle)).toEqual({ x: 2, y: 2, width: 28, height: 28 });
  expect(await from(track)).toEqual({ x: 0, y: 0, width: 52, height: 32 });
  expect(await from(sibling)).toEqual({ x: 68, y: 0, width: 52, height: 32 });
  await page.mouse.up();
});

test('a full corner glides to a small one as it is drawn', async ({ page }) => {
  await drawn(page);
  const box = page.getByRole('button', { name: 'Morph', exact: true }).locator('> .eq-box');
  expect(await style(box, 'borderTopLeftRadius')).toBe('20px');

  const at = await rect(box);
  await page.mouse.move(at.cx, at.cy);
  const [half] = await halfWay(box, () => page.mouse.down());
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
  // The gap the column leaves between the label and the box draws nothing, so the pointer there is on neither.
  const [above, below] = [await rect(label), await rect(box)];
  const top = above.y + above.height;
  expect(below.y).toBeGreaterThan(top);
  await page.mouse.move(below.x + 4, (top + below.y) / 2);
  await expect.poll(() => style(box, 'borderTopColor'), 'the pointer between the two hovers neither').toBe(border);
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

// The control around a disabled one stops at it (#2602). The sample has no disabled control inside an enabled one, so the
// host a lowering writes for one is put in the field, holding a part and an entry.
test('a press or a focus in a disabled control inside a field is not the field\'s', async ({ page }) => {
  await drawn(page);
  const { box, label } = await field(page);
  await box.evaluate((node) => node.firstElementChild!.insertAdjacentHTML('beforeend',
    '<div class="eq-control-disabled" style="display:contents">'
    + '<div id="locked-part" class="eq-box" style="width:16px;height:16px;flex-shrink:0"></div>'
    + '<input id="locked-entry" aria-label="Locked" style="width:16px"></div>'));
  const rest = await style(box, 'borderTopColor');
  const ink = await style(label, 'color');

  await label.hover();
  await expect.poll(() => style(box, 'borderTopColor')).not.toBe(rest);
  const hovered = await style(box, 'borderTopColor');
  await page.mouse.down();
  await expect.poll(() => style(box, 'borderTopColor'), 'a press on the field\'s own part').not.toBe(hovered);
  await page.mouse.up();

  await page.locator('#locked-part').hover();
  await page.mouse.down();
  await nextFrames(page);
  expect(await style(box, 'borderTopColor'), 'a press in the disabled control').toBe(hovered);
  await page.mouse.up();

  await page.mouse.move(0, 0);
  await page.locator('#locked-entry').focus();
  await nextFrames(page);
  expect(await style(label, 'color'), 'a focus in the disabled control').toBe(ink);
});

/** The colour an element's text is drawn in. */
const ink = (element: Locator) => element.evaluate((node) => getComputedStyle(node).color);

/** The colour of the line around a field: that of the nearest box above its entry that draws one. */
const line = (field: Locator) => field.evaluate((input) => {
  let node = input.parentElement!;
  while (getComputedStyle(node).borderTopWidth === '0px') node = node.parentElement!;
  return getComputedStyle(node).borderTopColor;
});

/** The type an element's text is set in. */
const typed = (element: Locator) => element.evaluate((node) => {
  const { fontSize, lineHeight, fontWeight } = getComputedStyle(node);
  return { fontSize, lineHeight, fontWeight };
});

test('a label follows whether its field holds text, gliding, and follows it back', async ({ page }) => {
  await drawn(page);
  const field = page.getByRole('textbox', { name: 'Name' });
  const label = page.getByText('Name', { exact: true });
  const filled = await typed(page.getByText('City', { exact: true }));
  const empty = await typed(label);
  expect(Number.parseFloat(filled.fontSize)).toBeLessThan(Number.parseFloat(empty.fontSize));
  const accent = await ink(page.getByText('City', { exact: true }));
  const quiet = await ink(label);
  expect(accent).not.toBe(quiet);
  const top = (await rect(field)).y;

  // The box that hands the type down glides, and the entry under it moves with the text's line. Read at a quarter of the time:
  // at half of it the curve leaves less than a pixel to go, and WebKit draws a line's box in whole pixels.
  const [shrinking, entry] = await halfWay(label.locator('..').or(field), () => field.pressSequentially('A'), 0.25);
  expect(shrinking.fontSize).toBeLessThan(Number.parseFloat(empty.fontSize));
  expect(shrinking.fontSize).toBeGreaterThan(Number.parseFloat(filled.fontSize));

  await expect.poll(() => typed(label)).toEqual(filled);
  await expect.poll(() => ink(label)).toBe(accent);
  const lifted = (await rect(field)).y;
  expect(lifted).toBeLessThan(top);
  expect(entry.y).toBeLessThan(top);
  expect(entry.y).toBeGreaterThan(lifted);

  await field.fill('');
  await expect.poll(() => typed(label)).toEqual(empty);
  await expect.poll(() => ink(label)).toBe(quiet);
});

test('hover and focus lie over the populated look', async ({ page }) => {
  await drawn(page);
  const city = page.getByRole('textbox', { name: 'City' });
  const rest = await line(page.getByRole('textbox', { name: 'Name' }));
  const populated = await line(city);
  expect(populated).not.toBe(rest);

  await city.hover();
  await expect.poll(() => line(city)).not.toBe(populated);
  const hovered = await line(city);

  await city.focus();
  await page.mouse.move(0, 0);
  await expect.poll(() => line(city)).not.toBe(populated);
  await expect.poll(() => line(city)).not.toBe(hovered);
  await city.blur();
  await expect.poll(() => line(city)).toBe(populated);
});

/** The box a control of the motion row draws. */
const motion = (page: Page, name: string) => page.getByRole('button', { name, exact: true }).locator('> .eq-box');

/** How many times slower the page's glides are while a case reads one: 15 ms, the shortest, become fifteen seconds. */
const SLOWER = 1000;

/**
 * Makes every glide of the page that many times slower, each in its proportion: a duration is written over the page's motion
 * factor, the one Reduce Motion sets to zero. Without it a case raced the sample's own glides, and on a busy machine one of
 * 15 ms was over before the browser answered the next question. The readers below answer in the times the page declares.
 */
const unhurried = (page: Page) =>
  page.evaluate((slower) => document.documentElement.style.setProperty('--eq-motion', String(slower)), SLOWER);

/** Each transition running on an element: the property, the duration it was given and its curve. */
const running = (element: Locator) => element.evaluate((node) => {
  const slower = Number(getComputedStyle(document.documentElement).getPropertyValue('--eq-motion') || 1) || 1;
  getComputedStyle(node).opacity;
  return (node.getAnimations() as CSSTransition[])
    .map((animation) => {
      const timing = animation.effect!.getTiming();
      const curve = (animation.effect as KeyframeEffect).getKeyframes()[0].easing;
      return {
        property: animation.transitionProperty,
        duration: Math.round((Number(timing.duration) / slower) * 1000) / 1000,
        curve: curve === 'linear' ? timing.easing! : curve,
      };
    })
    .sort((one, other) => one.property.localeCompare(other.property));
});

/** The transitions a change set running on an element, once they have begun: a state may reach the page a frame after its event. */
async function gliding(element: Locator) {
  await expect.poll(() => running(element)).not.toEqual([]);
  return running(element);
}

/** Ends every transition running on an element where it goes, once they have begun. */
async function finish(element: Locator) {
  await gliding(element);
  await element.evaluate((node) => node.getAnimations().forEach((animation) => animation.finish()));
}

/** Stops an element's transition of a property at a time and reads the value it stands at. */
async function seek(element: Locator, property: string, time: number) {
  await expect.poll(async () => (await running(element)).map((found) => found.property)).toContain(property);
  return element.evaluate((node, at) => {
    const slower = Number(getComputedStyle(document.documentElement).getPropertyValue('--eq-motion') || 1) || 1;
    const animation = (node.getAnimations() as CSSTransition[]).find((found) => found.transitionProperty === at.property)!;
    animation.pause();
    animation.currentTime = at.time * slower;
    return getComputedStyle(node).getPropertyValue(at.property);
  }, { property, time });
}

/** The channels of a colour as the browser writes it. */
const channels = (colour: string) => colour.match(/[\d.]+/g)!.map(Number);

const linear = /^(linear|cubic-bezier\(0, 0, 1, 1\))$/;

/** The duration the computed style lists for each property. */
const durations = (element: Locator) => element.evaluate((node) => {
  const style = getComputedStyle(node);
  const times = style.transitionDuration.split(', ');
  return Object.fromEntries(style.transitionProperty.split(', ').map((property, index) =>
    [property, times[index % times.length]]));
});

async function away(page: Page) {
  await page.mouse.move(0, 0);
}

// Each channel on its own motion, and into each look on that look's (#2728, #3012): ChannelMotionScreenTests reads the
// same numbers off Photon's frames.
test('each channel of a box glides on its own motion', async ({ page }) => {
  await drawn(page);
  await unhurried(page);
  const box = motion(page, 'Two motions');
  await box.click();
  const found = await gliding(box);
  expect(found.map(({ property, duration }) => [property, duration])).toEqual([
    ['background-color', 100],
    ['border-bottom-left-radius', 400],
    ['border-bottom-right-radius', 400],
    ['border-top-left-radius', 400],
    ['border-top-right-radius', 400],
  ]);
});

test('into a state on the state\'s motion, and out of it on the box\'s', async ({ page }) => {
  await drawn(page);
  await unhurried(page);
  const box = motion(page, 'In and back');
  const at = await rect(box);
  const rest = channels(await box.evaluate((node) => getComputedStyle(node).backgroundColor));

  await page.mouse.move(at.cx, at.cy);
  let found = await gliding(box);
  expect(found.map(({ property, duration }) => [property, duration]), 'into the hover').toEqual([['opacity', 400]]);
  expect(found[0].curve).toMatch(linear);
  await finish(box);
  expect(await box.evaluate((node) => getComputedStyle(node).opacity)).toBe('1');

  await page.mouse.down();
  found = await gliding(box);
  expect(found.map(({ property, duration }) => [property, duration]), 'into the press').toEqual([['background-color', 200]]);
  const half = channels(await seek(box, 'background-color', 100));
  await finish(box);
  const pressed = channels(await box.evaluate((node) => getComputedStyle(node).backgroundColor));
  for (const channel of [0, 1, 2]) expect(half[channel]).toBeCloseTo((rest[channel] + pressed[channel]) / 2, -0.5);

  await page.mouse.up();
  found = await gliding(box);
  expect(found.map(({ property, duration }) => [property, duration]), 'out of the press, still hovered')
    .toEqual([['background-color', 100]]);
  await finish(box);

  await away(page);
  found = await gliding(box);
  expect(found.map(({ property, duration }) => [property, duration]), 'out of the hover').toEqual([['opacity', 100]]);
  expect(Number(await seek(box, 'opacity', 50)), 'half way out').toBeCloseTo(0.7, 2);
});

// A box inside a box in its state keeps its own motion (#3012): a custom property is inherited, and the one inside
// declares its own at rest.
test('a box inside a hovered box keeps its own motion', async ({ page }) => {
  await drawn(page);
  await unhurried(page);
  // The box between the two buttons of the motion row, which is no control.
  const box = motion(page, 'In and back').locator('xpath=ancestor::button[1]/following-sibling::div[1]');
  const inner = box.locator('> .eq-box');
  const at = await rect(box);
  await page.mouse.move(at.x + at.width - 4, at.cy);
  expect((await gliding(box)).map(({ duration }) => duration), 'the one around').toEqual([400]);
  expect(await running(inner), 'the one inside is not hovered').toEqual([]);

  await inner.evaluate((node) => { (node as HTMLElement).style.opacity = '0.2'; });
  expect((await gliding(inner)).map(({ duration }) => duration), 'a change of its own').toEqual([70]);

  await inner.evaluate((node) => { (node as HTMLElement).style.opacity = ''; });
  const small = await rect(inner);
  await page.mouse.move(small.cx, small.cy);
  expect((await gliding(inner)).map(({ duration }) => duration), 'into its own hover').toEqual([300]);
});

test('a surface whose channels all snap shows a state at once, the theme\'s fade included', async ({ page }) => {
  await drawn(page);
  const box = motion(page, 'At once');
  const rest = await box.evaluate((node) => getComputedStyle(node).backgroundColor);
  expect(await box.evaluate((node) => getComputedStyle(node).transitionProperty)).toBe('none');
  const at = await rect(box);
  await page.mouse.move(at.cx, at.cy);
  expect(await running(box)).toEqual([]);
  expect(await box.evaluate((node) => getComputedStyle(node).backgroundColor)).not.toBe(rest);
});

// A glide of 400 ms turned round at a quarter onto a way back of 100 takes 25 of them, and turned round again 350: the
// values ChannelMotionNativeTests reads off Photon's frames (#2728).
test('a glide turned round takes the part of the way back it went', async ({ page }) => {
  await drawn(page);
  await unhurried(page);
  const box = motion(page, 'In and back');
  const at = await rect(box);
  await page.mouse.move(at.cx, at.cy);
  expect(Number(await seek(box, 'opacity', 100))).toBeCloseTo(0.55, 2);

  await away(page);
  await expect.poll(async () => (await running(box)).map(({ duration }) => duration)).toEqual([25]);
  const read = [];
  for (const time of [0, 12.5]) read.push(Number(await seek(box, 'opacity', time)));
  expect(read[0]).toBeCloseTo(0.55, 2);
  expect(read[1]).toBeCloseTo(0.475, 2);

  await page.mouse.move(at.cx, at.cy);
  await expect.poll(async () => (await running(box)).map(({ duration }) => duration), 'turned round again').toEqual([350]);
  await away(page);
});

// Material's button, its theme around it alone: ChannelMotionScreenTests reads Photon's frames against these (#1045).
test('a Material button moves as Material\'s does', async ({ page }) => {
  await drawn(page);
  const box = motion(page, 'Material');
  const listed = () => box.evaluate((node) => {
    const slower = Number(getComputedStyle(document.documentElement).getPropertyValue('--eq-motion') || 1) || 1;
    const style = getComputedStyle(node);
    const properties = style.transitionProperty.split(', ');
    const times = style.transitionDuration.split(', ').map((time) => `${Number.parseFloat(time) / slower}s`);
    const curves = style.transitionTimingFunction.match(/cubic-bezier\([^)]*\)|[a-z-]+/g)!;
    return Object.fromEntries(properties.map((property, index) =>
      [property, `${times[index % times.length]} ${curves[index % curves.length]}`]));
  });
  const rest = await listed();
  expect(rest['background-color']).toBe('0.015s cubic-bezier(0, 0, 1, 1)');
  expect(rest['box-shadow']).toBe('0.12s cubic-bezier(0.4, 0, 0.6, 1)');
  // Read as the page declares them, and slowed for what is read while it glides.
  await unhurried(page);

  const at = await rect(box);
  await page.mouse.move(at.cx, at.cy);
  const hovered = await listed();
  expect(hovered['box-shadow']).toBe('0.12s cubic-bezier(0.4, 0, 0.2, 1)');
  expect(hovered['background-color']).toBe('0.015s cubic-bezier(0, 0, 1, 1)');

  await finish(box);
  await away(page);
  await finish(box);

  const colour = () => box.evaluate((node) => getComputedStyle(node).backgroundColor);
  const still = channels(await colour());
  await page.getByRole('button', { name: 'At once', exact: true }).focus();
  await page.keyboard.press('Tab');
  expect((await listed())['background-color']).toBe('0.045s cubic-bezier(0, 0, 1, 1)');
  const coming = channels(await seek(box, 'background-color', 22.5));
  await finish(box);
  const focused = channels(await colour());
  for (const channel of [0, 1, 2]) expect(Math.abs(coming[channel] - (still[channel] + focused[channel]) / 2),
    'half of 45 ms into a focus').toBeLessThanOrEqual(1);

  await page.keyboard.press('Shift+Tab');
  const going = channels(await seek(box, 'background-color', 7.5));
  for (const channel of [0, 1, 2]) expect(Math.abs(going[channel] - (still[channel] + focused[channel]) / 2),
    'half of 15 ms out of it').toBeLessThanOrEqual(1);
});

/** The blur of the elevation, the last shadow of the list, as the browser writes it: its colour, then x, y and blur. */
const blur = (shadow: string) =>
  Number.parseFloat(shadow.split(/,(?![^(]*\))/).at(-1)!.trim().replace(/^[a-z]+\([^)]*\)\s*/, '').split(' ')[2]);

test('a Material button\'s elevation comes in on its own curve', async ({ page }) => {
  await drawn(page);
  await unhurried(page);
  const box = motion(page, 'Material');
  const at = await rect(box);
  await page.mouse.move(at.cx, at.cy);
  const half = await seek(box, 'box-shadow', 60);
  await finish(box);
  const full = await box.evaluate((node) => getComputedStyle(node).boxShadow);
  // cubic-bezier(0.4, 0, 0.2, 1) at half its 120 ms is 0.7756.
  expect(blur(half) / blur(full), `${half} of ${full}`).toBeCloseTo(0.7756, 2);
});

test.describe('with the page\'s scripts off', () => {
  test.use({ javaScriptEnabled: false });

  test('a state\'s motion is the style sheet\'s own', async ({ page }) => {
    await page.goto('/control-states');
    const box = motion(page, 'In and back');
    expect((await durations(box)).opacity).toBe('0.1s');
    await box.hover();
    await expect.poll(async () => (await durations(box)).opacity).toBe('0.4s');
    expect((await durations(box))['background-color'], 'the channel the hover does not name').toBe('0.1s');
  });
});

test.describe('under Reduce Motion', () => {
  test.use({ contextOptions: { reducedMotion: 'reduce' } });

  test('a state is shown at once, its own motion included', async ({ page }) => {
    await drawn(page);
    const box = motion(page, 'In and back');
    const at = await rect(box);
    await page.mouse.move(at.cx, at.cy);
    expect(await running(box)).toEqual([]);
    expect(await box.evaluate((node) => getComputedStyle(node).opacity)).toBe('1');
    expect(new Set(Object.values(await durations(box)))).toEqual(new Set(['0s']));
  });
});

test.describe('with scripts off', () => {
  test.use({ javaScriptEnabled: false });

  // The server's page of a field with a value is already populated: nothing flashes, and nothing waits for the script.
  test('a field the server sends a value in is drawn populated', async ({ page }) => {
    await page.goto('/control-states');
    const city = await typed(page.getByText('City', { exact: true }));
    const name = await typed(page.getByText('Name', { exact: true }));
    expect(Number.parseFloat(city.fontSize)).toBeLessThan(Number.parseFloat(name.fontSize));
    const accent = await ink(page.getByText('City', { exact: true }));
    expect(accent).not.toBe(await ink(page.getByText('Name', { exact: true })));
    await page.getByRole('textbox', { name: 'Name' }).pressSequentially('A');
    await expect.poll(() => typed(page.getByText('Name', { exact: true }))).toEqual(city);
    await expect.poll(() => ink(page.getByText('Name', { exact: true }))).toBe(accent);
  });
});

/** A control's part, found by the size its look states (#2998): the innermost of that size, past its wrappers. */
const sized = async (control: Locator, side: number) => (await control.evaluateHandle((node, size) =>
  [...node.querySelectorAll('*')].filter((e) => {
    const r = e.getBoundingClientRect();
    return Math.abs(r.width - size) < 0.5 && Math.abs(r.height - size) < 0.5;
  }).at(-1)!, side)).asElement()!;

test('a checkbox shows its state layer about its box under a real pointer, and moves nothing', async ({ page }) => {
  await drawn(page);
  const control = page.getByRole('checkbox', { name: 'Layered' });
  // A fine pointer draws the compact set: a box of 20 and a handle of 20.
  const box = await sized(control, 20);
  const layer = await sized(control, 40);
  const fill = () => layer.evaluate((node) => getComputedStyle(node as Element).backgroundColor);
  const at = (await box.boundingBox())!;
  const room = await rect(control);
  expect(await fill()).toBe('rgba(0, 0, 0, 0)');

  await page.mouse.move(at.x + at.width / 2, at.y + at.height / 2);
  await expect.poll(fill).not.toBe('rgba(0, 0, 0, 0)');
  const covering = (await layer.boundingBox())!;
  expect(covering.x).toBeCloseTo(at.x - 10, 1);
  expect(covering.y).toBeCloseTo(at.y - 10, 1);
  expect(await rect(control)).toEqual(room);
});

test('a switch keeps its pressed handle while the handle is dragged', async ({ page }) => {
  await drawn(page);
  const control = page.getByRole('switch', { name: 'Dragged' });
  const handle = await sized(control, 20);
  const width = async () => (await handle.boundingBox())!.width;
  const at = (await handle.boundingBox())!;

  await page.mouse.move(at.x + at.width / 2, at.y + at.height / 2);
  await page.mouse.down();
  await expect.poll(width).toBeCloseTo(30, 0);
  // Past the drag's slop of 12, so the gesture arms.
  await page.mouse.move(at.x + at.width / 2 + 20, at.y + at.height / 2, { steps: 4 });
  await nextFrames(page);
  // The drag has the handle, so it moved with the pointer, and the press is still on it.
  expect((await handle.boundingBox())!.x + (await width()) / 2).toBeGreaterThan(at.x + at.width / 2 + 6);
  expect(await width()).toBeCloseTo(30, 0);
  await page.mouse.up();
});
