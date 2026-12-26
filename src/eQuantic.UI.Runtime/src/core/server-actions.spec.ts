import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CancellationToken, CancellationTokenSource } from '../utils/cancellation';
import { installCulture } from '../utils/culture';
import { ServerActionsClient } from './server-actions';

/**
 * The culture a page was written in travels with its actions (#580), in the query keys ASP.NET's own
 * QueryStringRequestCultureProvider reads ahead of the cookie. The endpoint has no culture segment,
 * so the route that rendered `/pt-BR/...` answered nothing there, and a handler answered a Portuguese
 * page in the language of the cookie or of the browser.
 */
describe('a server action carries the culture of its page', () => {
  const addresses: string[] = [];

  beforeEach(() => {
    addresses.length = 0;
    vi.stubGlobal(
      'fetch',
      vi.fn(async (url: string) => {
        addresses.push(url);
        return new Response(JSON.stringify({ success: true, result: 'done' }), { status: 200 });
      }),
    );
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    installCulture('', '', {});
  });

  it('names the page culture, the format and the language each', async () => {
    installCulture('pt-BR', 'en-GB', {});

    await new ServerActionsClient().invoke('Counter/Increment');

    expect(addresses).toEqual(['/api/_equantic/actions?culture=en-GB&ui-culture=pt-BR']);
  });

  it('follows a switch with no reload', async () => {
    const client = new ServerActionsClient();
    installCulture('pt-BR', 'pt-BR', {});
    await client.invoke('Counter/Increment');
    installCulture('es', 'es', {});
    await client.invoke('Counter/Increment');

    expect(addresses[1]).toBe('/api/_equantic/actions?culture=es&ui-culture=es');
  });

  it('names nothing on a page with no culture installed, which keeps the cookie and the browser', async () => {
    installCulture('', '', {});

    await new ServerActionsClient().invoke('Counter/Increment');

    expect(addresses).toEqual(['/api/_equantic/actions']);
  });

  it('joins a base address that has a query of its own', async () => {
    installCulture('fr', 'fr', {});

    await new ServerActionsClient('/custom/actions?tenant=a').invoke('Counter/Increment');

    expect(addresses).toEqual(['/custom/actions?tenant=a&culture=fr&ui-culture=fr']);
  });
});

/**
 * How long the page waits for an action is the action's to say (#1881): the stub the compiler writes
 * hands `invoke` the `timeoutMs` that `[ServerAction(TimeoutSeconds = …)]` states, and one that states
 * none waits the default 30 seconds. Past it the request is abandoned and the call throws, naming the
 * time it waited.
 */
describe('a server action waits as long as it states', () => {
  let signals: AbortSignal[];

  beforeEach(() => {
    vi.useFakeTimers();
    signals = [];
    // A server that never answers: only the timeout ends the call.
    vi.stubGlobal(
      'fetch',
      vi.fn(
        (_url: string, init: RequestInit) =>
          new Promise<Response>((_resolve, reject) => {
            const signal = init.signal as AbortSignal;
            signals.push(signal);
            signal.addEventListener('abort', () =>
              reject(new DOMException('aborted', 'AbortError')),
            );
          }),
      ),
    );
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.unstubAllGlobals();
  });

  it('gives up at the timeout the action states, and not before', async () => {
    const call = new ServerActionsClient().invoke('Report/Run', [], { timeoutMs: 120_000 });
    const failed = expect(call).rejects.toThrow(
      'Server action timed out after 120000ms: Report/Run',
    );

    await vi.advanceTimersByTimeAsync(30_000);
    expect(signals[0].aborted).toBe(false);
    await vi.advanceTimersByTimeAsync(90_000);
    await failed;
    expect(signals[0].aborted).toBe(true);
  });

  it('gives up at 30 seconds when the action states nothing', async () => {
    const call = new ServerActionsClient().invoke('Report/Load');
    const failed = expect(call).rejects.toThrow(
      'Server action timed out after 30000ms: Report/Load',
    );

    await vi.advanceTimersByTimeAsync(30_000);
    await failed;
  });
});

/**
 * A token the caller handed the action ends its request (#3013): the stub names it in the options, and never among the
 * arguments. The page sees .NET's OperationCanceledException, which carries the token, and a token that outlives the
 * call holds nothing of it.
 */
describe('a server action ends with the token its caller cancels', () => {
  let signals: AbortSignal[];
  let bodies: string[];
  let answer: ((response: Response) => void) | null;

  /** Holds a call to .NET's exception of a cancelled one, with the token that cancelled it. */
  const canceled = (call: Promise<unknown>, token: CancellationToken) =>
    call.then(
      () => expect.fail('the call answered'),
      (error: Error & { cancellationToken?: CancellationToken }) => {
        expect(error.name).toBe('OperationCanceledException');
        expect(error.cancellationToken).toBe(token);
      },
    );

  beforeEach(() => {
    vi.useFakeTimers();
    signals = [];
    bodies = [];
    answer = null;
    vi.stubGlobal(
      'fetch',
      vi.fn(
        (_url: string, init: RequestInit) =>
          new Promise<Response>((resolve, reject) => {
            answer = resolve;
            bodies.push(init.body as string);
            const signal = init.signal as AbortSignal;
            signals.push(signal);
            signal.addEventListener('abort', () => reject(new DOMException('aborted', 'AbortError')));
          }),
      ),
    );
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.unstubAllGlobals();
  });

  const find = (...cancellationTokens: (CancellationToken | null)[]) =>
    new ServerActionsClient().invoke('Search/Find', ['tea'], { cancellationTokens });

  it('aborts the request and throws what an awaited call throws in .NET', async () => {
    const source = new CancellationTokenSource();
    const failed = canceled(find(source.token), source.token);

    expect(JSON.parse(bodies[0])).toEqual({ actionId: 'Search/Find', arguments: ['tea'] });
    expect(signals[0].aborted).toBe(false);
    source.cancel();
    await failed;
    expect(signals[0].aborted).toBe(true);
  });

  it('asks nothing with a token cancelled before the call', async () => {
    const source = new CancellationTokenSource();
    source.cancel();

    await canceled(find(source.token), source.token);
    expect(signals).toHaveLength(0);
  });

  it('is ended by any of the tokens it was handed, a null one aside', async () => {
    const first = new CancellationTokenSource();
    const second = new CancellationTokenSource();
    const failed = canceled(find(first.token, null, second.token), second.token);

    second.cancel();
    await failed;
  });

  it('ends while the answer is still arriving', async () => {
    const source = new CancellationTokenSource();
    const failed = canceled(find(source.token), source.token);
    // The headers came, and the body fails to be read once the request is aborted.
    answer!({
      ok: true,
      json: () => new Promise((_, reject) => signals[0].addEventListener('abort', () => reject(new Error('cut')))),
    } as unknown as Response);
    await vi.advanceTimersByTimeAsync(0);

    source.cancel();
    await failed;
  });

  it('answers as ever when nothing is cancelled, and leaves nothing on the token', async () => {
    const source = new CancellationTokenSource();
    const call = find(source.token, CancellationToken.none);
    answer!(new Response(JSON.stringify({ success: true, result: 'found' })));

    expect(await call).toBe('found');
    source.cancel();
    expect(signals[0].aborted).toBe(false);
  });

  it('still says it timed out when the wait runs out first', async () => {
    const source = new CancellationTokenSource();
    const call = new ServerActionsClient().invoke('Search/Find', ['tea'], {
      timeoutMs: 1_000,
      cancellationTokens: [source.token],
    });
    // Cancelled as the request ends, before the page reads why it did.
    signals[0].addEventListener('abort', () => source.cancel());
    const failed = expect(call).rejects.toThrow('Server action timed out after 1000ms: Search/Find');

    await vi.advanceTimersByTimeAsync(1_000);
    await failed;
  });

  it('still says it was cancelled when the wait runs out before the page reads why', async () => {
    const source = new CancellationTokenSource();
    let fail: ((reason: unknown) => void) | undefined;
    vi.stubGlobal('fetch', vi.fn(() => new Promise<Response>((_resolve, reject) => (fail = reject))));
    const call = new ServerActionsClient().invoke('Search/Find', ['tea'], {
      timeoutMs: 1_000,
      cancellationTokens: [source.token],
    });
    const failed = canceled(call, source.token);

    source.cancel();
    await vi.advanceTimersByTimeAsync(1_000);
    fail!(new DOMException('aborted', 'AbortError'));
    await failed;
  });

  it('throws the failure the server answered, with a token that never cancelled', async () => {
    const call = find(new CancellationTokenSource().token);
    answer!(new Response(JSON.stringify({ success: false, error: 'no' }), { status: 500 }));

    await expect(call).rejects.toThrow('Server action Search/Find failed with HTTP 500');
  });
});

/**
 * A call whose arguments break their DataAnnotations is refused by the server before the action runs, with
 * .NET's validation problem (#1984). The call throws the vocabulary's ServerValidationException, which a C#
 * `catch (ServerValidationException e)` takes by the type it says it is, each path's message a FieldError.
 * Any other failure throws the plain error it always did.
 */
describe('a server action refused by its arguments throws the server validation exception', () => {
  const answer = (status: number, body: unknown, type: string) =>
    vi.stubGlobal(
      'fetch',
      vi.fn(async () => new Response(JSON.stringify(body), { status, headers: { 'content-type': type } })),
    );

  afterEach(() => vi.unstubAllGlobals());

  it('carries every path and message, in the order the server wrote them', async () => {
    const { FieldError } = await import('../shared/components/FieldError');
    const { ServerValidationException } = await import('../shared/components/ServerValidationException');
    const { is } = await import('../utils/exceptions');
    answer(
      400,
      {
        type: 'https://tools.ietf.org/html/rfc9110#section-15.5.1',
        title: 'One or more validation errors occurred.',
        status: 400,
        errors: { Name: ['O campo Name é obrigatório.'], 'Address.PostalCode': ['inválido', 'curto'] },
      },
      'application/problem+json; charset=utf-8',
    );

    const thrown = await new ServerActionsClient().invoke('Clinic/Save', [{}]).catch((error: unknown) => error);

    expect(thrown).toBeInstanceOf(ServerValidationException);
    expect(is(thrown, 'eQuantic.UI.Primitives.ServerValidationException')).toBe(true);
    expect(is(thrown, 'System.Exception')).toBe(true);
    const refusal = thrown as InstanceType<typeof ServerValidationException>;
    expect(refusal.message).toBe('One or more validation errors occurred.');
    expect(refusal.errors).toEqual([
      new FieldError('Name', 'O campo Name é obrigatório.'),
      new FieldError('Address.PostalCode', 'inválido'),
      new FieldError('Address.PostalCode', 'curto'),
    ]);
  });

  it('keeps the body of a problem that is no validation refusal', async () => {
    await import('../shared/runtime-exports');
    answer(400, { title: 'Bad Request', status: 400 }, 'application/problem+json');

    await expect(new ServerActionsClient().invoke('Clinic/Save')).rejects.toThrow(
      'Server action Clinic/Save failed with HTTP 400: {"title":"Bad Request","status":400}',
    );
  });

  it('throws the plain error for a 400 that is no validation problem', async () => {
    await import('../shared/runtime-exports');
    answer(400, { success: false, error: 'Invalid request format.' }, 'application/json; charset=utf-8');

    await expect(new ServerActionsClient().invoke('Clinic/Save')).rejects.toThrow(
      'Server action Clinic/Save failed with HTTP 400: {"success":false,"error":"Invalid request format."}',
    );
  });
});
