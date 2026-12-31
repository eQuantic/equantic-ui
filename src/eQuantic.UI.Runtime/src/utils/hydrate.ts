import { dec, Decimal } from './decimal';
import { long } from './long';
import {
  dateTime,
  timeSpan,
  dateOnly,
  timeOnly,
  dateTimeOffset,
  DateOnly,
  DateTime,
  DateTimeOffset,
  TimeOnly,
  TimeSpan,
} from './datetime';
import { adoptMember, keepMember } from './adopt-member';
import { heldValue } from './held-value';
import { hydrateValue } from './hydrate-value';
import { closing } from './closures';
import { Dictionary, type PairParts } from './dictionary';
import { pair } from './tuples';
import { refilled } from './refilled';
import { SortedMap, SortedSet } from './sorted';
import { comparerOf, type Ordering } from './ordering';
import { LinkedList, Queue, Stack } from './collections';
import { hashSet } from './hash-set';
import { sameKey, type KeyEquality } from './key-equality';
import { RectangularArray } from './rectangular-array';

/**
 * TYPED hydration — the boundary where a value from the server (SSR state, a Server Action result)
 * becomes the runtime type the transpiled code computes with.
 *
 * The wire protocol (`EqJson`) sends what JavaScript cannot represent natively as STRINGS: `long`
 * as "9007199254740993", `decimal` as "0.1", dates as ISO-8601. The compiler KNOWS the C# type of
 * every state field and every Server Action's return, so it emits a small spec — this module's
 * input — and the value is coerced ONCE, here, instead of defensively at every use site.
 *
 * A spec says what a value IS:
 *  - a tag (`'long'`, `'decimal'`, `'dateTime'`, …) — a compat scalar, restored by its factory;
 *    `'single'` is the one whose wire form is already a number: a C# `float` travels as the
 *    shortest text that names IT, which JavaScript reads as the nearest DOUBLE — so it rounds back
 *    to the single here, before any arithmetic sees the difference;
 *  - `'held'` — a value whose type says nothing of it, an `object` or an interface: the server wrote its type beside it, and
 *    `utils/held-value.ts` makes of it what boxing it in the browser would (#3165);
 *  - `[spec]` — a list whose every element hydrates by the inner spec;
 *  - `{ collection, of, order, byValue }` — a collection the browser holds as its own class: the JSON
 *    array becomes the runtime's `HashSet` (its elements found as `byValue` says), `SortedSet` (in its
 *    element type's `order`), `Queue`, `Stack` or `LinkedList`, each element hydrated by `of` (null
 *    when elements arrive as they are);
 *  - `{ tuple }` — a value tuple: each item hydrates by the spec at its place (null when it arrives as it is);
 *  - `{ pair }` — a `KeyValuePair`: the array of its key and its value becomes the pair a dictionary yields;
 *  - `{ rectangular }` — a rectangular array (`int[,]`): its lengths and its elements become the runtime's
 *    `RectangularArray`, each element hydrated by the inner spec (null when elements arrive as they are);
 *  - `{ dict: spec, key, keyOf, byValue, sorted, order }` — a dictionary: its `[key, value]` pairs (or a
 *    JSON object) become the runtime's `Dictionary` (a `SortedMap` in its key type's `order` when
 *    `sorted`), each key revived by `key`, or hydrated by `keyOf` where it is no scalar, and each value
 *    hydrated by `dict` (null when values arrive as they are);
 *  - a class reference — a record/struct twin: the plain JSON object is rebuilt on the class's
 *    prototype (so `instanceof`, `equals`, `with` survive the wire) and each member hydrates by
 *    the class's own static `$hydration` map;
 *  - `{ members, of, closed }` — a constructed generic record or struct, rebuilt on its twin with the members
 *    its type arguments say, and marked with `closed`, the type it was built as, which its comparison reads;
 *  - `{ members, of, typeArguments }` — a type from a referenced assembly, coerced member by member
 *    onto a copy, built on its twin `of` when the runtime ships one; `typeArguments` are the specs
 *    of the type arguments that twin revives (`ServerTopic<T>`), kept in the members its
 *    `$typeArguments` names, as the constructor eqc calls keeps them;
 *  - `{ members, of, own, with, stores }` — a plain class of the app's a component holds: the object the browser made
 *    for itself, given the members that arrived, and where it holds none, one built by its constructor from the members
 *    `with` names. A member goes through its setter, and to the field it answers with, which `stores` names (#2922);
 *  - `{ same }` — a component's member whose object the server's code worked on and never replaced: that object itself is
 *    given what arrived, where any other is given it on a copy.
 *
 * Every branch is idempotent: a value that already has its runtime type passes through, so
 * hydrating twice (or hydrating a value that never crossed the wire) is harmless.
 */

/**
 * The scalar compat types whose wire form is a string, and an enum's that is not a flags one: its member's
 * name, which the browser holds as it is, or, for a value no member names, its digits, which the browser
 * holds as a number (`'enum'`), or as a BigInt for one over a long (`'enumLong'`) (#1238).
 */
export type HydrationTag =
  | 'decimal'
  | 'long'
  | 'single'
  | 'dateTime'
  | 'timeSpan'
  | 'dateOnly'
  | 'timeOnly'
  | 'dateTimeOffset'
  | 'enum'
  | 'enumLong';

/** An enum's value as EqJson writes one no member names: its digits, a sign in front of a negative one. A
 * member's name is a C# identifier, which never starts with a digit or a sign. */
const UNNAMED_ENUM = /^-?\d+$/;

/**
 * How a dictionary's key is revived from the wire: a number, a bool, or a compat scalar by its tag. A
 * spec that names none keeps what arrived, which is the key of a string, a char, a `Guid` and an enum
 * (its camelCase member name, the value transpiled code compares).
 */
export type HydrationKey = HydrationTag | 'number' | 'bool';

/** A dictionary: how its values hydrate, how its keys are revived, and which class holds it. */
export interface DictionarySpec {
  readonly dict: HydrationSpec | null;
  readonly key?: HydrationKey;
  /** How a key that is more than a scalar hydrates, which only a pair can carry: a record's or a struct's twin. */
  readonly keyOf?: HydrationSpec;
  readonly byValue?: KeyEquality;
  /** A sorted one, and which of .NET's two: a `SortedList` refuses a key already there in its own words. */
  readonly sorted?: 'dictionary' | 'list';
  /** How a sorted one orders its keys, by their type; absent for a type with no order of its own here. */
  readonly order?: Ordering;
  /** How a refusal writes its key, and a sorted one's its value, where the type decides it ({@link PairParts}). */
  readonly parts?: PairParts;
}

/** A collection the browser holds as one of its own classes, and how each element hydrates. */
export interface CollectionSpec {
  readonly collection: 'set' | 'sortedSet' | 'queue' | 'stack' | 'linkedList';
  readonly of: HydrationSpec | null;
  /** How a sorted set orders its elements, by their type; absent for a type with no order of its own here. */
  readonly order?: Ordering;
  /** How a set finds its elements, by their type ({@link KeyEquality}); absent for identity. */
  readonly byValue?: KeyEquality;
}

/**
 * Where a member's value belongs besides its setter, by the member's name: the field it answers with, since what arrived
 * is what that field held (`_items` for `Items => _items`), or null for one it answers by itself, which .NET gives
 * nothing back to.
 */
export type Stores = Readonly<Record<string, string | null>>;

/** A record/struct twin: a prototype to rebuild on, and its own member specs. */
export interface HydratableConstructor {
  readonly prototype: object;
  readonly $hydration?: Readonly<Record<string, HydrationSpec>>;
  /** What a bare number is as this type, for one the server writes as a number where it is one (a literal `Space`). */
  readonly $fromNumber?: (value: number) => object;
  /** The members that hold the specs of the type arguments it revives, in their parameters' order. */
  readonly $typeArguments?: readonly string[];
  /** The members the constructor a record is built through takes, where it holds what the wire does not carry. */
  readonly $primary?: readonly string[];
  /** Where the value of a member belongs when it is not the member itself. */
  readonly $stores?: Stores;
  /** A struct's zero, which holds what the wire does not carry: every member the server does not write. */
  readonly $zero?: () => object;
  /**
   * A closed hierarchy's base: which of its twins a payload is, read from the kind every one of them writes as
   * data (an `OpacityGradient`'s `gradientKind`, a `Brush`'s `brushKind`), since the wire carries no type.
   */
  readonly $kindOf?: (value: Readonly<Record<string, unknown>>) => HydratableConstructor | undefined;
  /**
   * A value the twin builds itself from a payload that is not its members' object, or undefined to leave it to the
   * members: a solid brush crosses as the token it holds (#2528).
   */
  readonly $revive?: (value: unknown) => unknown;
}

export type HydrationSpec =
  | HydrationTag
  | 'held'
  | readonly [HydrationSpec]
  | DictionarySpec
  | CollectionSpec
  | { readonly tuple: readonly (HydrationSpec | null)[] }
  | { readonly pair: readonly [HydrationSpec | null, HydrationSpec | null] }
  | { readonly rectangular: HydrationSpec | null }
  | {
      readonly members: Readonly<Record<string, HydrationSpec>>;
      readonly of?: HydratableConstructor;
      readonly typeArguments?: readonly (HydrationSpec | null)[];
      readonly closed?: string;
      /** A class of the app's own whose code the browser runs: what it holds there keeps what the wire does not carry. */
      readonly own?: true;
      /** The members the twin's constructor takes, in its order. Absent for a twin no constructor builds. */
      readonly with?: readonly string[];
      /** Where a member's value belongs when it is not the member itself: see {@link HydratableConstructor.$stores}. */
      readonly stores?: Stores;
      /** A closed hierarchy's kinds, each `{ of, members }` on its own twin: the one `of.$kindOf` names is built. */
      readonly kinds?: readonly { readonly of: HydratableConstructor; readonly members: Readonly<Record<string, HydrationSpec>> }[];
    }
  /** A member of a component whose object the server's code never replaced: the browser's is given what arrived itself. */
  | { readonly same: HydrationSpec }
  | HydratableConstructor;

/**
 * The value coerced to what the spec says it is. Null and undefined pass through untouched. `held` is what the browser
 * holds in its place, which a class of the app's own is given its members on: on a copy of it, or on the object itself
 * where it `stays`, with every object and every collection it holds.
 */
export function hydrate(incoming: unknown, spec: HydrationSpec, held?: unknown, stays = false): unknown {
  if (incoming == null) return incoming;
  if (spec === 'held') return heldValue(incoming);
  if (typeof spec === 'string') return scalar(incoming, spec);
  if (typeof spec === 'function') return instance(incoming, spec as HydratableConstructor, held, stays);
  if ('same' in spec) return hydrate(incoming, spec.same, held, true);
  if (Array.isArray(spec)) {
    const inner = (spec as readonly [HydrationSpec])[0];
    if (!Array.isArray(incoming)) return incoming;
    const items = itemsOf(held);
    const list = incoming.map((element, i) => hydrate(element, inner, items[i], stays));
    return stays ? refilled(held, list) : list;
  }
  // A TUPLE is positional: element i hydrates by spec i, and a null position passes through.
  if ('tuple' in (spec as { tuple?: readonly (HydrationSpec | null)[] })) {
    const parts = (spec as { tuple: readonly (HydrationSpec | null)[] }).tuple;
    return Array.isArray(incoming) ? placed(incoming, parts, held, stays) : incoming;
  }
  // A PAIR is the array of its key and its value, made the one a dictionary yields, which answers to both names.
  if ('pair' in (spec as { pair?: readonly (HydrationSpec | null)[] })) {
    if (!Array.isArray(incoming)) return incoming;
    const [key, value] = placed(incoming, (spec as { pair: readonly (HydrationSpec | null)[] }).pair, held, stays);
    return pair(key, value);
  }
  // A type from a referenced assembly coerces STRUCTURALLY: a shallow COPY of the plain object
  // with the named members hydrated, everything else verbatim. A copy, not a mutation: the payload
  // object may still be read by whoever else holds it. When the type is one the RUNTIME ships (a
  // vocabulary value type such as Rect), `of` names its twin and the copy is built on that
  // prototype; without it a Rect in a payload arrived as a plain object, and its getters and
  // methods were gone.
  if ('members' in (spec as { members?: Readonly<Record<string, HydrationSpec>> })) {
    const { members, of, typeArguments, closed, kinds, own, with: taken, stores } = spec as {
      members: Readonly<Record<string, HydrationSpec>>;
      of?: HydratableConstructor;
      typeArguments?: readonly (HydrationSpec | null)[];
      closed?: string;
      own?: true;
      with?: readonly string[];
      stores?: Stores;
      kinds?: readonly { of: HydratableConstructor; members: Readonly<Record<string, HydrationSpec>> }[];
    };
    if (typeof incoming === 'number' && of?.$fromNumber !== undefined) return of.$fromNumber(incoming);
    if (typeof incoming !== 'object' || Array.isArray(incoming)) return incoming;
    if (of && incoming instanceof (of as unknown as new (...args: never[]) => object))
      return incoming;
    // A value the twin builds from what is not its members' object: a solid brush crosses as its token (#2528).
    const revived = of?.$revive?.(incoming);
    if (revived !== undefined) return revived;
    // A closed hierarchy reached by its base is rebuilt as the kind it is, on that kind's own twin, never on the
    // abstract base: its kind arrives as data, which the base's twin reads (#1938).
    if (kinds !== undefined && of?.$kindOf !== undefined) {
      const twin = of.$kindOf(incoming as Record<string, unknown>);
      const kind = kinds.find((candidate) => candidate.of === twin);
      if (kind !== undefined) return hydrate(incoming, kind);
    }
    const source = incoming as Record<string, unknown>;
    const there = isHeld(held, of) ? held : undefined;
    const made = own || (stays && of === undefined) ? there : undefined;
    const slots = stores ?? storesOf(of);
    const member = once((key) => {
      const inner = ownSpec(members, key);
      const kept = heldIn(there, key, slots);
      if (inner !== undefined) return hydrate(source[key], inner, kept, stays);
      return made ? hydrateValue(kept, source[key]) : source[key];
    });
    // What the browser's constructor made is what the server's did, so it keeps what no member shows, and its class where
    // that derives from the one its holder names. One the server's code never replaced is given its members itself, since
    // what the component's constructor handed it to still points at it. Any other is copied: a static may hold it too.
    const result = made
      ? stays
        ? made
        : (Object.assign(Object.create(Object.getPrototypeOf(made) as object) as object, made) as object)
      : of
        ? taken === undefined
          ? blank(of, source, member)
          : built(of, taken, source, member)
        : {};
    // With no `of` and no `own`, the browser runs none of the class's code, so each member is the data that arrived. Where
    // the object stays it answers with that, whatever its getter works out from.
    if (of === undefined && !own) {
      for (const key of Object.keys(source)) if (storeOf(slots, key) !== null) keepMember(result, key, member(key));
      if (made) adoptStores(result, slots, Object.keys(source), member, stays);
    } else adoptMembers(result, slots, Object.keys(source), member, stays && result === made);
    // The specs of the type arguments the twin revives, which the wire never carries: the C# type
    // knows them and JSON does not. A topic that crossed without them revived no payload.
    if (of?.$typeArguments !== undefined && typeArguments !== undefined)
      of.$typeArguments.forEach((member, i) =>
        adoptMember(result, member, typeArguments[i] ?? null),
      );
    return closed === undefined ? result : closing(result, closed);
  }
  if ('dict' in (spec as DictionarySpec)) return settled(dictionary(incoming, spec as DictionarySpec, held, stays));
  if ('collection' in (spec as CollectionSpec)) return settled(collection(incoming, spec as CollectionSpec, itemsOf(held), stays));
  if ('rectangular' in (spec as object))
    return rectangularArray(incoming, (spec as { rectangular: HydrationSpec | null }).rectangular, itemsOf(held));
  return incoming;

  function settled(made: unknown): unknown {
    return stays ? refilled(held, made) : made;
  }
}

/**
 * What an object holds under a member's name, or in the field the member answers with: read where it is kept, since a
 * getter of the class may do more than answer, and may throw before what arrived is there.
 */
function heldIn(held: object | undefined, key: string, stores?: Stores): unknown {
  if (held === undefined) return undefined;
  const slot = Object.getOwnPropertyDescriptor(held, storeOf(stores, key) ?? key);
  return slot?.get ? slot.get.call(held) : slot?.value;
}

/** The items of a tuple or of a pair, each hydrated by its place's spec: one with none is as it arrived. */
function placed(incoming: readonly unknown[], parts: readonly (HydrationSpec | null)[], held: unknown, stays: boolean): unknown[] {
  const items = itemsOf(held);
  return incoming.map((element, i) => (parts[i] == null ? element : hydrate(element, parts[i]!, items[i], stays)));
}

/** What a list, a set or a tuple the browser holds has at each place, in the order the server writes one. */
const itemsOf = (held: unknown): readonly unknown[] =>
  typeof held === 'object' && held !== null && Symbol.iterator in held ? [...(held as Iterable<unknown>)] : [];

/** Whether the browser holds an object of a class where the value goes, one of `of` where the spec names a twin. */
function isHeld(held: unknown, of: HydratableConstructor | undefined): held is Record<string, unknown> {
  if (of) return held instanceof (of as unknown as new (...args: never[]) => object);
  return typeof held === 'object' && held !== null && !Array.isArray(held) && Object.getPrototypeOf(held) !== Object.prototype;
}

/**
 * A spec that names itself, for a class that holds its own kind: `nestedSpec(($self) => ({ of: Comment, members:
 * { replies: [$self] } }))`. Written out it would have no end, and cut short the values below the cut were plain data.
 * Where it names more than one, for classes that hold each other or one held in several places, it answers with the spec
 * and then what each name is: `nestedSpec(($self, $self2) => [{ dict: $self }, { … }, { … }])`.
 */
export function nestedSpec(describe: (...selves: HydrationSpec[]) => HydrationSpec | readonly HydrationSpec[]): HydrationSpec {
  const selves = Array.from({ length: describe.length }, () => ({}) as HydrationSpec);
  const described = describe(...selves) as HydrationSpec | readonly HydrationSpec[];
  const [root, ...named] = Array.isArray(described) ? (described as readonly HydrationSpec[]) : [selves[0], described as HydrationSpec];
  selves.forEach((self, i) => Object.assign(self as object, named[i]));
  return root;
}

/**
 * A collection from the array System.Text.Json wrote for it, in the order the collection enumerates
 * on the server. A stack enumerates from its top, which the runtime's `Stack` keeps at the END of its
 * items, so it is pushed from the array's end and its top still comes off first. A queue and a stack
 * grow one element at a time, as System.Text.Json reads them: the payload carries no capacity, and
 * .NET's reading of `[1]` holds it in an array of 4, where one sized to the elements held 1 (#866). A
 * value that is already its class is not an array, and passes through.
 */
function collection(incoming: unknown, spec: CollectionSpec, held: readonly unknown[], stays: boolean): unknown {
  if (!Array.isArray(incoming)) return incoming;
  const items = spec.of == null ? incoming : incoming.map((element, i) => hydrate(element, spec.of!, held[i], stays));
  switch (spec.collection) {
    case 'set':
      return hashSet(spec.byValue ?? false, items);
    case 'sortedSet':
      return new SortedSet(items, spec.order === undefined ? undefined : comparerOf(spec.order));
    case 'queue': {
      const queue = new Queue<unknown>();
      for (const item of items) queue.enqueue(item);
      return queue;
    }
    case 'stack': {
      const stack = new Stack<unknown>();
      for (let at = items.length - 1; at >= 0; at--) stack.push(items[at]);
      return stack;
    }
    case 'linkedList':
      return new LinkedList(items);
  }
}

/** A rectangular array from the lengths and the elements the server writes for it; one already built passes through. */
function rectangularArray(incoming: unknown, element: HydrationSpec | null, held: readonly unknown[]): unknown {
  if (incoming instanceof RectangularArray) return incoming;
  const { lengths, items } = incoming as { lengths?: number[]; items?: unknown[] };
  if (!Array.isArray(lengths) || !Array.isArray(items)) return incoming;
  return new RectangularArray(
    lengths,
    element === null ? items : items.map((item, i) => hydrate(item, element, held[i])),
  );
}

/**
 * A dictionary from the pairs the server writes for it, in their order (#437). A JSON object, which
 * the server still writes for a dictionary-like type outside the ones the browser holds as its class,
 * builds it too, in the order the parsed object holds: every name but an integer-like one keeps the
 * order it was written in.
 */
function dictionary(incoming: unknown, spec: DictionarySpec, held: unknown, stays: boolean): unknown {
  if (incoming instanceof Dictionary || incoming instanceof SortedMap) return incoming;
  if (typeof incoming !== 'object' || incoming === null) return incoming;
  const made = held instanceof Dictionary || held instanceof SortedMap ? held : undefined;
  const entry = (key: unknown, item: unknown): readonly [unknown, unknown] => [
    key,
    spec.dict == null ? item : hydrate(item, spec.dict, made?.get(key), stays),
  ];
  const entries = Array.isArray(incoming)
    ? (incoming as [unknown, unknown][]).map(([key, item]) =>
        entry(spec.keyOf === undefined ? pairKey(key, spec.key) : hydrate(key, spec.keyOf), item),
      )
    : Object.keys(incoming).map((name) =>
        entry(spec.key === undefined ? name : dictionaryKey(name, spec.key), (incoming as Record<string, unknown>)[name]),
      );
  return spec.sorted
    ? new SortedMap(
        entries,
        spec.order === undefined ? undefined : comparerOf(spec.order),
        spec.sorted,
        spec.parts,
      )
    : new Dictionary(entries, spec.byValue ?? false, spec.parts);
}

/**
 * A dictionary key from the value the server wrote for it in a pair: a number and a bool are already
 * themselves, a NaN or an infinite number arrives as its text ("NaN", "Infinity", "-Infinity"), a
 * single rounds back to the single it was, and a compat scalar is revived from its text.
 */
function pairKey(key: unknown, tag: HydrationKey | undefined): unknown {
  switch (tag) {
    case undefined:
    case 'bool':
      return key;
    case 'number':
      return typeof key === 'string' ? Number(key) : key;
    case 'single':
      return Math.fround(typeof key === 'string' ? Number(key) : (key as number));
    default:
      return scalar(key, tag);
  }
}

/** A dictionary key from the property name System.Text.Json wrote for it in an object. */
function dictionaryKey(name: string, key: HydrationKey): unknown {
  switch (key) {
    case 'number':
      return Number(name);
    case 'single':
      return Math.fround(Number(name));
    // Written True or False, and read in any case, as System.Text.Json reads a bool key.
    case 'bool':
      return name.trim().toLowerCase() === 'true';
    default:
      return scalar(name, key);
  }
}

/** A compat scalar from its wire form — pass-through when it already has the runtime type. */
function scalar(incoming: unknown, tag: HydrationTag): unknown {
  switch (tag) {
    case 'decimal':
      return incoming instanceof Decimal
        ? incoming
        : typeof incoming === 'string' || typeof incoming === 'number'
          ? dec(incoming)
          : incoming;
    case 'long':
      return typeof incoming === 'bigint'
        ? incoming
        : typeof incoming === 'string' || typeof incoming === 'number'
          ? long(incoming)
          : incoming;
    case 'single':
      return typeof incoming === 'number' ? Math.fround(incoming) : incoming;
    case 'dateTime':
      return typeof incoming === 'string' ? dateTime.fromJson(incoming) : incoming;
    case 'timeSpan':
      return typeof incoming === 'string' ? timeSpan.parse(incoming) : incoming;
    case 'dateOnly':
      return typeof incoming === 'string' ? dateOnly.parse(incoming) : incoming;
    case 'timeOnly':
      return typeof incoming === 'string' ? timeOnly.parse(incoming) : incoming;
    case 'dateTimeOffset':
      return typeof incoming === 'string' ? dateTimeOffset.parse(incoming) : incoming;
    case 'enum':
      return typeof incoming === 'string' && UNNAMED_ENUM.test(incoming) ? Number(incoming) : incoming;
    case 'enumLong':
      return typeof incoming === 'string' && UNNAMED_ENUM.test(incoming) ? BigInt(incoming) : incoming;
  }
}

/**
 * The tag of a compat scalar, from the value the runtime holds: the inverse of {@link scalar}, beside
 * it so the two read one table. A `long` is a BigInt, and a `decimal` and the dates are classes;
 * `'single'` has no type of its own here, a float being a number, so no value answers it.
 */
export function scalarTagOf(value: unknown): HydrationTag | undefined {
  if (typeof value === 'bigint') return 'long';
  if (value instanceof Decimal) return 'decimal';
  if (value instanceof DateTime) return 'dateTime';
  if (value instanceof TimeSpan) return 'timeSpan';
  if (value instanceof DateOnly) return 'dateOnly';
  if (value instanceof TimeOnly) return 'timeOnly';
  if (value instanceof DateTimeOffset) return 'dateTimeOffset';
  return undefined;
}

/**
 * A record/struct twin rebuilt from its plain JSON form: the prototype restored (methods,
 * `instanceof`), every member the class's `$hydration` names coerced, everything else copied
 * verbatim. A value that is already an instance passes through. A record is a value, made anew, and an object of the
 * app's it holds is still the browser's own.
 */
function instance(incoming: unknown, ctor: HydratableConstructor, held: unknown, stays: boolean): unknown {
  if (incoming instanceof (ctor as unknown as new (...args: never[]) => object)) return incoming;
  if (typeof incoming !== 'object' || Array.isArray(incoming)) return incoming;
  const revived = ctor.$revive?.(incoming);
  if (revived !== undefined) return revived;
  const source = incoming as Record<string, unknown>;
  // A closed hierarchy named by its base is rebuilt on the twin of the kind the payload is.
  const kind = ctor.$kindOf?.(source);
  if (kind !== undefined && kind !== ctor) return instance(incoming, kind, held, stays);
  const there = isHeld(held, ctor) ? held : undefined;
  const member = once((key) => {
    const spec = ownSpec(ctor.$hydration, key);
    return spec !== undefined ? hydrate(source[key], spec, heldIn(there, key, storesOf(ctor)), stays) : source[key];
  });
  const rebuilt = blank(ctor, source, member);
  adoptMembers(rebuilt, storesOf(ctor), Object.keys(source), member);
  return rebuilt;
}

/**
 * `read` asked once for each key: a member the primary constructor is handed is the member the value holds, the
 * one object a field initialized from the parameter shares with the property, as in .NET. Hydrated again for the
 * adoption, the field held one object and the property another.
 */
function once(read: (key: string) => unknown): (key: string) => unknown {
  const read$ = new Map<string, unknown>();
  return (key) => {
    if (!read$.has(key)) read$.set(key, read(key));
    return read$.get(key);
  };
}

/**
 * The value a twin's members are adopted onto. The wire carries what `EqJson` writes, the public properties, so
 * what it does not has to come from the twin: a record that holds more is built through its constructor, whose
 * field initializers may read the parameters, and a struct from its zero (#590). A private field the server
 * changed does not cross, so it is what its initializer says here. Anything else is the bare prototype.
 */
function blank(ctor: HydratableConstructor, source: object, member: (key: string) => unknown): object {
  // Its own: a derived record inherits the static, and its constructor takes other parameters.
  if (Object.prototype.hasOwnProperty.call(ctor, '$primary')) {
    return built(ctor, ctor.$primary!, source, member);
  }
  return ctor.$zero?.() ?? (Object.create(ctor.prototype) as object);
}

/** A record's own `$stores`: a derived one inherits the static, and may answer otherwise. */
function storesOf(ctor: HydratableConstructor | undefined): Stores | undefined {
  return ctor !== undefined && Object.prototype.hasOwnProperty.call(ctor, '$stores') ? ctor.$stores : undefined;
}

/**
 * Gives a value the members that arrived: each through its setter, which may do more than keep it, then to the field it
 * answers with, which a setter that works on what it is given would leave with other than what the server's held. A
 * setter whose field holds the value already is not run: nothing says the server ran it. Where one ran, the members with
 * no setter are given what arrived again, since it may have changed them.
 */
function adoptMembers(
  target: object,
  stores: Stores | undefined,
  keys: readonly string[],
  member: (key: string) => unknown,
  stays = false,
): void {
  const fields = target as Record<string, unknown>;
  const plain: string[] = [];
  let isSet = false;
  for (const key of keys) {
    const store = storeOf(stores, key);
    if (store === null || (store !== undefined && sameKey(fields[store], member(key)))) continue;
    if (adoptIn(target, key, member(key), stays)) isSet = true;
    else plain.push(key);
  }
  if (isSet) for (const key of plain) adoptIn(target, key, member(key), stays);
  adoptStores(target, stores, keys, member, stays);
}

/** Gives the fields members answer with what arrived for the members. */
function adoptStores(target: object, stores: Stores | undefined, keys: readonly string[], member: (key: string) => unknown, stays: boolean): void {
  for (const key of keys) {
    const store = storeOf(stores, key);
    if (store != null) adoptIn(target, store, member(key), stays);
  }
}

/** Gives a member its value, in the collection it holds already where the object is the browser's own ({@link refilled}). */
const adoptIn = (target: object, slot: string, value: unknown, stays: boolean): boolean =>
  adoptMember(target, slot, stays ? refilled(heldIn(target, slot), value) : value);

function storeOf(stores: Stores | undefined, key: string): string | null | undefined {
  return stores !== undefined && Object.prototype.hasOwnProperty.call(stores, key) ? stores[key] : undefined;
}

/** A twin's value from its own constructor, handed the members it takes. */
function built(
  ctor: HydratableConstructor,
  taken: readonly string[],
  source: object,
  member: (key: string) => unknown,
): object {
  const Twin = ctor as unknown as new (...members: unknown[]) => object;
  return new Twin(...taken.map((key) => (key in source ? member(key) : undefined)));
}

/**
 * The spec a map gives `key` ITSELF. The key comes from the payload, and a plain lookup answers for
 * `constructor` or `__proto__` with what every object inherits: a function, which reads as a twin.
 */
function ownSpec(
  specs: Readonly<Record<string, HydrationSpec>> | undefined,
  key: string,
): HydrationSpec | undefined {
  return specs !== undefined && Object.prototype.hasOwnProperty.call(specs, key)
    ? specs[key]
    : undefined;
}
