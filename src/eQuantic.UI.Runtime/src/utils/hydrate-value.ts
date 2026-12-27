import { long } from './long';
import { adoptMember } from './adopt-member';
import { answers, RESTORE } from './protocols';

/**
 * Coerce a value arriving from SSR state (or any server payload) so it matches the runtime type of
 * the field it is being assigned to.
 *
 * Values that JavaScript cannot represent natively cross the wire as strings (the `EqJson` protocol:
 * `decimal` -> string, `long`/`ulong` -> string). The transpiled state class initializes such fields
 * with the compat type as their default (`dec("0")`, `0n`), so the *existing* value tells us what the
 * incoming value should become. This keeps `decimal`/`long` fields exact after hydration without the
 * runtime needing any compile-time type metadata — and never touches genuine string/number fields,
 * whose defaults are plain strings/numbers. A value of a class restores one of its own from what arrived
 * ({@link RESTORE}), so the state's own value brings the type and nothing here names one (#3044).
 *
 * @param current  the field's current value (its default, set by the state constructor)
 * @param incoming the value parsed from the SSR/server JSON
 */
export function hydrateValue(current: unknown, incoming: unknown): unknown {
  if (incoming == null) return incoming;

  // A decimal, a date, a duration, a dictionary: the field's own value reads the form its type is written in.
  if (answers(current, RESTORE)) return current[RESTORE](incoming);

  // A NUMBER field fed a numeric string: EqJson writes Int64 as a string (so values beyond 2^53
  // survive the wire), but a `long` the transpiler typed as `number` must not end up holding a
  // string — later arithmetic would silently concatenate.
  if (typeof current === 'number' && typeof incoming === 'string') {
    const parsed = Number(incoming);
    return Number.isFinite(parsed) ? parsed : current;
  }

  // long/ulong field: restore the BigInt from its string (or number) representation.
  if (
    typeof current === 'bigint' &&
    (typeof incoming === 'string' || typeof incoming === 'number')
  ) {
    return long(incoming);
  }

  // Record/struct field: SSR sends the value as a plain JSON object, which loses the class prototype
  // (so its instance methods and `instanceof` would be gone). Rebuild it on the right prototype, taken
  // from the field's default (a record instance), and hydrate each member recursively using the
  // default's corresponding member as the witness — so nested records and compat-typed members (a
  // Decimal/DateTime inside the record) are restored too. Plain objects (anonymous types) keep the
  // `Object.prototype` and are left untouched; arrays are handled by their element witnesses.
  if (
    typeof current === 'object' &&
    current !== null &&
    !Array.isArray(current) &&
    typeof incoming === 'object' &&
    !Array.isArray(incoming)
  ) {
    const proto = Object.getPrototypeOf(current);
    if (proto && proto !== Object.prototype) {
      // What the wire does not carry stays as the value the page built holds it (#590).
      const rebuilt = Object.assign(Object.create(proto) as object, current);
      const witness = current as Record<string, unknown>;
      for (const key of Object.keys(incoming as Record<string, unknown>)) {
        adoptMember(
          rebuilt,
          key,
          hydrateValue(witness[key], (incoming as Record<string, unknown>)[key]),
        );
      }
      return rebuilt;
    }
  }

  return incoming;
}
