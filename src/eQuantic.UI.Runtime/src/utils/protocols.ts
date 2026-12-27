/**
 * What a value answers for itself, so a helper that takes any value asks it and names no type (#3044).
 *
 * The formatter, `ICollection<T>.Add`, the argument guards, a `Convert` of an `object` and the hydration of a field with no
 * spec each tested what they were handed against every class of the runtime in turn, so a page that wrote an `int`
 * downloaded the dates, the decimal and the sorted collections, to rule them out. A class carries its answer under a symbol
 * of this module instead: the value exists only where its module loaded, so the answer is there when it is asked for, and a
 * page with no date downloads none. What JavaScript has of its own (a number, a text, an array) the helper answers.
 *
 * An answer lives on the class, under a symbol, so JSON, `Object.keys`, a spread and a walk of the members never see it.
 * This module imports nothing, or it would bring to every page what the answers exist to leave out.
 */
import type { NumberKind } from './number-text';

/** The value's text in the culture in force: in the format C# names, or its own where it names none (null). */
export const TEXT = Symbol('eq.text');

/** The number an object holds for .NET, with its type: what goes into `string.Format` boxed, and a boxed `float`. */
export const NUMBER = Symbol('eq.number');

/** `ICollection<T>.Add`, for a collection whose own `add` takes something else than the item. */
export const ADD = Symbol('eq.add');

/** What reads the form a value of this type crosses the wire in: the value, or what arrived where it is no such form. */
export const RESTORE = Symbol('eq.restore');

/** A number's sign: below zero, zero, or above it. */
export const SIGN = Symbol('eq.sign');

/** The full name of the .NET type the value is. */
export const TYPE = Symbol('eq.type');

/**
 * The interfaces a hand-written class says it implements, `static $interfaces = DISPOSABLE`, as the twin of a compiled one
 * declares its own: a type test and a cast to `IDisposable` read them off the value's class. Every class here that stands
 * for a .NET type with a `Dispose` says so, or the browser would refuse a cast .NET takes (#3050).
 */
export const DISPOSABLE: readonly string[] = ['System.IDisposable'];

/** A number and the .NET type it is of, which a JavaScript number cannot say. */
export interface TypedNumber {
  readonly value: number;
  readonly kind: NumberKind;
}

/** Each answer, under its symbol. */
export interface Answers {
  [TEXT](format: string | null): string;
  readonly [NUMBER]: TypedNumber | undefined;
  [ADD](item: unknown): void;
  [RESTORE](incoming: unknown): unknown;
  readonly [SIGN]: number;
  readonly [TYPE]: string;
}

/** Whether the value has an answer of its own under `symbol`. One of JavaScript's own, a null included, has none. */
export function answers<S extends keyof Answers>(value: unknown, symbol: S): value is { [K in S]-?: NonNullable<Answers[K]> } {
  return (value as Partial<Answers> | null | undefined)?.[symbol] !== undefined;
}

/** The full name of the value's .NET type where the value says it, which one of JavaScript's own does not. */
export function typeOf(value: unknown): string | undefined {
  return answers(value, TYPE) ? value[TYPE] : undefined;
}
