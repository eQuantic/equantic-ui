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
 * This is the front door of a FORMAT: a number's is written by `number-text.ts`, and any other value is asked for its text
 * ({@link TEXT}), so it names no type (#3044). A value C# gives no format writes its own text, in `plain-text.ts`, and a page
 * that gives none never reaches this file (#3045).
 *
 * Every formatter reads the ACTIVE format culture, and a page with none installed is in the
 * invariant culture: it used to pass `undefined` to `Intl`, which is "whatever locale the browser is
 * in", so a pt-BR request rendered "1,234.50" on a US laptop and "1.234,50" on a Brazilian one, from
 * the same server response.
 */

import { exception } from './exceptions';
import { inInvariantCulture } from './format-culture';
import { numberText } from './number-text';
import { aligned, plain, type NumberKind } from './plain-text';
import { answers, NUMBER, TEXT, type TypedNumber } from './protocols';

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
  return aligned(invariant ? inInvariantCulture(() => textOf(value, spec, of)) : textOf(value, spec, of), alignment);
}

/** A value's text in a format, or its own ({@link plain}) where it is given none. */
function textOf(value: unknown, format: string | null, kind: NumberKind): string {
  if (format === null || value === null || value === undefined) return plain(value, kind);
  if (typeof value === 'number' || typeof value === 'bigint') return numberText(value, format, kind);
  if (answers(value, NUMBER)) return numberText(value[NUMBER].value, format, value[NUMBER].kind);
  // What takes no format writes its own text, as a value that is not IFormattable does in .NET.
  return answers(value, TEXT) ? value[TEXT](format) : plain(value, kind);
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
