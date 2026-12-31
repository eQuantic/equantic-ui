/**
 * What a value held as plain JavaScript is in .NET, where its shape alone cannot say (#742, #954). The browser
 * holds a `List<T>`, a `T[]` and a value tuple as one array, and an anonymous object and a value held as data
 * (a `Color`, a `Curve`) as one plain object, so once C# holds them as `object` the runtime compared them by
 * their shape: two lists with the same items were equal, as two tuples must be, and an anonymous object with a
 * color's members was that color.
 *
 * A mark says which. It lives in a WeakSet, not on the value, so JSON, `Object.keys`, a spread and a member walk
 * never see it, and a value leaves it behind when it is collected. A list and an array are marked where C#
 * converts them to `object` or an interface, which is where their static type stops saying what they are; an
 * anonymous object where it is made, and again where `with` copies it.
 *
 * What .NET writes for such a value is told in the same place (#2883): the name of its type for a list, an array or
 * a dictionary, and a function that writes a tuple, an anonymous object or a color from what its type says.
 */

const references = new WeakSet<object>();
const anonymous = new WeakSet<object>();
const texts = new WeakMap<object, HeldText>();

/** The text .NET writes for a value that cannot say it: the text itself, or what writes it from the value. */
export type HeldText = string | ((value: any) => string);

const boxes = new WeakMap<object, ItemBox>();
const items = new WeakMap<object, string>();

/** The box C# puts an element of a sequence in where it hands it over as an `object`. */
export type ItemBox = (item: unknown) => unknown;

/**
 * A list or an array on its way into `object` or an interface: compared and hashed by its identity from now on.
 * Only an array is marked: a `List<T>` and a `T[]` are arrays here, while what else an `IEnumerable<T>` holds (a
 * record of the app's, a set, a dictionary) answers its equality by its own type, a record by value, and a mark on
 * it compared a record by reference.
 */
export function asReference<T>(value: T, text?: HeldText): T {
  if (isAnArray(value)) references.add(value);
  return text === undefined ? value : held(value, text);
}

/** Whether `value` is a list or an array of .NET's, or a tuple: a JavaScript array, and the bytes the platform made, which are none. */
export function isAnArray(value: unknown): value is object {
  return Array.isArray(value) || ArrayBuffer.isView(value);
}

/** A value on its way into `object` or an interface, with the text .NET writes for it. */
export function held<T>(value: T, text: HeldText): T {
  if ((typeof value === 'object' && value !== null) || typeof value === 'function') texts.set(value as object, text);
  return value;
}

/** `made`, what `value` was made into, told the text `value` was. */
export function toldAs<T>(value: unknown, made: T): T {
  const text = texts.get(value as object);
  return text === undefined ? made : held(made, text);
}

/** The text a value was told it writes, or undefined where it was told none. */
export function heldText(value: unknown): string | undefined {
  const text = texts.get(value as object);
  return typeof text === 'function' ? text(value) : text;
}

/** Whether `value` is a list or an array that went into `object`, which .NET compares by reference. */
export function isReference(value: unknown): boolean {
  return typeof value === 'object' && value !== null && references.has(value);
}

/**
 * A sequence of members, floats, chars or tuples of them on its way into a face that says nothing of what it holds (`IEnumerable`,
 * `Array`, `object`). Its elements are held as they are, and a loop over that face is handed each as an `object`, so the sequence
 * keeps the box C# puts them in (#3169).
 */
export function boxingItems<T>(value: T, box: ItemBox): T {
  if (typeof value === 'object' && value !== null) boxes.set(value, box);
  return value;
}

/** The box the elements of `value` go into where they are handed over as objects; undefined where they are objects already. */
export function itemBoxOf(value: unknown): ItemBox | undefined {
  return typeof value === 'object' && value !== null ? boxes.get(value) : undefined;
}

/**
 * A collection on its way into a sequence of a base of what it holds, a sorted set of cards into an `IEnumerable<object>`, which
 * keeps the name of the type it is a collection of (#3315). The first name stays: each such conversion goes further from it.
 */
export function sequenceOf<T>(value: T, item: string): T {
  if (typeof value === 'object' && value !== null && !items.has(value)) items.set(value, item);
  return value;
}

/** The name of the type a collection is one of, where it went into a sequence of a base of it; undefined for any other value. */
export function itemNameOf(value: object): string | undefined {
  return items.get(value);
}

/**
 * The name .NET gives an object of a generic type, `Shop.Box`1[System.Int32]`, which its class here says without the arguments. It is
 * given where they are known: where the object is printed, and where it goes into a type that says less of it (#3313). Only the
 * type's own `toString` asks it, which a type derived from it may write over, so it is no text the object is {@link held} with.
 */
const names = new WeakMap<object, string>();

/** An object of a generic type, which keeps the first name it is given: the type it was made of. */
export function named<T>(value: T, name: string): T {
  if (typeof value === 'object' && value !== null && !names.has(value)) names.set(value, name);
  return value;
}

/** What an object of a generic type answers its `ToString` with. */
export function nameOf(value: object): string {
  return names.get(value) ?? '[object Object]';
}

/** The text of an object printed where its type arguments are known, a null one's as nothing. */
export function namedText(value: unknown, name: string): string {
  return value === null || value === undefined ? '' : String(named(value, name));
}

/** An anonymous object where eqc makes or copies one. */
export function anonymousObject<T extends object>(value: T): T {
  anonymous.add(value);
  return value;
}

/** Whether `value` is an anonymous object, which is never equal to a value held as data of the same members. */
export function isAnonymous(value: unknown): boolean {
  return typeof value === 'object' && value !== null && anonymous.has(value);
}

/**
 * The tag a box carries (`utils/box.ts`), read where a module the box itself imports meets one: an enum's text
 * handed a member that was boxed for a call whose lowering prints it by its type (`StringBuilder.Append(object)`),
 * which is the member's text either way.
 */
export const BOXED = Symbol('eq.boxed');

/** The value a box holds, or the value itself where it is no box. */
export function heldIn(value: unknown): unknown {
  return typeof value === 'object' && value !== null && (value as { [BOXED]?: boolean })[BOXED] === true
    ? (value as { value: unknown }).value
    : value;
}
