import { exception } from './exceptions';
import { printed, type Printed } from './plain-text';
import { identityHash } from './hash';
import { sameBy, type KeyEquality } from './key-equality';
import { ADD, RESTORE, TYPE } from './protocols';
import { BARE_COLLECTION, COLLECTION, collectionCount, getPrime, SlotTable } from './slots';
import { liveView } from './view';
// The pairs carry a long key as the BigInt it is, which JSON.stringify writes through the `toJSON`
// this module installs: without it, a dictionary keyed by a long could not be written at all.
import './long';

/**
 * How a dictionary finds a key, as .NET's default comparer for the key type does, which eqc says
 * (`utils/key-equality.ts`): by identity, by value, by the key's own equality, or by a comparison
 * eqc generated for a tuple. A set's elements are found by the same rule.
 */
export type { KeyEquality } from './key-equality';

/**
 * A pair a dictionary enumerates: it destructures as `[key, value]` and reads `.key` and `.value`,
 * the two ways C# takes a `KeyValuePair` apart (`foreach (var (k, v) in d)` and `kv.Key`).
 */
export type Pair<K, V> = [K, V] & { readonly key: K; readonly value: V };

/**
 * How a dictionary writes its key, and a sorted one its value after it, in the words it refuses a key with:
 * what the type of each half says that the value here cannot ({@link Printed}), as a pair's own text takes it.
 */
export type PairParts = readonly (Printed | null)[];

/** A pair of both shapes. */
export function pair<K, V>(key: K, value: V): Pair<K, V> {
  return Object.assign([key, value] as [K, V], { key, value });
}

/**
 * .NET's `Dictionary<TKey, TValue>`, the class every C# `Dictionary`, `IDictionary` and
 * `IReadOnlyDictionary` lowers to. `SortedDictionary` and `SortedList` keep their own (`sorted.ts`).
 *
 * Entries are held by SLOT, as .NET holds them: an insertion takes the slot a removal freed last, or
 * the next one, and enumeration walks the slots in order. So a dictionary enumerates in insertion
 * order while nothing is removed, and after a removal as .NET's does: `{ a, b, c }` less `a`, plus
 * `d`, enumerates `d, b, c`. The plain object this replaced listed integer keys ascending and turned
 * every key into a string, and a `Map` alone would append where .NET reuses the slot.
 *
 * A key is found as .NET's default comparer finds it, a choice eqc makes from the key type
 * ({@link KeyEquality}). By IDENTITY, through a `Map` of key to slot: SameValueZero is .NET's equality
 * for a number (NaN included), a string, a char, a bool, a long, an enum's name and a Guid. By VALUE,
 * through `$eq.equals` over the live slots: a record, a struct, a tuple, a decimal and a date. And by
 * the key's OWN equality where its type does not decide: a class, `object`, an interface, a type
 * parameter, whose value may be a record, a decimal or an instance of a class overriding `Equals`.
 * The slots and the finding are the {@link SlotTable} a `HashSet` keeps its elements in too.
 */
export class Dictionary<K, V> implements Iterable<Pair<K, V>> {
  static readonly $interfaces = [COLLECTION, BARE_COLLECTION];

  /** The entries, by slot, and how a key is found among them. */
  private readonly table: SlotTable<K, { key: K; value: V }>;
  /** Bumped when a NEW key goes in, the one change .NET's enumerator refuses: an overwrite, a
   *  removal and `Clear` leave a walk over the pairs running (measured). */
  private version = 0;
  /** Bumped by every change a view of the keys or the values must show: a key added or removed, a
   *  value replaced, a `Clear` and a `TrimExcess`. */
  private revision = 0;
  /** The live views `Keys` and `Values` answer, made on the first read and answered after it. */
  private keyView?: K[];
  private valueView?: V[];

  constructor(
    entries?: Iterable<readonly [K, V]> | null,
    byValue: KeyEquality = false,
    readonly parts?: PairParts,
  ) {
    this.table = new SlotTable(byValue);
    // A copy is sized for what it copies first, as .NET's sizes a dictionary's copy and any
    // ICollection<T>'s by their count: it grew one insertion at a time, so eight entries copied made a
    // capacity of 17 where .NET makes 11. A LINQ result is an array here, and is sized like one.
    const count = collectionCount(entries) ?? 0;
    if (count > 0) this.table.capacity = getPrime(count);
    // A constructor adds what it copies and what a collection initializer lists, as .NET's `Add`
    // does: a key already there is refused, where the indexer's write would replace it (#440).
    if (entries) for (const [key, value] of entries) this.add(key, value);
  }

  get [TYPE](): string {
    return 'System.Collections.Generic.Dictionary`2';
  }

  /** How the keys are found, as a `HashSet` says how its elements are. */
  get equality(): KeyEquality {
    return this.table.equality;
  }

  /**
   * `Add`: a new key, or .NET's refusal of one already there. The indexer's write replaces instead. It
   * answers the dictionary, so a collection initializer chains one call per entry and an entry that
   * throws stops the ones after it.
   */
  add(key: K, value: V): this {
    if (this.find(key) >= 0)
      throw exception(
        'System.ArgumentException',
        `An item with the same key has already been added. Key: ${keyText(key, this.parts?.[0])}`,
      );
    return this.set(key, value);
  }

  /** `Count`. */
  get size(): number {
    return this.table.size;
  }

  /** The key's slot, or -1. A null key is refused here, so every member refuses it as .NET's does. */
  private find(key: K): number {
    requireKey(key);
    return this.table.find(key);
  }

  /** `ContainsKey`. */
  has(key: K): boolean {
    return this.find(key) >= 0;
  }

  /**
   * The value for `key`, or undefined when it is absent. The indexer reads through `$eq.mapGet`,
   * which asks this and throws for an absent key, as .NET does.
   */
  get(key: K): V | undefined {
    const slot = this.find(key);
    return slot < 0 ? undefined : this.table.entries[slot]!.value;
  }

  /** The indexer's write: a key already there keeps its slot, a new one takes the slot freed last. */
  set(key: K, value: V): this {
    const found = this.find(key);
    this.revision++;
    if (found >= 0) {
      this.table.entries[found]!.value = value;
      return this;
    }
    this.table.insert({ key, value });
    this.version++;
    return this;
  }

  /** `TryAdd`: a key that is not there is added and answers true, one that is answers false and keeps its value. */
  tryAdd(key: K, value: V): boolean {
    if (this.find(key) >= 0) return false;
    this.set(key, value);
    return true;
  }

  /**
   * `ContainsValue`: whether a value is held, compared as .NET's default comparer compares the value
   * type ({@link KeyEquality}, which eqc says of the VALUE type here).
   */
  containsValue(value: V, byValue: KeyEquality = false): boolean {
    return containsValue(this.table.entries, value, byValue);
  }

  /** `Remove`: frees the key's slot for the next insertion, and answers whether the key was there. */
  delete(key: K): boolean {
    const slot = this.find(key);
    if (slot < 0) return false;
    this.table.release(slot);
    this.revision++;
    return true;
  }

  /** `Clear`: every slot goes, the freed ones too, so the next insertion takes the first. */
  clear(): void {
    this.table.clear();
    this.revision++;
  }

  /**
   * `EnsureCapacity`: the capacity, grown to the prime .NET settles on for `capacity` entries, where
   * the capacity asked for was answered as it was (#463). A negative one is refused.
   */
  ensureCapacity(capacity: number): number {
    if (capacity < 0) throw outOfRangeCapacity();
    if (this.table.capacity >= capacity) return this.table.capacity;
    this.version++;
    this.table.capacity = getPrime(capacity);
    return this.table.capacity;
  }

  /**
   * `TrimExcess()` and `TrimExcess(capacity)`: the entries packed into the first slots and no slot left
   * free, where the prime the capacity asks for is smaller than the one there is, so the next key is
   * appended as .NET appends it, where a freed slot took it (#463). A capacity below the count is
   * refused.
   */
  trimExcess(capacity: number = this.size): void {
    if (capacity < this.size) throw outOfRangeCapacity();
    const newSize = getPrime(capacity);
    if (newSize >= this.table.capacity) return;
    this.version++;
    this.revision++;
    this.table.compact(newSize);
  }

  /**
   * `Keys`, in slot order: a LIVE view, as .NET's `KeyCollection` is, where it was an array copied when
   * it was read, so `var ks = d.Keys; d["z"] = 2;` left `ks` without `z` (#463). Walked as the pairs
   * are, so a key added while the keys are walked ends the walk with .NET's
   * InvalidOperationException. See {@link view}.
   */
  keys(): K[] {
    return (this.keyView ??= this.view('key', (entry) => entry.key));
  }

  /** `Values`, in slot order: a live view, as .NET's `ValueCollection` is (#463). */
  values(): V[] {
    return (this.valueView ??= this.view('value', (entry) => entry.value));
  }

  /** A live view of the keys or the values ({@link liveView}), which refuses a change in a dictionary's
   *  words, as .NET's collections of a dictionary refuse ICollection<T>'s mutators. */
  private view<T>(collection: 'key' | 'value', pick: (entry: { key: K; value: V }) => T): T[] {
    return liveView({
      read: () => {
        const items: T[] = [];
        for (const entry of this.table.entries) if (entry !== undefined) items.push(pick(entry));
        return items;
      },
      revision: () => this.revision,
      count: () => this.size,
      walk: () => this.walk(pick),
      // `KeyCollection.Contains`: a key found as the dictionary finds one, by its own comparison.
      contains: collection === 'key' ? (key: T) => this.has(key as unknown as K) : undefined,
      refusal: () => mutatingAView(collection),
    });
  }

  /** The keys or the values, walked as the pairs are: a key added during the walk ends it. */
  private *walk<T>(pick: (entry: { key: K; value: V }) => T): Generator<T, undefined, unknown> {
    const version = this.version;
    for (const entry of this.table.entries) {
      if (entry === undefined) continue;
      yield pick(entry);
      if (this.version !== version) throw collectionModified();
    }
  }

  /**
   * The pairs, in slot order. A key added while they are walked ends the walk as .NET's enumerator
   * ends it, with its InvalidOperationException: walking the live slots visited each new key in
   * turn, so a loop that adds as it goes never ended.
   */
  *[Symbol.iterator](): Iterator<Pair<K, V>> {
    const version = this.version;
    for (const entry of this.table.entries) {
      if (entry === undefined) continue;
      yield pair(entry.key, entry.value);
      if (this.version !== version) throw collectionModified();
    }
  }

  /** A dictionary equals only itself, as .NET's does: `$eq.equals` asks a value's own `equals`. */
  equals(other: unknown): boolean {
    return this === other;
  }

  /** `GetHashCode()`: its identity's, as `equals` reads it. */
  getHashCode(): number {
    return identityHash(this);
  }

  /**
   * The pairs the server reads and writes for a dictionary (#437): `[key, value]` arrays in slot order,
   * each key and value written as a value of its type. A JSON object would have listed every
   * integer-like key first and ascending, and a page parses one before any code sees it.
   */
  toJSON(): [K | string, V][] {
    return pairsOf(this.table.entries);
  }

  /**
   * From what the server writes for one, for a field the compiler gave no spec. Nothing here says the key type, so a
   * key stays as it arrived, the value a pair holds or a property name; every field the compiler types carries its spec
   * and never reaches this.
   */
  [RESTORE](incoming: unknown): unknown {
    const pairs = pairsWritten(incoming);
    return pairs === null ? incoming : new Dictionary(pairs, false, this.parts);
  }

  [ADD](item: unknown): void {
    addPair(this, item);
  }
}

/** `ICollection<KeyValuePair<K, V>>.Add`, a dictionary's and a sorted one's: the pair's key and value. */
export function addPair<K, V>(to: { add(key: K, value: V): unknown }, item: unknown): void {
  const { key, value } = item as { key: K; value: V };
  to.add(key, value);
}

/**
 * The pairs in what the server wrote for a dictionary, or null where it is no such form, a dictionary already built
 * among it: the `[key, value]` arrays of {@link pairsOf}, or a JSON object's names and values.
 */
export function pairsWritten<K, V>(incoming: unknown): readonly (readonly [K, V])[] | null {
  if (Array.isArray(incoming)) return incoming as (readonly [K, V])[];
  if (typeof incoming !== 'object' || incoming === null || Object.getPrototypeOf(incoming) !== Object.prototype) return null;
  return Object.entries(incoming) as unknown as (readonly [K, V])[];
}

/**
 * The `[key, value]` pairs of a dictionary's live entries, in the order they enumerate. A NaN or an
 * infinite number key, which JSON would write as null, is written as its text, "NaN", "Infinity" or
 * "-Infinity", which .NET reads back.
 */
export function pairsOf<K, V>(entries: Iterable<{ key: K; value: V } | undefined>): [K | string, V][] {
  const pairs: [K | string, V][] = [];
  for (const entry of entries) {
    if (entry === undefined) continue;
    const key = entry.key;
    pairs.push([typeof key === 'number' && !Number.isFinite(key) ? String(key) : key, entry.value]);
  }
  return pairs;
}

/** .NET's InvalidOperationException for a collection changed under a walk over it. */
export function collectionModified(): Error {
  return exception(
    'System.InvalidOperationException',
    'Collection was modified; enumeration operation may not execute.',
  );
}

/** The same refusal in the words of System.Collections, the assembly `Stack<T>`, `LinkedList<T>` and
 * `SortedSet<T>` live in, where CoreLib's `Queue<T>`, `List<T>` and `Dictionary` word it as above. */
export function collectionModifiedAfterInstantiation(): Error {
  return exception(
    'System.InvalidOperationException',
    'Collection was modified after the enumerator was instantiated.',
  );
}

/** What a view of a dictionary's keys or values throws for a change asked of it, in .NET's words, a
 * sorted dictionary's and a sorted list's key written through the indexer included. */
export function mutatingAView(collection: 'key' | 'value'): Error {
  return exception('System.NotSupportedException', `Mutating a ${collection} collection derived from a dictionary is not allowed.`);
}

/**
 * A dictionary refuses a null key in every member, `ContainsKey`, `TryGetValue` and `Remove`
 * included, with .NET's words: a `Map` would have answered a miss, or filed an entry under null.
 */
export function requireKey(key: unknown): void {
  if (key == null) throw exception('System.ArgumentNullException', "Value cannot be null. (Parameter 'key')");
}

/**
 * Whether live entries hold `value`, compared as {@link KeyEquality} says: by `$eq.equals`, by the
 * value's own equality, or by SameValueZero (NaN is NaN, as a double's Equals holds).
 */
export function containsValue<V>(
  entries: Iterable<{ value: V } | undefined>,
  value: V,
  byValue: KeyEquality,
): boolean {
  const same = sameBy(byValue);
  for (const entry of entries) {
    if (entry !== undefined && same(entry.value, value)) return true;
  }
  return false;
}

/**
 * A key as .NET's messages write it, by its `ToString`, which is what a concatenation writes: a number and a
 * date in the culture in force, a bool as True or False, and by `how` where only its type says it, an enum's
 * member name or a tuple's `(1, 2)`, where the message wrote the name's key and `1,2`. A number no type is said
 * of is an integer, whose zero has no sign: the compiler says `'double'` of a double.
 */
export function keyText(key: unknown, how?: Printed | null): string {
  return printed(key === 0 && how == null ? 0 : key, how);
}

/**
 * A new dictionary, from `[key, value]` pairs or another dictionary, or of a capacity, whose keys are
 * found as `byValue` says ({@link KeyEquality}). A copy enumerates compacted, in the order of what it
 * copies, as .NET's does. Where the construction wrote a source, the compiler names the parameter it
 * binds to (`dictionary` or `collection`), and a null one is refused by that name, as .NET refuses it
 * (#726); with no name, a null is no source, which is how the compiler writes a construction that
 * copies none beside the equality. `parts` says how a key is written where its type decides it.
 */
export function dictionary<K, V>(
  entries?: Iterable<readonly [K, V]> | number | null,
  byValue: KeyEquality = false,
  source?: string,
  parts?: PairParts,
): Dictionary<K, V> {
  if (source !== undefined && entries == null) {
    throw exception('System.ArgumentNullException', `Value cannot be null. (Parameter '${source}')`);
  }
  if (typeof entries !== 'number') return new Dictionary<K, V>(entries, byValue, parts);
  // `new Dictionary<K, V>(capacity)`: the arrays .NET allocates for it, which `EnsureCapacity` answers.
  if (entries < 0) throw outOfRangeCapacity();
  const sized = new Dictionary<K, V>(null, byValue, parts);
  if (entries > 0) sized.ensureCapacity(entries);
  return sized;
}

/** `ThrowHelper.ThrowArgumentOutOfRangeException(ExceptionArgument.capacity)`'s words. */
function outOfRangeCapacity(): Error {
  return exception(
    'System.ArgumentOutOfRangeException',
    "Specified argument was out of the range of valid values. (Parameter 'capacity')",
  );
}

/** A bag of the DOM escape hatch: what a transpiled dictionary or the runtime's own code hands over. */
export type Bag<V> = Dictionary<string, V> | Readonly<Record<string, V>>;

/**
 * A bag's entries, in either form. `HtmlElement`'s attributes, events and styles are dictionaries
 * when transpiled C# builds them and plain objects when the runtime does, and every reader walks both.
 */
export function bagEntries<V>(bag: Bag<V>): Iterable<readonly [string, V]> {
  return bag instanceof Dictionary ? bag : Object.entries(bag);
}

/** How many entries a bag holds, in either form. */
export function bagSize(bag: Bag<unknown>): number {
  return bag instanceof Dictionary ? bag.size : Object.keys(bag).length;
}

/**
 * A bag as a plain object, for a reader that walks it and indexes it by name: a dictionary's entries
 * copied into a new object, a plain object handed back as it is, and nothing as a new empty object.
 */
export function plainBag<V>(bag: Bag<V> | null | undefined): Record<string, V> {
  if (bag == null) return {};
  return bag instanceof Dictionary ? Object.fromEntries(bag) : (bag as Record<string, V>);
}
