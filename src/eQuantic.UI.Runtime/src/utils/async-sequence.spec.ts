import { describe, expect, it } from 'vitest';
import { iterateAsync, produced } from './async-sequence';
import { iterate } from './linq';

const all = async <T>(sequence: AsyncIterable<T>): Promise<T[]> => {
  const items: T[] = [];
  for await (const item of sequence) items.push(item);
  return items;
};

describe('produced', () => {
  it('runs the body up to each item as the loop asks for it', async () => {
    const said: string[] = [];
    const sequence = produced<number>(async (give) => {
      said.push('begins');
      for (let i = 0; i < 2; i++) {
        await give(i);
        said.push(`past ${i}`);
      }
    });
    expect(said).toEqual([]);
    for await (const item of sequence) said.push(`has ${item}`);
    expect(said).toEqual(['begins', 'has 0', 'past 0', 'has 1', 'past 1']);
  });

  it('runs again for each loop, from the parameters the call was handed', async () => {
    const down = (n: number): AsyncIterable<number> =>
      produced<number>(
        async (give, left: number) => {
          while (left > 0) await give(left--);
        },
        () => [n],
      );
    const sequence = down(2);
    expect(await all(sequence)).toEqual([2, 1]);
    expect(await all(sequence)).toEqual([2, 1]);
  });

  it('leaves a body that never ends, and runs its finally before the loop goes on', async () => {
    const said: string[] = [];
    const sequence = produced<number>(async (give) => {
      try {
        for (let i = 0; ; i++) if (await give(i)) return;
      } finally {
        await Promise.resolve();
        said.push('closed');
      }
    });
    for await (const item of sequence) if (item === 3) break;
    said.push('after');
    expect(said).toEqual(['closed', 'after']);
  });

  it('hands on what the body throws, after the items it gave, and what its finally throws', async () => {
    const seen: number[] = [];
    await expect(
      (async () => {
        for await (const item of produced<number>(async (give) => {
          await give(1);
          throw new Error('no');
        }))
          seen.push(item);
      })(),
    ).rejects.toThrow('no');
    expect(seen).toEqual([1]);

    await expect(
      (async () => {
        for await (const _ of produced<number>(async (give) => {
          try {
            if (await give(1)) return;
          } finally {
            await Promise.reject(new Error('closing'));
          }
        }))
          break;
      })(),
    ).rejects.toThrow('closing');
  });

  it('is over once its body threw, and does not begin again', async () => {
    let begun = 0;
    const walk = produced<number>(async () => {
      begun++;
      throw new Error('no');
    })[Symbol.asyncIterator]();
    await expect(walk.next()).rejects.toThrow('no');
    expect(await walk.next()).toEqual({ value: undefined, done: true });
    expect(begun).toBe(1);
  });

  it('hands on what closing a loop of the body throws, when the loop over it leaves', async () => {
    const items = {
      moveNext: () => true,
      current: 1,
      close: () => {
        throw new Error('closing');
      },
    };
    const inner = () =>
      produced<number>(async (give) => {
        for (const item of iterate<number>(items, 'moveNext', 'current', 'close'))
          if (await give(item)) return;
      });
    const outer = produced<number>(async (give) => {
      for await (const item of inner()) if (await give(item)) return;
    });
    for (const sequence of [inner(), outer])
      await expect(
        (async () => {
          for await (const _ of sequence) break;
        })(),
      ).rejects.toThrow('closing');
  });

  it('hands on a promise as an item, without waiting for it', async () => {
    const failed = Promise.reject(new Error('late'));
    failed.catch(() => {});
    let held: unknown;
    for await (const task of produced<Promise<never>>(async (give) => {
      await give(failed);
    }))
      held = task;
    expect(held).toBe(failed);
  });

  it('is over for good once it ended, and never begins once it was left', async () => {
    const steps = produced<number>(async (give) => {
      await give(1);
    })[Symbol.asyncIterator]();
    expect(await steps.next()).toEqual({ value: 1, done: false });
    expect(await steps.next()).toEqual({ value: undefined, done: true });
    expect(await steps.next()).toEqual({ value: undefined, done: true });

    let ran = false;
    const never = produced<number>(async () => {
      ran = true;
    })[Symbol.asyncIterator]();
    await never.return?.();
    expect(await never.next()).toEqual({ value: undefined, done: true });
    expect(ran).toBe(false);
  });
});

describe('iterateAsync', () => {
  const upTo = (most: number, said: string[], thrown = 0) => {
    let current = 0;
    return {
      get current() {
        return current;
      },
      moveNextAsync: async () => {
        if (++current === thrown) throw new Error('no');
        return current <= most;
      },
      disposeAsync: async () => {
        said.push('disposed');
      },
    };
  };

  it('walks an enumerator by MoveNextAsync and Current, and disposes it once however the loop ends', async () => {
    const said: string[] = [];
    expect(await all(iterateAsync(upTo(2, said)))).toEqual([1, 2]);
    expect(said).toEqual(['disposed']);
    for await (const _ of iterateAsync(upTo(2, said))) break;
    expect(said).toEqual(['disposed', 'disposed']);
    await expect(all(iterateAsync(upTo(3, said, 2)))).rejects.toThrow('no');
    expect(said).toEqual(['disposed', 'disposed', 'disposed']);
  });

  it('disposes nothing where it is told so, whatever the enumerator has', async () => {
    const said: string[] = [];
    expect(await all(iterateAsync(upTo(2, said), 'moveNextAsync', 'current', null))).toEqual([
      1, 2,
    ]);
    for await (const _ of iterateAsync(upTo(2, said), 'moveNextAsync', 'current', null)) break;
    expect(said).toEqual([]);
  });

  it('walks one an async iterator fills as it is', async () => {
    expect(
      await all(
        iterateAsync(
          produced<number>(async (give) => {
            await give(7);
          }),
        ),
      ),
    ).toEqual([7]);
  });

  it('answers what a loop over it and a twin that iterates through it both read', async () => {
    const filled = () =>
      iterateAsync(
        produced<number>(async (give) => {
          await give(3);
          await give(4);
        }),
      );
    // The twin of a class that implements IAsyncEnumerable<T> hands back the iterator itself.
    const feed = { [Symbol.asyncIterator]: filled };
    expect(await all(feed)).toEqual([3, 4]);
    expect(await all(filled())).toEqual([3, 4]);
    expect(await all({ [Symbol.asyncIterator]: () => iterateAsync(upTo(2, [])) })).toEqual([1, 2]);
  });

  it('walks one by the names it is told its twin holds the members under', async () => {
    const said: string[] = [];
    let n = 0;
    const cursor = {
      ...upTo(9, said),
      moveNextAsync$1: async () => ++n < 3,
      get current$1() {
        return n * 10;
      },
      disposeAsync$1: async () => {
        said.push('own');
      },
    };
    expect(
      await all(iterateAsync(cursor, 'moveNextAsync$1', 'current$1', 'disposeAsync$1')),
    ).toEqual([10, 20]);
    expect(said).toEqual(['own']);
  });

  it('refuses a null one as MoveNextAsync on it does', () => {
    expect(() => iterateAsync(null as never)).toThrow(
      'Object reference not set to an instance of an object.',
    );
  });
});
