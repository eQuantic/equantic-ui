/**
 * What the server held as an `object`, or as an interface or a type parameter that says nothing of it, as the browser holds one
 * (#3165). JSON has no place for its type, so a long arrived as a text, a member as its name and a pair as an array, and a cast
 * to what it was answered wrong. The server writes the type beside such a value, and here it becomes what C#'s boxing makes of it
 * in the browser (`utils/box.ts`), whichever side boxed it.
 *
 * A text, a bool, a number of 53 bits and a null say what they are and arrive bare. ANY object or array is inside the server's
 * mark, so a mark is read where the server writes one and never out of what a visitor typed, whose own members may be called so.
 *
 * Nothing is built by a name that arrives. .NET's scalars are the table below, and any other name is looked up among the types the
 * modules of the page say how to build (`heldTypes`), which eqc wrote for the ones their code names.
 */
import { box, Boxed, CHAR, GUID, SINGLE } from './box';
import { exception } from './exceptions';
import { hydrate, type HydrationTag } from './hydrate';
import { heldNode } from './json-node';
import { anonymousObject, asReference, held } from './marks';
import { recordText } from './plain-text';
import { boxedAt, pair } from './tuples';

/** What the server writes in place of a type's name: `HeldPositions` holds the same words. */
const JSON_DATA = '';
const NODE = '{:}';
const ITEMS = '[]';
const TUPLE = '()';
const PAIR = '(,)';
const MEMBERS = '{}';

interface Marked {
  readonly $held: string;
  readonly value: unknown;
  /** The text .NET writes for it, where nothing else here says it: a list's own, or the names an anonymous object's members have in C#. */
  readonly text?: string | readonly string[];
}

/** Makes what C#'s boxing of a value of one type is, from the JSON the server wrote for the value. */
export type HeldType = (value: unknown) => unknown;

/** .NET's own scalars that JSON writes as a text, or as a number of no type. */
const scalars: Readonly<Record<string, HydrationTag>> = {
  'System.Int64': 'long',
  'System.UInt64': 'long',
  'System.Decimal': 'decimal',
  'System.DateTime': 'dateTime',
  'System.DateTimeOffset': 'dateTimeOffset',
  'System.DateOnly': 'dateOnly',
  'System.TimeOnly': 'timeOnly',
  'System.TimeSpan': 'timeSpan',
};

const types = new Map<string, HeldType>();

/** The data a mark was read off, which a second reading leaves as it is, whatever its members are called. */
const read = new WeakSet<object>();

/** Says how to build the types a module's code names where it holds an `object`, each by .NET's name of it. */
export function heldTypes(described: Readonly<Record<string, HeldType>>): readonly string[] {
  const names = Object.keys(described);
  for (const name of names) types.set(name, described[name]);
  return names;
}

/** A value of a held position as it arrived, as the browser holds it. One that is no mark is there already. */
export function heldValue(incoming: unknown): unknown {
  if (typeof incoming !== 'object' || incoming === null || read.has(incoming) || !Object.prototype.hasOwnProperty.call(incoming, '$held')) return incoming;
  const { $held: name, value, text } = incoming as Marked;
  switch (name) {
    case JSON_DATA:
    case NODE:
      if (typeof value === 'object' && value !== null) read.add(value);
      return name === NODE ? heldNode(value) : value;
    case ITEMS:
      return asReference((value as unknown[]).map(heldValue), text as string | undefined);
    case TUPLE:
    case PAIR: {
      const items = (value as unknown[]).map(heldValue);
      const boxed = items.flatMap((item, at) => (item instanceof Boxed ? [at] : []));
      return boxedAt(name === PAIR ? pair(items[0], items[1]) : items, ...boxed);
    }
    case MEMBERS: {
      const members = Object.entries(value as Record<string, unknown>);
      const made = anonymousObject(Object.fromEntries(members.map(([key, member]) => [key, heldValue(member)])));
      read.add(made);
      return text === undefined ? made : held(made, typeof text === 'string' ? text : (one) => recordText(one, '', text));
    }
    // A float, a char, a Guid and a double no JSON number is: NaN and the infinities arrive as their text.
    case SINGLE:
      return box(Math.fround(Number(value)), SINGLE);
    case CHAR:
    case GUID:
      return box(value, name);
    case 'System.Double':
      return Number(value);
  }
  const tag = Object.prototype.hasOwnProperty.call(scalars, name) ? scalars[name] : undefined;
  if (tag !== undefined) return hydrate(value, tag);
  const type = types.get(name);
  if (type === undefined)
    throw exception('System.InvalidOperationException', `The server held a '${name}' as an object, and no module of the page says how to build one.`);
  // .NET writes the name of its class for a collection of its own, and for an array of anything.
  return name.startsWith('System.Collections.') || name.endsWith('[]') ? held(type(value), name) : type(value);
}
