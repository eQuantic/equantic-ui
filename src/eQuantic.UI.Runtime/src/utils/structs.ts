/**
 * A mutable struct of the app's in code that does not know its type: a body generic over it, and an interface it is boxed as.
 *
 * C# copies a struct wherever it flows, and the twin copies it before it is written. Where the type is known the copy is the twin's
 * own `$clone()`. A generic body is written once for whatever stands for its type parameter, so it asks the value, which a class, a
 * number and a readonly struct answer with themselves (#3363). One thing the value does not show is whether it is a struct or the box
 * C# made of one: both are an instance of the twin's class, and where the type parameter is the INTERFACE its value is the box, an
 * object that every name shares and a call writes in place. So a boxing says which object is a box.
 */

/** The boxes C# made of a struct that an interface's member may write. */
const boxes = new WeakSet<object>();

type Struct = { $clone?: () => object } | null | undefined;

const copyOf = (value: unknown): object | undefined => (value as Struct)?.$clone?.();

/** Whether a value is a box C# made of such a struct, and no struct. */
export const isStructBox = (value: unknown): boolean =>
  typeof value === 'object' && value !== null && boxes.has(value);

/** What a variable of a type parameter holds, before a member of it is written there: a copy of a struct, and anything else itself. */
export function ownStruct<T>(value: T): T {
  return isStructBox(value) ? value : ((copyOf(value) as T | undefined) ?? value);
}

/** The box C# makes of a struct held as an object or an interface: a copy, known for a box. Anything else is itself, a box among it. */
export function boxStruct<T>(value: T): T {
  if (isStructBox(value)) return value;
  const box = copyOf(value);
  if (box === undefined) return value;
  boxes.add(box);
  return box as T;
}

/** The struct a box holds, a copy of it, once it is out of the box. Anything else is itself. */
export function structOf<T>(value: T): T {
  return isStructBox(value) ? (copyOf(value) as T) : value;
}
