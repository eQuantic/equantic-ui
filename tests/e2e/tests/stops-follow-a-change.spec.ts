import { expect, test, type Page } from '@playwright/test';
import { hydration, mounted, nextFrames, open } from '../support/pages';

/**
 * What Tab reaches after a component changed what it draws, with nothing else on the page drawn again (#3383). A scroll
 * view is a Tab stop of its own while nothing in it is one, and a pressable is a button of its own while it holds none.
 * Both kept the answer of the first drawing: words nobody could scroll to by the keyboard, two stops where one is owed,
 * and a button inside a button.
 */
// Firefox too: what Tab stops at is each engine's own answer (#3383).

type Around = 'scroll view' | 'pressable';

/** Mounts, between two buttons, `around` with a component in it that draws a text, and a button at every other press of N. */
async function mount(page: Page, around: Around): Promise<void> {
  await open(page, '/');
  await hydration(page);
  await mounted(
    page,
    async (around) => {
      const { StatefulComponent, StatelessComponent, Box, BoxStyle, Pressable, ScrollView, SizeValue, Text } = (await import(
        '@equantic/runtime' as string
      )) as Record<string, any>;
      const presses: string[] = [];
      const pressed = (name: string) => () => void presses.push(name);
      let change = (): void => {};
      class Changes extends StatefulComponent {
        button = false;
        build() {
          change = () => this.setState(() => (this.button = !this.button));
          return this.button ? new Pressable(new Text('Inside', 'bodyM'), pressed('inside')) : new Text('Words', 'bodyM');
        }
      }
      const room = new BoxStyle({ width: SizeValue.fixed(200), height: SizeValue.fixed(60) });
      class Scene extends StatelessComponent {
        build() {
          const held = new Box(new BoxStyle(), new Changes());
          return new Box(room, around === 'pressable' ? new Pressable(held, pressed('around')) : new ScrollView(held));
        }
      }
      document.body.innerHTML = '<button id="before">before</button><div id="scene"></div><button id="after">after</button>';
      new Scene().mount(document.getElementById('scene')!);
      Object.assign(window, { presses, change: () => change() });
    },
    around,
  );
  await nextFrames(page);
}

async function change(page: Page): Promise<void> {
  await page.evaluate(() => (window as unknown as { change: () => void }).change());
  await nextFrames(page);
}

/** What Tab stops at from the button before the scene to the one after it. */
async function stops(page: Page): Promise<string[]> {
  await page.focus('#before');
  const reached: string[] = [];
  for (let at = 0; at < 5; at++) {
    await page.keyboard.press('Tab');
    const stop = await page.evaluate(() => {
      const active = document.activeElement as HTMLElement;
      return active.id || (active.tagName === 'BUTTON' ? `button ${active.textContent}` : active.scrollHeight ? 'scroller' : 'nothing');
    });
    if (stop === 'after') return reached;
    reached.push(stop);
  }
  return [...reached, 'and never the button after it'];
}

test('Tab reaches a scroll view while what a component draws in it holds no stop (#3383)', async ({ page }) => {
  await mount(page, 'scroll view');
  expect(await stops(page), 'words alone: the scroll view is the way in').toEqual(['scroller']);
  await change(page);
  expect(await stops(page), 'a button in it is the one stop').toEqual(['button Inside']);
  await change(page);
  expect(await stops(page), 'words alone again').toEqual(['scroller']);
});

test('a button a component comes to draw in a pressable is pressed alone (#3383)', async ({ page }) => {
  await mount(page, 'pressable');
  expect(await stops(page)).toEqual(['button Words']);
  await change(page);
  await expect(page.locator('#scene button button')).toHaveCount(0);
  await page.locator('#scene').getByText('Inside').click();
  expect(await page.evaluate(() => (window as unknown as { presses: string[] }).presses)).toEqual(['inside']);
  await change(page);
  expect(await stops(page), 'the pressable is the button again').toEqual(['button Words']);
});
