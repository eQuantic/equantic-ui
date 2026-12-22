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
 *   `State`, while the component is handed what it was handed then;
 * - a component handed what another one of the page was loaded with takes THAT one's data. A list with no
 *   keys keeps its elements in place and moves the arguments through them, and a component that left and
 *   comes back is a new element: the browser cannot load again, where Flutter's new `State` would;
 * - an element handed what nothing was loaded for keeps its data beside the new argument, which is the
 *   parent's: a row marked as chosen keeps its price. An element that holds none has its defaults.
 *
 * What a component is handed is what the build says its parent hands it (`static $handed`): a member of
 * its own is always the server's, whatever a fresh instance starts it from.
 *
 * A navigation brings a new answer for a tree the layout keeps, drawn by the server as it first stood. An
 * element takes from it the data loaded for what it is handed, looked for first under the name its own
 * data came by, then the data loaded for what it was handed when its own landed, and keeps what it held
 * where the answer has neither. An entry does not say everything its component was handed (a key and an
 * argument that never crosses are not in it), so one that still answers for the component its name was
 * last loaded for is that one's, and no other row takes it by looking like it.
 */

import { componentIdentity, serverData, serverFieldsOf, serverNamesOf, takeServerFields, wasServed } from '../../core/component';
import type { BuildOwner } from '../components/BuildOwner';
import type { Element } from '../components/Element';

type Fields = Record<string, unknown>;

/** What a component was handed: its key, and each member its parent gives it (`witnessOf`). */
interface Handed {
  readonly key: string | null;
  readonly members: ReadonlyMap<string, unknown>;
}

/** One component's data, and the component it was loaded for. */
interface Claim {
  /** The document's entry: the loaded values, by member. */
  readonly loaded: Fields;
  /** The name the server gave it: the tree, the type and the place. */
  readonly name: string;
  /** What its component had been handed when the data landed, before it did. */
  readonly handed: Handed;
}

/** What an element took. The element is the key, so a list that reorders moves its rows' data. */
const claimOfElement = new WeakMap<Element, Claim>();

/** Whom an entry of the document was loaded for, once it has been taken. */
const claimOfEntry = new WeakMap<Fields, Claim>();

/** Whom each name of a tree was last loaded for, whichever document its data came with. */
const loadedForOf = new WeakMap<BuildOwner, Map<string, Handed>>();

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
  const claim = claimFor(component, element, name, handed, byPlace, loadedForIn(owner));
  if (claim === undefined) {
    unanswered.set(component, serverData());
    return;
  }
  claimOfElement.set(element, claim);
  // What the parent hands NOW wins: a member it changed since the data was taken is not the server's.
  takeServerFields(
    component,
    claim.loaded,
    (member) => !handed.members.has(member) || Object.is(handed.members.get(member), claim.handed.members.get(member)),
  );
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
  loadedFor: Map<string, Handed>,
): Claim | undefined {
  const held = claimOfElement.get(element);
  if (held !== undefined && serverFieldsOf(held.name) === held.loaded) {
    return isSame(held.handed, handed) ? held : (loadedWith(component, handed) ?? held);
  }
  // Where the server drew it, the entry is its own, though a row of the layout that looks like it built first.
  if (held === undefined && byPlace && (isFree(name) || wasLoadedFor(name, handed))) return claimEntry(name, handed, loadedFor);
  const names = serverNamesOf(componentIdentity(component));
  const entryFor = (wanted: Handed, among: readonly string[], then = wanted): Claim | undefined => {
    const own = among.find(
      (at) => isFree(at) && wasLoadedFor(at, wanted) && saysWhatChanged(at, wanted, then) && !isAnothers(at, wanted, loadedFor),
    );
    return own === undefined ? undefined : claimEntry(own, wanted, loadedFor);
  };
  // An element that holds nothing asks under its place, and under a name it was loaded by before it left.
  if (held === undefined) {
    const before = names.filter((at) => isLoadedFor(at, handed, loadedFor));
    return entryFor(handed, [name, ...before]) ?? loadedWith(component, handed);
  }
  // Its data came with an earlier document: a navigation has brought another answer, for what it is
  // handed now, or else for what it was handed then, beside which the parent's new argument stays.
  const all = [held.name, name, ...names];
  return (
    entryFor(handed, all, held.handed) ??
    loadedWith(component, handed) ??
    entryFor(held.handed, all) ??
    loadedWith(component, held.handed) ??
    held
  );
}

function loadedForIn(owner: BuildOwner): Map<string, Handed> {
  let loadedFor = loadedForOf.get(owner);
  if (loadedFor === undefined) loadedForOf.set(owner, (loadedFor = new Map()));
  return loadedFor;
}

/** Whether what `name` last carried was loaded for a component handed `handed`. */
function isLoadedFor(name: string, handed: Handed, loadedFor: Map<string, Handed>): boolean {
  const last = loadedFor.get(name);
  return last !== undefined && isSame(last, handed);
}

/** Whether the entry under `name` still answers for the component that name was last loaded for, and `handed` is not it. */
function isAnothers(name: string, handed: Handed, loadedFor: Map<string, Handed>): boolean {
  const last = loadedFor.get(name);
  return last !== undefined && !isSame(last, handed) && wasLoadedFor(name, last);
}

/** Takes the document's entry under `name`, which it carries, for a component handed `handed`. */
function claimEntry(name: string, handed: Handed, loadedFor: Map<string, Handed>): Claim {
  const loaded = serverFieldsOf(name)!;
  const claim: Claim = { loaded, name, handed };
  claimOfEntry.set(loaded, claim);
  loadedFor.set(name, handed);
  return claim;
}

function isFree(name: string): boolean {
  const entry = serverFieldsOf(name);
  return entry !== null && !claimOfEntry.has(entry);
}

/** The data of a component of this type handed the same, wherever the server drew it. */
function loadedWith(component: object, handed: Handed): Claim | undefined {
  for (const name of serverNamesOf(componentIdentity(component))) {
    const claim = claimOfEntry.get(serverFieldsOf(name)!);
    if (claim !== undefined && isSame(claim.handed, handed)) return claim;
  }
  return undefined;
}

function isSame(a: Handed, b: Handed): boolean {
  return a.key === b.key && [...a.members].every(([member, witness]) => Object.is(b.members.get(member), witness));
}

/** Whether the entry under `name`, which nobody has taken, carries the arguments in `handed`, as the server wrote them. */
function wasLoadedFor(name: string, handed: Handed): boolean {
  const entry = serverFieldsOf(name);
  return (
    entry !== null &&
    [...handed.members].every(([member, witness]) => !has(entry, member) || witnessOf(entry[member]) === witness)
  );
}

/** Whether the entry under `name` carries every argument that is not what it was `then`: one it cannot say tells nothing of whose it is. */
function saysWhatChanged(name: string, handed: Handed, then: Handed): boolean {
  const entry = serverFieldsOf(name)!;
  return [...handed.members].every(([member, witness]) => has(entry, member) || Object.is(then.members.get(member), witness));
}

/** What `component` holds before anything lands on it, for each member the build says its parent hands it. */
function handedTo(component: object): Handed {
  const { $handed: names = [], $hydration: crossing = {} } = component.constructor as {
    $handed?: readonly string[];
    $hydration?: object;
  };
  const held = component as Fields;
  const members = new Map(
    names.map((name) => [name, has(crossing, name) ? witnessOf(held[name]) : held[name]] as const),
  );
  return { key: (component as { readonly key?: string | null }).key ?? null, members };
}

/**
 * What tells a value from another: the text it crosses the wire in, which every value and collection of
 * the runtime writes itself in (`toJSON`), so a list handed as a new array of the same items is the same,
 * and one the page changed in place is not. A value with no such text, and one that never crosses, is
 * told by itself.
 */
function witnessOf(value: unknown): unknown {
  // JSON writes a NaN and both infinities as null, and the server writes them by their names.
  if (typeof value === 'number' && !Number.isFinite(value)) return JSON.stringify(String(value));
  try {
    return JSON.stringify(value ?? null) ?? value;
  } catch {
    return value;
  }
}

function has(target: object, member: string): boolean {
  return Object.prototype.hasOwnProperty.call(target, member);
}
