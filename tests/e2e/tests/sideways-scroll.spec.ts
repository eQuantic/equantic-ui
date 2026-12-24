import { expect, test, type Page } from '@playwright/test';
import { hydration, nextFrames, open } from '../support/pages';

/**
 * What a horizontal scroll view holds is as wide as it takes, and all of it can be scrolled to, as on Photon and in Flutter,
 * which lay it out in a room with no end (#2938). As a block it was as wide as the view, so a text in it wrapped at the
 * view's end, and one that keeps one line was cut there, with nothing to scroll to.
 *
 * jsdom lays nothing out, so this is the browser's own answer.
 */

type Scene = 'line' | 'box' | 'column' | 'row' | 'word' | 'paragraph' | 'chips' | 'cards' | 'short' | 'stated' | 'gate' | 'nested';

/** A view 342 wide: how far it scrolls, where what it holds ends once it is at its end, and each text in it. */
type Seen = { view: number; scrolls: number; height: number; content: number; page: number; texts: { end: number; cut: boolean; lines: number; past: number }[] };

async function show(page: Page, scene: Scene, dir = 'ltr'): Promise<Seen> {
  await page.evaluate(async ([scene, dir]) => {
    const { StatelessComponent, Text, SizeValue, Column, Row, Box, BoxStyle, ScrollView, AdaptiveNode, EdgeInsets } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const sentence = 'the words of a sentence that is longer than the line it stands in, and longer again than that';
    const word = 'Datenschutzerklärungsformularübersicht';
    const text = (words: string, maxLines = 0) => Object.assign(new Text(words, 'bodyM'), { maxLines });
    const into = (made: any, ...children: any[]) => {
      for (const child of children) made.add(child);
      return made;
    };
    const box = (style: object, child?: any) => new Box(new BoxStyle(style), child);
    const sideways = (child: any) => new ScrollView(child, 'horizontal');
    const chips = () => into(new Row(8), ...['Personal data', 'Terms of the service', 'Payment methods', 'Your order history'].map(
      (words) => box({ padding: EdgeInsets.all(8) }, text(words))));
    const scenes: Record<string, () => any> = {
      line: () => sideways(text(sentence, 1)),
      box: () => sideways(box({}, text(sentence, 1))),
      column: () => sideways(into(new Column(0, 'start', 'start', false, null, null, { width: SizeValue.fill }), text(sentence, 1), text('short', 1))),
      row: () => sideways(into(new Row(), text(sentence, 1), text(sentence, 1))),
      word: () => sideways(text(word + word)),
      paragraph: () => sideways(text(sentence)),
      chips: () => sideways(chips()),
      cards: () => sideways(into(new Row(8), ...[1, 2, 3].map(() => box({ width: SizeValue.fixed(160) }, text(word))))),
      short: () => sideways(box({}, text('short'))),
      stated: () => sideways(box({ width: SizeValue.fixed(500) }, text(sentence))),
      gate: () => sideways(new AdaptiveNode(text(sentence, 1), null, text(sentence, 1))),
      nested: () => into(new Row(), box({}, sideways(chips()))),
    };
    class Probe extends StatelessComponent {
      build() {
        return scenes[scene as string]();
      }
    }
    document.getElementById('scene')?.remove();
    const host = document.createElement('div');
    host.id = 'scene';
    host.dir = dir;
    host.style.cssText = 'position: absolute; left: 20px; top: 20px; width: 342px; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  }, [scene, dir]);
  await nextFrames(page);
  return page.evaluate((dir) => {
    const host = document.getElementById('scene')!;
    const view = [...host.querySelectorAll<HTMLElement>('*')].find((element) => getComputedStyle(element).overflowX === 'auto')!;
    const scrolls = view.scrollWidth - view.clientWidth;
    view.scrollLeft = dir === 'rtl' ? -scrolls : scrolls;
    const around = view.getBoundingClientRect();
    const texts = [...view.querySelectorAll<HTMLElement>('[class*="eq-type-"]')].filter((text) => text.getClientRects().length > 0);
    return {
      view: around.width,
      scrolls,
      height: around.height,
      content: view.firstElementChild!.getBoundingClientRect().width,
      page: host.scrollWidth,
      texts: texts.map((text) => {
        const at = text.getBoundingClientRect();
        const range = document.createRange();
        range.selectNodeContents(text);
        const rects = [...range.getClientRects()];
        return {
          end: dir === 'rtl' ? around.left - at.left : at.right - around.right,
          cut: text.scrollWidth > text.clientWidth,
          lines: new Set(rects.map((rect) => Math.round(rect.bottom / 4))).size,
          past: Math.max(...rects.map((rect) => rect.right)) - at.right,
        };
      }),
    };
  }, dir);
}

test('a horizontal scroll view scrolls to the end of what it holds, on one line (#2938)', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 800 });
  await open(page, '/');
  await hydration(page);
  for (const dir of ['ltr', 'rtl'])
    for (const scene of ['line', 'box', 'column', 'row', 'word', 'paragraph', 'chips', 'gate'] as const) {
      const seen = await show(page, scene, dir);
      const what = `${scene}, ${dir}`;
      expect(seen.view, `${what}: the view is as wide as its room`).toBe(342);
      expect(seen.scrolls, `${what}: there is more than the view shows`).toBeGreaterThan(100);
      for (const text of seen.texts) {
        expect(text.lines, `${what}: on one line`).toBe(1);
        expect(text.cut, `${what}: with no ellipsis`).toBe(false);
        expect(text.end, `${what}: the scroll reaches its end`).toBeLessThan(1);
      }
    }
});

test('and what it holds keeps the width it states, fills the view, and widens nothing around it (#2938)', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 800 });
  await open(page, '/');
  await hydration(page);

  const cards = await show(page, 'cards');
  expect(cards.scrolls, 'three cards of 160 and two gaps').toBe(3 * 160 + 2 * 8 - 342);
  for (const text of cards.texts) {
    expect(text.lines, 'a long word breaks inside its card').toBeGreaterThan(1);
    expect(text.past).toBeLessThan(1);
  }

  const stated = await show(page, 'stated');
  expect(stated.scrolls, 'a width the content states stands').toBe(500 - 342);
  expect(stated.texts[0]!.lines).toBeGreaterThan(1);

  const short = await show(page, 'short');
  expect([short.scrolls, short.content], 'content narrower than the view fills it').toEqual([0, 342]);

  const nested = await show(page, 'nested');
  expect(nested.page, 'the page is no wider for what the view holds').toBe(342);
  expect(nested.scrolls).toBeGreaterThan(100);
});
