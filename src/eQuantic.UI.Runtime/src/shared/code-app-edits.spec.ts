/**
 * What an app does to the text of a mounted editor with no key its surface hears: an undo in a toolbar, a formatter
 * (#3115). It is drawn at the next frame, as a key is. The folds, which said they changed at every edit, were what asked
 * for that frame, and left it to their next answer once they said so only when they do.
 */
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { CodeEditor } from './components/CodeEditor';
import { setPhotonTheme } from './photon-context';
import { materializeTheme } from './theme-bridge';
import photonData from './theme-bridge.photon.json';

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

describe('an edit an app makes (C# twin: CodeFoldingOfALongFileTests)', () => {
  let container: HTMLElement;

  beforeEach(() => {
    setPhotonTheme(materializeTheme(photonData as never));
    container = document.body.appendChild(document.createElement('div'));
  });

  afterEach(() => container.remove());

  /** The code drawn, without the field a person types into, which holds the lines around the caret. */
  const drawn = () => {
    const copy = container.cloneNode(true) as HTMLElement;
    for (const field of copy.querySelectorAll('textarea')) field.remove();
    return copy.textContent;
  };

  it.each([true, false])('is drawn at the next frame, with folding on: %s', async (folds) => {
    const editor = new CodeEditor('total = 1', 'plaintext', { showLineNumbers: false });
    editor.editor.folding.enabled = folds;
    editor.mount(container);
    await nextFrame();
    expect(drawn()).toContain('total = 1');

    editor.editor.insert('sub');
    await nextFrame();
    expect(drawn()).toContain('subtotal = 1');

    editor.editor.undo();
    await nextFrame();
    expect(drawn()).not.toContain('sub');
  });
});
