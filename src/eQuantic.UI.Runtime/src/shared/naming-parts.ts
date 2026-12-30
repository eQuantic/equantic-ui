/**
 * Which nameable each label part and description part reaches, settled as the browser's lowering unwinds (#1916; C#
 * twin: `NamingParts`, whose summary says why the rule is what it is; Photon's twin: `NamedByParts`).
 *
 * A part reaches the first ancestor that IS a nameable, or that HOLDS a nameable control no nearer part already
 * reached. The walk keeps two lists in reading order, the parts that reached nothing yet and the nameable controls it
 * met, and each node takes a mark of both before its subtree is lowered: what lies past the mark when it returns is its
 * subtree's. Two candidate controls are refused rather than guessed.
 *
 * A part takes its id only when it reaches a nameable, and the nameable lists the ids in `aria-labelledby` or
 * `aria-describedby`, after any it already lists, so the browser computes the name from what the parts say. A name read
 * through an id leaves out what is hidden inside it, and a merge hides the words it reads, so a part a merge read is
 * listed by the ids of those words (`wordsOf`), whichever of the two came first (#2856).
 */
import type { HtmlNode } from '../core/types';
import { openRecord, ownIn, reachedInto, wroteFrom, type LoweredRecord, type OpenControl } from './lowered-records';

/**
 * A part that reached nothing yet, and the component whose lowering it was lowered in (`within`). A part that has
 * passed a node holding a control names only a container from then on (`containerOnly`): the controls nearest to it
 * named themselves, and a control further away is not the one it stood beside.
 */
interface Pending {
  readonly describes: boolean;
  readonly host: HtmlNode;
  readonly id: string;
  readonly within: LoweredRecord | null;
  containerOnly: boolean;
}

/**
 * A nameable control the walk met, whether a nearer part already reached it, whether it carries a label of its own, and
 * the component it was lowered in.
 */
interface Candidate extends OpenControl {
  target: HtmlNode;
  claimed: boolean;
  /** The root of the component it was met in, when that component stood: what a part writes on the control, it writes on
   * a node of this render's own (`ownIn`). */
  readonly stoodIn: HtmlNode | null;
}

/** Where a node's subtree starts in the two lists. */
export interface PartsMark {
  readonly parts: number;
  readonly controls: number;
}

/** What each part's host was lowered as: nothing on the element says it. */
const hosts = new WeakMap<HtmlNode, 'label' | 'description'>();

/** Whether `node` is the host of a label part or of a description part, which its element does not say. */
export const partOf = (node: HtmlNode): 'label' | 'description' | undefined => hosts.get(node);

/** What a part gave the nameable it reached: the ids it is listed by, in which attribute of which element. */
interface Reached {
  readonly target: HtmlNode;
  readonly attribute: 'aria-labelledby' | 'aria-describedby';
  readonly id: string;
  ids: string;
}

/** The parts that reached a nameable, by their host. */
const reachedBy = new WeakMap<HtmlNode, Reached>();

/** How a merge read an element it hid (C# twin: `MergeRead`): one part whose id says it whole, a container whose id says
 *  its label and whose words follow, or a container that says nothing but its words. */
export type MergeRead = 'whole' | 'named' | 'into';

/** What a merge read and hid (C# twin: `RealizedElement.ReadByMerge`): still words of the part around it, unlike what an
 *  author left out of the reading. */
const reads = new WeakMap<HtmlNode, MergeRead>();

let pending: Pending[] = [];
let controls: Candidate[] = [];

/**
 * Runs one lowering walk with lists of its own, and puts back the lists of any walk it was started inside, so a walk
 * that fails leaves nothing behind for the next one.
 *
 * A walk that lowers components again alone (`relowerBuilt`) needs nothing more: a part that reached a nameable
 * outside the component it was lowered in, or a control a part outside reached, wrote into that component's lowering
 * from above, which marks it reached into (`reach`), so it is never lowered alone and draws again with its ancestor.
 * One that nothing reached and that now leaves another part or another control to the nodes above it is told by what it
 * leaves (`leftOpen`), and draws again with its ancestor too.
 */
export function inPartsWalk<T>(walk: () => T): T {
  const outer = { pending, controls };
  pending = [];
  controls = [];
  try {
    return walk();
  } finally {
    pending = outer.pending;
    controls = outer.controls;
  }
}

/** The lists' ends, before a node's subtree is lowered. */
export function beginParts(): PartsMark {
  return { parts: pending.length, controls: controls.length };
}

/**
 * What the nodes above will settle of what lies past the mark: each part that reached nothing yet and each control it
 * met, in reading order, by what the rules below read of them. Two lowerings of one subtree that leave the same are
 * settled the same way, whatever the subtree draws. Which element each part is drawn by is `partOf`'s to say.
 */
export function leftOpen(at: PartsMark): string {
  if (pending.length === at.parts && controls.length === at.controls) return '';
  const parts = pending.slice(at.parts).map((part) => (part.describes ? 'd' : 'l') + (part.containerOnly ? '-' : ''));
  const met = controls
    .slice(at.controls)
    .map((control) => (control.claimed ? 'x' : 'c') + (control.named ? 'n' : ''));
  return `${parts.join()}|${met.join()}`;
}

/** The controls past the mark, as they are now: what a component that stands leaves again (`leaveAgain`). */
export function controlsLeft(at: PartsMark): readonly OpenControl[] {
  return controls.slice(at.controls).map(({ target, within, claimed, named }) => ({ target, within, claimed, named }));
}

/** A component that stood leaves the controls it left when it was lowered. */
export function leaveAgain(record: LoweredRecord): void {
  for (const control of record.controls) controls.push({ ...control, stoodIn: record.root });
}

/**
 * A part lowered to `host`: it waits for the nameable it reaches. A part inside it is already among its words, so it
 * waits no more, and a control inside it is no candidate. A part that names a container only (`containerOnly`, the
 * vocabulary's `namesContainer`) is born in the state a part reaches by passing a node holding a control.
 */
export function partLowered(at: PartsMark, describes: boolean, host: HtmlNode, id: string, containerOnly: boolean): void {
  pending.length = at.parts;
  controls.length = at.controls;
  hosts.set(host, describes ? 'description' : 'label');
  pending.push({ describes, host, id, within: openRecord(), containerOnly });
}

/** A container that names itself: every part past the mark reaches `target`, and what it holds is no candidate outside. */
export function containerLowered(at: PartsMark, target: HtmlNode): void {
  reach(at, target, null);
  controls.length = at.controls;
}

/**
 * A nameable control: a part inside it reaches it, and it is then a candidate, claimed when one inside reached it. One
 * that carries a label of its own (`named`) is claimed against the parts that name: a field that names itself is no
 * field a dialog's title could be meant for. A name and a description are two channels, so the description beside it in
 * its own node still reaches it (C# twin: `NamingParts.Control`, #1609).
 */
export function controlLowered(at: PartsMark, target: HtmlNode, named: boolean): void {
  const claimed = pending.length > at.parts;
  reach(at, target, null);
  controls.length = at.controls;
  controls.push({ target, within: openRecord(), claimed, named, stoodIn: null });
}

/** A layer that is no dialog: a part inside it names nothing, and what it holds is no candidate outside it. */
export function boundaryLowered(at: PartsMark): void {
  pending.length = at.parts;
  controls.length = at.controls;
}

/**
 * Any other node: the parts past the mark that may still name a control reach the one candidate past it, which is then
 * claimed; two are refused. A node holding a control, claimed or not, leaves the parts still waiting to a container
 * alone: the controls beside them named themselves, and a control in another branch further up is not theirs.
 */
export function otherLowered(at: PartsMark, kind: string): void {
  if (pending.length === at.parts) return;
  let only: Candidate | null = null;
  let count = 0;
  for (let i = at.controls; i < controls.length; i++) {
    if (controls[i].claimed || controls[i].named) continue;
    only ??= controls[i];
    count++;
  }
  const seeking = pending.slice(at.parts).find((part) => !part.containerOnly);
  if (count > 1 && seeking) throw new Error(refusal(seeking.describes, kind, count));
  if (count === 1 && seeking) {
    reach(at, only!.target, only);
    only!.claimed = true;
  } else if (count === 0 && controls.length - at.controls === 1) {
    // A control that names itself, the node's one control, is described by the description parts beside it.
    const sole = controls[at.controls];
    if (sole.named && !sole.claimed && pending.slice(at.parts).some((part) => part.describes && !part.containerOnly)) {
      reach(at, sole.target, sole, true);
      sole.claimed = true;
    }
  }
  if (controls.length > at.controls) for (let i = at.parts; i < pending.length; i++) pending[i].containerOnly = true;
}

/** The words every producer refuses two candidates with (C# twin: `NamingParts.Refusal`). */
export function refusal(describes: boolean, kind: string, count: number): string {
  return (
    `A ${describes ? 'DescriptionPart' : 'LabelPart'} reaches a ${kind} holding ${count} controls it could ` +
    `${describes ? 'describe' : 'name'}, and it ${describes ? 'describes' : 'names'} none of them: give each ` +
    'field its own Column or Group, with its label and its control inside (#1916).'
  );
}

/**
 * The parts past the mark reach `target`, in reading order, and leave the list: every one of them for a container or a
 * control they stand inside (`only` null), and, for the one candidate a node holds (`only`), those that may still name
 * a control, the description parts alone for a control that names itself (`describesOnly`). A part, or a candidate, lowered inside a component that is not the one settling this node is written into
 * from above, so that component's lowering is no longer its own (`wroteFrom`): it draws again with its ancestor.
 */
function reach(at: PartsMark, target: HtmlNode, only: Candidate | null, describesOnly = false): void {
  const reacher = openRecord();
  const kept: Pending[] = [];
  let reached = false;
  let written = target;
  for (let i = at.parts; i < pending.length; i++) {
    const part = pending[i];
    if (only && (part.containerOnly || (describesOnly && !part.describes))) {
      kept.push(part);
      continue;
    }
    if (!reached && only) written = only.target = ownIn(only.stoodIn, target);
    part.host.attributes['id'] = part.id;
    wroteFrom(part.within, reacher);
    const attribute = part.describes ? 'aria-describedby' : 'aria-labelledby';
    const ids = wordsOf(part.host, part.id);
    const listed = written.attributes[attribute];
    written.attributes[attribute] = listed ? `${listed} ${ids}` : ids;
    reachedBy.set(part.host, { target: written, attribute, id: part.id, ids });
    reached = true;
  }
  if (only && reached) wroteFrom(only.within, reacher);
  pending.length = at.parts;
  pending.push(...kept);
}

/**
 * A nameable is listed by the words a merge hid from its part, so it reads what every component inside the part lowers
 * to, the ones with no merge yet included: each draws again with it, or the list keeps the ids of the words it had.
 */
function readInto(part: HtmlNode): void {
  for (const inner of part.children) {
    reachedInto(inner);
    readInto(inner);
  }
}

/** The classes of what stands over the page: a layer, a panel and its scrim (C# twin: `MergedReading.OverThePage`). */
const OVER_THE_PAGE = /(^| )eq-(overlay|anchor-panel|anchor-scrim)( |$)/;

/** Whether an element is a layer over the page, which nothing around it on the page reads: a reader meets it apart. */
export function overThePage(node: HtmlNode): boolean {
  return OVER_THE_PAGE.test(node.attributes['class'] ?? '');
}

/** Whether a reader of what holds an element passes over it: it is hidden, or it stands over the page (C# twin:
 *  `MergedReading.Hidden`). */
export function passedOver(node: HtmlNode): boolean {
  return node.attributes['aria-hidden'] === 'true' || node.attributes['hidden'] !== undefined || overThePage(node);
}

/** Whether an element is named by its author, an `aria-label` or an `alt`, rather than by what it holds (C# twin:
 *  NamedByAuthor). A name of spaces names nothing. */
export function namedByAuthor(node: HtmlNode): boolean {
  return !!node.attributes['aria-label']?.trim() || !!node.attributes['alt']?.trim();
}

/** A merge read this element and hides it, since its words are the merged stop's now. */
export function hideMerged(node: HtmlNode, read: MergeRead = 'whole'): void {
  node.attributes['aria-hidden'] = 'true';
  reads.set(node, read);
}

/** Whether a merge read this element and hid it. */
export const hiddenByMerge = (node: HtmlNode): boolean => reads.has(node);

/** How a merge read an element, or undefined when none did. */
export const readByMerge = (node: HtmlNode): MergeRead | undefined => reads.get(node);

/**
 * A merge read `host` and hid the words in it. When it is a part that reached a nameable, the nameable is listed by those
 * words from now on.
 */
export function partMerged(host: HtmlNode): void {
  const reached = reachedBy.get(host);
  if (!reached) return;
  const ids = wordsOf(host, reached.id);
  if (ids === reached.ids) return;
  // The merge is about to write on what it holds, so a control below a component that stood was made anew since the part
  // reached it: the one to list is the one the page draws.
  const target = ownIn(null, reached.target);
  const listed = ` ${target.attributes[reached.attribute]} `;
  target.attributes[reached.attribute] = listed.split(` ${reached.ids} `).join(` ${ids} `).trim();
  reached.ids = ids;
}

/** The element `id` names in a lowered tree, or null. */
export function elementOf(node: HtmlNode, id: string): HtmlNode | null {
  if (node.attributes['id'] === id) return node;
  for (const inner of node.children) {
    const found = elementOf(inner, id);
    if (found) return found;
  }
  return null;
}

/**
 * The ids a part, or a control, is listed by (C# twin: `NamingParts.WordsOf`): its own, `id`, unless a merge read what is
 * inside it. Then each word's, in reading order: what the merge hid, which is read however hidden when an id points at it,
 * and what stands beside it, an element whole. What its author named says that name alone, as it does outside a merge, and
 * what an author left out of the reading stays out.
 */
export function wordsOf(host: HtmlNode, id: string): string {
  readInto(host);
  if (!holdsMerged(host)) return id;
  const ids: string[] = [];
  let next = 0;
  // An earlier merge inside the part may have had its words numbered already.
  const fresh = (): string => {
    let free: string;
    do free = `${id}-${next++}`;
    while (elementOf(host, free));
    return free;
  };
  const collect = (node: HtmlNode): void => {
    for (const inner of node.children) {
      if (inner.tag === '#text') continue;
      const read = reads.get(inner);
      if (read) {
        if (read !== 'into' && inner.attributes['id']) ids.push(inner.attributes['id']);
        if (read === 'into') collect(inner);
      } else if (passedOver(inner)) continue;
      else if (holdsMerged(inner) && !namedByAuthor(inner)) collect(inner);
      else {
        ids.push((inner.attributes['id'] ||= fresh()));
      }
    }
  };
  collect(host);
  return ids.length > 0 ? ids.join(' ') : id;
}

/** Whether a merge read something inside an element. */
function holdsMerged(node: HtmlNode): boolean {
  return node.children.some((inner) => reads.has(inner) || (!passedOver(inner) && holdsMerged(inner)));
}
