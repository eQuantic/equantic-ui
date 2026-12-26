import { expect, test, type Page } from '@playwright/test';

/**
 * A card grabbed by a picture or a link inside it is carried (#2757). Every browser makes the two draggable by default:
 * it starts a drag of its own a few pixels from the press, before any slop of the SDK's, and cancels the pointer, so the
 * card stayed where it was. jsdom starts no such drag, so this is the browser's own.
 */
// Firefox too: each engine starts its own drag of a picture or a link at its own distance from the press (#2757).
const Picture = 'data:image/svg+xml;utf8,<svg xmlns="http://www.w3.org/2000/svg" width="60" height="30"><rect width="60" height="30" fill="teal"/></svg>';

/** The first card of the board with `what` at its top, where the pointer takes it by, and the cards as they stand. */
async function grabbedBy(page: Page, what: 'itself' | 'a picture' | 'a link' | 'a picture that says draggable') {
  await page.goto('/board');
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
  return page.evaluate(({ what, picture }) => {
    const cards = [...document.querySelectorAll<HTMLElement>('[data-eq-sort-item]')];
    let grip: HTMLElement = cards[0];
    if (what !== 'itself') {
      grip = document.createElement(what === 'a link' ? 'a' : 'img');
      if (grip instanceof HTMLImageElement) Object.assign(grip, { src: picture, width: 60, height: 30 });
      if (grip instanceof HTMLAnchorElement) Object.assign(grip, { href: '/x', textContent: 'a link in the card' });
      if (what.endsWith('draggable')) grip.setAttribute('draggable', 'true');
      grip.style.display = 'block';
      cards[0].firstElementChild!.prepend(grip);
    }
    const heard: string[] = [];
    for (const type of ['pointerup', 'pointercancel']) document.addEventListener(type, () => heard.push(type), true);
    Object.assign(window, { heard });
    const box = grip.getBoundingClientRect();
    return { x: box.x + 15, y: box.y + 10, under: cards[2].getBoundingClientRect().bottom + 5 };
  }, { what, picture: Picture });
}

/** Presses there, moves a pixel at a time past every slop, and lets go under the third card. */
async function carried(page: Page, from: { x: number; y: number; under: number }) {
  const order = () => page.evaluate(() => [...document.querySelectorAll('[data-eq-sort-item]')].map((card) => card.getAttribute('data-eq-sort-item') || card.textContent));
  const before = await order();
  await page.mouse.move(from.x, from.y);
  await page.mouse.down();
  for (let i = 1; i <= 20; i++) await page.mouse.move(from.x, from.y + i);
  await page.mouse.move(from.x, from.under, { steps: 10 });
  await page.mouse.up();
  return { heard: () => page.evaluate(() => (window as unknown as { heard: string[] }).heard), moved: async () => (await order())[0] !== before[0] };
}

for (const what of ['itself', 'a picture', 'a link'] as const) {
  test(`a card grabbed by ${what} is carried (#2757)`, async ({ page }) => {
    const drag = await carried(page, await grabbedBy(page, what));
    await expect.poll(drag.moved, 'the card is let go under the third one').toBe(true);
    await expect(page, 'the link is not followed').toHaveURL(/\/board$/);
    expect(await drag.heard(), 'the pointer is the page\'s to the end').not.toContain('pointercancel');
  });
}

test('a picture whose markup asks for the browser\'s drag keeps it (#2757)', async ({ page }) => {
  const drag = await carried(page, await grabbedBy(page, 'a picture that says draggable'));
  await expect.poll(drag.heard, 'the browser took the pointer for its own drag').toContain('pointercancel');
  expect(await drag.moved()).toBe(false);
});
