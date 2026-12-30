/**
 * C#-style formatting, resolved against the CULTURE the app is running in (Track L D7/D13).
 *
 * The rule the formatter exists to keep: a value written as text in C# — `{0:N2}`, `$"{x}"`, `"v=" + x`,
 * `d.ToString()` — must read the same on the server and in the browser. The server has real .NET;
 * here a text is drawn by hand from the culture's own `NumberFormatInfo` and `DateTimeFormatInfo`,
 * which the server writes from .NET and hands every page (`CultureFormat`, #471), and from `Intl` for a
 * culture whose data did not travel. Anything outside what is pinned is refused where the developer can
 * see it, never approximated at runtime.
 *
 * This is the front door. It writes what JavaScript has of its own, a number by `number-text.ts`, and asks
 * any other value for its text ({@link TEXT}): it named the decimal, the four dates, the duration and the
 * enums to recognise them, so a page that wrote an `int` downloaded them all (#3044).
 *
 * Every formatter reads the ACTIVE format culture, and a page with none installed is in the
 * invariant culture: it used to pass `undefined` to `Intl`, which is "whatever locale the browser is
 * in", so a pt-BR request rendered "1,234.50" on a US laptop and "1.234,50" on a Brazilian one, from
 * the same server response.
 */

import { exception } from './exceptions';
import { inInvariantCulture, inTheCultureInForce } from './format-culture';
import { numberText, type NumberKind } from './number-text';
import { answers, NUMBER, TEXT, type TypedNumber } from './protocols';
import { isPair, isTuple } from './tuples';

/**
 * A number on its way into `string.Format`, whose arguments are objects in C#: boxed with its kind,
 * which the formatter reads and nothing else ever sees. Anywhere else a boxed number is the plain
 * number, and its kind is lost (#378).
 */
export class FormatNumber implements TypedNumber {
  constructor(
    readonly value: number,
    readonly kind: NumberKind,
  ) {}

  get [NUMBER](): TypedNumber {
    return this;
  }
}

/** Boxes a number of the given kind for `string.Format`. Null stays null, and a boxed float says its own kind. */
export function asNumber(value: number | null | undefined, kind: NumberKind): unknown {
  return typeof value === 'number' ? new FormatNumber(value, kind) : value;
}

/**
 * @param value The value to format
 * @param format The format string (e.g. "C2", "N0", "yyyy-MM-dd"); none, or an empty one, is the
 *   value's own text, as its `ToString()` writes it in the culture in force
 * @param alignment Optional alignment width
 * @param invariant Format against the INVARIANT culture rather than the active one — what
 *   `ToString(CultureInfo.InvariantCulture)` asks for, and the shape a number written for a
 *   machine (a CSS length, a key, a wire value) has to keep whoever is reading the page.
 * @param kind A number's .NET type, where the compiler knows it ({@link NumberKind}).
 */
export function format(
  value: any,
  format: string | null,
  alignment?: number,
  invariant?: boolean,
  kind?: NumberKind,
): string {
  const spec = format || null;
  const of = kind ?? 'unknown';
  // Nothing is still aligned: `$"[{n,4}]"` is "[    ]" for a null n.
  return pad(invariant ? inInvariantCulture(() => textOf(value, spec, of)) : textOf(value, spec, of), alignment);
}

/**
 * A value's text, in a format or, with none, its own: what its `ToString()` writes in the culture in force, which
 * is what .NET writes for `{0}`, `$"{x}"`, `"v=" + x` and `x.ToString()` alike (#454). A number is
 * the shortest text that reads back, in .NET's notation (1E+21, which toLocaleString never writes),
 * in the culture's symbols and with no grouping, a float in its own digits; a negative integer's
 * minus sign is the culture's (sv-SE writes U+2212); a date is its type's own pattern. `String(v)`
 * was the old answer and it is invariant, so the one shape everybody writes was the one that quietly
 * disagreed with the server.
 */
function textOf(value: unknown, format: string | null, kind: NumberKind): string {
  if (value === null || value === undefined) return '';
  if (typeof value === 'number' || typeof value === 'bigint') return numberText(value, format, kind);
  if (typeof value === 'boolean') return value ? 'True' : 'False';
  // A number held with its type: one of string.Format's, or a boxed float, which writes its own digits (#768).
  if (answers(value, NUMBER)) return numberText(value[NUMBER].value, format, value[NUMBER].kind);
  if (answers(value, TEXT)) return value[TEXT](format);
  // What takes no format writes its own text, as a value that is not IFormattable does in .NET.
  if (typeof value === 'string') return value;
  if (isPair(value)) return pairText(value);
  if (isTuple(value)) return tupleText(value);
  // Its `ToString()` is handed no culture, so it writes in the one in force, in an invariant conversion too:
  // `string.Format(CultureInfo.InvariantCulture, "{0}", point)` in Portuguese is `Point { X = 1, Y = 2,5 }`.
  return inTheCultureInForce(() => String(value));
}

/**
 * What the type says of a value that the value cannot, where the compiler writes it into text: a
 * number's kind (a float's own digits, an integer's unsigned zero), or a function that writes a value
 * the formatter cannot read (an enum's member name, a data twin's own record text, a tuple's and an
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
  return typeof how === 'function' ? how(value) : format(value, null, undefined, undefined, how ?? undefined);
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
  const data = value as Record<string, unknown>;
  const written = members.map((member) => {
    const [label, how] = typeof member === 'string' ? [member, undefined] : member;
    return `${label} = ${printed(data[label.charAt(0).toLowerCase() + label.slice(1)], how)}`;
  });
  const body = written.length === 0 ? '{ }' : `{ ${written.join(', ')} }`;
  return name === '' ? body : `${name} ${body}`;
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

/** Text in a field of `|alignment|` characters: a positive width aligns right, a negative left. */
function pad(result: string, alignment?: number): string {
  if (alignment) {
    const width = Math.abs(alignment);
    if (result.length < width) {
      const padding = ' '.repeat(width - result.length);
      return alignment > 0 ? padding + result : result + padding;
    }
  }

  return result;
}

const FORMAT_INDEX =
  'Index (zero based) must be greater than or equal to zero and less than the size of the argument list.';

/**
 * .NET `string.Format(template, ...args)`. Substitutes `{i}` / `{i:spec}` placeholders (the latter via
 * {@link format}, so `{0:F2}` formats arg 0 to 2 decimals) and unescapes `{{`/`}}` to `{`/`}`. Mirrors
 * the interpolation path (`$"{x:F2}"`), which already uses `format`.
 */
export function stringFormat(template: string, ...args: unknown[]): string {
  return stringFormatArray(template, args);
}

/** `string.Format(CultureInfo.InvariantCulture, template, …)`: every placeholder written in the
 * invariant culture, whoever reads the page (#377). */
export function stringFormatInvariant(template: string, ...args: unknown[]): string {
  return stringFormatArray(template, args, true);
}

const UNCLOSED = 'Format item ends prematurely.';

/** What .NET says of a composite format it cannot read, where it stopped reading. */
const malformed = (at: number, reason: string): Error =>
  exception(
    'System.FormatException',
    `Input string was not in a correct format. Failure to parse near offset ${at}. ${reason}`,
  );

const isDigit = (c: string): boolean => c >= '0' && c <= '9';

/** `string.Format(template, args)` over an array handed whole, a null one refused by its name (#2852), in the
 * invariant culture where `invariant` says so. The template is read as .NET reads it, once and left to right:
 * `{{` and `}}` are braces, and a hole is `{index,width:specifier}`, with spaces after the comma and after either
 * number (#3312). One it cannot read throws where the page runs it and not at the build, a constant one included,
 * since it is the FormatException the C# throws, which the page may catch as it does. */
export function stringFormatArray(template: string, args: readonly unknown[] | null, invariant?: boolean): string {
  let text = '';
  writeFormat(template, args, invariant, (part) => (text += part));
  return text;
}

/** The same, each text and each hole handed to `write` as it is read: what is written before a hole that throws stays written,
 * as `StringBuilder.AppendFormat` leaves it. */
export function writeFormat(
  template: string,
  args: readonly unknown[] | null,
  invariant: boolean | undefined,
  write: (text: string) => void,
): void {
  if (invariant) return inInvariantCulture(() => writeFormat(template, args, false, write));
  // A null template is .NET's ArgumentNullException, by its parameter's name: read through null, it
  // was a NullReferenceException.
  if (template == null) throw exception('System.ArgumentNullException', "Value cannot be null. (Parameter 'format')");
  if (args == null) throw exception('System.ArgumentNullException', "Value cannot be null. (Parameter 'args')");
  let at = 0;
  const next = (): string => {
    if (++at >= template.length) throw malformed(at, UNCLOSED);
    return template[at];
  };
  for (;;) {
    const from = at;
    while (at < template.length && template[at] !== '{' && template[at] !== '}') at++;
    if (at > from) write(template.slice(from, at));
    if (at === template.length) return;
    const brace = template[at];
    let c = next();
    if (c === brace) {
      write(c);
      at++;
      continue;
    }
    if (brace === '}') throw malformed(at, 'Unexpected closing brace without a corresponding opening brace.');
    // A number, and the spaces .NET lets stand after one.
    const read = (): number => {
      if (!isDigit(c)) throw malformed(at, 'Expected an ASCII digit.');
      let n = 0;
      do {
        n = n * 10 + Number(c);
        c = next();
      } while (isDigit(c) && n < 1_000_000);
      while (c === ' ') c = next();
      return n;
    };
    const index = read();
    let width = 0;
    let spec: string | null = null;
    if (c === ',') {
      do c = next();
      while (c === ' ');
      const left = c === '-';
      if (left) c = next();
      width = left ? -read() : read();
    }
    if (c === ':') {
      const start = at + 1;
      do {
        c = next();
        if (c === '{') throw malformed(at, UNCLOSED);
      } while (c !== '}');
      spec = template.slice(start, at);
    }
    if (c !== '}') throw malformed(at, UNCLOSED);
    at++;
    // A hole past the values is refused once it is read whole, and what stands before it has been formatted.
    if (index >= args.length) throw exception('System.FormatException', FORMAT_INDEX);
    write(format(args[index], spec, width));
  }
}
