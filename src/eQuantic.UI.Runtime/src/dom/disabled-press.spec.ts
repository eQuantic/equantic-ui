/**
 * A disabled pressable that may not take the keyboard, a menu's item or a code action, is a button a browser still clicks.
 * That a browser clicks no disabled button, nor what is around it, is what these hold it to.
 */
import { afterEach, describe, expect, it } from 'vitest';
import { StatefulComponent } from '../core/component';
import { photonTheme } from '../shared/design-system.generated';
import { setPhotonTheme } from '../shared/photon-context';
import { Link, Pressable, Row, Text } from '../shared/vocabulary';
import { resetDisabledPress } from './disabled-press';

setPhotonTheme(photonTheme);

let host: HTMLElement;

function mount(tree: unknown): void {
  class Page extends StatefulComponent {
    build() {
      return tree as never;
    }
  }
  host = document.createElement('div');
  document.body.appendChild(host);
  new Page().mount(host);
}

const item = (pressed: string[], disabled: boolean) => {
  const made = new Pressable(new Text('Extract'), () => pressed.push('item'), null, null, disabled);
  made.canRequestFocus = false;
  return made;
};

/** A click on the words of the item, as a browser sends it. Answers whether something took it from the browser. */
function click(type: 'click' | 'auxclick' = 'click'): boolean {
  const words = host.querySelector('button.eq-press span') as HTMLElement;
  return !words.dispatchEvent(
    new MouseEvent(type, { bubbles: true, cancelable: true, button: type === 'click' ? 0 : 1 }),
  );
}

afterEach(() => {
  host.remove();
  resetDisabledPress();
});

describe('A click on a disabled pressable that may not take the keyboard', () => {
  it('is heard by nothing around it', () => {
    mount(new Row(8).with(new Text('Report.pdf')).with(item([], true)));
    const heard: string[] = [];
    host.addEventListener('click', (event) =>
      heard.push((event.target as HTMLElement).textContent!),
    );

    click();
    expect(heard).toEqual([]);

    host.querySelector('span')!.click();
    expect(heard, 'what is beside it still is').toEqual(['Report.pdf']);
  });

  it('follows no link around it, in this tab or another, and no router hears of it', () => {
    mount(new Link('/report', new Row(8).with(new Text('Report.pdf')).with(item([], true))));
    const heard: string[] = [];
    const router = (event: Event): void => void heard.push(event.type);
    document.addEventListener('click', router, true);
    try {
      expect(click()).toBe(true);
      expect(click('auxclick')).toBe(true);
    } finally {
      document.removeEventListener('click', router, true);
    }
    expect(heard).toEqual([]);
  });

  it('leaves the press of one that is not disabled', () => {
    const pressed: string[] = [];
    mount(new Row(8).with(item(pressed, true)).with(item(pressed, false)));

    (host.querySelectorAll('button.eq-press')[1] as HTMLElement).click();
    expect(pressed).toEqual(['item']);
  });
});
