/**
 * The closed type a generic type of the app's was built as, by instance (#651). C# compares a
 * record's EqualityContract, its closed type, so `Box<int>` never equals `Box<double>`; the twin is one
 * `Box` class for every type argument, and both values were a `Box` holding 1. Where C# names the
 * type arguments, the build marks the value with them, a generic class's too, whose runtime type is
 * compared by `GetType()` (`runtime-types.ts`); held aside, so its JSON and its members are the
 * value's alone.
 */
const closures = new WeakMap<object, string>();

/** `value` as built for the closed type `typeArguments` names. */
export const closing = <T>(value: T, typeArguments: string): T => {
  // A generic method's answer is marked at its call, and a record class's may be null.
  if (typeof value === 'object' && value !== null) closures.set(value, typeArguments);
  return value;
};

/**
 * `copy` as built for the closed type `source` was built as: a copy of a generic record or struct is a
 * value of its source's type. A struct's `$clone` and a record's `with` build the copy without its
 * constructor, so the copy went unmarked, and a boxed `Pair<double>` equalled a `Pair<int>` (#751).
 * Called on the bare copy, before a member or a patch is written to it: .NET's copy is of its closed
 * type from its allocation, so a copy constructor or an `init` accessor that compares the copy must
 * not meet an unmarked one (found by Copilot's review of #752).
 */
export const closingLike = <T extends object>(copy: T, source: object): T => {
  const closure = closures.get(source);
  if (closure !== undefined) closures.set(copy, closure);
  return copy;
};

/** The type arguments `value` was marked with, or undefined for a value built unmarked. */
export const closureOf = (value: object): string | undefined => closures.get(value);

/**
 * Whether two marks name one closed type. A value built where the type arguments were only known at
 * run time (inside generic code), or rebuilt from the wire, carries no mark: it is not taken for
 * another type, only the two marked differently are.
 */
export const sameMark = (mine: string | undefined, theirs: string | undefined): boolean =>
  mine === undefined || theirs === undefined || mine === theirs;

/** Whether two values of one generic record or struct are of one closed type, by {@link sameMark}. */
export const sameClosure = (value: object, other: object): boolean =>
  sameMark(closures.get(value), closures.get(other));

/** Each static generic class's statics, by the type arguments of the closed type they are (#1855). */
const closedStatics = new WeakMap<object, Map<string, object>>();

/**
 * The statics of the static generic class `type` for the closed type `typeArguments` names (#1855). C# keeps one set
 * of statics per closed type: `Cache<int>.Last` and `Cache<string>.Last` are two fields, and each closed type runs its
 * type initializer on its own first use. The twin is one class for every type argument, so each closed type is an
 * object made from the class, once, and the class's static members, reached on it, keep their state on it: a static's
 * getter and setter, the type initializer's slots and a static method read `this`. A static the class holds as a
 * constant is read through to the class until the closed type writes its own.
 */
export const statics = <C extends object>(type: C, typeArguments: string, zeros?: Zeros): C => {
  let closed = closedStatics.get(type);
  if (!closed) closedStatics.set(type, (closed = new Map()));
  let held = closed.get(typeArguments) as C | undefined;
  // Its own type initializer's state: read through to the class, every closed type would share one.
  if (!held) closed.set(typeArguments, (held = Object.assign(Object.create(type) as C, { $slots: null, $failure: null }, zeros)));
  return held;
};

/** The zero of each type argument a closed type's code asks for, by the name it asks it by (#2961). */
export type Zeros = Readonly<Record<string, () => unknown>>;

/** The classes of each generic type's closed types, and the prototypes that are theirs. */
const closedClasses = new WeakMap<object, Map<string, object>>();
const closedPrototypes = new WeakSet<object>();

/**
 * The class of the closed type `typeArguments` names, for a generic type whose instances ask the zero of a type argument
 * (#2961): `default(T)` in a `Ring<int>` is 0, and the twin is one class for every argument. It is the twin with the
 * closed type's `zeros` on its prototype, where the constructor, the first values and every method find them, and is made
 * once. In generic code, which has no name for the closed type, it is told by the zeros themselves ({@link tellZeros}). A value
 * of it is one of the twin's, which its `constructor` goes on being.
 */
export const closed = <C extends { readonly prototype: object }>(type: C, typeArguments: string | null, zeros: Zeros): C => {
  let classes = closedClasses.get(type);
  if (!classes) closedClasses.set(type, (classes = new Map()));
  const key = typeArguments ?? tellZeros(Object.values(zeros));
  let held = classes.get(key) as C | undefined;
  if (!held) {
    held = class extends (type as unknown as new (...args: unknown[]) => object) {} as unknown as C;
    delete (held.prototype as { constructor?: unknown }).constructor;
    Object.assign(held.prototype, zeros);
    closedPrototypes.add(held.prototype);
    classes.set(key, held);
  }
  return held;
};

/** The prototype of the class `value` is of: the twin's, for a value of a closed type's class. */
export const prototypeOf = (value: object): object | null => {
  const prototype = Object.getPrototypeOf(value) as object | null;
  return prototype !== null && closedPrototypes.has(prototype) ? (Object.getPrototypeOf(prototype) as object | null) : prototype;
};

/** A number for each class a zero is of, which tells two of one name apart. */
const classNumbers = new WeakMap<object, number>();
let classCount = 0;

/**
 * What tells a zero from every other type's: its value, or its class, the closed type it was built as and what it holds, each
 * under its name, since a value the browser holds as data is of no class of its own. A tuple is an array here and a pair is
 * one that answers its `key` and its `value` too.
 */
const told = (zero: unknown): unknown => {
  if (typeof zero !== 'object' || zero === null) return `${typeof zero} ${String(zero)}`;
  if (Array.isArray(zero)) return ['key' in zero ? 'pair' : 'tuple', ...zero.map(told)];
  const type = prototypeOf(zero) ?? zero;
  let number = classNumbers.get(type);
  if (number === undefined) classNumbers.set(type, (number = ++classCount));
  return [number, closureOf(zero) ?? null, ...Object.entries(zero).map(([name, held]) => [name, told(held)])];
};

/** What tells type arguments apart where nothing names them: the zero each one's maker makes. */
export const tellZeros = (zeros: readonly (() => unknown)[]): string => JSON.stringify(zeros.map((zero) => told(zero())));
