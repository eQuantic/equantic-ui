import { closingLike } from './closures';
import type { Settled } from './initializer';

/**
 * C#'s `with` over a VALUE the runtime hands out as a class instance (a TypeStyle, a ColorToken).
 * A record the compiler emits carries its own `with`, but a hand-written twin does not — and a
 * plain object spread would drop the prototype, taking every method on it. This copies the
 * prototype, then the fields, then the patch.
 */
export const withPatch = <T extends object>(value: T, patch: Partial<T>): T => {
  const copy = Object.assign(closingLike(Object.create(Object.getPrototypeOf(value)) as T, value), value, patch);
  // The members the patch sets pass the type's init accessors, as an object initializer's do.
  (copy as Partial<Settled>).$settle?.(patch);
  return copy;
};
