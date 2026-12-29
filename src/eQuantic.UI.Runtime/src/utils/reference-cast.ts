/**
 * A cast to a reference type, `(Dog)animal`, `(string)o`, a loop that names the type of its items and `Cast<Dog>()`
 * (#3050). .NET checks the value there and throws, and the twin handed it on as it was, so a cat went on under a dog's
 * name until a member it has not was read, or for good.
 */

import { Boxed, refused } from './box';
import { isPlainValue } from './key-equality';
import { heldType } from './unboxing';

/**
 * `value` itself where `is` says it is of the type, or where it is null, which every reference type takes; otherwise
 * .NET's InvalidCastException, with the value's type and the one asked for, `name`.
 *
 * An object of no class passes as it did: what the server wrote of a value held as `object` arrives as its members alone,
 * and nothing in it says which class it was.
 *
 * An object of an app's class says no .NET name yet, so the refusal names its JavaScript class, `Cat` for .NET's `App.Cat`,
 * and an array as `Array` (#2985).
 */
export function castTo<T>(value: unknown, is: (value: unknown) => boolean, name: string): T {
  if (value == null || is(value) || (isPlainValue(value) && !Array.isArray(value))) return value as T;
  throw refused(value instanceof Boxed ? value.type : heldType(value), name);
}
