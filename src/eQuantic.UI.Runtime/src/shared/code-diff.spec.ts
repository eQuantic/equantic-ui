/**
 * A diff in a real document (#2640): what moves its caret after the key that asked is drawn, the fold it went into
 * opened. A provider's answer always arrives later on the web, and the diff was drawn again for the key alone.
 */
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { StatelessComponent } from '../core/component';
import { CodeDiff } from './components/CodeDiff';
import { CodeLocation } from './components/CodeLocation';
import { CodePosition } from './components/CodePosition';
import { CodeRange } from './components/CodeRange';
import { setPhotonTheme } from './photon-context';
import { materializeTheme } from './theme-bridge';
import photonData from './theme-bridge.photon.json';
import { Column, Text } from './vocabulary';

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

/** Forty numbered lines, the second changed, so that all but the first few are folded away. */
const lines = (second: string) =>
  Array.from({ length: 40 }, (_, i) => (i === 1 ? second : `line${i}`)).join('\n');

class Review extends StatelessComponent {
  constructor(private readonly diff: CodeDiff) {
    super();
  }

  build(): Column {
    const column = new Column(0);
    column.add(this.diff as unknown as Text);
    return column;
  }
}

describe('a diff whose caret an answer moves (C# twin: CodeDefinitionsViewTests)', () => {
  let container: HTMLElement;

  beforeEach(() => {
    setPhotonTheme(materializeTheme(photonData as never));
    container = document.createElement('div');
    document.body.appendChild(container);
  });

  afterEach(() => container.remove());

  it('is drawn again when the answer arrives, the fold the place is in opened', async () => {
    const diff = new CodeDiff(lines('one'), lines('two'), 'plaintext');
    let answer: (places: CodeLocation[]) => void = () => {};
    diff.editor.definitions.providers.push({
      definitionsAsync: () => new Promise<CodeLocation[]>((resolve) => (answer = resolve)),
    });
    new Review(diff).mount(container);
    await nextFrame();
    expect(container.textContent).not.toContain('line20');

    expect(diff.editor.execute('goToDefinition')).toBe(true);
    await nextFrame();
    const at = (line: number) =>
      new CodeLocation(new CodeRange(new CodePosition(line, 0), new CodePosition(line, 6)));
    answer([at(20), at(30)]);
    await nextFrame();

    expect(diff.editor.selection.focus.line).toBe(20);
    expect(container.textContent).toContain('line20');
  });
});
