/**
 * A value's own text: what its `ToString()` writes in the culture in force, which is what .NET writes for `{0}`, `$"{x}"`,
 * `"v=" + x` and `x.ToString()` alike (#454). `format.ts` writes one in a format, and brings the pictures, the currencies and
 * the exact digits of a double, which a page that writes a count has no use for (#3045).
 *
 * What JavaScript has of its own is written here, and any other value is asked for its text ({@link TEXT}).
 */
import { activeFormatLocale, cultureFormat, inInvariantCulture, inTheCultureInForce, symbols } from './format-culture';
import { heldIn, heldText, isAnArray, isReference } from './marks';
import { answers, NUMBER, TEXT } from './protocols';
import { double, single } from './real-text';
import { isPair } from './tuples';

/** Which C# number a JavaScript number stands for, by the name of its .NET type. A number cannot
 * say it is a double, a single or an int, so whoever knows passes it: the compiler, from the static
 * type, at every call it writes. A float's digits are not the double's (#378), an integer rounds a
 * formatted half away from zero where a double rounds it to even (#393), and only an integer takes
 * `D`, `X` and `B` (#455). A value whose type did not travel (one typed as an object, a generic) is
 * `unknown`, and read by what it holds. A long and a decimal say what they are on their own, as a
 * BigInt and a Decimal. */
export type NumberKind = 'unknown' | 'double' | 'single' | IntegerKind;

/** An integer that travels as a JavaScript number. Its width is what `X` and `B` write a negative
 * one at, as its two's complement: `((short)-1).ToString("X")` is `FFFF`, an int's is `FFFFFFFF`
 * (#445), and a `nint`'s is the platform's, sixteen F's on the 64-bit hosts .NET serves from (#455).
 * An unsigned one is never negative, and its bits are its digits. */
export type IntegerKind =
  | 'sbyte'
  | 'byte'
  | 'int16'
  | 'uint16'
  | 'int32'
  | 'uint32'
  | 'nint'
  | 'nuint';

/** Whether a number of `kind` is an integer. */
export function isInteger(kind: NumberKind): kind is IntegerKind {
  return kind !== 'unknown' && kind !== 'double' && kind !== 'single';
}

/**
 * The text of a value C# gives no format, which the compiler writes for a hole, a concatenation and a `ToString()`.
 *
 * @param kind A number's .NET type, where the compiler knows it ({@link NumberKind}).
 * @param invariant In the invariant culture, whoever reads the page: what `ToString(CultureInfo.InvariantCulture)` asks for.
 */
export function plain(value: unknown, kind: NumberKind = 'unknown', invariant = false): string {
  return invariant ? inInvariantCulture(() => ownText(value, kind)) : ownText(value, kind);
}

/**
 * A number is the shortest text that reads back, in .NET's notation (1E+21, which toLocaleString never writes), in the
 * culture's symbols and with no grouping, a float in its own digits; a negative integer's minus sign is the culture's (sv-SE
 * writes U+2212); a date is its type's own pattern. `String(v)` was the old answer and it is invariant, so the one shape
 * everybody writes was the one that quietly disagreed with the server.
 */
function ownText(value: unknown, kind: NumberKind): string {
  if (value === null || value === undefined) return '';
  if (typeof value === 'string') return value;
  if (typeof value === 'number') return shortest(value, kind);
  // A long: all of its digits, in the culture's minus sign.
  if (typeof value === 'bigint') return inCulture(value.toString());
  if (typeof value === 'boolean') return value ? 'True' : 'False';
  // A number held with its type: one of string.Format's, or a boxed float, which writes its own digits (#768).
  if (answers(value, NUMBER)) return shortest(value[NUMBER].value, value[NUMBER].kind);
  if (answers(value, TEXT)) return value[TEXT](null);
  // The `ToString()` of any other is handed no culture, so it writes in the one in force, in an invariant conversion too:
  // `string.Format(CultureInfo.InvariantCulture, "{0}", point)` in Portuguese is `Point { X = 1, Y = 2,5 }`.
  return inTheCultureInForce(() => unformatted(value));
}

/** What a value that takes no format writes: the text its type told where it became an object, and else what it holds, a
 * tuple's items or a pair's halves. */
function unformatted(value: unknown): string {
  const told = heldText(value);
  if (told !== undefined) return told;
  if (isPair(value)) return pairText(value);
  if (Array.isArray(value)) return isReference(value) ? ANY_COLLECTION : tupleText(value);
  if (isUntoldCollection(value)) return ANY_COLLECTION;
  // A ToString may answer null, which is no text.
  return typeof value === 'object' ? ((value as object).toString() ?? '') : String(value);
}

/** The text of a collection nobody told the type of, by the interface every one is: never its items. */
const ANY_COLLECTION = 'System.Collections.IEnumerable';

/** Whether `value` is a set, a dictionary, a query or the platform's bytes, which write no text of their own. */
function isUntoldCollection(value: unknown): boolean {
  if (typeof value !== 'object' || value === null) return false;
  return ArrayBuffer.isView(value) || (Symbol.iterator in value && value.toString === Object.prototype.toString);
}

/**
 * The text of a value held as an interface of a collection's, `IReadOnlyList<int>` or `IEnumerable<string>`, which says
 * no type: the one it was told where it was given (#2987), a class of the app's own by its `toString`, and any other,
 * an array, a set or a query, by the interface it is.
 */
export function collectionText(value: unknown): string {
  if (value === null || value === undefined) return '';
  return isAnArray(value) ? (heldText(value) ?? ANY_COLLECTION) : plain(value);
}

/**
 * The shortest digits that read back as the value, in .NET's notation (1E+21, -0), with the
 * active culture's decimal separator and signs (sv-SE writes `−1,5` and `1E−05`, with the minus
 * its data spells, and `ar` writes `1E\u200e+21`): what `G` and `R` write, and the text of a
 * number with no specifier at all. An integer is its digits, and a zero has no sign: `-1 / 2`
 * truncates to -0 in JavaScript, which only a double's text keeps, and to 0 in C#.
 */
export function shortest(value: number, kind: NumberKind): string {
  if (!Number.isFinite(value)) return nonFinite(value);
  if (isInteger(kind)) return inCulture(String(value));
  return inCulture(kind === 'single' ? single(value) : double(value));
}

/**
 * A double's infinities and NaN are words, not digits: the culture's own symbols (`∞`, and the
 * invariant culture's `Infinity` and `NaN`), from its data, or as `Intl` writes them in a culture
 * whose data did not travel.
 */
function nonFinite(value: number): string {
  const data = cultureFormat();
  if (data === null) return new Intl.NumberFormat(activeFormatLocale()).format(value);
  const number = data.numberFormat;
  if (Number.isNaN(value)) return number.nanSymbol;
  return value > 0 ? number.positiveInfinitySymbol : number.negativeInfinitySymbol;
}

/** A number's invariant text (`-1.5E+21`) in the culture's symbols: its point, its minus signs
 * and the plus of its exponent. The text has at most one of each but the minus. */
export function inCulture(text: string): string {
  const { decimal, minus, plus } = symbols();
  if (decimal === '.' && minus === '-' && plus === '+') return text;
  return text.replace('.', decimal).replace(/-/g, minus).replace('+', plus);
}

/**
 * What the type says of a value that the value cannot, where the compiler writes it into text: a
 * number's kind (a float's own digits, an integer's unsigned zero), or a function that writes a value
 * nothing here can read (an enum's member name, a data twin's own record text, a tuple's and an
 * anonymous object's own text). A `Curve`'s points are floats, `'single'`, and a float writes the
 * single's own digits, `0.2` where the double under it reads `0.20000000298023224` (#518). A value
 * that says nothing (`null`, or no entry at all) is written from what it holds, a number as a double.
 */
export type Printed = NumberKind | ((value: any) => string);

/**
 * A member a record's text prints: its C# name, read under its twin's name (the name with its first
 * letter lowered, as `TwinName` names it), with what its type says ({@link Printed}).
 */
export type PrintedMember = string | readonly [string, Printed];

/** A value written as a concatenation writes it (#454), by what its type says ({@link Printed}). */
export function printed(value: unknown, how: Printed | null | undefined): string {
  return typeof how === 'function' ? how(heldIn(value)) : plain(value, how ?? undefined);
}

/**
 * The text .NET writes for a record, `Name { A = 1, B = x }` as `PrintMembers` lists it: the members
 * .NET prints, in its order, each written as a concatenation writes it (#454), a number in the
 * culture in force, a null as nothing, a bool as `True`. A record the browser holds as a class and one
 * it holds as plain data (`[TwinIsData]`, whose own string would be `[object Object]`) both write it
 * here, from the same members the compiler writes for its `ToString` method group
 * ({@link recordTextGroup}). An anonymous object's text is a record's with no name, `{ A = 1, B = x }`
 * and `{ }`, as the `ToString` C# writes for an anonymous type has it: the compiler passes an empty
 * name for one. A null value is the empty string, as `$"{value}"` is.
 */
export function recordText(value: unknown, name: string, members: readonly PrintedMember[]): string {
  if (value === null || value === undefined) return '';
  const body = members.length === 0 ? '{ }' : `{ ${membersText(value, members)} }`;
  return name === '' ? body : `${name} ${body}`;
}

/** The members alone of a {@link recordText}, `A = 1, B = x`, which a `PrintMembers` of the app's own is written beside. */
export function membersText(value: unknown, members: readonly PrintedMember[]): string {
  const data = value as Record<string, unknown>;
  return members
    .map((member) => {
      const [label, how] = typeof member === 'string' ? [member, undefined] : member;
      return `${label} = ${printed(data[label.charAt(0).toLowerCase() + label.slice(1)], how)}`;
    })
    .join(', ');
}

/**
 * The text .NET writes for a value tuple, `(1, a)` as `ValueTuple.ToString` writes it (#762): each
 * element as its own `ToString` writes it in the culture in force, a null one as nothing, between
 * parentheses and separated by `, `. A tuple is an array here, whose own string is JavaScript's
 * `1,a`, and one of eight elements or more is ONE array, which .NET nests in `Rest` and writes flat.
 * The compiler hands what each element's type says ({@link Printed}), in order, up to the last that
 * says anything. A null value, an empty `Nullable` tuple, is the empty string.
 */
export function tupleText(value: unknown, elements: readonly (Printed | null)[] = []): string {
  if (value === null || value === undefined) return '';
  return `(${(value as readonly unknown[]).map((item, at) => printed(item, elements[at])).join(', ')})`;
}

/**
 * The method group `value.ToString` of a value tuple, `Func<string> text = pair.ToString`: a delegate
 * writing the {@link tupleText} of the value as it is when the delegate is made, which the compiler
 * passes here, so it is read once, where C# copies it into the delegate.
 */
export function tupleTextGroup(value: unknown, elements: readonly (Printed | null)[] = []): () => string {
  return () => tupleText(value, elements);
}

/**
 * The text .NET writes for a `KeyValuePair`, `[key, value]`, each half as a concatenation writes it,
 * a null one as nothing, by what its type says ({@link Printed}). An empty `Nullable` one writes nothing.
 */
export function pairText(value: unknown, parts: readonly (Printed | null)[] = []): string {
  if (value === null || value === undefined) return '';
  const pair = value as { readonly key: unknown; readonly value: unknown };
  return `[${printed(pair.key, parts[0])}, ${printed(pair.value, parts[1])}]`;
}

/** The delegate of a `KeyValuePair`'s `ToString` method group: {@link pairText} of the value it was made with. */
export function pairTextGroup(value: unknown, parts: readonly (Printed | null)[] = []): () => string {
  return () => pairText(value, parts);
}

/**
 * The method group `value.ToString` of a value the browser holds as data, `Func<string> text =
 * curve.ToString`: a delegate writing the {@link recordText} of the value as it is when the delegate
 * is made, over the members a call writes. The compiler passes the receiver here, so it is read once,
 * where C# copies it into the delegate.
 */
export function recordTextGroup(
  value: unknown,
  name: string,
  members: readonly PrintedMember[],
): () => string {
  return () => recordText(value, name, members);
}

/**
 * The method group `value.ToString` of a value whose text the compiler writes from its type, where no
 * group of its own writes it (an enum's member name, an array's or a list's type name): a delegate
 * writing `write` of the value as it is when the delegate is made, which the compiler passes here, so it
 * is read once, where C# copies it into the delegate, and refused there when it is null (#913).
 */
export function textGroup(value: unknown, write: (value: any) => string): () => string {
  return () => write(value);
}

/** A text in a field of `|alignment|` characters, as `{x,5}` writes it: a positive width aligns right, a negative left. */
export function aligned(result: string, alignment?: number): string {
  if (alignment) {
    const width = Math.abs(alignment);
    if (result.length < width) {
      const padding = ' '.repeat(width - result.length);
      return alignment > 0 ? padding + result : result + padding;
    }
  }

  return result;
}
