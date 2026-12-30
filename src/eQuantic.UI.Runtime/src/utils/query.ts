/**
 * LINQ's deferred operators, run as .NET runs them (#685): an operator checks its arguments when it is
 * called and reads nothing, and its sequence reads the source one element at a time, each element only
 * after the callback before it returned, so a callback that changes its source changes what is read
 * next, and a list changed under the walk ends it with .NET's InvalidOperationException. Every operator
 * was an array method over a copy of the source, read whole before the first callback ran.
 *
 * A {@link Query} is what a deferred operator answers. It is iterable, so a `foreach`, a spread, another
 * operator and every helper that takes a sequence walk it, and it writes itself to JSON as the array of
 * its elements, as System.Text.Json writes an `IEnumerable<T>`.
 *
 * Each operator walks two ways, by the same steps: pulled, by a generator, for a `foreach` and every
 * consumer that takes an iterator, and pushed ({@link Query.each}), each element handed down the chain to
 * a consumer that reads to the end or to an answer: `ToList`, `Count`, `Any`, `First` and the others. A
 * generator per stage cost a chain five to nine times what the array methods cost (measured); a push
 * costs a call per element and stage.
 */
import { contains as held } from './collections';
import { exception } from './exceptions';
import { sameBy, type KeyEquality } from './key-equality';
import { isAList, listEach, listWalk } from './list-version';
import { bareCollectionCount, collectionCount, isCollection, isCollectionOf } from './slots';
import { comparisonOf, introSort, type SortOrder } from './sort';
import { isFixedSize } from './view';

/** .NET's refusal of a null argument, by the parameter's name. */
function nullArgument(parameter: string): Error {
  return exception('System.ArgumentNullException', `Value cannot be null. (Parameter '${parameter}')`);
}

/** One step of a pushed walk: an element handed to its consumer, which answers whether the walk goes on. */
export type Sink<T> = (item: T) => boolean;

/** A sequence a deferred operator answers: walked each time it is enumerated, as .NET's iterators are. */
export class Query<T> implements Iterable<T> {
  /**
   * @param open the walk, started anew each time the query is enumerated.
   * @param each the same walk pushed: each element handed to the sink until it answers false.
   * @param count how many elements it holds where that is known without walking it, as .NET's
   * iterators answer `GetCount(onlyIfCheap: true)`: a projection of a list counts the list and calls
   * no selector.
   */
  constructor(
    private readonly open: () => Iterator<T>,
    readonly each: (sink: Sink<T>) => void,
    readonly count?: () => number | undefined,
    /** The element at an index where it is read without walking, as .NET's iterators over a list answer
     *  `TryGetElementAt`, `TryGetFirst` and `TryGetLast`: a projection of a list runs its selector on that
     *  element alone. Undefined where the query has no such access. */
    readonly at?: (index: number) => { value: T } | undefined,
    /** The last element where it is read without walking to it, as an ordering reads its own (`TryGetLast`):
     *  undefined for an empty one. Undefined where the query has no such access. */
    readonly end?: () => { value: T } | undefined,
    /** `Count()` where it is what its sources count rather than a walk, as `Concat`, `Append` and `Prepend` answer it. */
    private readonly total?: () => number,
  ) {}

  [Symbol.iterator](): Iterator<T> {
    return this.open();
  }

  /** Its elements in a new array, the query walked once, pushed. */
  toArray(): T[] {
    const items: T[] = [];
    this.each((item) => {
      items.push(item);
      return true;
    });
    return items;
  }

  /** `Count()`: how many elements it hands over, every callback run, as .NET runs a projection's to count it. */
  size(): number {
    if (this.total !== undefined) return this.total();
    let elements = 0;
    this.each(() => {
      elements++;
      return true;
    });
    return elements;
  }

  /** The array of its elements, as System.Text.Json writes an `IEnumerable<T>`. */
  toJSON(): T[] {
    return this.toArray();
  }
}

/**
 * A source as C# enumerates it: a list through its version ({@link listWalk}), an array and every other
 * collection by its own iterator, a string by its chars, the UTF-16 code units, and a null refused by
 * the parameter's name. Read when the walk starts, never before.
 */
export function walk<T>(source: Iterable<T> | string | null | undefined, parameter = 'source'): Iterable<T> {
  if (source == null) throw nullArgument(parameter);
  if (typeof source === 'string') return source.split('') as unknown as T[];
  if (isAList(source)) return listWalk(source as T[]);
  if (Array.isArray(source)) return source;
  if (typeof (source as { [Symbol.iterator]?: unknown })[Symbol.iterator] !== 'function') {
    throw new TypeError(`A sequence was expected: ${Object.prototype.toString.call(source)}`);
  }
  return source;
}

/**
 * {@link walk} pushed: each element of a source handed to `sink` until it answers false, in the same order
 * and with the same checks, a query by its own push and a list through its version.
 */
export function eachOf<T>(source: Iterable<T> | string | null | undefined, sink: Sink<T>, parameter = 'source'): void {
  if (source instanceof Query) {
    source.each(sink);
    return;
  }
  if (source == null) throw nullArgument(parameter);
  if (isAList(source)) {
    listEach(source as T[], sink);
    return;
  }
  if (typeof source === 'string' || (Array.isArray(source) && isFixedSize(source))) {
    const items = source as ArrayLike<T>;
    for (let index = 0; index < items.length; index++) if (!sink(items[index])) return;
    return;
  }
  for (const item of walk(source, parameter)) if (!sink(item)) return;
}

/** A source copied as .NET's `ToArray` copies one, an `ICollection<T>` asked its `Count` first: what an ordering sorts. */
function copyOf<T>(source: Iterable<T> | string): T[] {
  void collectionCount(source);
  return arrayOf(source);
}

/** The elements of a source in a new array, pushed. */
function arrayOf<T>(source: Iterable<T> | string, parameter = 'source'): T[] {
  if (source instanceof Query) return source.toArray();
  const items: T[] = [];
  eachOf(
    source,
    (item) => {
      items.push(item);
      return true;
    },
    parameter,
  );
  return items;
}

/**
 * How many elements a source holds where that is known without walking it, as .NET reads it: a list's
 * or an array's length, and a query's own cheap count; undefined for anything that would have to be
 * walked.
 */
export function cheapCount(source: unknown): number | undefined {
  if (Array.isArray(source)) return source.length;
  if (source instanceof Query) return source.count?.();
  return undefined;
}

/**
 * How many elements a source holds where .NET's `TryGetNonEnumeratedCount` knows it: what
 * {@link cheapCount} knows, and the `Count` of an `ICollection<T>` or of an `ICollection`, a class of the app's
 * included (#3064). `Any()` and the count of a `Concat` of two ask it, as .NET's do: a sorted set's view counts
 * itself again when asked, and its `ExceptWith` reads that count.
 */
export function nonEnumeratedCount(source: unknown): number | undefined {
  const cheap = cheapCount(source);
  if (cheap !== undefined) return cheap;
  return collectionCount(source) ?? bareCollectionCount(source) ?? undefined;
}

/** The element at an index of a source read without walking it: a list's, an array's and a query's own. */
function randomAccess<T>(source: unknown): ((index: number) => { value: T } | undefined) | undefined {
  if (Array.isArray(source)) {
    return (index) => (index >= 0 && index < source.length ? { value: source[index] as T } : undefined);
  }
  if (source instanceof Query) return source.at as ((index: number) => { value: T } | undefined) | undefined;
  return undefined;
}

/** A source checked now, walked later: what every deferred operator holds. */
function checked<T>(source: Iterable<T> | string | null | undefined, parameter = 'source'): Iterable<T> | string {
  if (source == null) throw nullArgument(parameter);
  return source;
}

/** A callback checked now, as .NET checks its arguments when the operator is called. */
function required<F>(callback: F | null | undefined, parameter: string): F {
  if (callback == null) throw nullArgument(parameter);
  return callback;
}

/** `Where(predicate)`, the index overload included. */
export function where<T>(source: Iterable<T> | string, predicate: (item: T, index: number) => boolean): Query<T> {
  const from = checked(source);
  const test = required(predicate, 'predicate');
  return new Query(
    function* () {
      let index = 0;
      for (const item of walk(from)) if (test(item, index++)) yield item;
    },
    (sink) => {
      let index = 0;
      eachOf(from, (item) => !test(item, index++) || sink(item));
    },
  );
}

/**
 * `Select(selector)`, and with `indexed` the index overload, which .NET runs as a plain iterator: it has no
 * count nor element of its own to read without walking, so `Any()`, `Last()` and `ElementAt` over it run every
 * selector before the one that answers, where a projection of a list reads its count and one element alone.
 */
export function select<T, R>(
  source: Iterable<T> | string,
  selector: (item: T, index: number) => R,
  indexed = false,
): Query<R> {
  const from = checked(source);
  const project = required(selector, 'selector');
  const read = indexed ? undefined : randomAccess<T>(from);
  return new Query(
    function* () {
      let index = 0;
      for (const item of walk(from)) yield project(item, index++);
    },
    (sink) => {
      let index = 0;
      eachOf(from, (item) => sink(project(item, index++)));
    },
    indexed ? undefined : () => cheapCount(from),
    read === undefined
      ? undefined
      : (index) => {
          const found = read(index);
          return found === undefined ? undefined : { value: project(found.value, index) };
        },
    indexed || !(from instanceof Query) || from.end === undefined
      ? undefined
      : () => {
          const found = (from as Query<T>).end!();
          return found === undefined ? undefined : { value: project(found.value, 0) };
        },
  );
}

/** `SelectMany(collectionSelector)` and `SelectMany(collectionSelector, resultSelector)`. */
export function selectMany<T, C, R = C>(
  source: Iterable<T> | string,
  collectionSelector: (item: T, index: number) => Iterable<C> | string,
  resultSelector?: (item: T, inner: C) => R,
): Query<R> {
  const from = checked(source);
  // .NET names the one-selector overload's parameter `selector`, and the two-selector one's
  // `collectionSelector`.
  const many = required(collectionSelector, resultSelector === undefined ? 'selector' : 'collectionSelector');
  if (resultSelector === null) throw nullArgument('resultSelector');
  return new Query(
    function* () {
      let index = 0;
      for (const item of walk(from)) {
        for (const inner of walk(many(item, index++), 'collection')) {
          yield resultSelector === undefined ? (inner as unknown as R) : resultSelector(item, inner);
        }
      }
    },
    (sink) => {
      let index = 0;
      eachOf(from, (item) => {
        let going = true;
        eachOf(
          many(item, index++),
          (inner) => (going = sink(resultSelector === undefined ? (inner as unknown as R) : resultSelector(item, inner))),
          'collection',
        );
        return going;
      });
    },
  );
}

/** What `Concat` answers. It holds its sources in order, so that a `Concat` over it is one sequence of them all, as .NET's is, and
 *  not one of two whose first is this one: .NET counts three of them otherwise than it counts two ({@link countOfAll}). */
class Concatenated<T> extends Query<T> {
  constructor(readonly sources: readonly (Iterable<T> | string)[]) {
    super(
      function* () {
        for (const source of sources) yield* walk(source);
      },
      (sink) => {
        let going = true;
        for (const source of sources) {
          eachOf(source, (item) => (going = sink(item)));
          if (!going) return;
        }
      },
      () => countOfAll(sources, true),
      undefined,
      undefined,
      () => countOfAll(sources, false)!,
    );
  }
}

/** `Concat(second)`. */
export function concat<T>(first: Iterable<T> | string, second: Iterable<T> | string): Query<T> {
  const a = checked(first, 'first');
  const b = checked(second, 'second');
  return new Concatenated(a instanceof Concatenated ? [...(a as Concatenated<T>).sources, b] : [a, b]);
}

/**
 * How many the sources of a `Concat` hold, and with `cheap` undefined where one would have to be walked to know. .NET asks the first
 * two what they know without a walk, so a projection's elements are counted and not projected, the second only where the first
 * answered. Each one past them it asks its `Count` as an `ICollection<T>` or counts as `Count()` does, which runs a projection, the
 * last one first, and it knows such a count without a walk only where every source is an `ICollection<T>`.
 */
function countOfAll<T>(sources: readonly (Iterable<T> | string)[], cheap: boolean): number | undefined {
  if (cheap && sources.length > 2 && !sources.every(isCollection)) return undefined;
  let total = 0;
  for (let at = sources.length - 1; at > 1; at--) total += collectionCount(sources[at]) ?? count(sources[at]);
  for (const source of sources.slice(0, 2)) {
    const known = nonEnumeratedCount(source);
    if (known === undefined && cheap) return undefined;
    total += known ?? count(source);
  }
  return total;
}

/** How many `Append` and `Prepend` hold where that is known without a walk: their source's own cheap count, or its `Count` as an
 *  `ICollection<T>`. .NET does not ask an `ICollection` with no type argument here, as `Any()` over it does. */
function oneMoreThan(source: unknown): number | undefined {
  const known = cheapCount(source) ?? collectionCount(source);
  return known === null ? undefined : known + 1;
}

/** `Append(element)`. */
export function append<T>(source: Iterable<T> | string, element: T): Query<T> {
  const from = checked(source);
  return new Query(
    function* () {
      yield* walk(from);
      yield element;
    },
    (sink) => {
      let going = true;
      eachOf(from, (item) => (going = sink(item)));
      if (going) sink(element);
    },
    () => oneMoreThan(from),
    undefined,
    undefined,
    () => count(from) + 1,
  );
}

/** `Prepend(element)`. */
export function prepend<T>(source: Iterable<T> | string, element: T): Query<T> {
  const from = checked(source);
  return new Query(
    function* () {
      yield element;
      yield* walk(from);
    },
    (sink) => {
      if (sink(element)) eachOf(from, sink);
    },
    () => oneMoreThan(from),
    undefined,
    undefined,
    () => count(from) + 1,
  );
}

/** `TakeWhile(predicate)`, the index overload included. */
export function takeWhile<T>(source: Iterable<T> | string, predicate: (item: T, index: number) => boolean): Query<T> {
  const from = checked(source);
  const test = required(predicate, 'predicate');
  return new Query(
    function* () {
      let index = 0;
      for (const item of walk(from)) {
        if (!test(item, index++)) return;
        yield item;
      }
    },
    (sink) => {
      let index = 0;
      eachOf(from, (item) => test(item, index++) && sink(item));
    },
  );
}

/** `SkipWhile(predicate)`, the index overload included. */
export function skipWhile<T>(source: Iterable<T> | string, predicate: (item: T, index: number) => boolean): Query<T> {
  const from = checked(source);
  const test = required(predicate, 'predicate');
  return new Query(
    function* () {
      let index = 0;
      let skipping = true;
      for (const item of walk(from)) {
        if (skipping && test(item, index++)) continue;
        skipping = false;
        yield item;
      }
    },
    (sink) => {
      let index = 0;
      let skipping = true;
      eachOf(from, (item) => {
        if (skipping && test(item, index++)) return true;
        skipping = false;
        return sink(item);
      });
    },
  );
}

/** `AsEnumerable()`: the source itself, as .NET answers it. */
export function asEnumerable<T>(source: Iterable<T> | string): Iterable<T> | string {
  return source;
}

/**
 * `Any()` and `Any(predicate)`: the walk stops at the first element that answers, as .NET's does, so a
 * callback upstream runs only as far as that.
 */
export function any<T>(source: Iterable<T> | string, predicate?: (item: T) => boolean): boolean {
  const from = checked(source);
  if (predicate === null) throw nullArgument('predicate');
  // Without a predicate, a count known without walking answers, and no selector upstream runs.
  if (predicate === undefined) {
    const count = nonEnumeratedCount(from);
    if (count !== undefined) return count !== 0;
    const read = randomAccess<T>(from);
    if (read !== undefined) return read(0) !== undefined;
  }
  let found = false;
  eachOf(from, (item) => !(found = predicate === undefined || predicate(item)));
  return found;
}

/**
 * `Contains(value)`: an `ICollection<T>` answers by its own `Contains`, and any other sequence is walked by the elements' equality,
 * which eqc says. `element` is the name of the elements' type, where a sequence of it may be a collection of a type below it
 * ({@link isCollectionOf}), and null in generic code.
 */
export function contains(source: unknown, value: unknown, equality: KeyEquality = false, element?: string | null): boolean {
  if (source == null) throw nullArgument('source');
  if (isCollectionOf(source, element)) return held(source, value, equality);
  const same = sameBy(equality);
  return any(source as Iterable<unknown>, (item) => same(item, value));
}

/** `All(predicate)`: the walk stops at the first element that fails. */
export function all<T>(source: Iterable<T> | string, predicate: (item: T) => boolean): boolean {
  const from = checked(source);
  const test = required(predicate, 'predicate');
  let holds = true;
  eachOf(from, (item) => (holds = test(item)));
  return holds;
}

/**
 * `Count()` over a query: its elements handed over and counted, or, for an ordering, its source's, so no key is
 * read; and anything else held as a bare sequence by the count it knows.
 */
export function count<T>(source: Iterable<T> | string): number {
  const from = checked(source);
  if (from instanceof Query) return from.size();
  const known = nonEnumeratedCount(from);
  if (known !== undefined) return known;
  let elements = 0;
  eachOf(from, () => {
    elements++;
    return true;
  });
  return elements;
}

/** `Skip(count)`: a negative count skips nothing, as .NET's does, where a slice counted it from the end. */
export function skip<T>(source: Iterable<T> | string, count: number): Query<T> {
  const from = checked(source);
  // An ordering of which nothing is skipped is the ordering itself, in .NET too.
  if (from instanceof OrderedQuery || from instanceof OrderedPart) return count > 0 ? (from as Sliced<T>).part(count, Infinity) : (from as Query<T>);
  return new Query(
    function* () {
      let left = count;
      for (const item of walk(from)) {
        if (left > 0) {
          left--;
          continue;
        }
        yield item;
      }
    },
    (sink) => {
      let left = count;
      eachOf(from, (item) => {
        if (left > 0) {
          left--;
          return true;
        }
        return sink(item);
      });
    },
    () => {
      const total = cheapCount(from);
      return total === undefined ? undefined : Math.max(0, total - Math.max(0, count));
    },
  );
}

/** `Take(count)`: the walk stops once it has the count, and a negative count takes nothing. */
export function take<T>(source: Iterable<T> | string, count: number): Query<T> {
  const from = checked(source);
  if (from instanceof OrderedQuery || from instanceof OrderedPart) return (from as Sliced<T>).part(0, Math.max(0, count));
  return new Query(
    function* () {
      if (count <= 0) return;
      let left = count;
      for (const item of walk(from)) {
        yield item;
        if (--left === 0) return;
      }
    },
    (sink) => {
      if (count <= 0) return;
      let left = count;
      eachOf(from, (item) => sink(item) && --left > 0);
    },
    () => {
      const total = cheapCount(from);
      return total === undefined ? undefined : Math.min(total, Math.max(0, count));
    },
  );
}

/**
 * An operator the runtime has no walk of its own for, run when its query is walked rather than when it is
 * called, as .NET runs a deferred operator: `build` reads the source, as an array, once per walk. Its
 * other arguments were evaluated when it was called, as C# evaluates them.
 */
export function defer<S, R>(build: (source: S[]) => Iterable<R>, source: Iterable<S> | string, parameter = 'source'): Query<R> {
  const from = checked(source, parameter);
  return new Query(
    () => build(arrayOf(from, parameter))[Symbol.iterator](),
    (sink) => {
      for (const item of build(arrayOf(from, parameter))) if (!sink(item)) return;
    },
  );
}

/**
 * `First()` and `First(predicate)` over a query: the walk stops at the first element that answers, so a
 * callback upstream runs only as far as that, and an empty walk throws .NET's InvalidOperationException.
 */
export function first<T>(source: Iterable<T> | string, predicate?: (item: T) => boolean): T {
  const from = checked(source);
  if (predicate === null) throw nullArgument('predicate');
  const found = firstOf(from, predicate);
  if (found !== undefined) return found.value;
  throw exception(
    'System.InvalidOperationException',
    predicate === undefined ? 'Sequence contains no elements' : 'Sequence contains no matching element',
  );
}

/** `FirstOrDefault()` and `FirstOrDefault(predicate)` over a query, the element type's default for none. */
export function firstOrDefault<T>(source: Iterable<T> | string, predicate: ((item: T) => boolean) | undefined, fallback: T): T {
  const from = checked(source);
  if (predicate === null) throw nullArgument('predicate');
  const found = firstOf(from, predicate);
  return found === undefined ? fallback : found.value;
}

/** The first element that answers, read alone where the source can and the walk stopped there where it cannot;
 *  undefined for none. */
function firstOf<T>(source: Iterable<T> | string, predicate: ((item: T) => boolean) | undefined): { value: T } | undefined {
  if (predicate === undefined) {
    const read = randomAccess<T>(source);
    if (read !== undefined) return read(0);
    if (cheapCount(source) === 0) return undefined;
  }
  let found: { value: T } | undefined;
  eachOf(source, (item) => {
    if (predicate !== undefined && !predicate(item)) return true;
    found = { value: item };
    return false;
  });
  return found;
}

/**
 * `ElementAt(index)` and `ElementAtOrDefault(index)` over a query: the walk stops at the element, and an
 * index outside the sequence throws .NET's ArgumentOutOfRangeException, or answers the default.
 */
export function elementAt<T>(source: Iterable<T> | string, index: number, fallback?: { value: T }): T {
  const from = checked(source);
  const read = randomAccess<T>(from);
  if (read !== undefined) {
    const found = read(index);
    if (found !== undefined) return found.value;
  } else if (index >= 0) {
    let at = 0;
    let found: { value: T } | undefined;
    eachOf(from, (item) => {
      if (at++ !== index) return true;
      found = { value: item };
      return false;
    });
    if (found !== undefined) return found.value;
  }
  if (fallback !== undefined) return fallback.value;
  // An index outside a walked sequence is .NET's generic out-of-range, which a list's own indexer words otherwise.
  throw exception('System.ArgumentOutOfRangeException', "Specified argument was out of the range of valid values. (Parameter 'index')");
}

/**
 * `Last()` and `Last(predicate)` over a query: a projection of a list reads its last element alone, as
 * .NET's `TryGetLast` does, and anything else is walked whole, the last element that answers kept.
 */
export function last<T>(source: Iterable<T> | string, predicate?: (item: T) => boolean, fallback?: { value: T }): T {
  const from = checked(source);
  if (predicate === null) throw nullArgument('predicate');
  const found = lastOf(from, predicate);
  if (found !== undefined) return found.value;
  if (fallback !== undefined) return fallback.value;
  throw exception(
    'System.InvalidOperationException',
    predicate === undefined ? 'Sequence contains no elements' : 'Sequence contains no matching element',
  );
}

/** The last element that answers, read alone where the source can: a list's, a projection's of one, and an
 *  ordering's, which keeps the greatest it meets; the walk run whole where it cannot. Undefined for none. */
function lastOf<T>(source: Iterable<T> | string, predicate: ((item: T) => boolean) | undefined): { value: T } | undefined {
  if (source instanceof OrderedQuery) return (source as OrderedQuery<T>).greatest(predicate);
  if (predicate === undefined) {
    if (source instanceof Query && source.end !== undefined) return (source as Query<T>).end!();
    const count = cheapCount(source);
    const read = randomAccess<T>(source);
    if (count !== undefined && read !== undefined) return count > 0 ? read(count - 1) : undefined;
  }
  let found: { value: T } | undefined;
  eachOf(source, (item) => {
    if (predicate === undefined || predicate(item)) found = { value: item };
    return true;
  });
  return found;
}

// ---- orderings -----------------------------------------------------------------------------------

/** One key of an ordering: what it reads of an element, how two of them compare, and which way they go. */
interface Level<T> {
  readonly key: (item: T) => unknown;
  readonly compare: (a: unknown, b: unknown) => number;
  readonly descending: boolean;
}

function level<T, K>(key: ((item: T) => K) | null | undefined, order: SortOrder<K>, descending: boolean): Level<T> {
  return {
    key: required(key, 'keySelector'),
    compare: comparisonOf(order) as (a: unknown, b: unknown) => number,
    descending,
  };
}

/**
 * `elements` in the order of `levels`, as .NET's `EnumerableSorter` puts them: every element's first key read,
 * then every element's second, each once, and a map of their places sorted by the keys already read, with the
 * place itself as the last tiebreak, so the order is stable. The keys were read again at every comparison, so a
 * key that draws (`Random.Shared.Next()`, `Guid.NewGuid()`) gave some orders more often than others (#2767).
 * .NET sorts the whole through `Span.Sort`, which words what a comparison throws, and finds a `part` of it by a
 * walk of its own, which lets it through as it is.
 */
function ordered<T>(elements: readonly T[], levels: readonly Level<T>[], part = false): T[] {
  const keys = levels.map((each) => elements.map((item) => each.key(item)));
  const places = elements.map((_, place) => place);
  const compare = (a: number, b: number): number => {
    for (let at = 0; at < levels.length; at++) {
      const order = levels[at].compare(keys[at][a], keys[at][b]);
      if (order !== 0) return levels[at].descending !== order > 0 ? 1 : -1;
    }
    return a - b;
  };
  if (part) places.sort(compare);
  else introSort(places, 0, places.length, { compare, kind: 'comparer', name: 'System.Comparison`1[System.Int32]' });
  return places.map((place) => elements[place]);
}

/**
 * The first element of an ordering, or its `last`, found in one walk of the source as .NET's `CachingComparer`
 * finds it: the best element so far keeps its keys, and another's second key is read only where its first ties.
 */
function edge<T>(
  source: Iterable<T> | string,
  levels: readonly Level<T>[],
  last: boolean,
  predicate?: (item: T) => boolean,
  // Under one key alone .NET hands its comparer the later one first whichever way they go, and reads the answer turned round.
  direct = levels.length === 1 && predicate === undefined,
): { value: T } | undefined {
  let best: { value: T } | undefined;
  let keys: unknown[] = [];
  eachOf(source, (item) => {
    if (predicate !== undefined && !predicate(item)) return true;
    if (best === undefined) {
      best = { value: item };
      keys = levels.map((each) => each.key(item));
      return true;
    }
    for (let at = 0; at < levels.length; at++) {
      const { compare, descending } = levels[at];
      const key = levels[at].key(item);
      const order = !descending ? compare(key, keys[at]) : direct ? -compare(key, keys[at]) : compare(keys[at], key);
      if (order === 0) {
        // The one met later is the last so far, and the next is compared with its key.
        if (last && at === levels.length - 1) keys[at] = key;
        continue;
      }
      if (order > 0 === last) {
        best = { value: item };
        keys[at] = key;
        for (let under = at + 1; under < levels.length; under++) keys[under] = levels[under].key(item);
      }
      return true;
    }
    // Equal by every key: the one met later is after it.
    if (last) best = { value: item };
    return true;
  });
  return best;
}

/**
 * What `OrderBy`, `ThenBy` and `Order` answer, .NET's `IOrderedEnumerable<T>`: the source and the keys it is
 * ordered by, so a `ThenBy` of an ordering held in a local, a field or a parameter refines it, where it sorted
 * the elements again by its own key alone (#2991).
 */
export class OrderedQuery<T> extends Query<T> implements Sliced<T> {
  constructor(
    readonly source: Iterable<T> | string,
    readonly levels: readonly Level<T>[],
  ) {
    super(
      function* () {
        yield* ordered(copyOf(source), levels);
      },
      (sink) => eachOf(ordered(copyOf(source), levels), sink),
      () => nonEnumeratedCount(source),
      (index) => {
        if (index === 0) return edge(source, levels, false);
        const elements = index > 0 ? copyOf(source) : [];
        return index < elements.length && index > 0 ? { value: ordered(elements, levels, true)[index] } : undefined;
      },
      () => edge(source, levels, true),
    );
  }

  /** Its elements in a new array. A single element is in order, and .NET reads no key of it. */
  override toArray(): T[] {
    const elements = copyOf(this.source);
    return elements.length < 2 ? elements : ordered(elements, this.levels);
  }

  /** `Count()`: what its source counts, no key read. */
  override size(): number {
    return count(this.source);
  }

  /** `Last(predicate)`: the greatest of the elements that answer. */
  greatest(predicate?: (item: T) => boolean): { value: T } | undefined {
    return edge(this.source, this.levels, true, predicate);
  }

  part(skipped: number, taken: number): Query<T> {
    return new OrderedPart(this, skipped, taken);
  }
}

/** What `Skip` and `Take` cut a part from: `skipped` elements left out, and `taken` of what follows. */
interface Sliced<T> {
  part(skipped: number, taken: number): Query<T>;
}

/**
 * What `Skip` and `Take` leave of an ordering, .NET's `SkipTakeOrderedIterator`: its elements from one place up to
 * another. It counts its source and reads no key to say how many it has, and one of its elements is the ordering's
 * own, so its first is found in one walk.
 */
class OrderedPart<T> extends Query<T> implements Sliced<T> {
  constructor(
    private readonly whole: OrderedQuery<T>,
    private readonly from: number,
    private readonly taken: number,
  ) {
    const { source, levels } = whole;
    const to = from + taken;
    const elements = (): T[] => {
      if (taken <= 0) return [];
      const all = copyOf(source);
      return all.length <= from ? [] : ordered(all, levels, true).slice(from, to);
    };
    super(
      function* () {
        yield* elements();
      },
      (sink) => eachOf(elements(), sink),
      () => {
        const total = taken <= 0 ? 0 : nonEnumeratedCount(source);
        return total === undefined ? undefined : Math.max(0, Math.min(total, to) - from);
      },
      (index) => (index >= 0 && index < taken ? whole.at!(from + index) : undefined),
      () => {
        const all = taken <= 0 ? [] : copyOf(source);
        if (all.length <= from) return undefined;
        return to < all.length ? { value: ordered(all, levels, true)[to - 1] } : edge(all, levels, true, undefined, false);
      },
    );
  }

  /** `Count()`: what is left of its source's count, no key read. */
  override size(): number {
    return this.taken <= 0 ? 0 : Math.max(0, Math.min(count(this.whole.source), this.from + this.taken) - this.from);
  }

  part(skipped: number, count: number): Query<T> {
    return new OrderedPart(this.whole, this.from + skipped, Math.min(this.taken - skipped, count));
  }
}

/** `OrderBy(keySelector)` and `OrderByDescending`, a comparer handed to them in `order`. */
export function orderBy<T, K>(
  source: Iterable<T> | string,
  key: (item: T) => K,
  order: SortOrder<K>,
  descending = false,
): OrderedQuery<T> {
  return new OrderedQuery(checked(source), [level(key, order, descending)]);
}

/** `ThenBy(keySelector)` and `ThenByDescending`: the ordering under it refined by one more key. */
export function thenBy<T, K>(
  source: Iterable<T> | string,
  key: (item: T) => K,
  order: SortOrder<K>,
  descending = false,
): OrderedQuery<T> {
  const from = checked(source);
  if (!(from instanceof OrderedQuery)) {
    throw exception(
      'System.InvalidOperationException',
      'The ordering came as data: it holds its elements and not the keys they were ordered by. Order it again with OrderBy.',
    );
  }
  return new OrderedQuery((from as OrderedQuery<T>).source, [...(from as OrderedQuery<T>).levels, level(key, order, descending)]);
}

/** `Order()` and `OrderDescending()`: the elements by themselves. */
export function order<T>(source: Iterable<T> | string, how: SortOrder<T>, descending = false): OrderedQuery<T> {
  return orderBy(source, (item: T) => item, how, descending);
}
