/**
 * The sequences an `await foreach` walks (#2889, #3373). A JavaScript async generator is not one: C#'s runs again for each loop,
 * hands on a task it is asked to yield where a generator waits for it, and stands in a function whose `this` and `base` are the
 * method's, which an arrow keeps and a generator does not.
 */

import { receiver } from './exceptions';

/** Hands an item to the loop, and answers whether the loop left when it is the body's turn again. */
type Give<T> = (item: T) => Promise<boolean>;

type Body<T> = (give: Give<T>, ...written: any[]) => Promise<void>;

const OVER = { value: undefined, done: true } as const;

/**
 * What an async iterator answers: a sequence that runs its body from the start for each loop, up to each item as the loop asks for it.
 *
 * @param body the iterator's body, handed what gives an item to the loop and waits until the next is asked for. It returns where that
 * answers that the loop left, which runs its `finally`s and closes its own loops: JavaScript hands on what closing a loop throws where
 * the loop is left by a `return`, and drops it where it is left by a throw
 * @param written the parameters the body writes, as the call was handed them: each loop starts from those
 */
export function produced<T = any>(body: Body<T>, written?: () => any[]): AsyncIterable<T> {
  return { [Symbol.asyncIterator]: () => run((give) => body(give, ...(written?.() ?? []))) };
}

function run<T>(body: (give: Give<T>) => Promise<void>): AsyncIterableIterator<T> {
  // What gives the body its turn back at the yield it stands at, or null once it ended. Undefined before the first item is asked for.
  let at: ((left: boolean) => void) | null | undefined;
  let answer: (result: IteratorResult<T>) => void;
  let fail: (error: unknown) => void;
  const begin = (): void => {
    body(
      (item) =>
        new Promise((go) => {
          at = go;
          answer({ value: item, done: false });
        }),
    ).then(
      () => {
        at = null;
        answer(OVER);
      },
      (error) => {
        at = null;
        fail(error);
      },
    );
  };
  const turn = (left: boolean): Promise<IteratorResult<T>> =>
    at === null
      ? Promise.resolve(OVER)
      : new Promise((given, thrown) => {
          [answer, fail] = [given, thrown];
          if (at) at(left);
          else begin();
        });
  return {
    [Symbol.asyncIterator]() {
      return this;
    },
    next: () => turn(false),
    return() {
      // One no item was asked of never begins.
      at ??= null;
      return turn(true);
    },
  };
}

/**
 * The walk of an `await foreach` over the enumerator the `GetAsyncEnumerator` C# binds answers: by its `MoveNextAsync` and `Current`, and
 * disposed when the walk ends, however it ends. One an async iterator fills is walked as it is. What it answers is a sequence and its
 * iterator at once, since a loop reads the first and the twin of a class that implements `IAsyncEnumerable<T>` hands back the second.
 *
 * @param moveNextAsync the name the enumerator's twin holds the method under, as `current` and `disposeAsync` name the other two members
 * @param disposeAsync null where C# disposes nothing: it asks the type the method declares, and never what the enumerator is
 */
export function iterateAsync<T = any>(
  enumerator: any,
  moveNextAsync = 'moveNextAsync',
  current = 'current',
  disposeAsync: string | null = 'disposeAsync',
): AsyncIterableIterator<T> {
  receiver(enumerator);
  if (!(moveNextAsync in enumerator)) return enumerator[Symbol.asyncIterator]();
  const end = async (): Promise<IteratorReturnResult<undefined>> => {
    if (disposeAsync) await enumerator[disposeAsync]();
    return OVER;
  };
  const walk: AsyncIterableIterator<T> = {
    [Symbol.asyncIterator]: () => walk,
    async next() {
      try {
        if (await enumerator[moveNextAsync]()) return { value: enumerator[current], done: false };
      } catch (error) {
        await end();
        throw error;
      }
      return end();
    },
    return: end,
  };
  return walk;
}
