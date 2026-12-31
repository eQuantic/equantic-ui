import { describe, expect, it } from 'vitest';
import { awaited } from './awaiter';

describe('awaited', () => {
  it('answers a complete awaiter\'s result where it stands', () => {
    expect(awaited({ isCompleted: true, onCompleted: () => { throw new Error('asked'); }, getResult: () => 5 })).toBe(5);
  });

  it('ends when the awaiter calls back, and reads the result only then', async () => {
    let then = (): void => {};
    let result = 0;
    const ends = awaited({ isCompleted: false, onCompleted: (rest: () => void) => { then = rest; }, getResult: () => result });
    result = 7;
    then();
    expect(await ends).toBe(7);
  });

  it('throws what GetResult throws, now or after the call back', async () => {
    const getResult = (): never => { throw new Error('no'); };
    expect(() => awaited({ isCompleted: true, getResult })).toThrow('no');
    await expect(awaited({ isCompleted: false, onCompleted: (rest: () => void) => rest(), getResult })).rejects.toThrow('no');
  });

  it('asks for the members by the names the awaiter holds them under', async () => {
    expect(await awaited({ done: false, unsafeOnCompleted: (rest: () => void) => rest(), getResult$1: () => 3 },
      'done', 'unsafeOnCompleted', 'getResult$1')).toBe(3);
  });
});
