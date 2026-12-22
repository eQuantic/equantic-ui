/**
 * .NET's rectangular array, `T[,]` and every higher rank (#2651): its elements in ONE array, the last
 * dimension's index moving fastest, and the length of each dimension beside them, as .NET lays it out in
 * memory. It was an array of arrays, whose length is its rows' and whose walk hands a row, so `grid.Length`
 * answered 2 for a 2 by 3 grid and a `foreach` added two arrays; and the sized form built the rows as nulls,
 * so the first write to one threw.
 *
 * The compiler writes `$eq.collections.rectangular([2, 3], () => 0)` for `new int[2, 3]` and
 * `$eq.collections.rectangularOf([2, 2], [1, 2, 3, 4])` for the form with values, and reads and writes an
 * element through `item` and `setItem`, the names an indexer's twin answers to.
 */
import { exception } from './exceptions';

/** The longest a dimension may be in .NET (`Array.MaxLength`), and the most elements the whole array may hold. */
const MAX_LENGTH = 0x7fffffc7;
const MAX_ELEMENTS = 0xffffffff;

/** An index as C# takes one: an int as a number, a long and a native integer as a BigInt. */
type Index = number | bigint;

export class RectangularArray<T> implements Iterable<T> {
  constructor(
    /** How long each dimension is, the first one first. */
    readonly lengths: readonly number[],
    /** Every element, in the order .NET enumerates them. */
    readonly items: T[],
  ) {}

  /** `Length`: the elements of every dimension. */
  get length(): number {
    return this.items.length;
  }

  get rank(): number {
    return this.lengths.length;
  }

  /** Where in `items` an element is, refused where an index leaves its own dimension, as .NET refuses it. */
  at(...index: Index[]): number {
    let offset = 0;
    for (let dimension = 0; dimension < this.lengths.length; dimension++) {
      const length = this.lengths[dimension];
      const position = Number(index[dimension]);
      if (!(position >= 0 && position < length))
        throw exception(
          'System.IndexOutOfRangeException',
          'Index was outside the bounds of the array.',
        );
      offset = offset * length + position;
    }
    return offset;
  }

  item(...index: Index[]): T {
    return this.items[this.at(...index)];
  }

  /** Writes the element and answers the value written, as C#'s assignment does. */
  setItem(...indexAndValue: [...index: Index[], value: T]): T {
    const value = indexAndValue.pop() as T;
    return (this.items[this.at(...(indexAndValue as Index[]))] = value);
  }

  getLength(dimension: number): number {
    if (!(dimension >= 0 && dimension < this.lengths.length))
      throw exception(
        'System.IndexOutOfRangeException',
        'Array does not have that many dimensions.',
      );
    return this.lengths[dimension];
  }

  /** 0 for every dimension: C# writes no array that starts elsewhere. */
  getLowerBound(dimension: number): number {
    this.getLength(dimension);
    return 0;
  }

  getUpperBound(dimension: number): number {
    return this.getLength(dimension) - 1;
  }

  /** `Array.Clear`: every element its type's default again, each one its own. */
  clear(zero: () => T): void {
    for (let i = 0; i < this.items.length; i++) this.items[i] = zero();
  }

  /** The elements row after row, each read when the walk reaches it, as .NET's enumerator reads it. */
  [Symbol.iterator](): IterableIterator<T> {
    return this.items[Symbol.iterator]();
  }

  /** By reference, as .NET compares two arrays, where `equals` would compare the members of an object. */
  equals(other: unknown): boolean {
    return this === other;
  }

  /**
   * The JSON a rectangular array crosses as, its lengths beside its elements, which `EqJson` reads and
   * writes: System.Text.Json has no form for one, and rows of arrays lose the columns of an array with no row.
   */
  toJSON(): { lengths: readonly number[]; items: T[] } {
    return { lengths: this.lengths, items: this.items };
  }
}

/**
 * `new T[a, b]`: every element its type's default, which `zero` builds for each, so no two share a struct. The
 * sizes are refused in the order .NET reads them: a negative one, then a count of elements past its limit,
 * whatever a later size is, and last a dimension longer than an array may be.
 */
export function rectangular<T>(sizes: readonly Index[], zero: () => T): RectangularArray<T> {
  const lengths = sizes.map(Number);
  let count = 1;
  for (const length of lengths) {
    if (length < 0)
      throw exception('System.OverflowException', 'Arithmetic operation resulted in an overflow.');
    if ((count *= length) > MAX_ELEMENTS) throw tooLarge();
  }
  if (lengths.some((length) => length > MAX_LENGTH)) throw tooLarge();
  const items = new Array<T>(count);
  for (let i = 0; i < count; i++) items[i] = zero();
  return new RectangularArray(lengths, items);
}

const tooLarge = () =>
  exception('System.OutOfMemoryException', 'Array dimensions exceeded supported range.');

/** `new T[,] { { … }, { … } }`: the values in the order they are written, row after row. */
export function rectangularOf<T>(lengths: readonly number[], items: T[]): RectangularArray<T> {
  return new RectangularArray(lengths, items);
}
