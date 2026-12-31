/**
 * An `IList` read and written by its index, which says nothing of what the list holds: C# hands each element over as an `object`,
 * so one that a list of chars holds as it is comes in the box C# puts it in (`boxingItems`, #3169).
 */
import { item, setItem } from './collections';
import { itemBoxOf } from './marks';
import { unboxAny } from './tuples';

/** An element of the list, in its box where the list holds it in none. */
// eslint-disable-next-line @typescript-eslint/no-explicit-any -- an object of C#'s
export function itemOfAny(list: ArrayLike<unknown>, index: number): any {
  const held = item(list, index);
  return itemBoxOf(list)?.(held) ?? held;
}

/** The write beside {@link itemOfAny}: the value goes in as the list holds it, out of its box in a list of chars. */
export function setItemOfAny<T>(list: { [index: number]: unknown }, index: number, value: T): T {
  setItem(list, index, itemBoxOf(list) === undefined ? value : unboxAny(value));
  return value;
}
