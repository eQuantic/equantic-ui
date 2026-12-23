import { afterEach, describe, expect, it, vi } from 'vitest';
import { inheritedBy, pictureOf, wear } from './picture';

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
    const picture = pictureOf(shown('<div id="a" class="card" data-eq-hero="4"><label id="b"><input name="size" type="radio" checked></label></div>'));

    expect(picture.outerHTML).not.toMatch(/ (id|name|data-eq-[a-z-]+)=/);
    expect(picture.className).toBe('card');
    expect(picture.getAttribute('aria-hidden')).toBe('true');
  });

  it('leaves the page’s own choice of a group chosen', () => {
    const element = shown('<div><input name="size" type="radio" checked></div>');
    document.body.appendChild(pictureOf(element));

    expect(element.querySelector('input')!.checked).toBe(true);
  });

  it('keeps the room of what would run on its own, and starts none of it', () => {
    const picture = pictureOf(shown('<div><video class="wide" autoplay></video><iframe src="about:blank" class="page"></iframe></div>'));

    expect(picture.querySelector('video, iframe')).toBeNull();
    expect(Array.from(picture.children, (child) => child.className)).toEqual(['wide', 'page']);
  });

  it('copies what each canvas shows', () => {
    const element = shown('<div><canvas width="8" height="4"></canvas><canvas width="2" height="2"></canvas></div>');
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
    const section = shown('<section style="color: rgb(1, 2, 3); direction: rtl"><p style="--eq-font-family: Lora">x</p></section>');
    const copy = document.createElement('div');
    wear(copy, inheritedBy(section.firstElementChild!));

    expect(copy.style.color).toBe('rgb(1, 2, 3)');
    expect(copy.style.direction).toBe('rtl');
    expect(copy.style.getPropertyValue('--eq-font-family')).toBe('Lora');
  });
});
