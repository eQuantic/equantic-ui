/**
 * The sequences an `await foreach` walks (#2889, #3373). A JavaScript async generator is not one: C#'s runs again for each loop,
 * hands on a task it is asked to yield where a generator waits for it, and stands in a function whose `this` and `base` are the
 * method's, which an arrow keeps and a generator does not.
 */

import { exception } from './exceptions';

type Body<T> = (give: (item: T) => Promise<void>, ...written: any[]) => Promise<void>;

const OVER = { value: undefined, done: true } as const;

/** Thrown into a body where it yields, when its loop leaves: C# lets no `catch` hold a `yield`, so it runs the `finally`s and nothing else. */
const LEFT = {};

/**
 * What an async iterator answers: a sequence that runs its body from the start for each loop, up to each item as the loop asks for it.
 *
 * @param body the iterator's body, handed what gives an item to the loop and waits until the next is asked for
 * @param written the parameters the body writes, as the call was handed them: each loop starts from those
 */
export function produced<T = any>(body: Body<T>, written?: () => any[]): AsyncIterable<T> {
  return { [Symbol.asyncIterator]: () => run((give) => body(give, ...(written?.() ?? []))) };
}

function run<T>(
  body: (give: (item: T) => Promise<void>) => Promise<void>,
): AsyncIterableIterator<T> {
  // Where the body stands: at a yield, or null once it ended. Undefined before the first item is asked for.
  let at: { go(): void; leave(error: unknown): void } | null | undefined;
  let answer: (result: IteratorResult<T>) => void;
  let fail: (error: unknown) => void;
  const end = (error: unknown): void => {
    at = null;
    if (error === LEFT) answer(OVER);
    else fail(error);
  };
  const begin = (): void => {
    body(
      (item) =>
        new Promise((go, leave) => {
          at = { go, leave };
          answer({ value: item, done: false });
        }),
    ).then(() => end(LEFT), end);
  };
  const until = (turn: () => void): Promise<IteratorResult<T>> =>
    new Promise((given, thrown) => {
      [answer, fail] = [given, thrown];
      turn();
    });
  return {
    [Symbol.asyncIterator]() {
      return this;
    },
    next: () => (at === null ? Promise.resolve(OVER) : until(at ? at.go : begin)),
    return() {
      const from = at;
      if (from) return until(() => from.leave(LEFT));
      at = null;
      return Promise.resolve(OVER);
    },
  };
}

/**
 * The walk of an `await foreach` over the enumerator the `GetAsyncEnumerator` C# binds answers: by its `MoveNextAsync` and `Current`, and
 * disposed when the walk ends, however it ends. One an async iterator fills is walked as it is. What it answers is a sequence and its
 * iterator at once, since a loop reads the first and the twin of a class that implements `IAsyncEnumerable<T>` hands back the second.
 *
 * @param moveNextAsync the name the enumerator's twin holds the method under, as `current` and `disposeAsync` name the other two members
 */
export function iterateAsync<T = any>(
  enumerator: any,
  moveNextAsync = 'moveNextAsync',
  current = 'current',
  disposeAsync = 'disposeAsync',
): AsyncIterableIterator<T> {
  if (enumerator == null) {
    throw exception(
      'System.NullReferenceException',
      'Object reference not set to an instance of an object.',
    );
  }
  if (!(moveNextAsync in enumerator)) return enumerator[Symbol.asyncIterator]();
  const end = async (): Promise<IteratorReturnResult<undefined>> => {
    await enumerator[disposeAsync]?.();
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
