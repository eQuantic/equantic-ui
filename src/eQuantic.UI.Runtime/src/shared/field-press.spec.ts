import { afterEach, describe, expect, it } from 'vitest';
import { Reconciler } from '../dom/reconciler';
import { Box, BoxStyle, Column, Control, Pressable, TextEntry, type VisualChild } from './vocabulary';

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
  const press = (on: Element): MouseEvent => {
    const event = new MouseEvent('mousedown', { bubbles: true, cancelable: true, button: 0 });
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
});
