/**
 * WHAT EACH COMPONENT'S POSITION LOWERED TO, so a render its owner asked for lowers the components it
 * built and nothing else (E3b-3, #1455; docs/ELEMENT-TREE-PLAN.md 3.7).
 *
 * A component's lowering is the node its build returned, lowered; and then its PARENTS act on that
 * node: a flex places it (`align-self`), a flexible lets it grow, a presence names its motion, a
 * shortcut marks it, a node's own funnel writes its key. So a component lowered alone is not yet what
 * the page drew. The record keeps the root as the component's own lowering left it (`snapshot`), and
 * the root as the page drew it is the same object, `root`, which its parents went on to change. What
 * they did is the difference between the two, and it is replayed on the root a lowering alone makes
 * (`replay`), but only where it is a difference the replay can say exactly: the replay of the snapshot
 * must give back the page's root, attribute for attribute, or the record is not patched alone.
 *
 * A parent can also READ what its child lowered to, and decide its own element from it (whether the
 * child asks for all of an axis, its transition list, the shortcut chord already on it), or walk into
 * the child's subtree and number its rows. Then the child's lowering is not its own: `reachedInto`
 * marks the record, and a patch climbs to the nearest record above it that nothing reached into, the
 * page in the end, which lowers whole as before.
 *
 * A parent that decides by ONE THING ABOUT ALL ITS CHILD HOLDS, however deep (whether anything in it is a Tab stop), asks
 * it as a question (`ask`), and each component the answer was read through keeps the question and its own answer. It is
 * still lowered alone while it answers the same, and the page lowers whole when it does not (#3383). What the parent
 * writes into, once it has its answer, is another matter: that component is lowered with it from then on (`writesBelow`).
 *
 * Between the two stands what a parent writes BY A RULE THAT READS THE CHILD'S ROOT: a section's direction or a
 * dragged item's Tab stop, written only where the child says none itself, or a style it takes the place of,
 * whatever the child's was. The difference it made to one root is not what it would do to another, but the rule
 * is known, so the record keeps it (`writeByRule`), with the root as it stood before and after it, and the replay asks
 * it again of the root a lowering alone makes, in its place among the differences.
 *
 * An animated builder has a record too: it draws its own frames, with no build of the component above it, so what it
 * lowers there stands in the page as a component lowered alone does (#2751).
 *
 * A render that lowers the page whole reads the records too: a component whose build, and every build below it, is the
 * one its record was lowered from comes to the same markup, so it STANDS (`standing`). Its root is made again from the
 * snapshot, for the nodes above it to write on, and what is inside the root is shared with the last render, which the
 * reconciler passes over whole (#2288). It is Flutter's rule for a subtree handed the same widget, kept on through the
 * drawing.
 *
 * Held weakly, by position and by root: a position that leaves the tree, or a root the page no longer
 * draws, takes its record with it.
 */

import type { HtmlNode } from '../core/types';
import type { Element as Position } from './components/Element';
import { Scoped } from './scoped';
import { isAtomicClass } from './style-atomizer';

/** A node of a lowering as its own lowering left it, before any parent acted on it. */
export interface RootSnapshot {
  readonly key: string | number | undefined;
  readonly attributes: Readonly<Record<string, string | undefined>>;
  readonly events: Readonly<Record<string, unknown>>;
}

/**
 * How an ancestor wrote on a root by what the root says itself: the rule, which reads the root it is given and writes on
 * it, and the root as it stood before and after. What the other ancestors did is the difference between one rule's
 * `after` and the next one's `before`, so nothing a rule wrote is ever taken for a difference.
 */
export interface RootRule {
  readonly before: RootSnapshot;
  readonly write: (root: HtmlNode) => void;
  readonly after: RootSnapshot;
}

/**
 * What an ancestor asks of all that a node holds, to decide its own element by. It says its answer as a value that
 * compares, and asks itself of what the node holds through `ask`, so it goes no deeper than what settles it.
 */
export type Question<A extends boolean | string = boolean | string> = (node: HtmlNode) => A;

/** What the position of a component, or of an animated builder, lowered to in the last render that lowered it. */
export interface LoweredRecord {
  /** The position. */
  readonly position: Position;
  /** The record of the nearest one above, in the same tree: what a patch climbs to. */
  parent: LoweredRecord | null;
  /** The root it lowered to, as the page drew it, its parents' changes included. Null: nothing. */
  root: HtmlNode | null;
  /** The same root as the component's own lowering left it. */
  snapshot: RootSnapshot | null;
  /** An ancestor read what this lowered to, or walked into it: it cannot be lowered alone. */
  reachedInto: boolean;
  /** An ancestor wrote inside what this lowered to, below the root or on it as a part: the markup is not its own any more. */
  writtenInto: boolean;
  /** Something at the position or below it built since this was lowered, so it no longer says what the page draws. */
  stale: boolean;
  /** Everything in it says all it has to say in its element (`LoweringStrategy.stands`). */
  stands: boolean;
  /** The controls it left to the nodes above it, as it left them. */
  controls: readonly OpenControl[];
  /** What it left in the `Flexible`'s slot it stands in. Null: it stands in none. */
  slot: LeftInSlot | null;
  /** What its ancestors write on the root by a rule that reads it, from the nearest one out. */
  rules: readonly RootRule[];
  /**
   * The label and description parts, and the controls one could name, that its lowering left to the nodes above it
   * (`leftOpen`, naming-parts.ts). A lowering alone that leaves others changes what those nodes decided.
   */
  leaves: string;
  /** The questions its ancestors decided by, with what it answered. Null: none asked, or settled before it. */
  answers: Map<Question, boolean | string> | null;
  /** What the lowering needs to lower it again exactly as it did: its context and its ambients. */
  inputs: unknown;
}

/** A control a lowering left to the nodes above it, by what those nodes read of it (naming-parts.ts). */
export interface OpenControl {
  readonly target: HtmlNode;
  readonly within: LoweredRecord | null;
  readonly claimed: boolean;
  readonly named: boolean;
}

/** What a lowering left in the slot it stands in, by what a wrapper around it reads there (slot.ts). */
export interface LeftInSlot {
  /** The element nearest the slot is its root, which a render it stands in makes anew. */
  readonly byItsRoot: boolean;
  readonly keepsWidth: boolean;
  readonly keepsHeight: boolean;
  /** The components those sizes were read from. */
  readonly within: readonly (LoweredRecord | null)[];
}

const byPosition = new WeakMap<object, LoweredRecord>();
/** How many component lowerings ran: the test seam a render's cost is counted by. */
let lowerings = 0;

/** Test seam: how many components have been lowered so far. */
export function componentLowerings(): number {
  return lowerings;
}

const byRoot = new WeakMap<object, LoweredRecord>();
/** The rules kept for a node nothing has a record of, one list for each who draws it again (`rulesOn`): an animated
 * builder inside another holds the same nodes as the one around it, and each draws frames of its own. */
const followed = new WeakMap<object, RootRule[][]>();
const open = new Scoped<LoweredRecord | null>(null);

/** The positions the owner built while `collectBuilds` runs, in the order they built. */
let built: Position[] | null = null;

/** Called for every position an owner is about to build (`element-engine.ts`): kept while a collection runs. */
export function noteBuilding(position: Position | null): void {
  if (built && position) built.push(position);
}

/**
 * `position` built `node`. What was lowered for it, and for each one it stands in, no longer says what the page draws,
 * unless the node is the very one it built before: what is below that one builds and says so for itself. A frame that
 * builds every position has something no build is told of changed, so there the same node may draw something else.
 */
export function noteBuilt(position: Position | null, node: unknown, everyPosition: boolean): void {
  if (!everyPosition && position?.childAt(0)?.configuration === node) return;
  for (let at = position; at; at = at.parent) {
    const record = byPosition.get(at);
    if (record) record.stale = true;
  }
}

/** Runs `build` and answers what it returned and the positions it built. */
export function collectBuilds<T>(build: () => T): { result: T; positions: Position[] } {
  const outer = built;
  const positions: Position[] = [];
  built = positions;
  try {
    return { result: build(), positions };
  } finally {
    built = outer;
  }
}

/** The component lowering in flight, innermost first: what declares a shortcut now. */
export function openRecord(): LoweredRecord | null {
  return open.value;
}

/**
 * The position of the one of `records` that `record` is, or stands below: what declared a shortcut
 * whose binding names `record`. Matched by POSITION, since a component lowered again records itself
 * anew there: a binding declared before names the old record, one declared now names the new one,
 * and both belong to the same component. Undefined when `record` stands under none of them.
 */
export function declarerAmong(records: readonly LoweredRecord[], record: unknown): Position | undefined {
  for (let at = record as LoweredRecord | null | undefined; at; at = at.parent) {
    const position = at.position;
    if (records.some((candidate) => candidate.position === position)) return position;
  }
  return undefined;
}

/** The record of `position`, from the last render that lowered it, or null. */
export function recordOf(position: object): LoweredRecord | null {
  return byPosition.get(position) ?? null;
}

/**
 * Lowers what stands at `position` through `lower`, and keeps what it lowered to. Everything recorded
 * inside it has this one as its parent.
 */
export function lowerRecorded(
  position: Position,
  inputs: unknown,
  lower: () => HtmlNode | null,
  parent: LoweredRecord | null = open.value,
): HtmlNode | null {
  if ((position.configuration as { nodeKind?: string }).nodeKind === 'component') lowerings++;
  const record: LoweredRecord = {
    position,
    parent,
    root: null,
    snapshot: null,
    reachedInto: false,
    writtenInto: false,
    stale: false,
    stands: true,
    controls: [],
    slot: null,
    rules: [],
    leaves: '',
    answers: null,
    inputs,
  };
  const lowered = lowerWithin(record, lower);
  keep(record, lowered);
  // A component stands only if all it holds does.
  if (parent && !record.stands) parent.stands = false;
  return lowered;
}

/** What is being lowered says more than its element does (a shortcut, a panel, a part of a name): it is lowered again in
 * every render that reaches it. */
export function doesNotStand(): void {
  if (open.value) open.value.stands = false;
}

/** The roots made for components that stood, whose children the last render's tree holds too. */
const stood = new WeakSet<object>();

/** What each node the last render drew was made anew as, for this one to write on. */
const madeAnew = new WeakMap<HtmlNode, HtmlNode>();

/**
 * What the component at `position` lowered to, when it would lower to the same again: nothing at the position or below
 * it built, everything in it stands, no ancestor wrote inside it, and `sameInputs` says it is lowered with what it was.
 * The root is a new node, as the component's own lowering left it, and its children are the ones it had. Null when it
 * has to be lowered.
 */
export function standing(position: Position, sameInputs: (record: LoweredRecord) => boolean): LoweredRecord | null {
  const record = byPosition.get(position);
  if (!record || record.stale || !record.stands || record.writtenInto || !record.root || !record.snapshot) return null;
  // A component whose build is another one shares its root, which names the one inside: that one stands, below it.
  if (byRoot.get(record.root)?.position !== position || !sameInputs(record)) return null;
  const { key, attributes, events } = record.snapshot;
  const root = { ...record.root, attributes: { ...attributes }, events: { ...events } } as HtmlNode;
  if (key === undefined) delete root.key;
  else root.key = key as string;
  stood.add(root);
  record.controls = record.controls.map((control) => (control.target === record.root ? { ...control, target: root } : control));
  record.root = root;
  record.reachedInto = false;
  record.rules = [];
  record.answers = null;
  record.parent = open.value;
  byRoot.set(root, record);
  return record;
}

/**
 * `node`, which stands inside `root`, for an ancestor to write on. Where the root stood its children are the last
 * render's too, so each node on the way down to this one is made anew, and the last render keeps what it drew.
 */
export function ownIn(root: HtmlNode | null, node: HtmlNode): HtmlNode {
  // Another ancestor wrote in here first: the node is this render's own already.
  const already = latest(node);
  if (already !== node || !root || root === node || !stood.has(root)) return already;
  const own = (at: HtmlNode): HtmlNode | null => {
    for (let index = 0; index < at.children.length; index++) {
      const child = at.children[index];
      const copy = child === node || child.children.length > 0 ? copyOf(child) : null;
      const found = copy && (child === node ? copy : own(copy));
      if (!found) continue;
      at.children = at.children.slice();
      at.children[index] = copy!;
      return found;
    }
    return null;
  };
  return own(root) ?? node;
}

/**
 * An ancestor is about to write on `node` and on what it holds, whatever component drew it: none of those components is
 * lowered alone, or stands in the next render, and one that stood in this one is given markup of its own first.
 */
export function writesInto(node: HtmlNode): void {
  writesBelow(node);
  for (const child of node.children) writesInto(child);
}

/**
 * An ancestor is about to write on some of what `node` holds, and says so of each node on its way down: the component
 * whose root it is is lowered with that ancestor from here on, and one that stood in this render is given markup of its
 * own first. The components inside are left as they are, so one the ancestor writes nothing in still stands.
 */
export function writesBelow(node: HtmlNode): void {
  reachedInto(node);
  for (let record = byRoot.get(node) ?? null; record && record.root === node; record = record.parent)
    record.writtenInto = true;
  // Once: what it holds is its own from then on.
  if (stood.delete(node)) node.children = node.children.map(deepCopyOf);
}

/** Whether `node` is the root of a component that stood, so what it holds is the last render's too. */
export function sharesWhatItHolds(node: HtmlNode): boolean {
  return stood.has(node);
}

function copyOf(node: HtmlNode): HtmlNode {
  return { ...node, attributes: { ...node.attributes }, events: { ...node.events } };
}

/** `node`, or what it was made anew as. */
function latest(node: HtmlNode): HtmlNode {
  let at = node;
  for (let next = madeAnew.get(at); next; next = madeAnew.get(at)) at = next;
  return at;
}

/** `node` and all it holds, made anew. The records of the components inside name the copies, so writing on one marks them,
 * and so do the controls each leaves. */
function deepCopyOf(node: HtmlNode): HtmlNode {
  const copy = copyOf(node);
  madeAnew.set(node, copy);
  copy.children = node.children.map(deepCopyOf);
  const innermost = byRoot.get(node);
  for (let record = innermost ?? null; record && record.root === node; record = record.parent) {
    record.root = copy;
    record.controls = record.controls.map((control) => ({ ...control, target: latest(control.target) }));
  }
  if (innermost) byRoot.set(copy, innermost);
  return copy;
}

/** Runs `lower` with `record` as the lowering in flight, so what is lowered and declared in it stands below `record`. */
export function lowerWithin<T>(record: LoweredRecord, lower: () => T): T {
  return open.during(record, lower);
}

/** Keeps `lowered` as what `record`'s position drew, as its own lowering left it. */
export function keep(record: LoweredRecord, lowered: HtmlNode | null): void {
  record.root = lowered;
  record.snapshot = lowered ? snapshotOf(lowered) : null;
  record.reachedInto = false;
  record.rules = [];
  byPosition.set(record.position, record);
  // The INNERMOST record names a root: a component whose build returns another shares its root with it, and
  // the outer one is kept last, after the one inside it, which must stay reachable (review of #2315).
  if (lowered && !byRoot.has(lowered)) byRoot.set(lowered, record);
}

/**
 * An ancestor reads what `node` lowered to, or walks into it: when it is a component's root, that
 * component cannot be lowered alone. Called by every reader of a lowered child, and on every node a
 * walk over a lowered subtree visits, but the ones the walk settles by the root alone (a composite's cells).
 */
export function reachedInto(node: HtmlNode | null | undefined): void {
  if (!node) return;
  // Every component whose root it is, from the innermost out: each would otherwise be lowered alone past a
  // decision its own lowering fed.
  for (let record = byRoot.get(node) ?? null; record && record.root === node; record = record.parent)
    record.reachedInto = true;
}

/**
 * What `node` answers to `question`, for an ancestor that decides by it. When the node is a component's root the answer
 * is kept with its record, so the component may be lowered alone for as long as it answers the same (`answersAlike`).
 */
export function ask<A extends boolean | string>(question: Question<A>, node: HtmlNode): A {
  const answer = question(node);
  for (let record = byRoot.get(node) ?? null; record && record.root === node; record = record.parent)
    (record.answers ??= new Map()).set(question, answer);
  return answer;
}

/** Whether `next`, what the component of `record` lowered to alone, answers what its ancestors asked as it did before.
 * It is asked for good: the answers are kept with its new record. */
export function answersAlike(record: LoweredRecord, next: HtmlNode | null): boolean {
  if (!record.answers) return true;
  return next !== null && [...record.answers].every(([question, answer]) => ask(question, next) === answer);
}

/**
 * An ancestor writes on `node`, what its child lowered to, by a rule that reads it: `write` decides from the node it is
 * given and from nothing else, and writes on it alone. When the node is a component's root the rule is kept with its
 * record, so the component can still be lowered alone: what it says about itself may come or go, and the rule answers for
 * the new root (`replay`). Where two ancestors write the same attribute only if it is unsaid, the nearest one wrote first
 * and the other finds it said.
 */
export function writeByRule(node: HtmlNode, write: (root: HtmlNode) => void): void {
  if (byRoot.get(node)?.root !== node && !followed.has(node)) return write(node);
  const before = snapshotOf(node);
  write(node);
  keepRule(node, { before, write, after: snapshotOf(node) });
}

/** The rules ancestors write on `node` by from here on, for a drawing that is no component's to do them again (#2751). */
export function rulesOn(node: HtmlNode): readonly RootRule[] {
  const rules: RootRule[] = [];
  const lists = followed.get(node);
  if (lists) lists.push(rules);
  else followed.set(node, [rules]);
  return rules;
}

/** Keeps `rule` with every component whose root `node` is, from the innermost out, as `reachedInto` walks them, and with
 * whoever follows the node. */
function keepRule(node: HtmlNode, rule: RootRule): void {
  for (const rules of followed.get(node) ?? []) rules.push(rule);
  for (let record = byRoot.get(node) ?? null; record && record.root === node; record = record.parent)
    record.rules = [...record.rules, rule];
}

/**
 * An ancestor wrote into what `record` lowered to, below its root, where `reachedInto` cannot see it: a part's id, or
 * the ids a control is named by (naming-parts.ts, #1916). `record` and every record between it and `reacher`, the
 * component whose lowering did the writing, are marked, so none of them is lowered alone and loses what was written, and
 * none stands with it in the next render.
 */
export function wroteFrom(record: LoweredRecord | null, reacher: LoweredRecord | null): void {
  for (let at = record; at && at !== reacher; at = at.parent) at.writtenInto = true;
  reachedFrom(record, reacher);
}

/** An ancestor read what `record` lowered to, below its root, and decided by it, as a wrapper in a slot does (slot.ts):
 * marked as `wroteFrom` marks them, but nothing was written, so each may stand and be read again. */
export function reachedFrom(record: LoweredRecord | null, reacher: LoweredRecord | null): void {
  for (let at = record; at && at !== reacher; at = at.parent) at.reachedInto = true;
}

/**
 * The record to lower again for a component that built: its own, unless an ancestor reached into it,
 * or it has none (a component a container placed itself, read through for what it builds); then the
 * nearest one above that nothing reached into. Null when there is none: the page lowers whole.
 */
export function patchableAt(position: Position): LoweredRecord | null {
  let record: LoweredRecord | null = null;
  for (let at: Position | null = position; at && !record; at = at.parent) record = recordOf(at);
  while (record && (record.reachedInto || !record.root || !record.snapshot)) record = record.parent;
  return record;
}

/**
 * What the record's parents did to its root, done again to `next`, the root a lowering alone made.
 * Null when what they did cannot be said exactly: the replay of the snapshot does not give back the
 * root the page drew, so the record must not be patched alone. An id is a composite's, counted over the
 * roles of its row's cells: a root whose role changed counts another way, and its composite counts again.
 */
export function replay(
  record: Pick<LoweredRecord, 'root' | 'snapshot' | 'rules'>,
  next: HtmlNode | null,
): HtmlNode | null | undefined {
  const drawn = record.root;
  const before = record.snapshot;
  if (!drawn || !before || !next) return next === null && drawn === null ? null : undefined;
  // The replay must give back what the page drew from what the component lowered to; anything it
  // cannot say exactly is refused rather than guessed.
  const check = redo(before, record.rules, drawn, before, drawn.tag);
  if (!check || !same(check.root, snapshotOf(drawn))) return undefined;
  if (before.attributes['id'] !== drawn.attributes['id'] && before.attributes['role'] !== next.attributes['role']) return undefined;
  const done = redo(before, record.rules, drawn, snapshotOf(next), next.tag);
  if (!done) return undefined;
  if (done.root.key === undefined) delete next.key;
  else next.key = done.root.key as string;
  next.attributes = { ...done.root.attributes } as Record<string, string>;
  next.events = { ...done.root.events } as HtmlNode['events'];
  // The records the fresh lowering made hold the rules too, for the next time one of them is lowered alone.
  for (const rule of done.rules) keepRule(next, rule);
  return next;
}

/** Whether `node` is still as `snapshot` left it: nothing above it wrote on it. */
export function unchanged(node: HtmlNode, snapshot: RootSnapshot): boolean {
  return same(snapshotOf(node), snapshot);
}

/**
 * What the ancestors did from `before` to `drawn`, in the order they did it, laid on `target`, a root of the tag `tag`:
 * the difference up to each rule, then the rule, asked of the root it finds, and after the last one the difference that is
 * left. Answers the root it comes to and the rules as they were asked on the way, or undefined where a difference cannot
 * be said.
 */
function redo(
  before: RootSnapshot,
  rules: readonly RootRule[],
  drawn: HtmlNode,
  target: RootSnapshot,
  tag: string,
): { root: RootSnapshot; rules: RootRule[] } | undefined {
  const asked: RootRule[] = [];
  let from = before;
  let root = target;
  for (const rule of rules) {
    const found = apply(from, rule.before, root);
    if (!found) return undefined;
    const node = nodeOf(found, tag);
    rule.write(node);
    root = snapshotOf(node);
    asked.push({ before: found, write: rule.write, after: root });
    from = rule.after;
  }
  const last = apply(from, snapshotOf(drawn), root);
  return last && { root: last, rules: asked };
}

/** `root` as a node a rule reads and writes on: its element alone, with nothing inside. */
function nodeOf(root: RootSnapshot, tag: string): HtmlNode {
  return {
    tag,
    key: root.key,
    attributes: { ...root.attributes },
    events: { ...root.events },
    children: [],
  } as unknown as HtmlNode;
}

export function snapshotOf(node: HtmlNode): RootSnapshot {
  return { key: node.key ?? undefined, attributes: { ...node.attributes }, events: { ...node.events } };
}

/**
 * `target` with the difference from `before` to `after` laid on it: a key set, an attribute written
 * or taken away, an event handled, and classes as the lowering adds them, a semantic class in front
 * and an atomic one into the sorted set behind.
 */
function apply(before: RootSnapshot, after: RootSnapshot, target: RootSnapshot): RootSnapshot | undefined {
  const attributes: Record<string, string | undefined> = { ...target.attributes };
  for (const name of new Set([...Object.keys(before.attributes), ...Object.keys(after.attributes)])) {
    if (name === 'class') continue;
    if (before.attributes[name] === after.attributes[name]) continue;
    if (after.attributes[name] === undefined) delete attributes[name];
    else attributes[name] = after.attributes[name];
  }
  const classes = mergeClasses(before.attributes['class'], after.attributes['class'], target.attributes['class']);
  if (classes === undefined) return undefined;
  if (classes === '') delete attributes['class'];
  else attributes['class'] = classes;

  const events: Record<string, unknown> = { ...target.events };
  for (const name of new Set([...Object.keys(before.events), ...Object.keys(after.events)])) {
    if (before.events[name] === after.events[name]) continue;
    if (after.events[name] === undefined) delete events[name];
    else events[name] = after.events[name];
  }
  const key = before.key === after.key ? target.key : after.key;
  return { key, attributes, events };
}

/**
 * The classes `after` has over `before`, put on `target` the way the lowering puts them. Two ways
 * are known, and the one that gives back `after` from `before` is the one used:
 * - semantic classes in front and atomic ones as a sorted set behind (`prependClass`,
 *   `mergeAtomicDeclaration`, `replaceAtomicDeclaration`): the semantic classes a parent added stay
 *   where they stood around the child's own, and the atomic set takes the parent's and loses what
 *   the parent took away;
 * - the child's classes as one run, with the parent's before and after it (a class put in front of the
 *   string, or appended to it).
 * Neither giving back `after` means the classes cannot be said, and the record is not patched alone.
 */
function mergeClasses(before: string | undefined, after: string | undefined, target: string | undefined): string | undefined {
  // Nothing was done to them, so the target's stay in the order they are in.
  if (before === after) return target ?? '';
  const own = tokens(before);
  const drawn = tokens(after);
  const next = tokens(target);
  for (const model of [bySet, byRun]) {
    const back = model(own, drawn, own);
    if (back !== undefined && back.join(' ') === drawn.join(' ')) return model(own, drawn, next)?.join(' ');
  }
  return undefined;
}

/** Semantic classes in order, then the atomic ones sorted: what `mergeAtomicDeclaration` writes. */
function bySet(own: string[], drawn: string[], next: string[]): string[] | undefined {
  const removed = new Set(own.filter((c) => !drawn.includes(c)));
  const added = drawn.filter((c) => !own.includes(c));
  const firstOwn = drawn.findIndex((c) => own.includes(c) && !isAtomicClass(c));
  const lead = added.filter((c) => !isAtomicClass(c) && (firstOwn < 0 || drawn.indexOf(c) < firstOwn));
  const tail = added.filter((c) => !isAtomicClass(c) && !lead.includes(c));
  const kept = next.filter((c) => !removed.has(c));
  const semantic = [...lead, ...kept.filter((c) => !isAtomicClass(c)), ...tail];
  const atomic = [...new Set([...kept.filter(isAtomicClass), ...added.filter(isAtomicClass)])].sort();
  return [...semantic, ...atomic];
}

/** The child's classes as one run inside the parent's. */
function byRun(own: string[], drawn: string[], next: string[]): string[] | undefined {
  if (own.length === 0) return undefined;
  const first = drawn.indexOf(own[0]);
  if (first < 0 || drawn.slice(first, first + own.length).join(' ') !== own.join(' ')) return undefined;
  return [...drawn.slice(0, first), ...next, ...drawn.slice(first + own.length)];
}

function tokens(value: string | undefined): string[] {
  return (value ?? '').split(' ').filter(Boolean);
}

function same(a: RootSnapshot, b: RootSnapshot): boolean {
  if (a.key !== b.key) return false;
  return sameBag(a.attributes, b.attributes) && sameBag(a.events, b.events);
}

function sameBag(a: Readonly<Record<string, unknown>>, b: Readonly<Record<string, unknown>>): boolean {
  const keys = (bag: Readonly<Record<string, unknown>>) => Object.keys(bag).filter((name) => bag[name] !== undefined);
  const left = keys(a);
  if (left.length !== keys(b).length) return false;
  return left.every((name) => a[name] === b[name]);
}
