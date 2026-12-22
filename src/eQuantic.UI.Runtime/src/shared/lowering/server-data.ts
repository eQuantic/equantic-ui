/**
 * WHOSE the server's data is, once the browser's tree starts to change (#2677).
 *
 * The server names what a component loaded by its position, and the browser's first tree is the one the
 * server drew, so the position answers for the first build. After it a list reorders, a row leaves, and
 * the position names somebody else: every build of a fresh instance asked by position, so a row that
 * moved took the data of whoever had stood there, a `Key` or not, and the data was written over the
 * arguments the parent had just handed.
 *
 * Flutter answers with its `State`: what an element holds stays with the element, a key moves both, and
 * the configuration is always the parent's. The same three rules here:
 *
 * - an element that took a component's data KEEPS it, wherever its key moves it;
 * - a member the parent hands another value than it did when the data was taken is the parent's;
 * - an element that enters the tree later finds its place's data taken, and takes it back only as the
 *   component it was loaded for, by type, key and arguments, once nobody holds it. A section closed and
 *   opened again shows what it showed. The browser cannot load again, where Flutter's new `State` would.
 */

import { componentIdentity, serverFieldsOf, serverNamesOf, takeServerFields, wasServed } from '../../core/component';
import type { Element } from '../components/Element';

type Fields = Record<string, unknown>;

/** One component's data, and whose it is. */
interface Claim {
  /** The document's entry: one component's loaded values, by member. */
  readonly loaded: Fields;
  /** The name the server gave it: the tree, the type and the place. */
  readonly name: string;
  /** The component's own key, which is what tells it from its siblings anywhere but in its place. */
  readonly key: string | null;
  /** What each loaded member held before the data landed, as text: what the parent had handed. */
  readonly handed: ReadonlyMap<string, string | undefined>;
  /** The element that shows it. */
  holder: Element;
}

/** What an element took. The element is the key, so a list that reorders moves its rows' data. */
const claimOfElement = new WeakMap<Element, Claim>();

/** Who took an entry of the document. By the entry, so the next page's data starts with nobody's. */
const claimOfEntry = new WeakMap<Fields, Claim>();

/** A component as this module reads it: the key it was given. */
interface Keyed {
  readonly key?: string | null;
}

/**
 * Lands on `component`, a fresh instance `element` is about to build, what the server loaded for it.
 * `name` is what the server would call the place the element stands in.
 */
export function takeServerData(component: object, element: Element, name: string): void {
  if (wasServed(component)) return;
  const claim = claimFor(component, element, name);
  if (claim === null) return;
  const handed = claim.handed;
  // What the parent hands NOW wins: a member it changed since the data was taken is not the server's.
  takeServerFields(component, claim.loaded, (member) => textOf(component, member) === handed.get(member));
}

function claimFor(component: object, element: Element, name: string): Claim | null {
  const held = claimOfElement.get(element);
  const here = serverFieldsOf(name);
  // A navigation that keeps the element brings its place a fresh answer; any other render finds the
  // element's own, and so does a navigation whose answer says nothing of it.
  if (held !== undefined && (here === null || held.loaded === here || held.name !== name)) return held;
  if (here !== null) {
    const taken = claimOfEntry.get(here);
    if (taken === undefined) return hold(element, claimed(component, element, name, here));
    if (isFreeFor(taken, component)) return hold(element, taken);
  }
  // Somebody else's place, or one past every place the server drew.
  return held ?? returning(component, element, name);
}

/** The data of a component that left and comes back under its key, at another place than it left. */
function returning(component: object, element: Element, name: string): Claim | null {
  if ((component as Keyed).key == null) return null;
  for (const sibling of serverNamesOf(componentIdentity(component))) {
    const claim = sibling === name ? undefined : claimOfEntry.get(serverFieldsOf(sibling)!);
    if (claim !== undefined && isFreeFor(claim, component)) return hold(element, claim);
  }
  return null;
}

/** Whether `element` holds data still, which it keeps where a navigation brought the document none. */
export function holdsServerData(element: Element): boolean {
  return claimOfElement.has(element);
}

/** The claim a first build makes: with what the parent handed, read before the data lands on it. */
function claimed(component: object, holder: Element, name: string, loaded: Fields): Claim {
  const handed = new Map(Object.keys(loaded).map((member) => [member, textOf(component, member)] as const));
  const claim: Claim = { loaded, name, key: (component as Keyed).key ?? null, handed, holder };
  claimOfEntry.set(loaded, claim);
  return claim;
}

function hold(element: Element, claim: Claim): Claim {
  claim.holder = element;
  claimOfElement.set(element, claim);
  return claim;
}

/** Whether nobody shows `claim`'s data now and `component` is the one it was loaded for. */
function isFreeFor(claim: Claim, component: object): boolean {
  if (claim.holder.isActive || claim.key !== ((component as Keyed).key ?? null)) return false;
  return [...claim.handed].every(([member, text]) => textOf(component, member) === text);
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
