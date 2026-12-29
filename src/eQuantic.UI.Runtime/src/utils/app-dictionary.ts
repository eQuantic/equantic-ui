/**
 * A dictionary a page reads through `IDictionary<K, V>` or `IReadOnlyDictionary<K, V>`: one of the runtime's own classes, which
 * answers `get`, `has` and `size`, or a class of the app's, whose twin carries the members C# declares. Asked for the runtime's, it
 * threw at every member but its loop (#3288).
 */
import { implementsInterface } from './runtime-types';

/** The members of the two interfaces, as the twin of a class of the app's names them. */
interface Own<K, V> {
  readonly count: number;
  readonly keys: Iterable<K>;
  readonly values: Iterable<V>;
  containsKey(key: K): boolean;
  tryGetValue(key: K, value: { v: V }): boolean;
  item(key: K): V;
  setItem(key: K, value: V): void;
  add(key: K, value: V): void;
  remove(key: K): boolean;
  clear(): void;
}

/** One of the app's, asked by the names the runtime's classes answer to. */
export class AppDictionary<K, V> {
  constructor(readonly own: Own<K, V>) {}

  has(key: K): boolean {
    return this.own.containsKey(key);
  }

  get(key: K): V {
    return this.own.item(key);
  }

  set(key: K, value: V): this {
    this.own.setItem(key, value);
    return this;
  }

  add(key: K, value: V): this {
    this.own.add(key, value);
    return this;
  }

  /** `CollectionExtensions.TryAdd`. */
  tryAdd(key: K, value: V): boolean {
    if (this.own.containsKey(key)) return false;
    this.own.add(key, value);
    return true;
  }

  delete(key: K): boolean {
    return this.own.remove(key);
  }

  clear(): void {
    this.own.clear();
  }

  keys(): Iterable<K> {
    return this.own.keys;
  }

  values(): Iterable<V> {
    return this.own.values;
  }
}

/** The dictionary itself, or one of the app's to be asked as one. */
// eslint-disable-next-line @typescript-eslint/no-explicit-any -- eqc writes every dictionary `any`; the C# types what it holds.
export function dictionaryOf(dictionary: any): any {
  return implementsInterface(dictionary, 'System.Collections.Generic.IReadOnlyDictionary`2') ||
    implementsInterface(dictionary, 'System.Collections.Generic.IDictionary`2')
    ? new AppDictionary(dictionary)
    : dictionary;
}

/** The runtime's classes, as {@link dictionaryOf} answers them. */
interface Asked<K, V> {
  has(key: K): boolean;
  get(key: K): V | undefined;
  delete(key: K): boolean;
}

/** `TryGetValue(key, out value)`: the app's own, handed the variable, or a lookup that writes `missing` where the key is not there. */
export function tryGetValue<K, V>(
  dictionary: Asked<K, V>,
  key: K,
  value: { v: V },
  missing: V,
): boolean {
  if (dictionary instanceof AppDictionary) return dictionary.own.tryGetValue(key, value);
  const found = dictionary.has(key);
  value.v = found ? (dictionary.get(key) as V) : missing;
  return found;
}

/** `CollectionExtensions.GetValueOrDefault`, which asks `TryGetValue`. */
export function valueOrDefault<K, V>(dictionary: Asked<K, V>, key: K, missing: V): V {
  const value = { v: missing };
  return tryGetValue(dictionary, key, value, missing) ? value.v : missing;
}

/** `CollectionExtensions.Remove(key, out value)`, which asks `TryGetValue` and removes what it found. */
export function removeValue<K, V>(
  dictionary: Asked<K, V>,
  key: K,
  value: { v: V },
  missing: V,
): boolean {
  if (tryGetValue(dictionary, key, value, missing)) {
    dictionary.delete(key);
    return true;
  }
  value.v = missing;
  return false;
}
