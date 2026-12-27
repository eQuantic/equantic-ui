import { long } from './long';

/**
 * How a value of one type is read back from its wire form: what a hydration spec names for a scalar, and what a page's
 * module imports for the types it hydrates and for no other (#3046). Each type's own is beside the type (`decimal.ts`,
 * `datetime.ts`), and here are the ones a number, a `bigint` and an enum's name need, which no class of the runtime holds.
 *
 * Every one is idempotent: a value that already has its runtime type passes through.
 */
export interface Restorer {
  restore(incoming: unknown): unknown;
}

/** An enum's value as EqJson writes one no member names: its digits, a sign in front of a negative one. A
 * member's name is a C# identifier, which never starts with a digit or a sign. */
const UNNAMED_ENUM = /^-?\d+$/;

/** A `long`, from the digits EqJson writes for it. */
export const longRestorer: Restorer = {
  restore: (incoming) => (typeof incoming === 'string' || typeof incoming === 'number' ? long(incoming) : incoming),
};

/**
 * A C# `float`, which travels as the shortest text that names IT, read by JavaScript as the nearest DOUBLE: it rounds back
 * to the single before any arithmetic sees the difference. A dictionary's key arrives as its text, and so does a number
 * JSON has no form for.
 */
export const singleRestorer: Restorer = {
  restore: (incoming) =>
    typeof incoming === 'number' || typeof incoming === 'string' ? Math.fround(Number(incoming)) : incoming,
};

/**
 * An enum's value that is not a flags one: its member's name, which the browser holds as it is, or, for a value no member
 * names, its digits, which the browser holds as a number (#1238).
 */
export const enumRestorer: Restorer = {
  restore: (incoming) => (typeof incoming === 'string' && UNNAMED_ENUM.test(incoming) ? Number(incoming) : incoming),
};

/** The same for an enum over a long, whose unnamed value the browser holds as a BigInt. */
export const enumLongRestorer: Restorer = {
  restore: (incoming) => (typeof incoming === 'string' && UNNAMED_ENUM.test(incoming) ? BigInt(incoming) : incoming),
};
