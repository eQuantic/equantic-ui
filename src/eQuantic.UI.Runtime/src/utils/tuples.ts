/**
 * What tells a value tuple and a `KeyValuePair` from the other arrays of the browser, where C# holds one as `object` (#3169).
 * A tuple is an array, as a list and a `T[]` are, and a pair an array that answers `key` and `value`. A list and an array
 * are marked where they go into an `object` (`utils/marks.ts`), so an array with no mark there is a tuple.
 */
import type { Pair } from './dictionary';
import { heldIn, isReference, toldAs } from './marks';

/** A pair of both shapes: it destructures as `[key, value]` and answers `key` and `value`. */
export function pair<K, V>(key: K, value: V): Pair<K, V> {
  return Object.assign([key, value] as [K, V], { key, value });
}

/** Whether a value is a `KeyValuePair`, which alone among the arrays here answers `key` and `value`. */
export function isPair(value: unknown): value is readonly [unknown, unknown] {
  return Array.isArray(value) && 'key' in value && 'value' in value;
}

/** Whether a value held as `object` is a value tuple, of `count` items where one is named. */
export function isTuple(value: unknown, count?: number): value is readonly unknown[] {
  return (
    Array.isArray(value) &&
    (count === undefined || value.length === count) &&
    !isReference(value) &&
    !isPair(value)
  );
}

/** Where a tuple or a pair that went into an `object` holds what the boxing put in a box, or in one of its own tuples. */
const boxedItems = new WeakMap<object, readonly number[]>();

/**
 * A tuple or a pair on its way into an `object`, whose items at `at` went into their boxes with it. An item C# held as an `object`
 * already is not one of them: it stays in its box when the tuple comes out.
 */
export function boxedAt<T extends object>(value: T, ...at: number[]): T {
  boxedItems.set(value, at);
  return value;
}

/**
 * A value out of the box it may be in, for a reader that does not know its type (#3169): a cast to a type parameter (`(T)bag[key]`),
 * which JavaScript does not hand the type to, an element of a sequence that says none cast to one, and the receiver of a typed `Equals`.
 * A tuple and a pair that were boxed are made of what each item's box holds, one inside another too; any other value is the one that
 * went in, a list and what it holds included. What was told the text .NET writes for the first is told of the second.
 *
 * So a `T` that is `object` gives a value with no type, as every value of a type parameter is held here (#755).
 */
// eslint-disable-next-line @typescript-eslint/no-explicit-any -- the caller says what it is
export function unboxAny(value: unknown): any {
  const at = typeof value === 'object' && value !== null ? boxedItems.get(value) : undefined;
  if (at === undefined) return heldIn(value);
  const items = [...(value as readonly unknown[])];
  for (const index of at) items[index] = unboxAny(items[index]);
  return toldAs(value, isPair(value) ? pair(items[0], items[1]) : items);
}

/**
 * A value held as an `object` on its way into a `dynamic` (#3169), which is held with no type here: what reads one compares, hands on and
 * tests the value itself, so a char is out of its box, alone and in a tuple or a pair, as one given to a `dynamic` at once is. A member and
 * a float stay in theirs, which writes the text .NET writes for them.
 */
// eslint-disable-next-line @typescript-eslint/no-explicit-any -- a dynamic is read as anything
export function asDynamic(value: unknown): any {
  return Array.isArray(value) ||
    (value as { type?: unknown } | null | undefined)?.type === 'System.Char'
    ? unboxAny(value)
    : value;
}
