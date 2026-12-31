/**
 * What a line of code is drawn with (#3157): one text in one box, whose runs say only the colour that is theirs. A text for
 * each token wrote its size, its face and its whole style again for each word, in every row of a page of code.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CodeBlock } from './components/CodeBlock';
import { CodeCollapse } from './components/CodeCollapse';
import { CodeDecoration } from './components/CodeDecoration';
import { CodeEditor } from './components/CodeEditor';
import { CodeFold } from './components/CodeFold';
import { CodePosition } from './components/CodePosition';
import { CodeRange } from './components/CodeRange';
import { CodeRows } from './components/CodeRows';
import { Color, ColorToken } from './value-types';
import { setPhotonTheme } from './photon-context';
import { materializeTheme } from './theme-bridge';
import photonData from './theme-bridge.photon.json';

describe('a line of code', () => {
  let container: HTMLElement;
  /** How wide the page's fonts draw a character: 0 is a page that measures nothing, which a server's is. */
  let advance = 8;

  beforeEach(() => {
    setPhotonTheme(materializeTheme(photonData as never));
    vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue({
      font: '',
      measureText: (text: string) => ({ width: text.length * advance }),
    } as unknown as CanvasRenderingContext2D);
    advance = 8;
    container = document.createElement('div');
    document.body.appendChild(container);
  });

  afterEach(() => {
    container.remove();
    vi.restoreAllMocks();
    setPhotonTheme(materializeTheme(photonData as never));
  });

  const show = (code: string, props: object = {}) => {
    new CodeBlock(code, 'csharp', { showLineNumbers: false, ...props }).mount(container);
    return texts();
  };

  /** The texts the code is drawn as: the spans no other span holds. */
  const texts = () =>
    [...container.querySelectorAll<HTMLElement>('span')].filter(
      (span) => span.parentElement!.tagName !== 'SPAN',
    );

  /** What each run of a text says. */
  const runsOf = (text: Element) => [...text.children].map((run) => run.textContent);

  /** The rules of the page that the classes of an element name. */
  const rulesOf = (element: HTMLElement) => {
    const sheet = (document.getElementById('eq-atomic') as HTMLStyleElement).sheet!;
    const rules = [...sheet.cssRules].map((rule) => rule.cssText);
    return [...element.classList].flatMap((name) =>
      rules.filter((rule) => rule.startsWith(`.${name} `)),
    );
  };

  it('is one text in one box, with a run for each colour', () => {
    const [line, ...rest] = show('    return amount;');

    expect(rest).toEqual([]);
    expect(runsOf(line)).toEqual(['    return ', 'amount', ';']);
    expect(line.parentElement!.tagName).toBe('DIV');
    expect([...line.parentElement!.children]).toEqual([line]);
  });

  it('says the weight and the slant of what stands out in its own run, in the same text', () => {
    new CodeBlock('# One\nplain **two** *three*', 'markdown', { showLineNumbers: false }).mount(
      container,
    );
    const [heading, line, ...rest] = texts();
    const styled = (run: Element) =>
      rulesOf(run as HTMLElement).flatMap(
        (rule) => /font-(?:weight|style): [^;]+/.exec(rule) ?? [],
      );

    expect(rest).toEqual([]);
    expect(heading.textContent).toBe('# One');
    expect(styled(heading)).toEqual(['font-weight: 700']);
    expect([...line.children].map((run) => [run.textContent!.trim(), styled(run)])).toEqual([
      ['plain', []],
      ['**two**', ['font-weight: 700']],
      ['*three*', ['font-style: italic']],
    ]);
  });

  const colourOf = (element: HTMLElement) =>
    rulesOf(element).filter((rule) => /\{ color: /.test(rule));

  it('says in a run the colour that is its own, and nothing else', () => {
    const [line] = show('    return amount;');
    const [keyword, name] = [...line.children] as HTMLElement[];

    expect(rulesOf(keyword)).toEqual([expect.stringMatching(/\{ color: [^;]+; \}$/)]);
    expect(name.className, "the code's own ink is the text's").toBe('');
  });

  it('is a text with no run in it where it has one colour', () => {
    const [line, ...rest] = show('// a comment of several words');

    expect(rest).toEqual([]);
    expect(line.children).toHaveLength(0);
    expect(line.textContent).toBe('// a comment of several words');
    const [plain] = show('amount');
    expect(colourOf(line), 'the colour of a comment').toHaveLength(1);
    expect(colourOf(line)).not.toEqual(colourOf(plain));
  });

  it('keeps an empty line, and one of spaces alone', () => {
    expect(show('a\n\n   \nb').map((line) => line.textContent)).toEqual(['a', ' ', '   ', 'b']);
  });

  it('gives a space the colour of what is beside it', () => {
    const [line] = show('return return  return x');

    expect(runsOf(line)).toEqual(['return return  return ', 'x']);
  });

  it('puts a wide letter on cells of its own, between two texts', () => {
    const drawn = show('var a中b = 1;').map((text) => text.textContent);

    expect(drawn).toEqual(['var a', '中', 'b = 1;']);
    expect(runsOf(texts()[2]), 'its own runs alone').toEqual(['b ', '= ', '1', ';']);
  });

  it('gives a stretch that reads right to left a text of its own', () => {
    const [shalom, olam] = ['\u05E9\u05DC\u05D5\u05DD', '\u05E2\u05D5\u05DC\u05DD'];
    const drawn = show(`Join("${shalom}", "${olam}");`).map((text) => text.textContent);

    // The comma stands between two texts, and not inside a paragraph that reads from its right.
    expect(drawn).toEqual(['Join(', `"${shalom}"`, ', ', `"${olam}"`, ');']);
    // So does a mark that turns what follows it, and a letter past U+FFFF.
    expect(show('a = "\u202Eb"; c').map((text) => text.textContent)[1]).toBe('"\u202Eb"');
    container.replaceChildren();
    expect(show('a = "\u{1E900}"; c').map((text) => text.textContent)[1]).toBe('"\u{1E900}"');
    container.replaceChildren();
    expect(show('var \u043F = "\u20AC\u2026";'), 'other letters turn nothing').toHaveLength(1);
  });

  it('puts the marker of a folded header after its text', () => {
    const drawn = show('class A\n{\n}\n', {
      folds: [new CodeFold(0, 2)],
      foldedLines: [0],
      rows: new CodeRows(4, [], [new CodeCollapse(1, 2, false)]),
    }).map((text) => text.textContent);

    expect(drawn.slice(0, 2)).toEqual(['class A', '⋯']);
  });

  it('draws a selected word as a run in the ink selected text takes', async () => {
    const magenta = [255, 0, 255, 255];
    setPhotonTheme(
      materializeTheme({ ...(photonData as object), onSelection: [magenta, magenta] } as never),
    );
    const editor = new CodeEditor('one two one', 'csharp', { showLineNumbers: false });
    editor.mount(container);
    expect(runsOf(texts()[0])).toEqual([]);

    editor.editor.select(new CodeRange(new CodePosition(0, 4), new CodePosition(0, 7)), false);
    await new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve)));

    expect(runsOf(texts()[0])).toEqual(['one ', 'two ', 'one']);
  });

  describe('while no text is measured, as on a server', () => {
    const measured = (width: number, code: string, props: object) => {
      advance = width;
      container.replaceChildren();
      return show(code, props).map((text) => text.textContent);
    };

    it('gives the gutter the room of its longest number', () => {
      const lines = 'a\n'.repeat(120);

      // As many digits as 121 has, with nothing for a reader.
      expect(measured(0, lines, { showLineNumbers: true }).slice(0, 3)).toEqual(['000', '1', '2']);
      expect(texts()[0].closest('[aria-hidden="true"]')).not.toBeNull();
      expect(measured(8, lines, { showLineNumbers: true }).slice(0, 2)).toEqual(['1', '2']);
    });

    it('draws no mark that stands on columns, and the wash of a whole line', () => {
      const blue = Color.fromRgb(18, 52, 86);
      const word = new CodeRange(new CodePosition(0, 4), new CodePosition(0, 9));
      const decorations = [
        new CodeDecoration(word, 'dots'),
        new CodeDecoration(word, 'squiggle'),
        new CodeDecoration(word, 'line').with({ color: new ColorToken(blue, blue) }),
      ];
      const washes = () =>
        [...container.querySelectorAll<HTMLElement>('div')].filter((box) =>
          rulesOf(box).some((rule) => /background-color: (rgb\(18, 52, 86\)|#123456)/.test(rule)),
        );

      measured(0, 'var first = 1;', { decorations });
      expect(container.querySelectorAll('svg')).toHaveLength(0);
      expect(washes()).toHaveLength(1);
      expect(rulesOf(washes()[0]).join(' ')).toContain('width: 100%');

      measured(8, 'var first = 1;', { decorations });
      expect(container.querySelectorAll('svg')).toHaveLength(2);
    });
  });

  it('numbers a line in one box of the gutter, and keeps the chevron beside the number', () => {
    const block = new CodeBlock('class A\n{\n}', 'csharp', {
      folds: [new CodeFold(0, 2)],
      onFoldPressed: () => {},
    });
    block.mount(container);
    const number = (text: string) => texts().find((span) => span.textContent === text)!;

    const plain = number('2').parentElement!;
    const header = number('1').parentElement!;

    expect([...plain.children]).toHaveLength(1);
    expect(plain.parentElement, 'a number is straight in its box').toBe(
      number('3').parentElement!.parentElement,
    );
    expect(header.parentElement!.parentElement, "a header's number shares its box").toBe(
      plain.parentElement,
    );
    expect(header.parentElement!.querySelector('button,[role=button]')).not.toBeNull();
  });
});
