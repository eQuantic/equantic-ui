import { afterEach, describe, expect, it, vi } from 'vitest';
import { pictureOf } from './picture';
import { inheritedBy, wear } from './section-values';

afterEach(() => {
  vi.restoreAllMocks();
  document.body.innerHTML = '';
});

function shown(html: string): HTMLElement {
  document.body.innerHTML = html;
  return document.body.firstElementChild as HTMLElement;
}

describe('a picture of an element', () => {
  it('is found by nothing that finds the element', () => {
    const picture = pictureOf(
      shown(
        '<div id="a" class="card" data-eq-hero="4"><label id="b"><input name="size" type="radio" checked></label></div>',
      ),
    );

    expect(picture.outerHTML).not.toMatch(/ (id|name|data-eq-[a-z-]+)=/);
    expect(picture.className).toBe('card');
    expect(picture.getAttribute('aria-hidden')).toBe('true');
  });

  it('leaves the page’s own choice of a group chosen', () => {
    const element = shown('<div><input name="size" type="radio" checked></div>');
    document.body.appendChild(pictureOf(element));

    expect(element.querySelector('input')!.checked).toBe(true);
  });

  it('hangs an open panel from its anchor, and shows it in no top layer', () => {
    const picture = pictureOf(
      shown('<div><div class="eq-anchor-panel" popover="manual" data-eq-raised>x</div></div>'),
    );

    expect(picture.innerHTML).toBe('<div class="eq-anchor-panel">x</div>');
  });

  it('keeps the room of what would run on its own, and starts none of it', () => {
    const picture = pictureOf(
      shown(
        '<div><video class="wide" autoplay></video><iframe src="about:blank" class="page"></iframe></div>',
      ),
    );

    expect(picture.querySelector('video, iframe')).toBeNull();
    expect(Array.from(picture.children, (child) => child.className)).toEqual(['wide', 'page']);
  });

  it('starts nothing that is the element itself', () => {
    const picture = pictureOf(
      shown('<iframe src="about:blank" class="page" style="width: 40px"></iframe>'),
    );

    expect(picture.tagName).toBe('DIV');
    expect(picture.className).toBe('page');
    expect(picture.style.width).toBe('40px');
    expect(picture.getAttribute('aria-hidden')).toBe('true');
  });

  it('keeps the look of a header that is scrolled or has collapsed, and gives it to what stands in one', () => {
    const page = shown(
      '<div><header data-eq-pinned data-eq-scrolled data-eq-collapse="40" style="--eq-collapse: 0.5"><p>x</p></header></div>',
    );
    const whole = pictureOf(page).firstElementChild as HTMLElement;
    expect(whole.hasAttribute('data-eq-scrolled')).toBe(true);
    expect(whole.hasAttribute('data-eq-collapse')).toBe(true);
    expect(whole.hasAttribute('data-eq-pinned')).toBe(false);
    expect(whole.style.getPropertyValue('--eq-collapse')).toBe('0.5');

    const room = document.createElement('div');
    wear(room, inheritedBy(page.querySelector('p')!));
    expect(room.hasAttribute('data-eq-scrolled')).toBe(true);
    expect(room.hasAttribute('data-eq-collapse')).toBe(true);
  });

  it('gives the look of the nearest header, and not of a farther one that has scrolled', () => {
    const page = shown(
      '<div><header data-eq-pinned data-eq-scrolled><p>far</p><section><header data-eq-pinned><b>x</b></header></section></header></div>',
    );
    const looksOf = (selector: string) =>
      inheritedBy(page.querySelector(selector)!).some(([name]) => name === 'data-eq-scrolled');
    expect([looksOf('p'), looksOf('b')]).toEqual([true, false]);

    page.querySelector('section > header')!.setAttribute('data-eq-scrolled', '');
    expect(looksOf('b')).toBe(true);
  });

  it('copies what each canvas shows', () => {
    const element = shown(
      '<div><canvas width="8" height="4"></canvas><canvas width="2" height="2"></canvas></div>',
    );
    const drawn: unknown[] = [];
    vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockImplementation(
      () => ({ drawImage: (source: unknown) => drawn.push(source) }) as never,
    );
    pictureOf(element);

    expect(drawn).toEqual(Array.from(element.querySelectorAll('canvas')));
  });

  it('wears what the element inherits where it stands', () => {
    // The variable is the element's own here: happy-dom answers no custom property from an ancestor. The specs of a
    // section's faces and steps hand `lift` one that a scope above declares.
    const section = shown(
      '<section style="color: rgb(1, 2, 3); direction: rtl"><p style="--eq-font-family: Lora">x</p></section>',
    );
    const copy = document.createElement('div');
    wear(copy, inheritedBy(section.firstElementChild!));

    expect(copy.style.color).toBe('rgb(1, 2, 3)');
    expect(copy.style.direction).toBe('rtl');
    expect(copy.style.getPropertyValue('--eq-font-family')).toBe('Lora');
  });
});
