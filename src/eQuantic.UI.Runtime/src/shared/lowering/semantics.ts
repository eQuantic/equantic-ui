/**
 * The lowering of what a subtree means to a reader: merged, excluded and named semantics, and the parts that name or
 * describe a nameable (C# twin: `WebLoweringVisitor.Semantics.cs`).
 */

import type { HtmlNode } from '../../core/types';
import {
  containerLowered,
  elementOf,
  hiddenByMerge,
  hideMerged,
  namedByAuthor,
  overThePage,
  partLowered,
  partMerged,
  passedOver,
  readByMerge,
  wordsOf,
  type PartsMark,
} from '../naming-parts';
import type { DescriptionPartNode, ExcludeSemanticsNode, LabelPartNode, MergeSemanticsNode, SemanticsNode, VisualNodeValue } from '../nodes';
import { reachedInto } from '../lowered-records';
import type { LoweringContext, LoweringStrategy } from './registry';
import { element, sizeValue } from './styles';
import { lowerNode, pathScope } from './walk';
import { capsAt, fills } from './containers';

/**
 * A SUBTREE HEARD AS ONE STOP (C# twin: LowerMergeSemantics): the child lowered and read by
 * `mergeReading`, which names the one stop by the parts it hides, and a host around it. The host takes
 * the child's fill and cap, as the group's does.
 *
 * With a `headingLevel` the host IS the heading, and what it is written as is decided AFTER the child is
 * lowered, from the markup this lowering wrote and never from the node the developer handed over
 * (`isPhrasing`): an `h{level}` when everything inside is phrasing content, so a text title stays the
 * heading a crawler reads, and a `div` with `role="heading"` and `aria-level` when it is not, since a row
 * cannot sit inside a heading element. The two are one heading with one name. A payload may predate the
 * field or carry anything at all, so a level HTML does not have is no heading rather than an `h9`.
 *
 * A host nothing names is no stop, so it takes neither the heading's tag nor a role: an empty title, or one
 * made only of controls, is a plain host around what it draws, as Photon announces no heading for it (#2060).
 */
export function lowerMergeSemantics(node: MergeSemanticsNode, context: LoweringContext, path: string): HtmlNode {
  const child = lowerNode(node.child, context, null, path + '/0');
  const level = node.headingLevel;
  const heading =
    child !== null && typeof level === 'number' && Number.isInteger(level) && level >= 1 && level <= 6;
  const attributes: Record<string, string> = {};
  let tag = 'div';
  const named = child && mergeReading(child, `eq-merge-${pathScope(path)}`, heading);
  if (named) {
    if (!heading) attributes['role'] = 'group';
    else if (isPhrasing(child)) tag = `h${level}`;
    else {
      attributes['role'] = 'heading';
      attributes['aria-level'] = String(level);
    }
    attributes['aria-labelledby'] = named;
  }
  const host = semanticsHost(node.child, attributes, undefined, false, tag, heading);
  if (named) mergedHosts.add(host);
  if (child) host.children.push(child);
  return host;
}

/**
 * Whether the markup lowered for a subtree is PHRASING CONTENT ONLY (C# twin: PhrasingContent): text and
 * the elements that sit inside a line of text, which is all an `h1`-`h6` may hold. A `span` (a text and
 * its runs) and an `a` holding phrasing, a `br`, an `img` and an `svg` with everything inside it; any
 * other element (a `div` from a box, a row or a stack, a `button`, an `input`) is not.
 */
function isPhrasing(node: HtmlNode | null): boolean {
  if (node === null) return false;
  if (node.tag === '#text') return true;
  switch (node.tag) {
    case 'svg':
    case 'br':
    case 'img':
      return true;
    case 'span':
    case 'a':
      return node.children.every(isPhrasing);
    default:
      return false;
  }
}

/**
 * A SUBTREE A READER PASSES OVER (C# twin: LowerExcludeSemantics): a host marked `aria-hidden` while it
 * excludes, and a plain one when it does not, so the shape is the same either way.
 */
export function lowerExcludeSemantics(node: ExcludeSemanticsNode, context: LoweringContext, path: string): HtmlNode {
  const host = semanticsHost(node.child, {}, undefined, false);
  if (node.excluding !== false) host.attributes['aria-hidden'] = 'true';
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * A PART THAT NAMES OR DESCRIBES ITS NEAREST NAMEABLE (C# twin: LowerPart, #1916): a host with no role, and the child
 * lowered inside it. Which nameable it reaches, and the id it then takes, the funnel settles as the walk unwinds
 * (naming-parts.ts).
 */
export function lowerPart(node: LabelPartNode | DescriptionPartNode, context: LoweringContext, path: string): HtmlNode {
  const host = semanticsHost(node.child, {}, undefined, false);
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * A PART NAMED BY ITS AUTHOR (C# twin: LowerSemantics, #1935): a host whose role takes the name its author writes,
 * `role="img"`, which makes what it holds presentational, so the part is one stop named by its label and nothing it
 * draws is heard besides. With no label the host bears no role and what it holds speaks for itself.
 */
export function lowerSemantics(node: SemanticsNode, context: LoweringContext, path: string): HtmlNode {
  const named = !!node.label;
  const host = semanticsHost(node.child, named ? { role: 'img' } : {}, named ? node.label : undefined, false);
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * THE ONE HOST of the nine wrappers that put an element between a parent and its child to carry semantics
 * (C# twin: SemanticsHost): progress, adjustable, liveRegion, group, mergeSemantics, excludeSemantics,
 * labelPart, descriptionPart and semantics. It is the web's stand-in for Flutter's `Semantics` proxy box, which takes exactly its child's size, and it
 * writes the rule once: the box a reader outlines is the box it names, so the host takes the child's width
 * contract (`fit-content`, or `100%` when the child fills), the child's cap as `max-width` and `100%` height
 * when the child fills down. A wrapper that took the width and dropped the rest is the half-contract that
 * made the Link diverge (#239, #241, held by role-host-bounds.spec.ts).
 *
 * What differs is the role's `attributes` (none for the four that bear no role, nor for an unnamed semantics), the accessible `label`,
 * written right after them when it is not empty, whether the host `takesPointer` (`pointer-events:
 * auto`, the adjustable's), and its `tag`, a `div` unless a merge that is a heading writes an `h1`-`h6`. A
 * `heading` host with no cap of its child's is capped at the line it sits on (`max-width: 100%`), as Flutter's
 * proxy box takes its parent's maximum: a one-line title cannot wrap, so `fit-content` alone grows to the whole
 * text, past the bar, and its ellipsis never shows (#1611). The child is not lowered here. The style's keys are written in the
 * order the adjustable's host always had (width, max-width, pointer-events, height), so the order
 * the atomic rules are first registered in does not move.
 */
export function semanticsHost(
  child: VisualNodeValue,
  attributes: Record<string, string>,
  label: string | undefined,
  takesPointer: boolean,
  tag = 'div',
  heading = false,
): HtmlNode {
  const fill = fills(child);
  const cap = capsAt(child);
  const host = element(tag, {
    width: fill.width ? '100%' : 'fit-content',
    'max-width': sizeValue(cap) ?? (heading ? '100%' : undefined),
    'pointer-events': takesPointer ? 'auto' : undefined,
    height: fill.height ? '100%' : undefined,
  });
  for (const [name, value] of Object.entries(attributes)) host.attributes[name] = value;
  if (label) host.attributes['aria-label'] = label;
  return host;
}

/** The ARIA roles of the controls a merge's stop becomes (C# twin: MergedReading's ControlRoles). */
const MERGE_CONTROL_ROLES = new Set([
  'button', 'link', 'textbox', 'searchbox', 'slider', 'checkbox', 'switch', 'gridcell', 'radio', 'tab',
  'menuitem', 'menuitemcheckbox', 'menuitemradio', 'option', 'combobox', 'treeitem',
]);

/** What a merge whose stop is a control read: it has all become that control's, so a heading merge around it takes no
 *  part from it (C# twin: RealizedElement.MergedIntoAControl). */
const mergedIntoAControl = new WeakSet<HtmlNode>();

/** The hosts a merge named, which are its stops. Their `aria-labelledby` does not tell them apart: a container a
 *  `LabelPart` names carries one too, and it is no stop of a merge's (#2856). The server writes the two apart. */
const mergedHosts = new WeakSet<HtmlNode>();

/**
 * How a merge is written into the markup it lowered (C# twin: MergedReading, whose summary says why).
 * The subtree is cut into the parts a reader would have stopped on, a layout element walked into, so the
 * parts of a row are named apart; each part with something to say is named by an id and hidden, and the first
 * control names itself by them in reading order. With no control the host is the stop, and this answers the ids
 * that name it, or null when the host is no stop: a control is, or nothing says anything. Every element walked is
 * REACHED INTO, so a component inside is never lowered again without the merge around it. A container is walked into
 * after its label, and hidden when it holds no control, so it is heard once (#2905). A part that names or describes the
 * control is read where it stands, and the control says it no more. What stands over the page is no part. A merge that is a
 * `heading` is the one difference: the host is the stop, whatever is inside, named by the parts it hides, and a
 * control inside is left as it is and is no part of the name.
 */
function mergeReading(child: HtmlNode, prefix: string, heading = false): string | null {
  const control = heading ? null : firstMergeControl(child, true);
  const ids: string[] = [];
  const walked: HtmlNode[] = [];
  // The parts read whole, and where among the ids the control says its own.
  const whole: HtmlNode[] = [];
  let own = 0;
  let next = 0;
  const idOf = (node: HtmlNode, fresh: string): string => {
    const id = node.attributes['id'];
    if (id) return id;
    node.attributes['id'] = fresh;
    return fresh;
  };
  // The ids a control says its own name by: its own, unless a merge inside it hid its words, which are then listed.
  const ownWords = (node: HtmlNode, fresh: string): string[] => {
    const id = idOf(node, fresh);
    return namedByAuthor(node) ? [id] : wordsOf(node, id).split(' ');
  };
  // `again`: inside a heading an inner merge made, which holds a control, what that merge read and hid is read again, so the
  // control says its own among those words.
  const collect = (node: HtmlNode, again = false): void => {
    reachedInto(node);
    const read = again ? readByMerge(node) : undefined;
    if (read) {
      if (read !== 'into') ids.push(idOf(node, `${prefix}-${next++}`));
      if (read === 'whole') whole.push(node);
      else for (const inner of node.children) collect(inner, true);
      return;
    }
    if (node.tag === '#text' || passedOver(node)) return;
    walked.push(node);
    if (node === control) {
      own = ids.length;
      return;
    }
    if (isMergeControl(node)) return;
    // An inner merge made one control of all of this. Unless that control is this merge's too, there is no part to take from
    // it.
    if (mergedIntoAControl.has(node) && !contains(node, control)) return;
    const merged = mergedHosts.has(node) && node.attributes['aria-labelledby'];
    if (merged) {
      // An inner merge's group: its parts become this merge's, and the group is no stop of its own any more.
      if (firstMergeControl(node)) for (const inner of node.children) collect(inner, true);
      else ids.push(...merged.split(' ').filter((id) => id));
      delete node.attributes['aria-labelledby'];
      // An inner merge that was a heading is no heading any more: the outer one is the stop.
      if (node.attributes['role'] === 'heading') delete node.attributes['aria-level'];
      delete node.attributes['role'];
      if (/^h[1-6]$/.test(node.tag)) node.attributes['role'] = 'none';
      return;
    }
    if (heading && isLinkedText(node)) {
      // The words of a link inside a text are the text's, as Photon announces the paragraph whole and then its
      // links: the text names the heading and is not hidden, since hiding it would hide the link with it.
      if (saysSomething(node)) ids.push(idOf(node, `${prefix}-${next++}`));
      return;
    }
    if (isLinkedText(node)) {
      // The same words beside a control: the runs that link are said among them, and each is still a stop of its own.
      for (const run of node.children) {
        if (run === control || !isMergeControl(run)) collect(run, again);
        else if (saysSomething(run)) ids.push(idOf(run, `${prefix}-${next++}`));
      }
      return;
    }
    if (!readsAsOne(node)) {
      // A container its author named says its name and is then read into, unless a part inside it names it: then its name
      // is among the words it holds.
      const named = namedByAuthor(node) && !namedByItsParts(node);
      if (named) ids.push(idOf(node, `${prefix}-${next++}`));
      for (const inner of node.children) collect(inner, again && !mergedIntoAControl.has(node));
      // One that holds no control is hidden with its words, or a reader would land on it and hear its name again. One that
      // holds a control keeps its role: hiding it would hide the control with it.
      if (groups(node) && !holdsStop(node, child)) hideMerged(node, named ? 'named' : 'into');
      return;
    }
    if (namedByAuthor(node) && mergeHolds(node, control, true)) {
      // A part named over a control says its name alone, and is not hidden, for the same reason.
      ids.push(idOf(node, `${prefix}-${next++}`));
      return;
    }
    if (!namedByAuthor(node) && mergeHolds(node, control)) {
      for (const inner of node.children) collect(inner, again && !mergedIntoAControl.has(node));
      return;
    }
    if (saysSomething(node)) ids.push(idOf(node, `${prefix}-${next++}`));
    // A picture named with spaces gives no name, and a reader would still land on it.
    else if (!node.attributes['aria-label'] && !node.attributes['alt']) return;
    hideMerged(node);
    whole.push(node);
  };
  collect(child);
  // What a part inside named is named by the words this hid from it.
  for (const node of walked) partMerged(node);
  if (control) {
    // What the merge says before or after the control, the control says no more: of the ids it is listed by, a part's or an
    // inner merge's, the ones left are those of words read nowhere else.
    const said = new Set(ids);
    for (const node of whole) idsSaid(node, said);
    const listed = control.attributes['aria-labelledby']?.split(' ') ?? [];
    const speaks = (id: string): boolean => {
      const word = elementOf(child, id);
      return !word || saysSomething(word) || hiddenByMerge(word);
    };
    const left = listed
      .flatMap((id) => {
        const part = said.has(id) ? null : elementOf(child, id);
        // A part that holds a container the merge read into, which keeps its role: only its controls are read nowhere else.
        return part && walked.includes(part) && [...said].some((its) => elementOf(part, its))
          ? controlsIn(part).flatMap((inner) => ownWords(inner, `${prefix}-${next++}`))
          : [id];
      })
      .filter((id) => !said.has(id) && speaks(id));
    // With no part that says something to name it, it says itself.
    ids.splice(own, 0, ...(left.length > 0 ? left : listed.some(speaks) ? [] : ownWords(control, `${prefix}-c`)));
    const described = control.attributes['aria-describedby']?.split(' ').filter((id) => !said.has(id));
    if (described) {
      if (described.length > 0) control.attributes['aria-describedby'] = described.join(' ');
      else delete control.attributes['aria-describedby'];
    }
    // Only its own name: nothing to join, so the control is read as it was.
    if (ids.some((id) => id !== control.attributes['id'])) control.attributes['aria-labelledby'] = ids.join(' ');
    if (firstMergeControl(child, true)) mergedIntoAControl.add(child);
    return null;
  }
  return ids.length > 0 ? ids.join(' ') : null;
}

/** An element a person operates: its written role is a control's, or, with none, its tag is one. */
function isMergeControl(node: HtmlNode): boolean {
  const role = node.attributes['role'];
  if (role !== undefined) return MERGE_CONTROL_ROLES.has(role.split(' ').filter((token) => token)[0] ?? '');
  switch (node.tag) {
    case 'button':
    case 'textarea':
    case 'select':
      return true;
    case 'a':
      return node.attributes['href'] !== undefined;
    case 'input':
      return node.attributes['type'] !== 'hidden';
    default:
      return false;
  }
}

const contains = (node: HtmlNode, control: HtmlNode | null): boolean =>
  node.children.some((inner) => inner === control || contains(inner, control));

/** The first control in reading order, or, when only one `heard` counts, the first that is not inside a part its author
 *  named, which Photon announces whole (C# twin: FirstControl). */
function firstMergeControl(node: HtmlNode, heard = false): HtmlNode | null {
  if (node.tag === '#text' || passedOver(node)) return null;
  if (isMergeControl(node)) return node;
  if (heard && namedByAuthor(node) && readsAsOne(node)) return null;
  for (const inner of node.children) {
    const found = firstMergeControl(inner, heard);
    if (found) return found;
  }
  return null;
}

/** The ids of what is said with an element read whole (C# twin: IdsSaid): what stands in it, unless its author named the
 *  element that holds it, which then says that name alone, or left it out of the reading. */
function idsSaid(node: HtmlNode, said: Set<string>): void {
  if (node.attributes['id']) said.add(node.attributes['id']);
  if (namedByAuthor(node)) return;
  for (const inner of node.children) if (!passedOver(inner) || hiddenByMerge(inner)) idsSaid(inner, said);
}

/**
 * Whether hiding an element would hide a stop the merge leaves where it is (C# twin: HoldsStop): a control in it, or in
 * what it owns, as a table's row owns the cells that stand in its columns, or a layer over the page. `root` is what the
 * merge reads, where what the element owns stands.
 */
function holdsStop(node: HtmlNode, root: HtmlNode): boolean {
  if (firstMergeControl(node)) return true;
  return node.children.some((inner) => overThePage(inner) || holdsStop(inner, root)) || ownsStop(node, root);
}

function ownsStop(node: HtmlNode, root: HtmlNode): boolean {
  const owned = node.attributes['aria-owns']?.split(' ') ?? [];
  return owned.some((id) => {
    const at = elementOf(root, id);
    return at !== null && firstMergeControl(at) !== null;
  });
}

/** The controls in an element, but for those in what its author named (C# twin: ControlsIn). */
function controlsIn(node: HtmlNode): HtmlNode[] {
  if (isMergeControl(node)) return [node];
  return passedOver(node) || namedByAuthor(node) ? [] : node.children.flatMap(controlsIn);
}

/** Whether a merge finds a word in an element: text, or a name its author gave, of anything but a control (C# twin:
 *  Reads). */
function reads(node: HtmlNode): boolean {
  if (node.tag === '#text') return (node.textContent ?? '').trim().length > 0;
  if (isMergeControl(node) || (passedOver(node) && !hiddenByMerge(node))) return false;
  return namedByAuthor(node) || isLinkedText(node) || node.children.some(reads);
}

/** Whether an element is a text with a run that links: runs and nothing else, one of them an `a` (C# twin:
 *  IsLinkedText). A link of its own is a control and holds what it wraps. */
function isLinkedText(node: HtmlNode): boolean {
  return (
    node.children.length > 0 &&
    node.children.every(
      (run) => (run.tag === 'span' || run.tag === 'a') && run.children.every((leaf) => leaf.tag === '#text'),
    ) &&
    node.children.some(isMergeControl)
  );
}

/** Whether an element must be walked into rather than be a part: it holds a control, which a hidden part
 *  would hide with it, or something a reader already passes over (C# twin: Holds). An element named by its
 *  author is read by that name, so what it holds hidden cannot reach it and only a control counts (#1935). */
function mergeHolds(node: HtmlNode, control: HtmlNode | null, byAuthor = false): boolean {
  return node.children.some(
    (inner) =>
      inner.tag !== '#text' &&
      (inner === control || isMergeControl(inner) || (!byAuthor && passedOver(inner)) ||
        mergeHolds(inner, control, byAuthor)),
  );
}

/** The roles that group what they hold, walked into like a layout element (C# twin: ContainerRoles). */
const MERGE_CONTAINER_ROLES = new Set([
  'group', 'status', 'log', 'alert', 'list', 'listbox', 'table', 'grid', 'row', 'rowgroup', 'cell', 'columnheader',
  'rowheader', 'tablist', 'radiogroup', 'dialog', 'alertdialog', 'tree', 'region', 'none', 'presentation',
]);

/** Whether what an element holds names it, a part a nameable's `aria-labelledby` lists, and says something: that name is
 *  over the one its author gave it (C# twin: NamedByItsParts). A part that is a control alone does not count, since a merge
 *  reads no control but its stop. */
function namedByItsParts(node: HtmlNode): boolean {
  const listed = (node.attributes['aria-labelledby'] ?? '').split(' ').filter((id) => id);
  const speaks = (inner: HtmlNode): boolean =>
    !isMergeControl(inner) &&
    ((listed.includes(inner.attributes['id'] ?? '') && (hiddenByMerge(inner) || reads(inner))) || inner.children.some(speaks));
  return listed.length > 0 && node.children.some(speaks);
}

/** Whether a reader stops on an element that is read into: it has a role that groups (C# twin: Groups). */
function groups(node: HtmlNode): boolean {
  const role = (node.attributes['role'] ?? '').split(' ').filter((token) => token)[0];
  return role !== undefined && role !== 'none' && role !== 'presentation';
}

/** Whether an element is one part: it holds only text, it is named by a label, it is an image, or it has a
 *  role of its own that does not group what it holds (C# twin: ReadsAsOne). */
function readsAsOne(node: HtmlNode): boolean {
  const role = node.attributes['role'];
  if (role !== undefined) return !MERGE_CONTAINER_ROLES.has(role.split(' ').filter((token) => token)[0] ?? '');
  if (namedByAuthor(node)) return true;
  return node.tag === 'img' || (node.children.length > 0 && node.children.every((inner) => inner.tag === '#text'));
}

/** Whether a part has a word for a reader: text, or an element named by a label. */
function saysSomething(node: HtmlNode): boolean {
  if (node.tag === '#text') return (node.textContent ?? '').trim().length > 0;
  if (passedOver(node)) return false;
  if (namedByAuthor(node)) return true;
  return node.children.some(saysSomething);
}

/** A container that names itself, or a node that holds one (a group, a live region). */
export const containerSettle = (_node: unknown, lowered: HtmlNode, mark: PartsMark): void => containerLowered(mark, lowered);

/**
 * C# twin: `WebLoweringVisitor.Semantics.cs`, `LowerMergeSemantics`.
 */
export const mergeSemanticsStrategy: LoweringStrategy<'mergeSemantics'> = { lower: (node, context, _horizontalAxis, path) => lowerMergeSemantics(node, context, path) };

/**
 * C# twin: `WebLoweringVisitor.Semantics.cs`, `LowerExcludeSemantics`.
 */
export const excludeSemanticsStrategy: LoweringStrategy<'excludeSemantics'> = { lower: (node, context, _horizontalAxis, path) => lowerExcludeSemantics(node, context, path) };

/**
 * C# twin: `WebLoweringVisitor.Semantics.cs`, `LowerPart`.
 */
export const labelPartStrategy: LoweringStrategy<'labelPart'> = {
  lower: (node, context, _horizontalAxis, path) => lowerPart(node, context, path),
  settle: (node, lowered, mark, path) =>
    partLowered(mark, false, lowered, `eq-label-${pathScope(path)}`, node.namesContainer === true),
};

/**
 * C# twin: `WebLoweringVisitor.Semantics.cs`, `LowerPart`.
 */
export const descriptionPartStrategy: LoweringStrategy<'descriptionPart'> = {
  lower: (node, context, _horizontalAxis, path) => lowerPart(node, context, path),
  settle: (_node, lowered, mark, path) => partLowered(mark, true, lowered, `eq-desc-${pathScope(path)}`, false),
};

/**
 * C# twin: `WebLoweringVisitor.Semantics.cs`, `LowerSemantics`.
 */
export const semanticsStrategy: LoweringStrategy<'semantics'> = { lower: (node, context, _horizontalAxis, path) => lowerSemantics(node, context, path) };
