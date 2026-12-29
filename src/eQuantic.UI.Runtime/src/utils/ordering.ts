/**
 * How .NET's `Comparer<T>.Default` orders a value of a type, which the compiler names from the type it
 * knows, since a value alone cannot say it: a C# string and a C# char are both strings here and order
 * differently there, the one in the current culture and the other by its code unit.
 *
 *  - `value` — by `<`: an integer, a long, a char, a bool;
 *  - `real` — a double or a float as `double.CompareTo` orders it: a NaN before every number, and
 *    equal to another NaN, where `<` finds it neither less nor greater than anything;
 *  - `text` — a string in the current culture, as `string.CompareTo` orders one;
 *  - `comparable` — by the value's own `compareTo`: a decimal, a date, and a type of the app's own
 *    that implements `IComparable`;
 *  - `boxed` — a key held as `object` or `IComparable`, by the type the value shows it has: what is
 *    boxed with its type (an enum's member, a float, a char) by that type, a tuple by its items in turn, each
 *    boxed so too, and anything else by its kind, a text in the current culture;
 *  - `reference` — a key held as a type no tuple has, a class or an interface of a collection: the same, but an
 *    array there is a list, which has no order;
 *  - `shown` — a value of a type parameter, by what it shows it is (`comparedTo`): the compiler refuses the
 *    generic code closed over a type whose value shows it wrong, a char, a Guid or an enum;
 *  - `uncomparable` — a struct .NET cannot compare, which throws for a value beside itself too;
 *  - a list of orderings — a tuple, an array here, by each item in turn, as `ValueTuple.CompareTo` does;
 *  - an enum's values by name ({@link EnumOrder}) — a member crosses as its camelCase name, and
 *    .NET orders it by its value, so `High` after `Low` whatever their names say.
 *
 * A null comes before every value and equals another null, as it does in .NET. One table serves
 * `Max`/`Min`, every sorted collection the compiler builds, and every one a hydration rebuilds, so
 * a set that crossed from the server orders as one the browser makes.
 */
import { Boxed, compareTo as compareBoxed } from './box';
import { exception } from './exceptions';
import { typeOf } from './protocols';
import { implementsInterface } from './runtime-types';
import { uncomparable } from './sort';
import { compare as compareStrings } from './string-statics';
import { isTuple } from './tuples';
import { heldType } from './unboxing';
import { isFixedSize } from './view';

export type Ordering = 'value' | 'real' | 'text' | 'comparable' | 'boxed' | 'reference' | 'shown' | 'uncomparable' | EnumOrder | readonly Ordering[];

/**
 * A non-flags enum's members, by the camelCase name a value crosses as, and the value .NET orders it
 * by: a number, or a BigInt for a 64-bit enum. A flags enum is its value here and orders as a `value`.
 */
export type EnumOrder = Readonly<Record<string, number | bigint>>;

interface Comparable {
  compareTo(other: unknown): number;
}

/**
 * The comparer of each enum, by its members' names and values, and of each tuple, by its items' orderings:
 * every order the compiler writes for one type is an object of its own, and two sorted sets of it compare with
 * one function, as .NET's share `Comparer<T>.Default`, where each made its own and the set operations took
 * another path (#865).
 */
const builtComparers = new Map<string, (a: unknown, b: unknown) => number>();

/** What tells one ordering from another: its name, or what it is built of. */
function describe(ordering: Ordering): string {
  if (typeof ordering === 'string') return ordering;
  if (isATuple(ordering)) return `(${ordering.map(describe).join()})`;
  return JSON.stringify(Object.entries(ordering).sort(([x], [y]) => (x < y ? -1 : x > y ? 1 : 0)));
}

function isATuple(ordering: EnumOrder | readonly Ordering[]): ordering is readonly Ordering[] {
  return Array.isArray(ordering);
}

/** The comparer of an ordering: one function for each, an enum's and a tuple's included. */
export function comparerOf(ordering: Ordering): (a: unknown, b: unknown) => number {
  if (typeof ordering === 'object') {
    const built = describe(ordering);
    let comparer = builtComparers.get(built);
    if (comparer === undefined) {
      comparer = isATuple(ordering) ? byItems(ordering) : byEnum(ordering);
      builtComparers.set(built, comparer);
    }
    return comparer;
  }
  switch (ordering) {
    case 'text':
      return byText;
    case 'comparable':
      return byCompareTo;
    case 'real':
      return byReal;
    case 'boxed':
      return byBox;
    case 'reference':
      return byReference;
    case 'shown':
      return byShown;
    case 'uncomparable':
      return uncomparable;
    default:
      return byValue;
  }
}

function byValue(a: unknown, b: unknown): number {
  if (a == null) return b == null ? 0 : -1;
  if (b == null) return 1;
  return (a as number) < (b as number) ? -1 : (a as number) > (b as number) ? 1 : 0;
}

function byReal(a: unknown, b: unknown): number {
  if (a == null) return b == null ? 0 : -1;
  if (b == null) return 1;
  if (Number.isNaN(a)) return Number.isNaN(b) ? 0 : -1;
  if (Number.isNaN(b)) return 1;
  return (a as number) < (b as number) ? -1 : (a as number) > (b as number) ? 1 : 0;
}

function byText(a: unknown, b: unknown): number {
  return compareStrings(a as string | null | undefined, b as string | null | undefined, 'currentCulture');
}

function byEnum(values: EnumOrder): (a: unknown, b: unknown) => number {
  // A value no member names is held as itself (an undeclared one, cast in), a 64-bit enum's a BigInt,
  // and orders as itself; Number() rounded one past 2^53.
  const valueOf = (name: unknown): number | bigint =>
    Object.prototype.hasOwnProperty.call(values, name as string)
      ? values[name as string]
      : typeof name === 'bigint'
        ? name
        : Number(name);
  return (a, b) => {
    if (a == null) return b == null ? 0 : -1;
    if (b == null) return 1;
    const x = valueOf(a);
    const y = valueOf(b);
    return x < y ? -1 : x > y ? 1 : 0;
  };
}

function byCompareTo(a: unknown, b: unknown): number {
  if (a == null) return b == null ? 0 : -1;
  if (b == null) return 1;
  return (a as Comparable).compareTo(b);
}

function byItems(orderings: readonly Ordering[]): (a: unknown, b: unknown) => number {
  const items = orderings.map(comparerOf);
  return (a, b) => {
    if (a == null) return b == null ? 0 : -1;
    if (b == null) return 1;
    for (let at = 0; at < items.length; at++) {
      const order = items[at]((a as readonly unknown[])[at], (b as readonly unknown[])[at]);
      if (order !== 0) return order;
    }
    return 0;
  };
}

/** `Comparer.Default.Compare` of two keys held as an `object`. */
function byBox(a: unknown, b: unknown): number {
  return byWhatEachIs(a, b, isComparable);
}

/** The same where no key is a tuple: an array there is a list, which has no order. */
function byReference(a: unknown, b: unknown): number {
  return byWhatEachIs(a, b, (value) => !Array.isArray(value) && isComparable(value));
}

/** One object beside itself is equal and a null is first, before either is asked. Then the first one compares itself, or
 * the second where the first is no `IComparable`, its answer turned round. */
function byWhatEachIs(a: unknown, b: unknown, comparable: (value: unknown) => boolean): number {
  if (a === b) return 0;
  if (a == null || b == null) return uncomparable(a, b);
  if (comparable(a)) return byItself(a, b);
  return comparable(b) ? -byItself(b, a) : uncomparable(a, b);
}

/**
 * Whether the value is an `IComparable`, the one contract .NET's default comparer asks a value for: one of JavaScript's
 * own, a boxed one, a tuple, which is an array no mark says is a list, one of .NET's that says its type, or one whose
 * class says it implements the interface. An `IComparable<T>` alone, or a method of that name, is not it.
 */
function isComparable(value: unknown): boolean {
  if (typeof value !== 'object' || value instanceof Boxed) return typeof value !== 'function';
  if (Array.isArray(value)) return isTuple(value) && !isFixedSize(value);
  if (typeof (value as Partial<Comparable>).compareTo !== 'function') return false;
  return typeOf(value) !== undefined || implementsInterface(value, 'System.IComparable');
}

/**
 * `IComparable<T>.CompareTo(T)`, through the interface or a type parameter held to it (#3290): the value compares itself, with one of
 * its own type. A box asks its type, and what it is compared with is not in one, as C# hands a `T`. `order` says what neither value
 * shows: how a text compares that is no string's, a `Guid`'s, or how each item of a tuple does.
 */
export function comparedTo(value: unknown, other: unknown, order?: 'value' | readonly ItemOrder[]): number {
  if (value == null) throw exception('System.NullReferenceException', 'Object reference not set to an instance of an object.');
  if (value instanceof Boxed) {
    return compareBoxed(value, other == null || other instanceof Boxed ? other : new Boxed(other, value.type, value.shape));
  }
  if (isTuple(value)) return byItsItems(value, other as readonly unknown[], order as readonly ItemOrder[] | undefined);
  if (typeof value === 'object') return (value as Comparable).compareTo(other);
  if (other == null) return 1;
  return order === undefined ? byItself(value, other) : byValue(value, other);
}

/** How an item of a tuple compares, where its value does not show it: by an ordering, or, a tuple of its own, as each item of it does. */
type ItemOrder = Ordering | readonly ItemOrder[] | undefined;

/** `ValueTuple<…>.CompareTo` of one of its own type: each item in turn by the default comparer of its type, a null first. */
function byItsItems(tuple: readonly unknown[], other: readonly unknown[], orders?: readonly ItemOrder[]): number {
  for (let at = 0; at < tuple.length; at++) {
    const order = byAnItem(tuple[at], other[at], orders?.[at]);
    if (order !== 0) return order;
  }
  return 0;
}

function byAnItem(a: unknown, b: unknown, order: ItemOrder): number {
  // A box says its type, unless its item is an `object`, whose comparer asks both.
  if (order === undefined || a == null || b == null || (a instanceof Boxed && order !== 'boxed' && order !== 'reference')) return byShown(a, b);
  return isTuple(a) && Array.isArray(order) ? byItsItems(a, b as readonly unknown[], order) : comparerOf(order as Ordering)(a, b);
}

/** `Comparer<T>.Default` of a `T` nothing names: a null first, and then what the value shows it is. One that is no object of .NET's
 * says its order as it does alone, and a type that does not compare throws once two of its values meet. */
function byShown(a: unknown, b: unknown): number {
  if (a == null || b == null) return a != null ? 1 : b == null ? 0 : -1;
  const compares = typeof a !== 'object' || a instanceof Boxed || isTuple(a) || typeof (a as Partial<Comparable>).compareTo === 'function';
  return compares ? comparedTo(a, b) : byReference(a, b);
}

/** `a.CompareTo(object)`, which refuses a value of another type. */
function byItself(a: unknown, b: unknown): number {
  if (a instanceof Boxed) return compareBoxed(a, b);
  // A tuple compares itself as `ValueTuple` does, each item by its own default comparer.
  if (isTuple(a)) return byBoxedItems(a, b);
  if (typeof a === 'object') return (a as Comparable).compareTo(b);
  if (typeof a !== typeof b) {
    throw exception('System.ArgumentException', `Object must be of type ${heldType(a).replace('System.', '')}.`);
  }
  return typeof a === 'string' ? byText(a, b) : typeof a === 'number' ? byReal(a, b) : byValue(a, b);
}

/**
 * `ValueTuple`'s own `CompareTo(object)`, which takes a tuple of its own type and refuses any other value. What a tuple holds as an
 * `object` may be of another type in each, and .NET asks it only where the items before it are equal, so the types of two items
 * are asked when they are met, and two tuples of different types that differ before that are ordered.
 */
function byBoxedItems(a: readonly unknown[], b: unknown): number {
  const refused = (): Error => exception('System.ArgumentException', `Argument must be of type ${heldType(a)}. (Parameter 'other')`);
  if (!isTuple(b, a.length)) throw refused();
  for (let at = 0; at < a.length; at++) {
    if (!isOfOneType(a[at], b[at])) throw refused();
    const order = byBox(a[at], b[at]);
    if (order !== 0) return order;
  }
  return 0;
}

/** Whether two items of one place in two tuples may be of one type, by what each shows of its own: a null is of any. */
function isOfOneType(a: unknown, b: unknown): boolean {
  if (a == null || b == null) return true;
  if (a instanceof Boxed || b instanceof Boxed) return a instanceof Boxed && b instanceof Boxed && a.type === b.type;
  if (isTuple(a)) return isTuple(b, a.length) && a.every((item, at) => isOfOneType(item, b[at]));
  return typeof a === typeof b;
}
