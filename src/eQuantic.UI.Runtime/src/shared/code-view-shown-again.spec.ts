/**
 * An editor and a diff an app keeps in a field and shows again, in a tab (#2808). The scroller they are given then is a new
 * one, at the top, and the lines were built where the one before it stood: the view was blank until a person scrolled it.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from '../core/component';
import { CodePosition } from './components/CodePosition';
import { CodeDiff } from './components/CodeDiff';
import { CodeEditor } from './components/CodeEditor';
import { setPhotonTheme } from './photon-context';
import { materializeTheme } from './theme-bridge';
import photonData from './theme-bridge.photon.json';
import { SizeValue } from './value-types';
import { Column, Text } from './vocabulary';

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

const LINES = 10_000;
const file = (first: string) =>
  [first, ...Array.from({ length: LINES }, (_, i) => `line${i};`)].join('\n');

/** A page with one file under a tab, kept as the app made it while another tab shows. */
class Tabbed extends StatefulComponent {
  private shown = true;

  constructor(private readonly kept: unknown) {
    super();
  }

  show(shown: boolean): void {
    this.setState(() => (this.shown = shown));
  }

  build(): Column {
    const column = new Column(0);
    column.add(this.shown ? (this.kept as Text) : new Text('another tab', 'bodyM'));
    return column;
  }
}

/** A page with one file beside a preview, which stand the other way round once swapped. */
class Sided extends StatefulComponent {
  private swapped = false;

  constructor(private readonly kept: unknown) {
    super();
  }

  swap(): void {
    this.setState(() => (this.swapped = !this.swapped));
  }

  build(): Column {
    const column = new Column(0);
    const sides = [new Text('a preview', 'bodyM'), this.kept as Text];
    for (const side of this.swapped ? sides.reverse() : sides) column.add(side);
    return column;
  }
}

describe('a file shown again (C# twin: CodeEditorPerfTests)', () => {
  let container: HTMLElement;

  beforeEach(() => {
    setPhotonTheme(materializeTheme(photonData as never));
    vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockReturnValue(600);
    vi.spyOn(HTMLElement.prototype, 'clientWidth', 'get').mockReturnValue(800);
    container = document.createElement('div');
    document.body.appendChild(container);
  });

  afterEach(() => {
    container.remove();
    vi.restoreAllMocks();
  });

  /** Whether `line` is drawn. The field a person types into holds the lines around the caret besides, and draws none. */
  const draws = (line: number) => {
    const drawn = container.cloneNode(true) as HTMLElement;
    for (const field of drawn.querySelectorAll('textarea')) field.remove();
    return drawn.textContent!.includes(`line${line};`);
  };

  /** The scroller the code goes down in, which holds the ones it goes across in. */
  const scroller = () => container.querySelector<HTMLElement>('[data-eq-scroll]')!;

  /** Scrolls it, and says so as a browser does: this one moves a scroller and raises nothing. */
  const scrollTo = (offset: number) => {
    scroller().scrollTop = offset;
    scroller().dispatchEvent(new Event('scroll'));
  };

  it.each([
    ['an editor', () => new CodeEditor(file('one'), 'plaintext', { height: SizeValue.fill })],
    [
      'a diff',
      () =>
        new CodeDiff(file('one'), file('two'), 'plaintext', {
          height: SizeValue.fill,
          context: LINES,
        }),
    ],
  ])('%s holds the lines at the top of its new view', async (_, open) => {
    const page = new Tabbed(open());
    page.mount(container);
    await nextFrame();
    expect(draws(3)).toBe(true);

    scrollTo(90_000);
    await nextFrame();
    expect(draws(3)).toBe(false);
    expect(draws(5_010)).toBe(true);

    page.show(false);
    await nextFrame();
    expect(container.textContent).toBe('another tab');
    page.show(true);
    await nextFrame();

    expect(scroller().scrollTop).toBe(0);
    expect(draws(3)).toBe(true);
  });

  it('an editor asked to show a line holds it in its new view too', async () => {
    const editor = new CodeEditor(file('one'), 'plaintext', { height: SizeValue.fill });
    const page = new Tabbed(editor);
    page.mount(container);
    await nextFrame();
    editor.editor.revealInCenter(new CodePosition(5_001, 0));
    await nextFrame();
    const asked = scroller().scrollTop;
    scrollTo(asked);
    await nextFrame();
    expect(draws(5_000)).toBe(true);

    scrollTo(400);
    await nextFrame();
    expect(draws(5_000)).toBe(false);

    page.show(false);
    await nextFrame();
    page.show(true);
    await nextFrame();

    expect(scroller().scrollTop).toBe(asked);
    expect(draws(5_000)).toBe(true);
  });

  it.each([
    [
      'an editor',
      (): unknown => new CodeEditor(file('one'), 'plaintext', { height: SizeValue.fill }),
    ],
    [
      'a diff',
      (): unknown =>
        new CodeDiff(file('one'), file('two'), 'plaintext', {
          height: SizeValue.fill,
          context: LINES,
        }),
    ],
  ])('%s moved within its page draws the lines its new view shows', async (_, make) => {
    const page = new Sided(make());
    page.mount(container);
    await nextFrame();
    scrollTo(90_000);
    await nextFrame();
    expect(draws(3)).toBe(false);

    page.swap();
    await nextFrame();

    expect(scroller().scrollTop, 'the browser stands a new scroller at the top').toBe(0);
    expect(draws(3)).toBe(true);
  });
});
