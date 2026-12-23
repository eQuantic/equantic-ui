/**
 * What the gesture core does about the page's text selection (#1598), for every gesture on it: a sortable
 * list, a draggable, a sheet dismissed by dragging. A mouse press on text starts the browser's selection,
 * and the browser extends it on its own mouse moves, which a `pointermove`'s preventDefault does not stop.
 * jsdom starts no selection, so each case makes the one the press would have made, as the browser does.
 */

import { afterEach, describe, expect, it } from 'vitest';
import { clickGuards } from './click-guard';
import { followPointer, type PointerGesture } from './pointer-gesture';

function pointer(target: EventTarget, type: string, x: number, y: number): PointerEvent {
  const event = new PointerEvent(type, {
    clientX: x,
    clientY: y,
    bubbles: true,
    cancelable: true,
    pointerType: 'mouse',
    button: 0,
  });
  target.dispatchEvent(event);
  return event;
}

/** The words under the press, selected as a mouse press on text selects them. */
function pressOnText(): { text: HTMLElement; down: PointerEvent } {
  const text = document.createElement('span');
  text.textContent = 'DATE';
  document.body.appendChild(text);
  const down = pointer(text, 'pointerdown', 10, 10);
  document.getSelection()!.selectAllChildren(text);
  return { text, down };
}

/** A gesture that arms past the slop and decides nothing. */
const travelling = (): PointerGesture => ({
  arms: (ev) => Math.abs(ev.clientX - 10) > 12,
  move: () => undefined,
  release: () => undefined,
  cancel: () => undefined,
});

const selected = (): string => document.getSelection()!.toString();

describe('a pointer gesture and the text selection', () => {
  // The owner of the click guards these gestures arm, as a controller's delegate is.
  const guards = clickGuards();
  afterEach(() => {
    guards.release();
    document.getSelection()!.removeAllRanges();
    document.documentElement.style.userSelect = '';
    document.body.innerHTML = '';
  });

  it('clears the selection the press started once the gesture arms, and lets none start until it ends', () => {
    const { text, down } = pressOnText();
    followPointer(down, travelling(), guards);
    expect(selected()).toBe('DATE');

    pointer(document, 'pointermove', 40, 10);
    expect(selected()).toBe('');
    expect(document.documentElement.style.userSelect).toBe('none');
    const started = new Event('selectstart', { bubbles: true, cancelable: true });
    text.dispatchEvent(started);
    expect(started.defaultPrevented).toBe(true);

    pointer(document, 'pointerup', 40, 10);
    expect(document.documentElement.style.userSelect).toBe('');
    const after = new Event('selectstart', { bubbles: true, cancelable: true });
    text.dispatchEvent(after);
    expect(after.defaultPrevented).toBe(false);
  });

  it('leaves the selection to a press that never becomes a gesture', () => {
    const { down } = pressOnText();
    followPointer(down, travelling(), guards);

    pointer(document, 'pointermove', 15, 10);
    pointer(document, 'pointerup', 15, 10);
    expect(selected()).toBe('DATE');
    expect(document.documentElement.style.userSelect).toBe('');
  });

  it('holds the selection while any of two gestures is armed, and gives the page its own back after the last', () => {
    document.documentElement.style.userSelect = 'text';
    const { text, down } = pressOnText();
    const first = followPointer(down, travelling(), guards);
    const second = followPointer(down, travelling(), guards);
    pointer(document, 'pointermove', 40, 10);

    first.cancel();
    expect(document.documentElement.style.userSelect).toBe('none');
    const started = new Event('selectstart', { bubbles: true, cancelable: true });
    text.dispatchEvent(started);
    expect(started.defaultPrevented).toBe(true);

    second.cancel();
    expect(document.documentElement.style.userSelect).toBe('text');
  });

  it('gives the page back its own user-select when the gesture is cancelled', () => {
    document.documentElement.style.userSelect = 'text';
    const { down } = pressOnText();
    const followed = followPointer(down, travelling(), guards);

    pointer(document, 'pointermove', 40, 10);
    expect(document.documentElement.style.userSelect).toBe('none');
    followed.cancel();
    expect(document.documentElement.style.userSelect).toBe('text');
  });
});

describe("a pointer gesture and the browser's own drag", () => {
  const guards = clickGuards();
  afterEach(() => {
    guards.release();
    document.body.innerHTML = '';
  });

  /** What the browser fires where a mouse that holds a picture or a link travels: whether the page kept it from starting. */
  const dragStarted = (on: Node): boolean => {
    const event = new Event('dragstart', { bubbles: true, cancelable: true });
    on.dispatchEvent(event);
    return !event.defaultPrevented;
  };

  it('keeps a picture from being dragged by the browser from the press, before the gesture arms, until it ends', () => {
    const picture = document.body.appendChild(document.createElement('img'));
    expect(dragStarted(picture)).toBe(true);

    followPointer(pointer(picture, 'pointerdown', 10, 10), travelling(), guards);
    pointer(document, 'pointermove', 14, 10);
    expect(dragStarted(picture)).toBe(false);
    pointer(document, 'pointermove', 40, 10);
    expect(dragStarted(picture)).toBe(false);

    pointer(document, 'pointerup', 40, 10);
    expect(dragStarted(picture)).toBe(true);
  });

  it('gives the browser its drag back when the gesture is cancelled, and leaves it to what the page made draggable', () => {
    const own = document.body.appendChild(document.createElement('div'));
    own.setAttribute('draggable', 'true');
    const picture = own.appendChild(document.createElement('img'));
    const link = document.body.appendChild(document.createElement('a'));

    const followed = followPointer(pointer(link, 'pointerdown', 10, 10), travelling(), guards);
    expect(dragStarted(link)).toBe(false);
    expect(dragStarted(picture)).toBe(true);

    followed.cancel();
    expect(dragStarted(link)).toBe(true);
  });

  // A sheet's surface follows a press on a field inside it too, and a browser moves a field's selected text by that drag.
  it("leaves a field the drag of its own selected text, and holds the text's around it", () => {
    const surface = document.body.appendChild(document.createElement('div'));
    const words = surface.appendChild(document.createTextNode('words'));
    const input = surface.appendChild(document.createElement('input'));
    const editable = surface.appendChild(document.createElement('div'));
    editable.setAttribute('contenteditable', 'true');
    const written = editable.appendChild(document.createTextNode('written'));

    const followed = followPointer(pointer(input, 'pointerdown', 10, 10), { ...travelling(), element: surface }, guards);
    expect(dragStarted(input)).toBe(true);
    expect(dragStarted(written)).toBe(true);
    expect(dragStarted(words)).toBe(false);
    followed.cancel();
  });
});
