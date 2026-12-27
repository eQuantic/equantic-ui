/**
 * WHOSE the server's data is, once the browser's tree starts to change (#2677).
 *
 * The server names what a component loaded by its position, and the browser's first tree is the one the
 * server drew, so the position answers for the first build. After it a list reorders, a row leaves, and
 * the position names somebody else: every build of a fresh instance asked by position, so a row that
 * moved took the data of whoever had stood there, a `Key` or not, and the data was written over the
 * arguments the parent had just handed.
 *
 * What a prefetch loads is decided by the component it runs on: its type, its key and its arguments. So
 * those say whose the data is from then on, in this order:
 *
 * - the element that took a component's data KEEPS it, wherever its key moves it, as Flutter's holds its
 *   `State`, while the component is handed what it was handed then: the same values, or the very object it was,
 *   whatever the page and the component have done to it since. An object another component was handed is that
 *   one's, though it says what this one was handed;
 * - a component handed what another one of the page was loaded with takes THAT one's data. A list with no
 *   keys keeps its elements in place and moves the arguments through them, and a component that left and
 *   comes back is a new element: the browser cannot load again, where Flutter's new `State` would;
 * - an element handed what nothing was loaded for keeps its data beside the new argument, which is the
 *   parent's: a row marked as chosen keeps its price. An element that holds none has its defaults.
 *
 * What a component is handed is what the build says its parent hands it (`static $handed`): a member of
 * its own is always the server's, whatever a fresh instance starts it from. An object it was handed stays
 * the parent's own, as in .NET, where what either does to it the other sees (#2942): the document's copy of
 * it lands only where it says something else, which is what the server's code made of it, or where nothing
 * tells whether it does.
 *
 * A navigation brings a new answer for a tree the layout keeps, drawn by the server as it first stood. An
 * element takes from it the data loaded for what it is handed, an object as it said then or as it says now,
 * looked for first under the name its own data came by. Where the answer has none it takes the data loaded for
 * what it was handed when its own landed, and keeps what it held where the answer has neither. A component that
 * comes to the page then takes what the server loads for it, whatever the page has done to its objects before.
 * An entry does not say everything its component was handed (a key and an
 * argument that never crosses are not in it), so one that still answers for the component its name was
 * last loaded for is that one's, and no other row takes it by looking like it. Nor does it always say an
 * argument as the parent handed it: a member the server's own code writes (`static $loads`) carries what
 * was loaded, so it tells two rows apart where nothing else does, and never refuses an answer by itself.
 */

import { componentIdentity, serverData, serverFieldsOf, serverNamesOf, takeServerFields, wasServed } from '../../core/component';
import { prototypeOf } from '../../utils/closures';
import type { BuildOwner } from '../components/BuildOwner';
import type { Element } from '../components/Element';

type Fields = Record<string, unknown>;

/** What a component was handed: its key, and each member its parent gives it (`witnessOf`). */
interface Handed {
  readonly key: string | null;
  readonly members: ReadonlyMap<string, unknown>;
  /** The values themselves, by member: an object the page keeps is the same one, whatever it says since. */
  readonly held: ReadonlyMap<string, unknown>;
  /** Those of them the server's own code writes, whatever the parent handed. */
  readonly loads: readonly string[];
}

/** One component's data, and the component it was loaded for. */
interface Claim {
  /** The document's entry: the loaded values, by member. */
  readonly loaded: Fields;
  /** The name the server gave it: the tree, the type and the place. */
  readonly name: string;
  /** What its component had been handed when the data landed, before it did. */
  readonly handed: Handed;
  /** Whether the server left each object of those as it was handed, by the member, once it has been asked. */
  readonly untouched: Map<string, boolean>;
}

/** What an element took. The element is the key, so a list that reorders moves its rows' data. */
const claimOfElement = new WeakMap<Element, Claim>();

/** Whom an entry of the document was loaded for, once it has been taken. */
const claimOfEntry = new WeakMap<Fields, Claim>();

/** Every object a component had been handed when its data landed. What another element is handed may be one of them. */
const handedObjects = new WeakSet<object>();

/** Whom each name of a tree was last loaded for, whichever document its data came with. */
const lastClaims = new WeakMap<BuildOwner, Map<string, Claim>>();

/** The elements that have asked for their data: one asks by its place the first time alone. */
const asked = new WeakSet<Element>();

/** The document an instance found nothing in: a kept one holds its own state from then on. */
const unanswered = new WeakMap<object, object | null>();

/** The frame each tree first built in with the document's data: the one the server drew. */
const arrivals = new WeakMap<BuildOwner, { readonly data: object | null; readonly frame: number }>();

/**
 * Lands on `component`, a fresh instance `element` is about to build, what the server loaded for it.
 * `name` is what the server would call the place the element stands in.
 */
export function takeServerData(component: object, element: Element, name: string, owner: BuildOwner): void {
  if (wasServed(component) || unanswered.get(component) === serverData()) return;
  const byPlace = isArriving(owner) && !asked.has(element);
  asked.add(element);
  const handed = handedTo(component);
  const claim = claimFor(component, element, name, handed, byPlace, lastClaimsOf(owner));
  if (claim === undefined) {
    unanswered.set(component, serverData());
    return;
  }
  claimOfElement.set(element, claim);
  takeServerFields(component, claim.loaded, (member, land) => {
    if (!handed.members.has(member)) return true;
    // What the parent hands NOW wins: a member it changed since the data was taken is not the server's, and
    // neither is an object the server left as it was handed.
    if (!Object.is(handed.members.get(member), claim.handed.members.get(member))) return false;
    let untouched = claim.untouched.get(member);
    if (untouched === undefined) claim.untouched.set(member, (untouched = isLeftAs(handed.held.get(member), claim.loaded[member], land)));
    return !untouched;
  });
}

/** Whether `element` holds data still, which it keeps where a navigation brought the document none. */
export function holdsServerData(element: Element): boolean {
  return claimOfElement.has(element);
}

/** Whether `owner` is building the tree the document's data was drawn with. */
function isArriving(owner: BuildOwner): boolean {
  const data = serverData();
  let arrival = arrivals.get(owner);
  if (arrival === undefined || arrival.data !== data) {
    arrival = { data, frame: owner.frame };
    arrivals.set(owner, arrival);
  }
  return arrival.frame === owner.frame;
}

function claimFor(
  component: object,
  element: Element,
  name: string,
  handed: Handed,
  byPlace: boolean,
  last: Map<string, Claim>,
): Claim | undefined {
  const names = serverNamesOf(componentIdentity(component));
  const kept = claimOfElement.get(element);
  // An object another component was loaded with goes on being that one's, though it says what this one was handed.
  const held =
    kept !== undefined && holdsAnothers(handed, kept.handed) ? (nearest([kept, ...names.map((at) => last.get(at))], handed) ?? kept) : kept;
  if (held !== undefined && serverFieldsOf(held.name) === held.loaded) {
    return isSame(held.handed, handed) ? held : (loadedWith(component, handed) ?? held);
  }
  // Where the server drew it, the entry is its own, though a row of the layout that looks like it built first.
  if (held === undefined && byPlace && (isFree(name) || missedBy(name, handed) < Infinity))
    return claimEntry(name, asEntrySays(name, handed, asItWas(handed, last.get(name))), last);
  // An element that holds nothing asks under its place, and under a name it was loaded by before it left.
  const before = held === undefined ? names.filter((at) => last.has(at) && isSame(last.get(at)!.handed, handed)) : [];
  const own = held === undefined ? [name, ...before] : [held.name];
  const others = held === undefined ? [] : [name, ...names];
  const entryFor = (...asked: readonly Handed[]): Claim | undefined => {
    let found: { readonly at: string; readonly wanted: Handed } | undefined;
    let least = Infinity;
    for (const among of [own, others]) {
      for (const wanted of asked) {
        for (const at of among) {
          if (!isFree(at)) continue;
          const before = last.get(at);
          const isItsOwn = before !== undefined && isSame(before.handed, wanted);
          const missed = missedBy(at, wanted, isItsOwn ? before : held);
          // One that answers as well for the component its name was last loaded for is that one's.
          const isAnothers = before !== undefined && !isItsOwn && missedBy(at, before.handed, before) <= missed;
          if (missed < least && !isAnothers) {
            found = { at, wanted };
            least = missed;
          }
        }
      }
    }
    if (found === undefined) return undefined;
    return claimEntry(found.at, held === undefined ? asEntrySays(found.at, handed, found.wanted) : found.wanted, last);
  };
  // The document is of the page as it first stood, so an object changed since is looked for as it was then, and as it
  // is now. Last comes what an element was handed when its data landed, beside which the parent's new argument stays:
  // a navigation has brought another answer.
  const was = asItWas(handed, held ?? nearest(before.map((at) => last.get(at)), handed));
  return (
    entryFor(was, handed) ??
    loadedWith(component, handed) ??
    (held && (entryFor(held.handed) ?? loadedWith(component, held.handed) ?? held))
  );
}

/** Whether `handed` holds an object that another component had been handed when its data landed, and `then` does not. */
function holdsAnothers(handed: Handed, then: Handed): boolean {
  return [...handed.held].some(([member, value]) => isObject(value) && value !== then.held.get(member) && handedObjects.has(value));
}

function lastClaimsOf(owner: BuildOwner): Map<string, Claim> {
  let last = lastClaims.get(owner);
  if (last === undefined) lastClaims.set(owner, (last = new Map()));
  return last;
}

/** Takes the document's entry under `name`, which it carries, for a component handed `handed`. */
function claimEntry(name: string, handed: Handed, last: Map<string, Claim>): Claim {
  const loaded = serverFieldsOf(name)!;
  const claim: Claim = { loaded, name, handed, untouched: new Map() };
  for (const value of handed.held.values()) if (isObject(value)) handedObjects.add(value);
  claimOfEntry.set(loaded, claim);
  last.set(name, claim);
  return claim;
}

function isFree(name: string): boolean {
  const entry = serverFieldsOf(name);
  return entry !== null && !claimOfEntry.has(entry);
}

/** The data of a component of this type handed the same, wherever the server drew it. */
function loadedWith(component: object, handed: Handed): Claim | undefined {
  return nearest(
    serverNamesOf(componentIdentity(component)).map((name) => claimOfEntry.get(serverFieldsOf(name)!)),
    handed,
  );
}

/** The one of `claims` whose component was handed what `handed` holds: the very values first, and then what says the same. */
function nearest(claims: readonly (Claim | undefined)[], handed: Handed): Claim | undefined {
  let near: Claim | undefined;
  let least = Infinity;
  for (const claim of claims) {
    if (claim === undefined || !isSame(claim.handed, handed)) continue;
    let others = 0;
    for (const [member, value] of handed.held) if (!Object.is(claim.handed.held.get(member), value)) others++;
    if (others < least) {
      near = claim;
      least = others;
    }
    if (others === 0) break;
  }
  return near;
}

/** Whether `a` and `b` are the same arguments: each says the same, or is the very object, whatever it says now. */
function isSame(a: Handed, b: Handed): boolean {
  const isItself = (member: string) => isObject(a.held.get(member)) && a.held.get(member) === b.held.get(member);
  return a.key === b.key && [...a.members].every(([member, witness]) => Object.is(b.members.get(member), witness) || isItself(member));
}

/** `handed` as it said when the data of `claim` landed, where that component was handed the same. */
function asItWas(handed: Handed, claim: Claim | undefined): Handed {
  if (claim === undefined || !isSame(claim.handed, handed)) return handed;
  const { members } = claim.handed;
  return [...members].every(([member, witness]) => Object.is(handed.members.get(member), witness)) ? handed : { ...handed, members };
}

/**
 * `handed` as the entry under `name` was loaded for it, for a component that comes to the page now: a member it says as it
 * said in `was` is the page's since, and any other is what the server has just made of it.
 */
function asEntrySays(name: string, handed: Handed, was: Handed): Handed {
  if (was === handed) return handed;
  const entry = serverFieldsOf(name)!;
  const saysWas = (member: string) => has(entry, member) && witnessOf(entry[member]) === was.members.get(member);
  return { ...handed, members: new Map([...handed.members].map(([member, now]) => [member, saysWas(member) ? was.members.get(member) : now] as const)) };
}

/**
 * How many of the arguments in `handed` the entry under `name` says otherwise, each one the server's code
 * writes itself, and Infinity where it was not loaded for a component handed them. An argument is said as the
 * parent hands it, or as the server last wrote it in `known`, the data of a component handed the same. One the
 * parent has changed since `known` has to be in the entry as it is now: nothing else tells whose the entry is.
 */
function missedBy(name: string, handed: Handed, known?: Claim): number {
  const entry = serverFieldsOf(name);
  if (entry === null) return Infinity;
  let missed = 0;
  for (const [member, witness] of handed.members) {
    const isKept = known === undefined || Object.is(known.handed.members.get(member), witness);
    const said = has(entry, member) ? witnessOf(entry[member]) : undefined;
    if (said === undefined ? isKept : said === witness || (isKept && known !== undefined && said === witnessOf(known.loaded[member]))) continue;
    if (!isKept || !handed.loads.includes(member)) return Infinity;
    missed++;
  }
  return missed;
}

/** What `component` holds before anything lands on it, for each member the build says its parent hands it. */
function handedTo(component: object): Handed {
  const { $handed: names = [], $loads: loads = [], $hydration: crossing = {} } = component.constructor as {
    $handed?: readonly string[];
    $loads?: readonly string[];
    $hydration?: object;
  };
  const held = new Map(names.map((name) => [name, (component as Fields)[name]] as const));
  const members = new Map([...held].map(([name, value]) => [name, has(crossing, name) ? witnessOf(value) : value] as const));
  return { key: (component as { readonly key?: string | null }).key ?? null, members, held, loads };
}

/**
 * What tells a value from another: the text it crosses the wire in, which every value and collection of
 * the runtime writes itself in (`toJSON`), so a list handed as a new array of the same items is the same,
 * and one the page changed in place is not. A value with no such text, and one that never crosses, is
 * told by itself.
 */
function witnessOf(value: unknown): unknown {
  try {
    return JSON.stringify(value ?? null, named) ?? value;
  } catch {
    return value;
  }
}

/** JSON writes a NaN and both infinities as null, and the server writes them by their names. */
function named(_: string, value: unknown): unknown {
  return typeof value === 'number' && !Number.isFinite(value) ? String(value) : value;
}

/** Whether the server left `handed` as it was: an object that says still what the document says of it, `said`. */
function isLeftAs(handed: unknown, said: unknown, land: () => unknown): boolean {
  if (!isObject(handed) || !isObject(said)) return false;
  try {
    return says(handed, said, land);
  } catch {
    // A member of the app's own that throws here says nothing.
    return false;
  }
}

/**
 * Whether `held` says `said`, the document's own text, and nothing that text leaves out. `land` answers what the text is
 * rebuilt as: its C# type tells a float from a double of the same digits, and a record kept behind its base's type from
 * one that lost a member. Where nothing tells, the answer is no: what was loaded lands, and the page's object is
 * replaced, where one kept by mistake would hide what was loaded. One thing alone is taken for the page's own that may
 * not be: behind its base's type, a record of another type and a member that is null now, which its class leaves out
 * then, are written as a record left alone is.
 */
function says(held: unknown, said: unknown, land: () => unknown): boolean {
  if (!isObject(said)) {
    const witness = witnessOf(held);
    // A float, an enum's value no member names and what a record computes from the time cross as another text, and
    // say what the rebuilt one says: landing it would change nothing.
    return witness === witnessOf(said) || (held != null && witness === witnessOf(rebuiltBy(land)));
  }
  if (!isObject(held)) return false;
  const own = writtenBy(held);
  const landed = rebuiltBy(land);
  const rebuilt = isObject(landed) ? (landed as Fields) : {};
  if (Array.isArray(own)) {
    const items = writtenBy(rebuilt);
    return Array.isArray(said) && own.length === said.length && said.every((item, at) => says(own[at], item, () => items[at]));
  }
  if (Array.isArray(said)) return false;
  return (
    // The server writes the members it computes too, which `held` answers itself. `$type` is a name of the wire's own.
    Object.entries(said).every(([name, member]) =>
      has(own, name) || name in held
        ? says((has(own, name) ? own : (held as Fields))[name], member, () => rebuilt[name])
        : name.startsWith('$'),
    ) &&
    // What it leaves out says null now, or is no member of the base `held` is kept behind.
    Object.entries(own).every(([name, member]) => has(said, name) || member == null || (derives(held, rebuilt) && !(name in rebuilt)))
  );
}

/** What `land` answers, or nothing: a member rebuilt without what no wire carries may throw. */
function rebuiltBy(land: () => unknown): unknown {
  try {
    return land();
  } catch {
    return undefined;
  }
}

/** What JSON is made of `value` from: itself, or what its class says. A list is an array, and any other object its members. */
function writtenBy(value: object): Fields {
  return ((value as { toJSON?: () => unknown }).toJSON?.() ?? value) as Fields;
}

/** Whether the class of `held` derives from the class of `rebuilt`, which a plain object has none of. */
function derives(held: object, rebuilt: object): boolean {
  const base = prototypeOf(rebuilt) as object;
  return base !== Object.prototype && base !== prototypeOf(held) && Object.prototype.isPrototypeOf.call(base, held);
}

function isObject(value: unknown): value is object {
  return typeof value === 'object' && value !== null;
}

function has(target: object, member: string): boolean {
  return Object.prototype.hasOwnProperty.call(target, member);
}
