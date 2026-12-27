/**
 * How the document says which element carries a `GlobalKey` (#676): `data-eq-key` holds the number of each key the element
 * carries, and what is asked of a key finds its node by it. The runtime alone writes it: a number means a key of this page,
 * and the server has none of them.
 *
 * An element can carry several, since a component's root is the element of the node its build returned.
 */

import type { GlobalKey } from './components/GlobalKey';

/** The attribute, whose value is a list of words, as `class` is. */
export const KEY_MARKER = 'data-eq-key';

const numbers = new WeakMap<GlobalKey, string>();
let last = 0;

/** The word `key` is written as. */
export function wordOf(key: GlobalKey): string {
  let word = numbers.get(key);
  if (word === undefined) {
    word = String(++last);
    numbers.set(key, word);
  }
  return word;
}
