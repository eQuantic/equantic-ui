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
 */

import { componentIdentity, serverFieldsOf, serverNamesOf, takeServerFields, wasServed } from '../../core/component';
import type { Element } from '../components/Element';

type Fields = Record<string, unknown>;

/** What a component was handed: its key, and each member that crosses, as text. */
interface Handed {
  readonly key: string | null;
  readonly members: ReadonlyMap<string, string | undefined>;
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

/** Whom an entry of the document was loaded for, once its place has built. */
const claimOfEntry = new WeakMap<Fields, Claim>();

/**
 * Lands on `component`, a fresh instance `element` is about to build, what the server loaded for it.
 * `name` is what the server would call the place the element stands in.
 */
export function takeServerData(component: object, element: Element, name: string): void {
  if (wasServed(component)) return;
  const handed = handedTo(component);
  const claim = claimFor(component, element, name, handed);
  if (claim === undefined) return;
  claimOfElement.set(element, claim);
  // What the parent hands NOW wins: a member it changed since the data was taken is not the server's.
  takeServerFields(component, claim.loaded, (member) => handed.members.get(member) === claim.handed.members.get(member));
}

/** Whether `element` holds data still, which it keeps where a navigation brought the document none. */
export function holdsServerData(element: Element): boolean {
  return claimOfElement.has(element);
}

function claimFor(component: object, element: Element, name: string, handed: Handed): Claim | undefined {
  const held = claimOfElement.get(element);
  const here = serverFieldsOf(name);
  // The first build of a place answers by the place alone, and so does a navigation's fresh answer for a
  // place whose element the layout kept. An element a key moved there holds its own.
  if (here !== null && !claimOfEntry.has(here) && (held === undefined || held.name === name)) {
    const claim: Claim = { loaded: here, name, handed };
    claimOfEntry.set(here, claim);
    return claim;
  }
  if (held !== undefined && isSame(held.handed, handed)) return held;
  return loadedWith(component, handed) ?? held;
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
  return a.key === b.key && [...a.members].every(([member, text]) => b.members.get(member) === text);
}

/** What `component` holds before anything lands on it, for each member the build says crosses. */
function handedTo(component: object): Handed {
  const { $hydration: crossing = {} } = component.constructor as { $hydration?: object };
  const members = new Map(Object.keys(crossing).map((member) => [member, textOf(component, member)] as const));
  return { key: (component as { readonly key?: string | null }).key ?? null, members };
}

/**
 * A member's value as the text it crosses the wire in, which every value and collection of the runtime
 * writes itself in (`toJSON`), so a list handed as a new array of the same items is the same, and one
 * the page changed in place is not. Undefined for a value with no such text, whose server data stays.
 */
function textOf(component: object, member: string): string | undefined {
  try {
    const value = (component as Fields)[member];
    // JSON writes a NaN and both infinities as null.
    return typeof value === 'number' ? String(value) : JSON.stringify(value);
  } catch {
    return undefined;
  }
}
