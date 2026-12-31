/**
 * A value C# boxed into `object`, `ValueType`, `Enum` or an interface whose .NET type the browser cannot read from
 * the value itself (#552, #768, #954, #2499, #3169, #3382): an enum member, held as its camelCase key (or its number, for a flags
 * enum), a float, held as a number, a char, held as a string of one character, and a Guid, held as its text. Boxed as itself, a member
 * was a string of its name, a float printed a double's digits, a member of another enum spelled the same was that member, and a char
 * and a Guid were the text of them: equal to it, under it in a dictionary and in its place in an order.
 *
 * The box carries the type, so it answers `Equals`, `GetHashCode` and `ToString` as .NET's boxed value does, an
 * unboxing to anything but its own type (or, for an enum, its underlying type) is refused, and JSON writes the
 * value it holds, so the wire does not move. An int and a double, a long and a ulong held as `object` stay one kind each:
 * boxing every number would cost every `object` of an app. A value tuple and a pair, arrays here, are boxed item by item,
 * an array of their own whose items carry their types (`utils/tuples.ts`).
 */
import {
  hold,
  isDefined as definedIn,
  name as nameIn,
  numberOf,
  text as enumText,
  underlying,
  unbox as unboxNumber,
  values as valuesOf,
  type EnumShape,
  type EnumValue,
} from './enums';
import { exception } from './exceptions';
import { guidText } from './guid';
import { hash } from './hash';
import { BOXED } from './marks';
import { NUMBER, TEXT, type TypedNumber } from './protocols';
import { single } from './real-text';
import { heldType, holds } from './unboxing';

/** The type name a boxed float carries, .NET's own. */
export const SINGLE = 'System.Single';

/** The type name a boxed char carries. */
export const CHAR = 'System.Char';

/** The type name a boxed Guid carries. */
export const GUID = 'System.Guid';

/** An enum member, a float, a char or a Guid held as `object`, with its type. */
export class Boxed {
  constructor(
    /** What the browser holds for the value unboxed: a member's key or number, the float's number, the char, or the Guid's text. */
    readonly value: unknown,
    /** The .NET type's full name, which an unboxing and an equality compare. */
    readonly type: string,
    /** The enum's shape, which writes its text and gives its number; none for a float, a char and a Guid. */
    readonly shape?: EnumShape,
  ) {}

  /** The tag a module below the box reads it by (`utils/marks.ts`). */
  get [BOXED](): boolean {
    return true;
  }

  /** `Equals(object)`: a box of the same type holding the same value; a float's NaN equal to itself, as .NET's. */
  equals(other: unknown): boolean {
    if (!(other instanceof Boxed) || other.type !== this.type) return false;
    return other.value === this.value || (Number.isNaN(this.value) && Number.isNaN(other.value));
  }

  /** `GetHashCode()`: the hash the value has unboxed, an enum's being its underlying value's. */
  getHashCode(): number {
    if (this.shape === undefined) return hash(this.value);
    return hash(numberOf(this.value, this.shape));
  }

  /** `ToString()` in the invariant culture, for a caller that is no formatter; the formatter writes it in the culture in force. */
  toString(): string {
    if (this.shape !== undefined) return enumText(this.value, this.shape);
    return this.type === SINGLE ? single(this.value as number) : (this.value as string);
  }

  /** A boxed float is a number of its type to the formatter, which writes a member, a char and a Guid by {@link TEXT} (#768). */
  get [NUMBER](): TypedNumber | undefined {
    return this.type === SINGLE ? { value: this.value as number, kind: 'single' } : undefined;
  }

  /** A member's name, or the format its enum takes, and a Guid in the format it takes. A char takes any format and writes itself. */
  [TEXT](format: string | null): string {
    if (this.type === GUID) return guidText(this.value as string, format);
    return this.shape === undefined ? this.toString() : enumText(this.value, this.shape, format);
  }

  /**
   * What an order reads (`<`, `>`, a sort by a key held as `IComparable`): the number, a member's by its value, and a
   * char, whose text is its code unit. It read the text, so a sort put 10 before 9. Joined to a text it is still its text.
   */
  [Symbol.toPrimitive](hint: string): string | EnumValue {
    return hint === 'number' ? (unboxed(this) as string | EnumValue) : this.toString();
  }

  /** What JSON writes: the value itself, as it was written before it was boxed. */
  toJSON(): unknown {
    return this.value;
  }
}

/** A boxing conversion of an enum member (with its shape), a float, a char or a Guid: null stays null, and a box stays itself. */
export function box(value: unknown, type: string, shape?: EnumShape): unknown {
  if (value == null || value instanceof Boxed) return value;
  return new Boxed(value, type, shape);
}

/**
 * An unboxing to a primitive value type (`(float)o`, `(int)o`): a box gives what it holds when it holds that
 * type, and an enum's box gives its number to the enum's underlying type, as the runtime unboxes it; anything
 * else in a box is refused with .NET's InvalidCastException. A null is refused with the NullReferenceException
 * .NET throws, unless the target is nullable. A value the browser never boxed (an int, a double, a text) is
 * refused when it cannot be the target's, as its kind, its fraction or its range shows (`utils/unboxing.ts`), and
 * passes as it is otherwise (#2488). A cast to `string` asks the same: a text, or a null, and nothing else (#3169).
 */
export function unbox(value: unknown, type: string, nullable = false): unknown {
  if (value == null) {
    if (nullable) return null;
    throw exception('System.NullReferenceException', 'Object reference not set to an instance of an object.');
  }
  if (!(value instanceof Boxed)) {
    if (holds(value, type)) return value;
    throw refused(heldType(value), type);
  }
  if (value.type === type) return value.value;
  if (value.shape !== undefined && underlying(value.shape) === type) return numberOf(value.value, value.shape);
  throw refused(value.type, type);
}

/**
 * The unboxing to a struct or a record struct of the app's (`(Point)o`), whose twin is a class: an instance of it
 * is the value, a null is refused unless the target is nullable, and anything else is refused with .NET's
 * InvalidCastException, where the twin handed it on as it was (#2488). Typed by the class it is handed, so a
 * member read off the value is the struct's to a twin that is type-checked.
 */
export function unboxTo<T>(value: unknown, type: abstract new (...args: never[]) => T, name: string): T;
export function unboxTo<T>(value: unknown, type: abstract new (...args: never[]) => T, name: string, nullable: boolean): T | null;
export function unboxTo<T>(value: unknown, type: abstract new (...args: never[]) => T, name: string, nullable = false): T | null {
  if (value == null) {
    if (nullable) return null;
    throw exception('System.NullReferenceException', 'Object reference not set to an instance of an object.');
  }
  if (value instanceof type) return value;
  throw refused(heldType(value), name);
}

/**
 * The unboxing to a value tuple or a pair (`((int, char))o`): `test` says whether the value is one of its items' types, and
 * `read` makes the tuple of what each item's box holds, where one is boxed. A null and a value of any other type are
 * refused as {@link unbox} refuses them (#3169).
 */
export function unboxTuple<T>(
  value: unknown,
  test: (held: unknown) => boolean,
  name: string,
  nullable = false,
  read?: (held: unknown) => T,
): T | null {
  if (value == null) {
    if (nullable) return null;
    throw exception('System.NullReferenceException', 'Object reference not set to an instance of an object.');
  }
  if (!test(value)) throw refused(heldType(value), name);
  return read === undefined ? (value as T) : read(value);
}

/**
 * Whether an item of a tuple that is unboxed may be one of `type`: its box says so. One in no box, from code that knows no type of it
 * (a type parameter's, a server's), is asked what the same value alone is asked, and a text whether it is a member's key.
 */
export function isItemOf(value: unknown, type: string, shape?: EnumShape): boolean {
  if (value instanceof Boxed) return value.type === type;
  if (shape === undefined) return holds(value, type);
  return typeof value === 'string' ? shape.keys?.includes(value) === true : holds(value, underlying(shape));
}

/** .NET's InvalidCastException for an unboxing of a value of type `held` to type `type`. */
export function refused(held: string, type: string): Error {
  return exception('System.InvalidCastException', `Unable to cast object of type '${held}' to type '${type}'.`);
}

/**
 * What a `Convert` of an `object` reads from a box: an enum member's number, through the enum's IConvertible,
 * and a float's own number, a char and a Guid as they are; anything else as it is.
 */
export function unboxed(value: unknown): unknown {
  if (!(value instanceof Boxed)) return value;
  if (value.shape === undefined) return value.value;
  return numberOf(value.value, value.shape);
}

/** Whether `value` is a box of the type named, which `is` asks of a value held as `object`. */
export function isBoxOf(value: unknown, type: string): value is Boxed {
  return value instanceof Boxed && value.type === type;
}

/** The box's number, read as the other enum's own when it has the same underlying type, or refused. */
function memberOf(given: Boxed, shape: EnumShape, name: string): string | EnumValue {
  if (given.type === name) return given.value as string | EnumValue;
  if (given.shape !== undefined && underlying(given.shape) === underlying(shape))
    return hold(numberOf(given.value, given.shape), shape);
  throw exception('System.InvalidCastException', `Unable to cast object of type '${given.type}' to type '${name}'.`);
}

/**
 * `(Tone)o`, the unboxing to an enum: its own box gives the member, and a box of another enum over the same
 * underlying type gives the member with its number, as the runtime unboxes it; any other box is refused, and
 * what is not a box goes to the enum's own unboxing, which takes a number and refuses the rest.
 */
export function unboxEnum(given: unknown, shape: EnumShape, name: string, nullable = false): string | EnumValue | null {
  if (nullable && given == null) return null;
  return given instanceof Boxed ? memberOf(given, shape, name) : unboxNumber(given, shape, name);
}

/**
 * `Enum.IsDefined(Type, object)`: a box of the enum asks for its member, a box of another type is refused in
 * .NET's words, and anything else is asked as the enum asks it: a string by its name, a number by its value.
 */
export function isDefined(given: unknown, shape: EnumShape, as: 'held' | 'number' | 'name' | 'object', type?: string): boolean {
  if (as === 'object' && given instanceof Boxed) return definedIn(sameEnum(given, type), shape, 'held');
  return definedIn(given, shape, as);
}

/** The box of a member held as `Enum`, or .NET's NullReferenceException for a call through null. */
function member(given: unknown): Boxed {
  if (given == null) throw exception('System.NullReferenceException', 'Object reference not set to an instance of an object.');
  return given as Boxed;
}

/**
 * `HasFlag(Enum)` where the value or the flag is held as `Enum`: whether every bit of the flag is set in the value,
 * a flag of another enum refused in .NET's words, and a null one too.
 */
export function hasFlag(given: unknown, flag: unknown): boolean {
  const held = member(given);
  if (flag == null) throw exception('System.ArgumentNullException', "Value cannot be null. (Parameter 'flag')");
  const asked = flag as Boxed;
  if (asked.type !== held.type)
    throw exception('System.ArgumentException', `The argument type, '${asked.type}', is not the same as the enum type '${held.type}'.`);
  const value = numberOf(held.value, held.shape!);
  const bits = numberOf(asked.value, asked.shape!);
  // Two numbers settle at 32 bits, where a uint's high bit is negative on one side of the test alone.
  return typeof value === 'bigint' ? (value & (bits as bigint)) === bits : (value & (bits as number)) === (Number(bits) | 0);
}

/**
 * `CompareTo(object)` of a member held as `Enum`, or of a member, a float, a char or a Guid whose argument is held in a box: by its
 * value, a null before it, a float's NaN before every number, a char by its code, a Guid by its text, whose digits stand in the order
 * .NET compares its fields, and another type's value refused.
 */
export function compareTo(given: unknown, other: unknown): number {
  const held = member(given);
  if (other == null) return 1;
  const type = other instanceof Boxed ? other.type : heldType(other);
  if (type !== held.type)
    throw exception(
      'System.ArgumentException',
      held.shape === undefined
        ? `Object must be of type ${held.type === GUID ? "GUID. (Parameter 'value')" : `${held.type.slice('System.'.length)}.`}`
        : `Object must be the same type as the enum. The type passed in was '${type}'; the enum type was '${held.type}'.`,
    );
  // A char answers the difference of the two codes, as `char.CompareTo` does.
  if (type === CHAR) return codeOf(held) - codeOf(other as Boxed);
  const value = unboxed(held) as EnumValue;
  const against = unboxed(other) as EnumValue;
  if (Number.isNaN(value) || Number.isNaN(against)) return Number(Number.isNaN(against)) - Number(Number.isNaN(value));
  return value < against ? -1 : value > against ? 1 : 0;
}

/** The code of the char a box holds. */
export function codeOf(held: Boxed): number {
  return (held.value as string).charCodeAt(0);
}

/** What a box holds, where the enum statics take only their own enum's box, in .NET's words otherwise. */
function sameEnum(given: Boxed, type: string | undefined): unknown {
  if (given.type !== type)
    throw exception(
      'System.ArgumentException',
      `Object must be the same type as the enum. The type passed in was '${given.type}'; the enum type was '${type}'.`,
    );
  return given.value;
}

/** `Enum.GetName(Type, object)`: a box of the enum gives the member it holds, and a box of another type is refused. */
export function name(given: unknown, shape: EnumShape, as: 'held' | 'number' | 'object', type?: string): string | null {
  if (as === 'object' && given instanceof Boxed) return nameIn(sameEnum(given, type), shape, 'held');
  return nameIn(given, shape, as);
}

/** `Enum.GetValues(Type)`, which answers an `Array` of boxed members; the generic overload answers them unboxed. */
export function values(shape: EnumShape, type?: string): unknown[] {
  const held = valuesOf(shape);
  return type === undefined ? held : held.map((value) => new Boxed(value, type, shape));
}
