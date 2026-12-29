import { afterEach, describe, expect, it } from 'vitest';
import { Reconciler } from '../dom/reconciler';
import { Anchored, Box, BoxStyle, Column, Control, Pressable, TextEntry, type VisualChild } from './vocabulary';

/**
 * A press on a part of a field is its entry's (#815): a control of several nodes gives a press that nothing inside takes
 * to the one entry it holds, as Compose's decoration box and Material Web's text field do. The C#
 * `APressOnAFieldFocusesItsEntryTests` pin the same on Photon.
 */
describe('a press on a control of several nodes', () => {
  afterEach(() => (document.body.innerHTML = ''));

  const column = (...children: VisualChild[]): Column => {
    const made = new Column(0);
    made.children.push(...children);
    return made;
  };
  const mount = (node: Control): HTMLElement => {
    const made = new Reconciler().createDomElement(node.render()) as HTMLElement;
    document.body.appendChild(made);
    return made;
  };
  const press = (on: Element, clientX = 0): MouseEvent => {
    const event = new MouseEvent('mousedown', { bubbles: true, cancelable: true, button: 0, clientX });
    on.dispatchEvent(event);
    return event;
  };
  const room = () => new Box(new BoxStyle({ height: 8 }));

  it('focuses the entry it holds, and keeps the browser from taking the focus back', () => {
    const host = mount(new Control(column(room(), new TextEntry('Ada', () => {}))));

    const event = press(host.firstElementChild!.firstElementChild!);

    expect(document.activeElement).toBe(host.querySelector('input'));
    expect(event.defaultPrevented).toBe(true);
    expect((document.activeElement as HTMLInputElement).selectionStart).toBe(3);
  });

  it('leaves a button its own press', () => {
    const host = mount(
      new Control(column(new TextEntry('Ada', () => {}), new Pressable(room(), () => {}))),
    );

    const event = press(host.querySelector('button')!.firstElementChild!);

    expect(event.defaultPrevented).toBe(false);
    expect(document.activeElement).not.toBe(host.querySelector('input'));
  });

  it('gives a press to neither of two entries', () => {
    const host = mount(
      new Control(column(room(), new TextEntry('a', () => {}), new TextEntry('b', () => {}))),
    );

    const event = press(host.firstElementChild!.firstElementChild!);

    expect(event.defaultPrevented).toBe(false);
  });

  it('gives a press in a control nested in it to the inner one alone', () => {
    const host = mount(
      new Control(column(new TextEntry('outer', () => {}), new Control(column(room(), new TextEntry('inner', () => {}))))),
    );
    const inner = host.querySelectorAll('input')[1];

    press(inner.closest('.eq-control')!.firstElementChild!.firstElementChild!);

    expect(document.activeElement).toBe(inner);
  });

  it('leaves the room of a panel hung inside it to the panel', () => {
    const panel = new Box(new BoxStyle({ width: 200, height: 80 }));
    const host = mount(new Control(column(new TextEntry('Ada', () => {}), new Anchored(room(), panel, 'bottomStart', null, 4, true))));

    press(host.querySelector('.eq-anchor-panel')!.firstElementChild!);

    expect(document.activeElement).not.toBe(host.querySelector('input'));
  });

  it.each([
    ['ltr', 10, 0],
    ['ltr', 300, 3],
    ['rtl', 10, 3],
    ['rtl', 300, 0],
  ])('puts the caret at the end of a %s text the press at %i is on', (direction, clientX, caret) => {
    const host = mount(new Control(column(room(), new TextEntry('Ada', () => {}))));
    const input = host.querySelector('input')!;
    input.style.direction = direction;
    input.getBoundingClientRect = () => new DOMRect(100, 0, 100, 20);

    press(host.firstElementChild!.firstElementChild!, clientX);

    expect(input.selectionStart).toBe(caret);
  });
});
