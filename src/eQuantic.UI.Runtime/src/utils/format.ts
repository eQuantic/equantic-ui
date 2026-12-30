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

/** `string.Format(template, args)` over an array handed whole, a null one refused by its name (#2852), in the
 * invariant culture where `invariant` says so. */
export function stringFormatArray(template: string, args: readonly unknown[] | null, invariant = false): string {
  if (invariant) return inInvariantCulture(() => stringFormatArray(template, args));
  // A null template is .NET's ArgumentNullException, by its parameter's name: read through null, it
  // was a NullReferenceException.
  if (template == null) throw exception('System.ArgumentNullException', "Value cannot be null. (Parameter 'format')");
  if (args == null) throw exception('System.ArgumentNullException', "Value cannot be null. (Parameter 'args')");
  return template.replace(
    /\{\{|\}\}|\{(\d+)(?:,(-?\d+))?(?::([^}]*))?\}/g,
    (m, idx, width, spec) => {
      if (m === '{{') return '{';
      if (m === '}}') return '}';
      // A placeholder past the values is .NET's FormatException, where it was written as nothing.
      if (Number(idx) >= args.length) throw exception('System.FormatException', FORMAT_INDEX);
      const v = args[Number(idx)];
      // `{0,5}` aligns what the placeholder writes; it was left in the text as written.
      const alignment = width != null ? Number(width) : undefined;
      return format(v, spec ?? null, alignment);
    },
  );
}
