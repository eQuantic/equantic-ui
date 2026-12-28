import { test, expect, type CDPSession, type Page } from '@playwright/test';
import { settled } from '../support/pages';

/**
 * A gesture of the app's own (#1563), on the dashboard's `/gestures` screen: cards in a scrolling list, each inside a
 * `RawGestureDetector` hosting the sample's `HoldThenDrag`, each holding a button. The recognizer competes for the
 * pointer with the button's press and the list's scroll in one arena.
 *
 * What only a browser proves is the browser's own scroll, the one member the runtime cannot hold: it starts a pan by
 * its own slop and announces it with `pointercancel`, and the runtime keeps it from starting only by preventing a
 * `touchmove` once a recognizer has won. So the finger here is real touch input, `Input.dispatchTouchEvent` on a
 * context with touch, which Chromium turns into its own gestures and scrolls, as a phone's finger is; the arena's
 * cases are `gesture-arena.spec.ts`'s, and its rule is `gesture-arena.fixture.json`'s on both targets.
 */
// Firefox too: a link inside a gesture is one of its cases, and the two engines do not send its clicks alike (#2756).

/** What the page saw of a finger: every `touchmove` (cancelable, prevented), every `pointercancel`. */
interface Seen {
  touchmoves: { cancelable: boolean; prevented: boolean }[];
  cancels: { x: number; y: number }[];
}

async function open(page: Page): Promise<string[]> {
  const errors: string[] = [];
  page.on('pageerror', (error) => errors.push(error.message));
  await page.setViewportSize({ width: 1280, height: 900 });
  await page.goto('/gestures');
  await settled(page);
  await expect(page.getByRole('group', { name: 'Cards', exact: true })).toBeVisible();
  // Watched from the window, after every listener of the document ran: whether the runtime prevented each move.
  await page.evaluate(() => {
    const seen: Seen = { touchmoves: [], cancels: [] };
    (window as unknown as { __seen: Seen }).__seen = seen;
    window.addEventListener('touchmove', (e) => seen.touchmoves.push({ cancelable: e.cancelable, prevented: e.defaultPrevented }), {
      passive: true,
    });
    window.addEventListener('pointercancel', (e) => seen.cancels.push({ x: e.clientX, y: e.clientY }));
  });
  return errors;
}

const seen = (page: Page): Promise<Seen> => page.evaluate(() => (window as unknown as { __seen: Seen }).__seen);

/** The list's scroller: the element inside the `Cards` group that scrolls. */
async function listTop(page: Page): Promise<number> {
  return page.getByRole('group', { name: 'Cards', exact: true }).evaluate((group) => {
    for (const element of [group, ...Array.from(group.querySelectorAll('*'))]) {
      const overflow = getComputedStyle(element).overflowY;
      if (overflow === 'auto' || overflow === 'scroll') return element.scrollTop;
    }
    throw new Error('The Cards group holds no scroller');
  });
}

/** The point on a card's title a finger or a mouse presses, away from its button: one the list shows, not clips. */
async function titleOf(page: Page, card: string): Promise<{ x: number; y: number }> {
  const group = page.getByRole('group', { name: card, exact: true });
  const box = (await group.getByText(card, { exact: true }).boundingBox())!;
  const at = { x: Math.round(box.x + 8), y: Math.round(box.y + box.height / 2) };
  expect(await group.evaluate((element, [x, y]) => element.contains(document.elementFromPoint(x, y)), [at.x, at.y])).toBe(true);
  return at;
}

/** The card's own transform, which only a lift writes. */
const transformOf = (page: Page, card: string): Promise<string> =>
  page
    .getByRole('group', { name: card, exact: true })
    .locator(':scope > div')
    .first()
    .evaluate((face) => getComputedStyle(face).transform);

const report = (page: Page, name: 'Moved' | 'Opened') => page.getByRole('group', { name, exact: true });

/** A finger, as Chromium's input pipeline receives one. */
class Finger {
  private constructor(private readonly cdp: CDPSession) {}

  static async on(page: Page): Promise<Finger> {
    return new Finger(await page.context().newCDPSession(page));
  }

  down(x: number, y: number): Promise<unknown> {
    return this.cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x, y, id: 1 }] });
  }

  /** Travels from (x, y) by (dx, dy) in `steps` moves, `everyMs` apart. */
  async travel(x: number, y: number, dx: number, dy: number, steps: number, everyMs: number): Promise<void> {
    for (let i = 1; i <= steps; i++) {
      await this.cdp.send('Input.dispatchTouchEvent', {
        type: 'touchMove',
        touchPoints: [{ x: x + (dx * i) / steps, y: y + (dy * i) / steps, id: 1 }],
      });
      await new Promise((resolve) => setTimeout(resolve, everyMs));
    }
  }

  up(): Promise<unknown> {
    return this.cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
  }
}

/**
 * The two links a card holds: the title of "Book the venue", a run of its text that links to the board, and a `Link` as
 * the lowering writes one, put around another card's title. The run is the one a click did not reach (#2825). Both are
 * real anchors, whose click the browser fires itself and the app's router reads first.
 */
const LINKS: Record<string, (page: Page) => Promise<{ x: number; y: number }>> = {
  'A run that links': (page) => titleOf(page, 'Book the venue'),
  'A Link': async (page) => {
    await page.getByRole('group', { name: 'Draft the brief', exact: true }).getByText('Draft the brief', { exact: true }).evaluate((title) => {
      const link = document.createElement('a');
      link.className = 'eq-link';
      link.setAttribute('href', '/board');
      link.style.pointerEvents = 'auto';
      title.replaceWith(link);
      link.append(title);
    });
    return titleOf(page, 'Draft the brief');
  },
};

for (const [what, put] of Object.entries(LINKS)) {
  test.describe(`${what} inside a gesture of the app's own`, () => {
    test('a hold the recognizer won follows no link (#2756)', async ({ page }) => {
      await open(page);
      const at = await put(page);

      await page.mouse.move(at.x, at.y);
      await page.mouse.down();
      await page.waitForTimeout(600);
      await page.mouse.up();

      await expect(report(page, 'Moved'), 'the hold was the card\'s').toContainText('by (0, 0)');
      // A navigation the click began would have changed the address by now: the router writes it as it starts.
      await page.waitForTimeout(300);
      await expect(page).toHaveURL(/\/gestures$/);
    });

    test('a click follows it', async ({ page }) => {
      await open(page);
      const at = await put(page);

      await page.mouse.click(at.x, at.y);

      await expect(page).toHaveURL(/\/board$/);
    });

    // A middle button's release is an `auxclick`, which no `click` listener hears and which opens the link in a tab.
    test('a middle button held until the recognizer won opens no tab, and a middle click opens one', async ({ page, context }) => {
      await open(page);
      const at = await put(page);
      // The sample's recognizer takes the primary button alone: it is told this one is, and the browser is not.
      await page.evaluate(() => window.addEventListener('pointerdown', (down) => {
        Object.defineProperty(down, 'buttons', { value: 1 });
      }, { capture: true }));

      await page.mouse.move(at.x, at.y);
      await page.mouse.down({ button: 'middle' });
      await page.waitForTimeout(600);
      await page.mouse.up({ button: 'middle' });

      await expect(report(page, 'Moved'), 'the hold was the card\'s').toContainText('by (0, 0)');
      await page.waitForTimeout(500);
      expect(context.pages()).toHaveLength(1);

      const opened = context.waitForEvent('page');
      await page.mouse.click(at.x, at.y, { button: 'middle' });
      await opened;
      await expect(page).toHaveURL(/\/gestures$/);
    });

    // Firefox counts one click for Enter on a link, as for a pointer's, and says the pointer it has none of is -1.
    test('Enter on it follows it while a pointer the recognizer won is still held there', async ({ page }) => {
      await open(page);
      const at = await put(page);

      await page.mouse.move(at.x, at.y);
      await page.mouse.down();
      await page.waitForTimeout(600);
      await page.evaluate(([x, y]) => document.elementFromPoint(x, y)!.closest('a')!.focus(), [at.x, at.y]);
      await page.keyboard.press('Enter');

      await expect(page).toHaveURL(/\/board$/);
      await page.mouse.up();
    });
  });
}

test.describe('A gesture of the app\'s own, with a finger', () => {
  test.skip(({ browserName }) => browserName !== 'chromium', 'the finger is one Chromium\'s own protocol sends');
  test.use({ hasTouch: true });

  test('a hold then a drag moves the card, and the list does not scroll', async ({ page }) => {
    const errors = await open(page);
    const finger = await Finger.on(page);
    const at = await titleOf(page, 'Review the copy');
    const before = await listTop(page);

    await finger.down(at.x, at.y);
    await page.waitForTimeout(600);
    // Halfway, the lifted card follows the finger sideways.
    await finger.travel(at.x, at.y, 30, 40, 4, 16);
    await expect.poll(() => transformOf(page, 'Review the copy')).toBe('matrix(1, 0, 0, 1, 30, 0)');
    await finger.travel(at.x + 30, at.y + 40, 30, 40, 4, 16);
    await finger.up();

    await expect(report(page, 'Moved')).toHaveText('Moved Review the copy by (60, 80)');
    expect(await listTop(page)).toBe(before);
    const what = await seen(page);
    console.log(`hold then drag: ${JSON.stringify(what)}, scrollTop ${before} -> ${await listTop(page)}`);
    expect(what.cancels).toEqual([]);
    expect(what.touchmoves.length).toBeGreaterThan(0);
    expect(what.touchmoves.every((move) => move.cancelable && move.prevented)).toBe(true);
    await expect(report(page, 'Opened')).toHaveText('No card opened yet.');
    expect(errors).toEqual([]);
  });

  test('a swipe at once scrolls the list, and the card does not move', async ({ page }) => {
    const errors = await open(page);
    const finger = await Finger.on(page);
    const at = await titleOf(page, 'Draft the brief');
    const before = await listTop(page);

    await finger.down(at.x, at.y);
    await finger.travel(at.x, at.y, 0, -80, 5, 10);
    await finger.up();

    await expect.poll(() => listTop(page)).toBeGreaterThan(before);
    const what = await seen(page);
    console.log(`swipe at once: ${JSON.stringify(what)}, scrollTop ${before} -> ${await listTop(page)}`);
    expect(what.cancels.length).toBe(1);
    expect(what.touchmoves.some((move) => move.prevented)).toBe(false);
    await page.waitForTimeout(600);
    await expect(report(page, 'Moved')).toHaveText('No card moved yet.');
    expect(await transformOf(page, 'Draft the brief')).toBe('none');
    expect(errors).toEqual([]);
  });

  test("a tap presses the card's button", async ({ page }) => {
    const errors = await open(page);
    const finger = await Finger.on(page);
    const button = (await page
      .getByRole('group', { name: 'Book the venue', exact: true })
      .getByRole('button', { name: 'Open' })
      .boundingBox())!;
    const x = Math.round(button.x + button.width / 2);
    const y = Math.round(button.y + button.height / 2);

    await finger.down(x, y);
    await page.waitForTimeout(50);
    await finger.up();

    await expect(report(page, 'Opened')).toHaveText('Opened: Book the venue');
    await page.waitForTimeout(600);
    await expect(report(page, 'Moved')).toHaveText('No card moved yet.');
    expect(errors).toEqual([]);
  });
});

test.describe('A gesture of the app\'s own, with a mouse', () => {
  test('a hold then a drag moves the card, and the document holds no selection', async ({ page }) => {
    const errors = await open(page);
    const at = await titleOf(page, 'Order the prints');
    const before = await listTop(page);

    await page.mouse.move(at.x, at.y);
    await page.mouse.down();
    await page.waitForTimeout(600);
    await page.mouse.move(at.x + 100, at.y, { steps: 10 });
    await expect.poll(() => transformOf(page, 'Order the prints')).toBe('matrix(1, 0, 0, 1, 100, 0)');
    await page.mouse.up();

    await expect(report(page, 'Moved')).toHaveText('Moved Order the prints by (100, 0)');
    expect(await page.evaluate(() => getSelection()?.toString() ?? '')).toBe('');
    expect(await listTop(page)).toBe(before);
    expect(errors).toEqual([]);
  });

  test("a click presses the card's button, and moves nothing", async ({ page }) => {
    const errors = await open(page);
    await page.getByRole('group', { name: 'Send the invites', exact: true }).getByRole('button', { name: 'Open' }).click();

    await expect(report(page, 'Opened')).toHaveText('Opened: Send the invites');
    await expect(report(page, 'Moved')).toHaveText('No card moved yet.');
    expect(errors).toEqual([]);
  });
});

/**
 * The floor plan under the cards (#1663), which two fingers carry, scale and turn. What only a browser proves is what it does
 * with the same two fingers by itself: it pinches the page, or pans it, unless `touch-action` and the runtime hold it off
 * from the second finger's landing. What the recognizer makes of them is `scale-gesture.fixture.json`'s, on both targets.
 */
type At = { x: number; y: number };

/** The middle of the plan, with the whole of it in the window. */
async function planMiddle(page: Page): Promise<At> {
  const plan = page.getByRole('group', { name: 'Floor plan', exact: true });
  await plan.evaluate((element) => element.scrollIntoView({ block: 'center' }));
  const box = (await plan.boundingBox())!;
  return { x: Math.round(box.x + box.width / 2), y: Math.round(box.y + box.height / 2) };
}

/** What the page says of the plan: how many times its size it is, how far it went and how far it is turned. */
async function planIs(page: Page): Promise<{ scale: number; x: number; y: number; turned: number; room: string }> {
  const said = (await page.getByRole('group', { name: 'Plan', exact: true }).textContent())!;
  const [, scale, x, y, turned, room] = /^([\d.]+) times its size, at (-?\d+), (-?\d+), turned (-?\d+)°, (.+) chosen$/.exec(said)!;
  return { scale: Number(scale), x: Number(x), y: Number(y), turned: Number(turned), room };
}

/** Where the page around the plan is, and how large the browser shows it. */
const pageIs = (page: Page): Promise<{ scrolled: number; scale: number }> =>
  page.getByRole('group', { name: 'Floor plan', exact: true }).evaluate((plan) => {
    let scrolled = window.scrollY;
    for (let element = plan.parentElement; element; element = element.parentElement) scrolled += element.scrollTop;
    return { scrolled, scale: window.visualViewport!.scale };
  });

/** One finger lands, then the other, and both travel from where they landed to where each one goes. */
async function twoFingers(page: Page, from: [At, At], to: [At, At]): Promise<void> {
  const cdp = await page.context().newCDPSession(page);
  const send = (type: 'touchStart' | 'touchMove' | 'touchEnd', points: At[]) =>
    cdp.send('Input.dispatchTouchEvent', { type, touchPoints: points.map((point, id) => ({ ...point, id })) });
  await send('touchStart', [from[0]]);
  await send('touchStart', from);
  for (let i = 1; i <= 10; i++) {
    await send('touchMove', from.map((point, finger) => ({
      x: point.x + ((to[finger].x - point.x) * i) / 10,
      y: point.y + ((to[finger].y - point.y) * i) / 10,
    })));
    await page.waitForTimeout(16);
  }
  await send('touchEnd', []);
}

test.describe('Two fingers on the floor plan', () => {
  test.skip(({ browserName }) => browserName !== 'chromium', 'the fingers are those Chromium\'s own protocol sends');
  test.use({ hasTouch: true });

  test('that part enlarge the plan, press none of its rooms and leave the page as it was', async ({ page }) => {
    const errors = await open(page);
    const { x, y } = await planMiddle(page);
    const before = await pageIs(page);

    await twoFingers(page, [{ x: x - 30, y }, { x: x + 30, y }], [{ x: x - 90, y }, { x: x + 90, y }]);

    await expect.poll(async () => (await planIs(page)).scale).toBeGreaterThan(1.7);
    expect(await planIs(page)).toMatchObject({ turned: 0, room: 'no room' });
    expect(await pageIs(page)).toEqual(before);
    expect((await seen(page)).cancels, 'the browser took neither finger').toEqual([]);
    expect(errors).toEqual([]);
  });

  test('that go around each other turn it', async ({ page }) => {
    await open(page);
    const { x, y } = await planMiddle(page);

    await twoFingers(page, [{ x: x - 60, y }, { x: x + 60, y }], [{ x, y: y - 60 }, { x, y: y + 60 }]);

    await expect.poll(async () => (await planIs(page)).turned).toBeGreaterThan(60);
    expect((await planIs(page)).turned).toBeLessThanOrEqual(90);
  });

  test('that go the same way carry it, and the page scrolls nowhere', async ({ page }) => {
    await open(page);
    const { x, y } = await planMiddle(page);
    const before = await pageIs(page);

    await twoFingers(page, [{ x: x - 30, y: y - 30 }, { x: x + 30, y: y - 30 }], [{ x: x - 30, y: y + 30 }, { x: x + 30, y: y + 30 }]);

    await expect.poll(async () => (await planIs(page)).y).toBeGreaterThan(35);
    // Whichever finger the browser tells first, two that go the same way neither turn it nor change its size.
    expect(await planIs(page)).toMatchObject({ scale: 1, turned: 0 });
    expect(await pageIs(page)).toEqual(before);
  });

  test('and one finger there scrolls the page, and chooses the room it taps', async ({ page }) => {
    await open(page);
    const { x, y } = await planMiddle(page);
    const before = await pageIs(page);
    const finger = await Finger.on(page);

    await finger.down(x, y);
    await finger.travel(x, y, 0, 80, 8, 16);
    await finger.up();
    await expect.poll(async () => (await pageIs(page)).scrolled).toBeLessThan(before.scrolled);
    expect(await planIs(page)).toMatchObject({ scale: 1, x: 0, y: 0, room: 'no room' });

    await planMiddle(page);
    const hall = (await page.getByRole('button', { name: 'Hall', exact: true }).boundingBox())!;
    await finger.down(hall.x + hall.width / 2, hall.y + hall.height / 2);
    await finger.up();
    await expect.poll(async () => (await planIs(page)).room).toBe('Hall');
  });
});

test('plus and minus zoom the floor plan the keyboard is on (#1663)', async ({ page }) => {
  const errors = await open(page);
  const plan = page.getByRole('group', { name: 'Floor plan', exact: true });

  await plan.focus();
  await page.keyboard.press('+');
  await expect.poll(async () => (await planIs(page)).scale).toBe(1.25);
  await page.keyboard.press('-');
  await page.keyboard.press('-');
  await expect.poll(async () => (await planIs(page)).scale).toBe(0.8);

  await page.keyboard.press('Tab');
  await expect(plan.getByRole('button', { name: 'Hall', exact: true })).toBeFocused();
  expect(errors).toEqual([]);
});
