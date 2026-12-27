import { describe, expect, it } from 'vitest';
import { hydrate as $eq$hydrate } from './hydrate';
import { equals } from './equals';
import { typesOf } from './exceptions';
import { arrayClear } from './list';
import { RectangularArray, rectangular, rectangularOf } from './rectangular-array';
import { longRestorer } from './hydrate-scalars';

/** The .NET type and message of what a call throws. */
function thrown(act: () => unknown): string {
  try {
    act();
  } catch (error) {
    return `${typesOf(error)?.[0]}: ${(error as Error).message}`;
  }
  return 'nothing';
}

describe('a rectangular array', () => {
  it('holds the default of every element, each one its own', () => {
    const grid = rectangular([2, 3], () => ({ x: 0 }));
    grid.item(1, 2).x = 5;

    expect(grid.length).toBe(6);
    expect(grid.rank).toBe(2);
    expect([...grid].map((dot) => dot.x)).toEqual([0, 0, 0, 0, 0, 5]);
  });

  it('is read and written by one index for each dimension, the last one moving fastest', () => {
    const cube = rectangularOf([2, 1, 3], [1, 2, 3, 4, 5, 6]);

    expect(cube.item(1, 0, 2)).toBe(6);
    expect(cube.item(1n, 0, 0)).toBe(4);
    expect(cube.setItem(0, 0, 1, 9)).toBe(9);
    expect([...cube]).toEqual([1, 9, 3, 4, 5, 6]);
  });

  it('refuses an index that leaves its own dimension, inside the elements or not', () => {
    const grid = rectangularOf([2, 2], [1, 2, 3, 4]);
    const outside = 'System.IndexOutOfRangeException: Index was outside the bounds of the array.';

    // [0, 2] is the third of the four elements, and no element of the first row.
    for (const [row, column] of [
      [0, 2],
      [2, 0],
      [-1, 0],
      [0, -1],
    ]) {
      expect(thrown(() => grid.item(row, column))).toBe(outside);
      expect(thrown(() => grid.setItem(row, column, 9))).toBe(outside);
    }
    expect([...grid]).toEqual([1, 2, 3, 4]);
  });

  it('answers each dimension, and refuses one it does not have', () => {
    const grid = rectangular([0, 3], () => 0);

    expect([grid.getLength(0), grid.getLength(1)]).toEqual([0, 3]);
    expect([grid.getLowerBound(1), grid.getUpperBound(0), grid.getUpperBound(1)]).toEqual([
      0, -1, 2,
    ]);
    for (const ask of [
      () => grid.getLength(2),
      () => grid.getUpperBound(-1),
      () => grid.getLowerBound(2),
    ])
      expect(thrown(ask)).toBe(
        'System.IndexOutOfRangeException: Array does not have that many dimensions.',
      );
  });

  // Each measured on .NET 10.
  it.each([
    [[-1, 3], 'System.OverflowException: Arithmetic operation resulted in an overflow.'],
    [[0, -1], 'System.OverflowException: Arithmetic operation resulted in an overflow.'],
    [[2147483647, -1], 'System.OverflowException: Arithmetic operation resulted in an overflow.'],
    [[100000, 100000], 'System.OutOfMemoryException: Array dimensions exceeded supported range.'],
    [
      [100000, 100000, -1],
      'System.OutOfMemoryException: Array dimensions exceeded supported range.',
    ],
    [
      [100000, 100000, 0],
      'System.OutOfMemoryException: Array dimensions exceeded supported range.',
    ],
    [[2147483647, 0], 'System.OutOfMemoryException: Array dimensions exceeded supported range.'],
    [[0, 100000, 100000], 'nothing'],
    [[50000, 50000, 0], 'nothing'],
    [[2147483591, 0], 'nothing'],
  ])('refuses the sizes %j as .NET does', (sizes, refusal) => {
    expect(thrown(() => rectangular(sizes, () => 0))).toBe(refusal);
  });

  it('is cleared to its type’s default, its length kept', () => {
    const grid = rectangularOf([1, 2], [3, 4]);
    arrayClear(grid, () => 0);

    expect([...grid]).toEqual([0, 0]);
    expect(grid.length).toBe(2);
  });

  it('compares by reference, as an array does', () => {
    const grid = rectangularOf([1, 1], [1]);

    expect(equals(grid, grid)).toBe(true);
    expect(equals(grid, rectangularOf([1, 1], [1]))).toBe(false);
  });

  it('crosses as its lengths and its elements, and is rebuilt from them', () => {
    const wire = JSON.parse(JSON.stringify(rectangularOf([2, 1], [1, 2])));
    expect(wire).toEqual({ lengths: [2, 1], items: [1, 2] });

    const grid = $eq$hydrate(wire, { rectangular: null }) as RectangularArray<number>;
    expect(grid).toBeInstanceOf(RectangularArray);
    expect(grid.item(1, 0)).toBe(2);
    expect($eq$hydrate(grid, { rectangular: null })).toBe(grid);
  });

  it('hydrates each element by its own spec', () => {
    const grid = $eq$hydrate(
      { lengths: [1, 2], items: ['9007199254740993', '2'] },
      { rectangular: longRestorer },
    ) as RectangularArray<bigint>;

    expect(grid.item(0, 0)).toBe(9007199254740993n);
  });
});
