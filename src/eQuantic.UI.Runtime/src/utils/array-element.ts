/**
 * An element of a one-dimensional `T[]`, as .NET reaches it to write it: a position outside the array is refused with
 * the IndexOutOfRangeException .NET throws, where JavaScript's own subscript grew the array to hold it (#2886). A
 * `List<T>` has its own (`list-version.ts`) and a rectangular array too (`rectangular-array.ts`). A `byte[]` is a
 * `Uint8Array`, so what is asked of the array is its length and its subscript alone.
 */
import { exception, receiver } from './exceptions';

type Elements<T> = { readonly length: number; [index: number]: T };

/**
 * `index` as a place `array` has, for a write that names the element before its value runs: `a[i] += v`, a member of
 * the struct the element holds, and `out a[i]`. A `long` subscript is a BigInt, which answers as the number it is.
 */
export function arrayIndex(array: { readonly length: number }, index: number | bigint): number {
  receiver(array);
  if (index >= 0 && index < array.length) return Number(index);
  throw exception('System.IndexOutOfRangeException', 'Index was outside the bounds of the array.');
}

/** `array[index] = value`, which C# checks once the value ran, and which answers the value. */
export function arraySet<T>(array: Elements<T>, index: number | bigint, value: T): T {
  return (array[arrayIndex(array, index)] = value);
}
