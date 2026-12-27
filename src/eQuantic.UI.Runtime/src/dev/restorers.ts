import {
  DateOnly,
  dateOnlyRestorer,
  DateTime,
  DateTimeOffset,
  dateTimeOffsetRestorer,
  dateTimeRestorer,
  TimeOnly,
  timeOnlyRestorer,
  TimeSpan,
  timeSpanRestorer,
} from '../utils/datetime';
import { Decimal, decimalRestorer } from '../utils/decimal';
import { enumLongRestorer, enumRestorer, longRestorer, singleRestorer, type Restorer } from '../utils/hydrate-scalars';

/**
 * Every scalar's restorer, by the name a hot reload writes it as. A page's module names the ones it hydrates with and
 * the core knows of none (#3046); a document reload carries text, so the dev runtime, which no visitor downloads, keeps
 * the table that turns a name back into the function.
 */
const RESTORERS = {
  decimal: decimalRestorer,
  long: longRestorer,
  single: singleRestorer,
  dateTime: dateTimeRestorer,
  timeSpan: timeSpanRestorer,
  dateOnly: dateOnlyRestorer,
  timeOnly: timeOnlyRestorer,
  dateTimeOffset: dateTimeOffsetRestorer,
  enum: enumRestorer,
  enumLong: enumLongRestorer,
} as const satisfies Readonly<Record<string, Restorer>>;

export type ScalarName = keyof typeof RESTORERS;

/** The restorer a carried spec names. */
export const restorerNamed = (name: ScalarName): Restorer => RESTORERS[name];

/** The name of the restorer a page's spec holds. */
export const scalarNamed = (restorer: Restorer): ScalarName | undefined =>
  (Object.keys(RESTORERS) as ScalarName[]).find((name) => RESTORERS[name] === restorer);

/**
 * The scalar a value the runtime holds is, by name: a `long` is a BigInt, and a `decimal` and the dates are classes.
 * `'single'` has no type of its own here, a float being a number, so no value answers it.
 */
export function scalarNameOf(value: unknown): ScalarName | undefined {
  if (typeof value === 'bigint') return 'long';
  if (value instanceof Decimal) return 'decimal';
  if (value instanceof DateTime) return 'dateTime';
  if (value instanceof TimeSpan) return 'timeSpan';
  if (value instanceof DateOnly) return 'dateOnly';
  if (value instanceof TimeOnly) return 'timeOnly';
  if (value instanceof DateTimeOffset) return 'dateTimeOffset';
  return undefined;
}
