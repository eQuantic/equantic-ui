/**
 * The browser's line to a code server (#2937): each question is a request of its own, which the next key aborts, and its
 * answer is the engine's own types again. What is asked and when is `ServedCode`'s, proved over the server's half in
 * `tests/eQuantic.UI.Server.Tests/CodeServer`.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CancellationToken, CancellationTokenSource } from '../../utils/cancellation';
import { is } from '../../utils/exceptions';
import { CodeCompletionContext } from '../components/CodeCompletionContext';
import { CodeCompletionItem } from '../components/CodeCompletionItem';
import { CodeDocument } from '../components/CodeDocument';
import { CodeHover } from '../components/CodeHover';
import { CodeLanguages } from '../components/CodeLanguages';
import { CodePosition } from '../components/CodePosition';
import { CodeRange } from '../components/CodeRange';
import { CodeSnippet } from '../components/CodeSnippet';
import { WebCodeServer } from './code-server';

type Asked = { url: string; init: RequestInit; question: Record<string, unknown> };

const isCancelled = (error: unknown): boolean => is(error, 'System.OperationCanceledException');

const SERVES = {
  asks: ['completion', 'entry', 'hover'],
  completes: ['.'],
  signs: [],
  signsAgain: [],
};

describe('ICodeServer on the web', () => {
  const asked: Asked[] = [];
  let answer: (
    question: Record<string, unknown>,
    signal: AbortSignal,
  ) => Promise<Response> | Response;

  const reply = (members: Record<string, unknown> = {}): Response =>
    new Response(
      JSON.stringify({
        kind: 'answered',
        holds: 0,
        serves: null,
        list: null,
        entry: null,
        hover: null,
        ...members,
      }),
    );

  beforeEach(() => {
    asked.length = 0;
    answer = (question) => reply(question.introduce === true ? { serves: SERVES } : {});
    vi.stubGlobal('fetch', (url: string, init: RequestInit) => {
      const question = JSON.parse(init.body as string) as Record<string, unknown>;
      asked.push({ url, init, question });
      return Promise.resolve(answer(question, init.signal!));
    });
  });

  afterEach(() => vi.unstubAllGlobals());

  const opened = async (path?: string) => {
    const code = new WebCodeServer().open('pad', path);
    await vi.waitFor(() => expect(code.triggerCharacters).toEqual(['.']));
    return code;
  };

  it('opens with one small question, and knows the characters before any is typed', async () => {
    await opened('Shapes.cs');

    expect(asked).toHaveLength(1);
    expect(asked[0].url).toBe('/api/_equantic/code');
    expect(asked[0].init.method).toBe('POST');
    expect(asked[0].init.headers).toEqual({ 'Content-Type': 'application/json' });
    expect(asked[0].question).toMatchObject({
      served: 'pad',
      path: 'Shapes.cs',
      ask: 'opening',
      introduce: true,
      text: null,
    });
    expect(asked[0].question.editor).toMatch(/^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$/);
  });

  it('asks about the text as what differs, and is answered with the engine’s types', async () => {
    const code = await opened();
    answer = () =>
      reply({
        hover: {
          range: { anchor: { line: 1, column: 0 }, focus: { line: 1, column: 3 } },
          text: 'the second line',
        },
      });

    const first = CodeDocument.fromText('one\ntwo\nthree');
    const hover = await code.hoverAsync(first, new CodePosition(1, 1), CancellationToken.none);
    await code.hoverAsync(
      first.replace(new CodeRange(new CodePosition(1, 3)), '!', { v: null! }),
      new CodePosition(1, 1),
      CancellationToken.none,
    );

    expect(hover).toBeInstanceOf(CodeHover);
    expect(hover!.range.equals(new CodeRange(new CodePosition(1, 0), new CodePosition(1, 3)))).toBe(
      true,
    );
    expect(asked[1].question).toMatchObject({
      ask: 'hover',
      position: { line: 1, column: 1 },
      text: {
        revision: 1,
        since: 0,
        change: { from: 0, removed: 1, lines: ['one', 'two', 'three'] },
        lines: 3,
        length: 13,
      },
    });
    expect(asked[2].question.text).toEqual({
      revision: 2,
      since: 1,
      change: { from: 1, removed: 1, lines: ['two!'] },
      lines: 3,
      length: 14,
    });
  });

  it('makes the list its provider made of the one that crossed', async () => {
    const code = await opened();
    const shape = {
      label: '',
      kind: 'method',
      insertText: null,
      filterText: null,
      sortText: null,
      detail: null,
      documentation: null,
      replacing: null,
      snippet: null,
      writtenOnceResolved: false,
      preselect: false,
      commitCharacters: ['(', ' '],
    };
    answer = (question) =>
      question.ask === 'entry'
        ? reply({
            entry: {
              item: { ...shape, label: 'Load', documentation: 'What it does.' },
              snippet: 'Load($1);$0',
            },
          })
        : reply({
            list: {
              labels: ['Save', 'Load'],
              shape: [0, 0],
              shapes: [{ item: shape, snippet: 'Any($0)' }],
              isIncomplete: true,
            },
          });

    const list = await code.completeAsync(
      CodeDocument.fromText('a.'),
      new CodePosition(0, 2),
      new CodeCompletionContext('character', CodeLanguages.cSharp),
      CancellationToken.none,
    );
    const resolved = await code.resolveAsync(list.items[1], CancellationToken.none);

    expect(list.isIncomplete).toBe(true);
    expect(
      list.items.map((item: CodeCompletionItem) => [item.label, item.kind, item.commitCharacters]),
    ).toEqual([
      ['Save', 'method', ['(', ' ']],
      ['Load', 'method', ['(', ' ']],
    ]);
    expect(list.items[0]).toBeInstanceOf(CodeCompletionItem);
    expect(asked[1].question).toMatchObject({
      ask: 'completion',
      list: 1,
      trigger: 'character',
      language: 'C#',
    });
    expect(asked[2].question).toMatchObject({
      ask: 'entry',
      list: 1,
      entry: 1,
      text: null,
    });
    expect(resolved.documentation).toBe('What it does.');
    // What each writes is a snippet again, whose stops an editor walks: the words of one are all that crosses.
    expect(list.items[0].snippet).toEqual(CodeSnippet.parse('Any($0)'));
    expect(resolved.snippet).toBeInstanceOf(CodeSnippet);
    expect(resolved.snippet).toEqual(CodeSnippet.parse('Load($1);$0'));
  });

  it('aborts the request when the next key cancels the question, and says it as .NET does', async () => {
    const code = await opened();
    answer = (_, signal) =>
      new Promise((_resolve, reject) => {
        signal.addEventListener('abort', () => reject(new DOMException('aborted', 'AbortError')));
      });
    const key = new CancellationTokenSource();

    const hover = code.hoverAsync(CodeDocument.fromText('one'), new CodePosition(0, 0), key.token);
    await vi.waitFor(() => expect(asked).toHaveLength(2));
    key.cancel();

    await expect(hover).rejects.toSatisfy(isCancelled);
    expect((asked[1].init.signal as AbortSignal).aborted).toBe(true);
  });

  it('asks nothing for a question cancelled before it was asked', async () => {
    const code = await opened();
    const key = new CancellationTokenSource();
    key.cancel();

    await expect(
      code.hoverAsync(CodeDocument.fromText('one'), new CodePosition(0, 0), key.token),
    ).rejects.toSatisfy(isCancelled);

    expect(asked).toHaveLength(1);
  });

  it.each([401, 403, 404, 405])('is refused once by a %i, and asks no more', async (status) => {
    answer = () => new Response('', { status });
    const code = new WebCodeServer().open('pad');
    const document = CodeDocument.fromText('one');
    const at = new CodePosition(0, 0);
    await vi.waitFor(() => expect(asked).toHaveLength(1));

    await expect(code.hoverAsync(document, at, CancellationToken.none)).rejects.toThrow(
      /no code named 'pad'/,
    );
    const before = asked.length;
    expect(await code.hoverAsync(document, at, CancellationToken.none)).toBeNull();

    expect(asked).toHaveLength(before);
  });

  it('says a failure of the server’s, and asks again at the next key', async () => {
    const code = await opened();
    answer = () => new Response('', { status: 500 });
    const document = CodeDocument.fromText('one');

    await expect(
      code.hoverAsync(document, new CodePosition(0, 0), CancellationToken.none),
    ).rejects.toThrow(/HTTP 500/);
    answer = () =>
      reply({
        hover: {
          range: { anchor: { line: 0, column: 0 }, focus: { line: 0, column: 3 } },
          text: 'it',
        },
      });

    expect(
      (await code.hoverAsync(document, new CodePosition(0, 0), CancellationToken.none))!.text,
    ).toBe('it');
  });
});
