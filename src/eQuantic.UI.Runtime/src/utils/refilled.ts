import { Dictionary } from './dictionary';
import { HashSet } from './hash-set';

/**
 * The collection an object holds, with what `made` has in it: the one what arrived is put in, since another field may have
 * been made over it (`_totals = new Totals(_items)`), as may an object the page's constructor made. The browser's own
 * code gave it, so it is a collection of the same kind; any other, and one nothing can be put in, is `made` itself.
 */
export function refilled(held: unknown, made: unknown): unknown {
  if (held === made || held == null || made == null || Object.getPrototypeOf(held) !== Object.getPrototypeOf(made)) return made;
  if (Array.isArray(held) && Object.isExtensible(held)) {
    held.length = 0;
    for (const item of made as unknown[]) held.push(item);
    return held;
  }
  if (held instanceof HashSet) {
    held.clear();
    for (const item of made as HashSet<unknown>) held.add(item);
    return held;
  }
  if (held instanceof Dictionary) {
    held.clear();
    for (const { key, value } of made as Dictionary<unknown, unknown>) held.set(key, value);
    return held;
  }
  return made;
}
