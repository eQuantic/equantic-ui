/**
 * A field somebody types in is given more lines (#2836): the browser's `<input>` becomes a `<textarea>`, another element,
 * and the focus is the node's, so the typing goes on where it was. Photon's twin is `FieldLinesHostTests`, and the engines'
 * own caret is `tests/e2e/tests/field-lines.spec.ts`.
 */
import { afterEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from '../core/component';
import { resetFocusManager } from '../dom/focus-manager';
import { FocusNode } from './components/FocusNode';
import { UI$textInput } from './components/UI$textInput';
import { photonTheme } from './design-system.generated';
import { setPhotonTheme } from './photon-context';
import { Column, Text } from './vocabulary';

setPhotonTheme(photonTheme);

const nextFrame = () =>
  new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

/** A field that takes three lines once what is typed in it is long. */
class Page extends StatefulComponent {
  note = 'ad';

  constructor(private readonly node: FocusNode | null) {
    super();
  }

  build(): never {
    const page = new Column(4);
    const field = UI$textInput(this.note, (value: string) => this.setState(() => (this.note = value)), Text.fromString('Note') as never);
    page.add(Object.assign(field, { focusNode: this.node, lines: this.note.length > 4 ? 3 : 1 }) as never);
    return page as never;
  }
}

afterEach(() => {
  vi.restoreAllMocks();
  document.body.innerHTML = '';
  resetFocusManager();
});

describe('a field given more lines while somebody types in it', () => {
  for (const named of [false, true]) {
    it(`keeps the keyboard and the selection${named ? ", and the app's node hears nothing" : ''}`, async () => {
      const node = named ? new FocusNode() : null;
      const host = document.createElement('div');
      document.body.appendChild(host);
      new Page(node).mount(host);
      await nextFrame();
      const input = host.querySelector('input')!;
      input.focus();
      await nextFrame();
      if (node) expect(node.hasFocus).toBe(true);
      let told = 0;
      if (node) node.changed = () => told++;

      input.value = 'abcxd';
      input.setSelectionRange(2, 4);
      input.dispatchEvent(new Event('input', { bubbles: true }));
      await nextFrame();

      const area = host.querySelector('textarea')!;
      expect(area.value).toBe('abcxd');
      expect(document.activeElement).toBe(area);
      expect([area.selectionStart, area.selectionEnd]).toEqual([2, 4]);
      if (node) expect([node.hasFocus, told]).toEqual([true, 0]);
    });
  }

  it('leaves nothing focused, and its node says so, when the browser refuses the new one', async () => {
    const node = new FocusNode();
    const host = document.createElement('div');
    document.body.appendChild(host);
    new Page(node).mount(host);
    await nextFrame();
    const input = host.querySelector('input')!;
    input.focus();
    await nextFrame();
    // A stylesheet that hides a field of several lines: the browser's `focus` does nothing on it.
    const refused = vi.spyOn(HTMLTextAreaElement.prototype, 'focus').mockImplementation(() => {});

    input.value = 'abcxd';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    await nextFrame();

    expect(refused).toHaveBeenCalled();
    expect(host.querySelector('textarea')).not.toBeNull();
    expect(node.hasFocus).toBe(false);
  });
});
