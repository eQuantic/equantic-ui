/**
 * `List<T>`'s and `Array`'s members that a JavaScript array method only resembles, as .NET answers
 * them, with the checks .NET makes in the order it makes them (#488):
 *
 *  - `Sort`, by .NET's introspective sort and the comparer the compiler names (`utils/sort.ts`):
 *    `sort()` compares the elements' text, and is stable where .NET's is not;
 *  - `BinarySearch`, which answers the complement of the insertion point for a value it does not
 *    find, where a `findIndex` answered -1;
 *  - `IndexOf`, `LastIndexOf` and their ranges, by the element type's equality ({@link KeyEquality}):
 *    `indexOf` never finds a NaN, a record, a tuple or a decimal equal to the one sought (#425);
 *  - `Find` and `FindLast`, which answer the element type's default for no match, and `FindIndex`'s
 *    and `FindLastIndex`'s ranges, which `findIndex` took for its predicate;
 *  - `AddRange` and `InsertRange`, one element at a time, where a spread passed an engine's cap on a
 *    call's arguments, and `InsertRange`'s index checked (#1060);
 *  - `Insert`, `RemoveAt`, `RemoveRange` and `GetRange`, their positions checked, where a `splice` or
 *    a `slice` clamped them to the array or counted a negative one from its end (#1160);
 *  - `RemoveAll`, which answers how many it removed, asking the predicate once per element in order;
 *  - `CopyTo`, which writes into the array it is handed, where `[...list]` made a copy nothing read.
 *
 * An array stands for a `List<T>` and for a `T[]` alike. Where the two check differently, each has
 * its own function, named for it.
 */
import { exception, receiver } from './exceptions';
import { int32Text, refusedInt32, throwIfNegativeCount, throwIfNull } from './guards';
import { sameBy, type KeyEquality } from './key-equality';
import { changed } from './list-version';
import { RectangularArray } from './rectangular-array';
import { refuseAResize } from './view';
import { binarySearchIn, introSort, type SortOrder } from './sort';
import { collectionCount } from './slots';
import { comparerOf, type Ordering } from './ordering';
import { compare as compareStrings, equals as equalStrings, type StringComparison } from './string-statics';

// ---- .NET's words ------------------------------------------------------------------------------

function argumentNull(parameter: string): Error {
  return exception('System.ArgumentNullException', `Value cannot be null. (Parameter '${parameter}')`);
}

function outOfRange(parameter: string, message: string): Error {
  return exception('System.ArgumentOutOfRangeException', `${message} (Parameter '${parameter}')`);
}

const NON_NEGATIVE = 'Non-negative number required.';
const INVALID_OFF_LEN =
  'Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.';
const INDEX_LESS_OR_EQUAL =
  'Index was out of range. Must be non-negative and less than or equal to the size of the collection.';
const INDEX_LESS = 'Index was out of range. Must be non-negative and less than the size of the collection.';
const COUNT = 'Count must be positive and count must refer to a location within the string/array/collection.';
const BIGGER_THAN_COLLECTION = 'Larger than collection size.';

/** `ArgumentOutOfRangeException.ThrowIfLessThan(value, 0)`. */
function requireAtLeastZero(parameter: string, value: number): void {
  if (value < 0) {
    throw refusedInt32(parameter, value, `${parameter} ('${int32Text(value)}') must be greater than or equal to '0'.`);
  }
}

// ---- a list's construction ----------------------------------------------------------------------

/**
 * `new List<T>(collection)`: the array of what the collection enumerates, a string's chars as its
 * UTF-16 code units, and a null collection refused by its name, as .NET refuses it (#726). A spread
 * read a null through null, a TypeError, and a string by its code points. A collection typed `any`
 * in a type-checked module is copied as `any[]`, as its spread was, which `T`'s default keeps.
 */
export function listCopy<T = any>(collection: Iterable<T> | string | null): T[] {
  if (collection == null) throw argumentNull('collection');
  if (typeof collection === 'string') return collection.split('') as unknown as T[];
  // Its count is asked before it is copied, as .NET asks one (#3064).
  void collectionCount(collection);
  return Array.from(collection);
}

// ---- a list's capacity --------------------------------------------------------------------------

/**
 * `new List<T>(capacity)`: an array sizes nothing ahead, but .NET's constructor refuses a negative
 * capacity, and the compiler hands it here before the list's elements are evaluated, as C# evaluates
 * the constructor's argument first. The capacity was dropped unread, so a call that made it never ran
 * and a negative one built a list.
 */
export function listCapacity(capacity: number): void {
  if (capacity < 0) throw outOfRange('capacity', NON_NEGATIVE);
}

// ---- the comparers a sort or a search is handed --------------------------------------------------

const orders = new Map<string, SortOrder<unknown>>();

/**
 * The default comparer of a type, `Comparer<T>.Default`, by the ordering the compiler names for it
 * (`ValueOrdering`), with the helper .NET picks: `'comparable'` for an `IComparable<T>`, `'real'` for
 * a double or a float, `'comparer'` for any other (an enum, a `Nullable<T>`). A null ordering is a type
 * .NET's default comparer cannot order, which throws once it is asked to compare two elements.
 */
export function order<T>(ordering: Ordering | null, kind: SortOrder<T>['kind'] = 'comparer'): SortOrder<T> {
  if (typeof ordering === 'object' && ordering !== null) return { compare: comparerOf(ordering), kind, name: '' };
  const key = `${ordering}|${kind}`;
  let found = orders.get(key);
  if (found === undefined) {
    found = { compare: ordering === null ? null : comparerOf(ordering), kind, name: '' };
    orders.set(key, found);
  }
  return found as SortOrder<T>;
}

/** `StringComparer.Ordinal` and its siblings, handed to a sort or a search: `string.Compare` by that
 *  comparison, an ordinal one answering the difference .NET's does. */
export function stringOrder(comparison: StringComparison): SortOrder<string> {
  const key = `string|${comparison}`;
  let found = orders.get(key) as SortOrder<string> | undefined;
  if (found === undefined) {
    found = {
      compare: (a: string, b: string) => compareStrings(a, b, comparison),
      kind: 'comparer',
      name: '',
    };
    orders.set(key, found as SortOrder<unknown>);
  }
  return found;
}

/**
 * An `IComparer<T>` value handed to a sort or a search: its own `compare`, named in .NET's message
 * about an inconsistent comparer, or, for a null one, the type's default comparer, as .NET takes it.
 */
export function comparerOrder<T>(
  comparer: { compare(a: T, b: T): number } | null | undefined,
  fallback: SortOrder<T>,
  name: string,
): SortOrder<T> {
  if (comparer == null) return fallback;
  return { compare: (a, b) => comparer.compare(a, b), kind: 'comparer', name };
}

// ---- the comparers a search is handed ------------------------------------------------------------

/** An `IEqualityComparer<T>`, by the name its twin holds `Equals(T, T)` under (`TwinMethodName`): `equals` is a value's own. */
interface EqualityComparer<T> {
  equals$both(a: T, b: T): boolean;
}

/** `StringComparer.OrdinalIgnoreCase` and its siblings, handed to a search: `string.Equals` by that comparison. */
export function stringEquality(comparison: StringComparison): EqualityComparer<string | null> {
  return { equals$both: (a, b) => equalStrings(a, b, comparison) };
}

/** `EqualityComparer<T>.Create(equals, getHashCode)`: the hash is for what keeps its elements, which a search does not. */
export function createdEquality<T>(
  equals: ((a: T, b: T) => boolean) | null,
  _getHashCode?: ((item: T) => number) | null,
): EqualityComparer<T> {
  if (equals == null) throw argumentNull('equals');
  return { equals$both: equals };
}

/**
 * What LINQ's `Contains` asks of each element when it is handed a comparer: whether the comparer finds it equal to `value`,
 * the element handed first, as .NET hands it. A null comparer is the element type's default.
 */
export function equalTo<T>(
  value: T,
  comparer: EqualityComparer<T> | null | undefined,
  otherwise: KeyEquality = false,
): (item: T) => boolean {
  if (comparer != null) return (item) => comparer.equals$both(item, value);
  const same = sameBy(otherwise);
  return (item) => same(item, value);
}

// ---- Sort ----------------------------------------------------------------------------------------

/** `List<T>.Sort()`, `Sort(IComparer<T>)` and `Sort(int index, int count, IComparer<T>)`. */
export function listSort<T>(list: T[], how: SortOrder<T>, index?: number, count?: number): void {
  if (index === undefined || count === undefined) {
    introSort(list, 0, list.length, how);
    changed(list);
    return;
  }
  if (index < 0) throw outOfRange('index', NON_NEGATIVE);
  if (count < 0) throw outOfRange('count', NON_NEGATIVE);
  if (list.length - index < count) throw exception('System.ArgumentException', INVALID_OFF_LEN);
  introSort(list, index, count, how);
  changed(list);
}

/** `List<T>.Sort(Comparison<T>)`. */
export function listSortBy<T>(list: T[], comparison: ((a: T, b: T) => number) | null, name: string): void {
  if (comparison == null) throw argumentNull('comparison');
  introSort(list, 0, list.length, { compare: comparison, kind: 'comparer', name });
  changed(list);
}

/** `Array.Sort(array)`, `Sort(array, IComparer<T>)` and `Sort(array, int index, int length, IComparer<T>)`. */
export function arraySort<T>(array: T[] | null, how: SortOrder<T>, index?: number, length?: number): void {
  if (array == null) throw argumentNull('array');
  if (index === undefined || length === undefined) {
    introSort(array, 0, array.length, how);
    return;
  }
  if (index < 0) throw outOfRange('index', NON_NEGATIVE);
  if (length < 0) throw outOfRange('length', NON_NEGATIVE);
  if (array.length - index < length) throw exception('System.ArgumentException', INVALID_OFF_LEN);
  introSort(array, index, length, how);
}

/** `Array.Sort(array, Comparison<T>)`. */
export function arraySortBy<T>(array: T[] | null, comparison: ((a: T, b: T) => number) | null, name: string): void {
  if (array == null) throw argumentNull('array');
  if (comparison == null) throw argumentNull('comparison');
  introSort(array, 0, array.length, { compare: comparison, kind: 'comparer', name });
}

// ---- Reverse -------------------------------------------------------------------------------------

/**
 * `List<T>.Reverse()` and `Reverse(int index, int count)`: the list, or the range of it, reversed IN PLACE,
 * as .NET reverses it. A list's own `Reverse` was LINQ's, a reversed copy thrown away, so the list stayed as
 * it was, and the range was not read at all (#1076).
 */
export function listReverse<T>(list: T[], index?: number, count?: number): void {
  if (index === undefined || count === undefined) {
    list.reverse();
    changed(list);
    return;
  }
  if (index < 0) throw outOfRange('index', NON_NEGATIVE);
  if (count < 0) throw outOfRange('count', NON_NEGATIVE);
  if (list.length - index < count) throw exception('System.ArgumentException', INVALID_OFF_LEN);
  reverseRange(list, index, count);
  changed(list);
}

/** `Array.Reverse(array)` and `Reverse(array, int index, int length)`, in place, a null array refused. */
export function arrayReverse<T>(array: T[] | null, index?: number, length?: number): void {
  if (array == null) throw argumentNull('array');
  if (index === undefined || length === undefined) {
    array.reverse();
    return;
  }
  if (index < 0) throw outOfRange('index', NON_NEGATIVE);
  if (length < 0) throw outOfRange('length', NON_NEGATIVE);
  if (array.length - index < length) throw exception('System.ArgumentException', INVALID_OFF_LEN);
  reverseRange(array, index, length);
}

function reverseRange<T>(items: T[], index: number, count: number): void {
  for (let i = index, j = index + count - 1; i < j; i++, j--) {
    const item = items[i];
    items[i] = items[j];
    items[j] = item;
  }
}

// ---- Clear and Resize ----------------------------------------------------------------------------

/**
 * `Array.Clear(array)` and `Clear(array, int index, int length)`: each element its type's default again, which
 * `zero` answers for each, so no two share a struct, and the array as long as it was. A range outside the array
 * is refused with nothing cleared. It was a `splice(0)`, which emptied the array whatever the range (#2666). A
 * rectangular array is cleared by its elements, whatever its dimensions (#2651).
 */
export function arrayClear(
  array: unknown[] | RectangularArray<unknown> | null,
  zero: () => unknown,
  index?: number,
  length?: number
): void {
  if (array == null) throw argumentNull('array');
  const items = array instanceof RectangularArray ? array.items : array;
  const from = index ?? 0;
  const count = length ?? items.length;
  if (from < 0 || count < 0 || from + count > items.length)
    throw exception(
      'System.IndexOutOfRangeException',
      'Index was outside the bounds of the array.'
    );
  for (let i = from; i < from + count; i++) items[i] = zero();
}

/**
 * `Array.Resize(ref array, int newSize)`: the array of that size the variable holds from then on, with what
 * fits of the one it held and `zero` for the rest. The one it held stays as it was, for every other name of it,
 * as .NET leaves it, and is answered itself where it has that size already. It was the length of the one it
 * held that changed, with holes for the rest (#2693). The size comes first, so the array is read once the
 * size was.
 */
export function arrayResize<T>(size: number, array: T[] | null, zero: () => unknown): T[] {
  if (size < 0) throw outOfRange('newSize', NON_NEGATIVE);
  if (array?.length === size) return array;
  // An array of its own: the bytes a platform hands are no longer than they are.
  const resized = Array.from(array ?? []).slice(0, size);
  while (resized.length < size) resized.push(zero() as T);
  return resized;
}

// ---- BinarySearch --------------------------------------------------------------------------------

/** `List<T>.BinarySearch(item)`, `(item, IComparer<T>)` and `(index, count, item, IComparer<T>)`. */
export function binarySearch<T>(list: readonly T[], item: T, how: SortOrder<T>, index?: number, count?: number): number {
  if (index === undefined || count === undefined) return binarySearchIn(list, 0, list.length, item, how);
  if (index < 0) throw outOfRange('index', NON_NEGATIVE);
  if (count < 0) throw outOfRange('count', NON_NEGATIVE);
  if (list.length - index < count) throw exception('System.ArgumentException', INVALID_OFF_LEN);
  return binarySearchIn(list, index, count, item, how);
}

// ---- IndexOf and LastIndexOf ---------------------------------------------------------------------

function indexIn<T>(items: readonly T[], value: T, start: number, count: number, equality: KeyEquality): number {
  const same = sameBy(equality);
  for (let at = start; at < start + count; at++) if (same(items[at], value)) return at;
  return -1;
}

function lastIndexIn<T>(items: readonly T[], value: T, start: number, count: number, equality: KeyEquality): number {
  const same = sameBy(equality);
  for (let at = start; at > start - count; at--) if (same(items[at], value)) return at;
  return -1;
}

/** `Array.IndexOf(array, value, startIndex, count)`'s checks. */
function arrayIndexOfChecks(length: number, startIndex: number, count: number): void {
  if (startIndex < 0 || startIndex > length) throw outOfRange('startIndex', INDEX_LESS_OR_EQUAL);
  if (count < 0 || count > length - startIndex) throw outOfRange('count', COUNT);
}

/** `List<T>.IndexOf(item)`, `(item, index)` and `(item, index, count)`, by the element type's equality. */
export function indexOf<T>(list: readonly T[], item: T, equality: KeyEquality = false, index?: number, count?: number): number {
  if (index === undefined) return indexIn(list, item, 0, list.length, equality);
  if (index > list.length) throw outOfRange('index', INDEX_LESS_OR_EQUAL);
  if (count === undefined) {
    arrayIndexOfChecks(list.length, index, list.length - index);
    return indexIn(list, item, index, list.length - index, equality);
  }
  if (count < 0 || index > list.length - count) throw outOfRange('count', COUNT);
  arrayIndexOfChecks(list.length, index, count);
  return indexIn(list, item, index, count, equality);
}

/** `List<T>.LastIndexOf(item)`, `(item, index)` and `(item, index, count)`, by the element type's equality. */
export function lastIndexOf<T>(list: readonly T[], item: T, equality: KeyEquality = false, index?: number, count?: number): number {
  const size = list.length;
  if (index === undefined) return size === 0 ? -1 : lastIndexIn(list, item, size - 1, size, equality);
  if (count === undefined) {
    if (index >= size) throw outOfRange('index', INDEX_LESS);
    count = index + 1;
  }
  if (size !== 0 && index < 0) throw outOfRange('index', NON_NEGATIVE);
  if (size !== 0 && count < 0) throw outOfRange('count', NON_NEGATIVE);
  if (size === 0) return -1;
  if (index >= size) throw outOfRange('index', BIGGER_THAN_COLLECTION);
  if (count > index + 1) throw outOfRange('count', BIGGER_THAN_COLLECTION);
  return lastIndexIn(list, item, index, count, equality);
}

/** `Array.IndexOf(array, value)`, `(array, value, startIndex)` and `(array, value, startIndex, count)`. */
export function arrayIndexOf<T>(
  array: readonly T[] | null,
  value: T,
  equality: KeyEquality = false,
  startIndex?: number,
  count?: number,
): number {
  const items = requireArray(array);
  const start = startIndex ?? 0;
  const length = count ?? items.length - start;
  arrayIndexOfChecks(items.length, start, length);
  return indexIn(items, value, start, length, equality);
}

/** `Array.LastIndexOf(array, value)`, `(array, value, startIndex)` and `(array, value, startIndex, count)`. */
export function arrayLastIndexOf<T>(
  array: readonly T[] | null,
  value: T,
  equality: KeyEquality = false,
  startIndex?: number,
  count?: number,
): number {
  const items = requireArray(array);
  const start = startIndex ?? items.length - 1;
  const length = count ?? (startIndex === undefined ? items.length : items.length === 0 ? 0 : start + 1);
  if (items.length === 0) {
    if (start !== -1 && start !== 0) throw outOfRange('startIndex', INDEX_LESS);
    if (length !== 0) throw outOfRange('count', COUNT);
    return -1;
  }
  if (start < 0 || start >= items.length) throw outOfRange('startIndex', INDEX_LESS);
  if (length < 0 || start - length + 1 < 0) throw outOfRange('count', COUNT);
  return lastIndexIn(items, value, start, length, equality);
}

// ---- Find, FindLast, FindIndex, FindLastIndex ----------------------------------------------------
//
// A list's own members read the list, so a null one is the TypeError of reading it, which is .NET's
// NullReferenceException; `Array`'s statics refuse a null array by name first ({@link requireArray}).

/** `Array`'s statics refuse a null array before anything else, by its parameter's name. */
function requireArray<T>(array: readonly T[] | null): readonly T[] {
  if (array == null) throw argumentNull('array');
  return array;
}

/** `List<T>.Find(match)`: the first match, or the element type's default. */
export function find<T>(items: readonly T[], match: ((item: T) => boolean) | null, fallback: T): T {
  if (match == null) throw argumentNull('match');
  for (let at = 0; at < items.length; at++) if (match(items[at])) return items[at];
  return fallback;
}

/** `List<T>.FindLast(match)`: the last match, or the element type's default. */
export function findLast<T>(items: readonly T[], match: ((item: T) => boolean) | null, fallback: T): T {
  if (match == null) throw argumentNull('match');
  for (let at = items.length - 1; at >= 0; at--) if (match(items[at])) return items[at];
  return fallback;
}

/** `List<T>.FindIndex(match)`, `(startIndex, match)` and `(startIndex, count, match)`. */
export function findIndex<T>(
  items: readonly T[],
  match: ((item: T) => boolean) | null,
  startIndex = 0,
  count?: number,
): number {
  const length = count ?? items.length - startIndex;
  if (startIndex < 0 || startIndex > items.length) throw outOfRange('startIndex', INDEX_LESS_OR_EQUAL);
  if (length < 0 || startIndex > items.length - length) throw outOfRange('count', COUNT);
  if (match == null) throw argumentNull('match');
  for (let at = startIndex; at < startIndex + length; at++) if (match(items[at])) return at;
  return -1;
}

/** `List<T>.FindLastIndex(match)`, `(startIndex, match)` and `(startIndex, count, match)`. */
export function findLastIndex<T>(
  items: readonly T[],
  match: ((item: T) => boolean) | null,
  startIndex?: number,
  count?: number,
): number {
  const start = startIndex ?? items.length - 1;
  const length = count ?? (startIndex === undefined ? items.length : start + 1);
  if (match == null) throw argumentNull('match');
  if (items.length === 0) {
    if (start !== -1) throw outOfRange('startIndex', INDEX_LESS);
  } else if (start < 0 || start >= items.length) {
    throw outOfRange('startIndex', INDEX_LESS);
  }
  if (length < 0 || start - length + 1 < 0) throw outOfRange('count', COUNT);
  for (let at = start; at > start - length; at--) if (match(items[at])) return at;
  return -1;
}

/** `Array.Find(array, match)`. */
export function arrayFind<T>(array: readonly T[] | null, match: ((item: T) => boolean) | null, fallback: T): T {
  return find(requireArray(array), match, fallback);
}

/** `Array.FindLast(array, match)`. */
export function arrayFindLast<T>(array: readonly T[] | null, match: ((item: T) => boolean) | null, fallback: T): T {
  return findLast(requireArray(array), match, fallback);
}

/** `Array.FindIndex(array, match)`, `(array, startIndex, match)` and `(array, startIndex, count, match)`. */
export function arrayFindIndex<T>(
  array: readonly T[] | null,
  match: ((item: T) => boolean) | null,
  startIndex = 0,
  count?: number,
): number {
  return findIndex(requireArray(array), match, startIndex, count);
}

/** `Array.FindLastIndex(array, match)`, `(array, startIndex, match)` and `(array, startIndex, count, match)`. */
export function arrayFindLastIndex<T>(
  array: readonly T[] | null,
  match: ((item: T) => boolean) | null,
  startIndex?: number,
  count?: number,
): number {
  return findLastIndex(requireArray(array), match, startIndex, count);
}

// ---- AddRange, InsertRange -----------------------------------------------------------------------

/** What a range adds: an array as it is, and anything else as {@link listCopy} copies it, a null refused. */
function rangeOf<T>(collection: Iterable<T> | string | null): readonly T[] {
  return Array.isArray(collection) ? collection : listCopy(collection);
}

/**
 * `List<T>.AddRange(collection)`: the collection's elements appended in its order, one `push` each. It
 * was `push(...items)`, which hands every element to the call as an argument, and an engine caps a
 * call's arguments (V8 near 125,000, JavaScriptCore near 640,000), so a large range threw a RangeError
 * where .NET adds any number (#1060). The spread also read a string by its code points and a null as a
 * TypeError. The length is read once, so a list added to itself adds what it held, as .NET's does. A
 * null list is refused first, as the call through null is, even for an empty range.
 */
export function addRange<T>(list: T[], collection: Iterable<T> | string | null): void {
  receiver(list);
  const items = rangeOf(collection);
  for (let i = 0, count = items.length; i < count; i++) list.push(items[i]);
  if (items.length > 0) changed(list);
}

/**
 * `List<T>.InsertRange(index, collection)`: the collection's elements in its order from `index`, checked
 * as .NET checks them: the list, a null collection, the index, and only then the collection read, so a
 * refused index enumerates nothing and asks a sorted set's view no count. It was `splice(index, 0, ...items)`, which
 * passed the cap `push` did (#1060), and an index past the end appended where .NET refuses it, a
 * negative one inserting before the last. The elements from `index` on are taken off and put back after
 * the range, so a list inserted into itself inserts what it held.
 */
export function insertRange<T>(list: T[], index: number, collection: Iterable<T> | string | null): void {
  receiver(list);
  if (collection == null) throw argumentNull('collection');
  if (index < 0 || index > list.length) throw outOfRange('index', INDEX_LESS_OR_EQUAL);
  const range = rangeOf(collection);
  // An empty range moves nothing: the tail is taken off and put back only for a range that inserts.
  if (range.length === 0) return;
  const items = range === list ? list.slice() : range;
  const tail = list.splice(index);
  for (let i = 0, count = items.length; i < count; i++) list.push(items[i]);
  for (let i = 0, count = tail.length; i < count; i++) list.push(tail[i]);
  changed(list);
}

// ---- Insert, RemoveAt, RemoveRange, GetRange ----------------------------------------------------

const INSERT_INDEX = 'Index must be within the bounds of the List.';

/**
 * `List<T>.Insert(index, item)` and `IList<T>.Insert`, the index checked as .NET checks it: from 0 to
 * the count, the count itself appending. It was `splice(index, 0, item)`, which appended for an index
 * past the end and inserted before the last for a negative one, where .NET refuses both (#1160). A
 * list's face over a twin calls the twin's own `insert`.
 */
export function insert<T>(list: T[] | { insert(index: number, item: T): void }, index: number, item: T): void {
  receiver(list);
  refuseAResize(list);
  if (!Array.isArray(list)) {
    list.insert(index, item);
    return;
  }
  if (index < 0 || index > list.length) throw outOfRange('index', INSERT_INDEX);
  list.splice(index, 0, item);
  changed(list);
}

/**
 * `List<T>.RemoveAt(index)` and `IList<T>.RemoveAt`, the index checked as .NET checks it: it was
 * `splice(index, 1)`, which removed nothing for an index past the end and the last element for -1
 * (#1160). A list's face over a twin calls the twin's own `removeAt`.
 */
export function removeAt<T>(list: T[] | { removeAt(index: number): void }, index: number): void {
  receiver(list);
  refuseAResize(list);
  if (!Array.isArray(list)) {
    list.removeAt(index);
    return;
  }
  if (index < 0 || index >= list.length) throw outOfRange('index', INDEX_LESS);
  list.splice(index, 1);
  changed(list);
}

/** The range `List<T>.RemoveRange` and `GetRange` take, checked as .NET checks it, in its order. */
function requireRange(list: readonly unknown[], index: number, count: number): void {
  if (index < 0) throw outOfRange('index', NON_NEGATIVE);
  if (count < 0) throw outOfRange('count', NON_NEGATIVE);
  if (list.length - index < count) throw exception('System.ArgumentException', INVALID_OFF_LEN);
}

/**
 * `List<T>.RemoveRange(index, count)`: it was `splice(index, count)`, which removed what the list
 * held of a range past its end and counted a negative index from the end, where .NET refuses both
 * (#1160).
 */
export function removeRange<T>(list: T[], index: number, count: number): void {
  receiver(list);
  requireRange(list, index, count);
  if (count > 0) {
    list.splice(index, count);
    changed(list);
  }
}

/**
 * `List<T>.GetRange(index, count)`: a new list of the range, checked as {@link removeRange} checks it.
 * It was `slice(index, index + count)`, which answered what the list held of a range past its end,
 * and read the index twice.
 */
export function getRange<T>(list: readonly T[], index: number, count: number): T[] {
  receiver(list);
  requireRange(list, index, count);
  return list.slice(index, index + count);
}

/** The text of `count` chars of `buffer` from `index`, as `TextWriter.Write(char[], int, int)` writes them, a range that leaves the
 * buffer refused in its words. */
export function charsWritten(buffer: readonly string[] | null, index: number, count: number): string {
  throwIfNull(buffer, 'buffer');
  throwIfNegativeCount(index, 'index');
  throwIfNegativeCount(count, 'count');
  return getRange(buffer!, index, count).join('');
}

// ---- RemoveAll, CopyTo ---------------------------------------------------------------------------

/**
 * `List<T>.RemoveAll(match)`: .NET's single pass, the predicate asked once per element in order, the
 * kept elements moved down over the removed ones; answers how many were removed.
 */
export function removeAll<T>(list: T[], match: ((item: T) => boolean) | null): number {
  if (match == null) throw argumentNull('match');
  const size = list.length;
  let free = 0;
  while (free < size && !match(list[free])) free++;
  if (free >= size) return 0;
  let current = free + 1;
  while (current < size) {
    while (current < size && match(list[current])) current++;
    if (current < size) list[free++] = list[current++];
  }
  list.length = free;
  changed(list);
  return size - free;
}

/**
 * `List<T>.CopyTo(array)` and `CopyTo(array, arrayIndex)`: the list's elements written into `array` from
 * `arrayIndex`, checked as `Array.Copy` checks them. A receiver typed `ICollection<T>` may be another
 * collection when the call runs: a set copies itself, as the interface call reaches the set's own
 * `CopyTo`, and any other collection is copied in its order (#429). Read as an array, a set threw.
 */
export function copyTo<T>(list: readonly T[] | Iterable<T>, array: T[] | null, arrayIndex = 0): void {
  if (Array.isArray(list)) {
    copyRange(list, 0, array, arrayIndex, list.length);
    return;
  }
  const own = (list as { copyTo?: unknown }).copyTo;
  if (typeof own === 'function') {
    (own as (array: T[] | null, arrayIndex: number) => void).call(list, array, arrayIndex);
    return;
  }
  const items = [...list];
  copyRange(items, 0, array, arrayIndex, items.length);
}

/** `List<T>.CopyTo(index, array, arrayIndex, count)`. */
export function copyRangeTo<T>(list: readonly T[], index: number, array: T[] | null, arrayIndex: number, count: number): void {
  if (list.length - index < count) throw exception('System.ArgumentException', INVALID_OFF_LEN);
  copyRange(list, index, array, arrayIndex, count);
}

/** `Array.Copy(source, sourceIndex, destination, destinationIndex, length)`, checked in .NET's order. */
function copyRange<T>(source: readonly T[], sourceIndex: number, destination: T[] | null, destinationIndex: number, length: number): void {
  if (destination == null) throw argumentNull('destinationArray');
  throwIfNegativeCount(length, 'length');
  requireAtLeastZero('sourceIndex', sourceIndex);
  if (sourceIndex + length > source.length) {
    throw exception(
      'System.ArgumentException',
      "Source array was not long enough. Check the source index, length, and the array's lower bounds. (Parameter 'sourceArray')",
    );
  }
  requireAtLeastZero('destinationIndex', destinationIndex);
  if (destinationIndex + length > destination.length) {
    throw exception(
      'System.ArgumentException',
      "Destination array was not long enough. Check the destination index, length, and the array's lower bounds. (Parameter 'destinationArray')",
    );
  }
  // Read before written, as Array.Copy copies an overlapping range.
  const copied = source.slice(sourceIndex, sourceIndex + length);
  for (let at = 0; at < length; at++) destination[destinationIndex + at] = copied[at];
}
