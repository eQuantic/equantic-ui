import { receiver } from './exceptions';
import { isAnonymous, isReference } from './marks';

/** The contract `IEquatable<T>` over the value's own type, which `EqualityComparer<T>.Default` asks. */
export const SELF = 'System.IEquatable<T>|@';

/** The statics a twin the build writes carries, which say what kind of value it is (`RecordTypeEmitter`). */
type TwinStatics = { $record?: unknown; $zero?: unknown; $equatable?: unknown };

/**
 * Whether a value's own `Equals` checks the reference before it reads anything, as C# synthesizes a record
 * CLASS's: `(object)this == other || …`, so a record compared with itself is equal and no member is compared.
 * Its twin says it is a record (`$record`) and carries no zero (`$zero`, which every struct's twin carries), and
 * its class answers no `IEquatable<T>` over itself with a method of the app's own (`|@` in an `$equatable` of its
 * own, not one a base's twin holds), which replaces the synthesized one and checks nothing it did not write. A
 * struct's `Equals`, a class's override and the app's typed `Equals` check no reference.
 */
export function checksItsReference(value: unknown): boolean {
  if (value === null || typeof value !== 'object') return false;
  const type = (value as { constructor?: TwinStatics }).constructor;
  if (type === undefined || type.$record !== true || typeof type.$zero === 'function') return false;
  const own = Object.prototype.hasOwnProperty.call(type, '$equatable') ? type.$equatable : undefined;
  return own === null || typeof own !== 'object' || (own as Record<string, unknown>)[SELF] === undefined;
}

/** Whether a value compared with itself is still asked: it carries an `Equals` that checks no reference. */
function asksItself(value: unknown): boolean {
  return (
    typeof value === 'object' &&
    value !== null &&
    typeof (value as { equals?: unknown }).equals === 'function' &&
    !checksItsReference(value)
  );
}

/**
 * Structural (value) equality for .NET value-shaped data: records, `record struct`/`struct`, value
 * tuples, and anonymous types — all represented as plain JS objects / arrays by the transpiler.
 *
 * .NET semantics modelled:
 *  - records & structs compare by VALUE (each member equal), not by reference;
 *  - value tuples `(a, b)` compare element-wise;
 *  - the compat types (Decimal, DateTime, TimeSpan, …) carry their own `.equals`, so we delegate to
 *    it rather than walking their internals.
 *
 * This backs `Equals`, `==`/`!=` on records and structs, and the value-based `Contains`/`Distinct`
 * and keyed operators. C# only allows `==` between the SAME record/struct type (mixing types doesn't
 * compile), and LINQ collections are homogeneous, so a field-by-field walk is faithful without a
 * runtime type tag.
 *
 * A number compares as a double's `Equals` does, which is not `===`: NaN equals NaN there
 * (`EqualityComparer<double>.Default`), so two records with a NaN member are equal and group as one
 * key. A value tuple's `==` is the exception, its elements' own operators, which the compiler lowers
 * where it knows their types (TupleEquality): a tuple and an array are both arrays here.
 */
export function equals(a: unknown, b: unknown): boolean {
  // Identical reference, or equal primitives (number/string/boolean/bigint/symbol). A value that carries
  // an `Equals` is asked even of itself, as .NET asks it, unless that `Equals` checks the reference first.
  if (a === b && !asksItself(a)) return true;

  // Two numbers `===` did not match are equal only as two NaNs, as a double's Equals holds them.
  if (typeof a === 'number' && typeof b === 'number') return a !== a && b !== b;

  // Nullish: equal only if both are null/undefined (a === b already caught both-undefined etc.).
  if (a == null || b == null) return a == null && b == null;

  const ta = typeof a;
  if (ta !== typeof b) {
    // A twin whose C# conversion from a number passes it through (`Space`) holds a literal as the bare number, so a
    // number against such a value is that literal: `default(Space) == 0`.
    const [bare, held] = ta === 'number' ? [a, b] : [b, a];
    const twin = typeof held === 'object' ? (held as { constructor?: { $fromNumber?: (value: number) => unknown } }).constructor : undefined;
    return typeof bare === 'number' && typeof twin?.$fromNumber === 'function' && equals(held, twin.$fromNumber(bare));
  }

  // Non-objects that aren't `===` are not equal (e.g. 1 vs 2, "a" vs "b", 1n vs 2n).
  if (ta !== 'object') return false;

  // A list or an array that went into `object` compares by reference, as .NET's do, and an anonymous object
  // never equals a value of another type that has the same members, a value held as data included (#742, #954).
  if (isReference(a) || isReference(b)) return false;
  if (isAnonymous(a) !== isAnonymous(b)) return false;

  // Compat value types expose their own structural equality (Decimal, DateTime, TimeSpan, DateOnly,
  // TimeOnly, DateTimeOffset). Delegate to it.
  const aEq = (a as { equals?: unknown }).equals;
  if (typeof aEq === 'function') return (aEq as (o: unknown) => boolean).call(a, b);

  // Value tuples are arrays — compare element-wise.
  const aArr = Array.isArray(a);
  const bArr = Array.isArray(b);
  if (aArr || bArr) {
    if (!aArr || !bArr) return false;
    if (a.length !== b.length) return false;
    for (let i = 0; i < a.length; i++) {
      if (!equals(a[i], b[i])) return false;
    }
    return true;
  }

  // Plain objects (records / structs / anonymous types): same own keys, each member equal.
  const ao = a as Record<string, unknown>;
  const bo = b as Record<string, unknown>;
  const ak = Object.keys(ao);
  const bk = Object.keys(bo);
  if (ak.length !== bk.length) return false;
  for (const k of ak) {
    if (!Object.prototype.hasOwnProperty.call(bo, k)) return false;
    if (!equals(ao[k], bo[k])) return false;
  }
  return true;
}

/**
 * An instance `value.Equals(other)` whose receiver may be null, an anonymous object's: refused as .NET
 * refuses a call through null, after the argument was evaluated, then compared as `same` compares, the
 * comparison its type compares by. `same` is null where the compiler knows the other value is of another
 * type (a tuple or an anonymous object of other element or member types, which the browser holds as the
 * same array or plain object), which .NET finds unequal before it reads a member.
 */
export function equalsInstance(
  value: unknown,
  other: unknown,
  same: ((a: unknown, b: unknown) => boolean) | null = equals,
): boolean {
  receiver(value);
  return same !== null && same(value, other);
}

/**
 * The method group `value.Equals` of a value the browser holds as data, `Func<object, bool> same =
 * color.Equals`: a delegate over the value as it is when the delegate is made, comparing as
 * {@link equals} does, or as `same` does where the compiler hands the comparison the value's type
 * compares by: a tuple holding an array compares that element by reference, and an anonymous object
 * compares only with one of its own members (`utils/key-equality.ts`). The compiler passes the
 * receiver here, so it is read once, where C# copies it into the delegate: a receiver that is a call
 * runs once, and a local reassigned afterwards leaves the delegate holding the value it was made with.
 * The receiver is a value type's or an anonymous object the compiler made, never null, so there is no
 * refusal.
 */
export function equalsGroup(
  value: unknown,
  same: (a: unknown, b: unknown) => boolean = equals,
): (other: unknown) => boolean {
  return (other) => same(value, other);
}
