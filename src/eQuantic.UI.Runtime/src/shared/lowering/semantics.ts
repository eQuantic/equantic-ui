/**
 * The lowering of what a subtree means to a reader: merged, excluded and named semantics, and the parts that name or
 * describe a nameable (C# twin: `WebLoweringVisitor.Semantics.cs`).
 */

import type { HtmlNode } from '../../core/types';
import { containerLowered, hiddenByMerge, hideMerged, partLowered, partMerged, passedOver, type PartsMark } from '../naming-parts';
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
 * after its label, and hidden when it holds no control, so it is heard once (#2905). A merge that is a
 * `heading` is the one difference: the host is the stop, whatever is inside, named by the parts it hides, and a
 * control inside is left as it is and is no part of the name.
 */
function mergeReading(child: HtmlNode, prefix: string, heading = false): string | null {
  const control = heading ? null : firstMergeControl(child);
  const ids: string[] = [];
  const walked: HtmlNode[] = [];
  let next = 0;
  const idOf = (node: HtmlNode, fresh: string): string => {
    const id = node.attributes['id'];
    if (id) return id;
    node.attributes['id'] = fresh;
    return fresh;
  };
  const collect = (node: HtmlNode): void => {
    reachedInto(node);
    if (node.tag === '#text' || passedOver(node)) return;
    walked.push(node);
    if (node === control) {
      // A control an inner merge already named keeps the parts it was named by, its own id among them.
      const inner = node.attributes['aria-labelledby'];
      if (inner) ids.push(...inner.split(' ').filter((id) => id));
      else ids.push(idOf(node, `${prefix}-c`));
      return;
    }
    if (isMergeControl(node)) return;
    // An inner merge made one control of all of this, so a heading around it has no part to take from it.
    if (heading && mergedIntoAControl.has(node)) return;
    const merged = mergedHosts.has(node) && node.attributes['aria-labelledby'];
    if (merged) {
      // An inner merge's group: its parts become this merge's, and the group is no stop of its own any more.
      ids.push(...merged.split(' ').filter((id) => id));
      delete node.attributes['aria-labelledby'];
      // An inner merge that was a heading is no heading any more: the outer one is the stop.
      if (node.attributes['role'] === 'heading') delete node.attributes['aria-level'];
      delete node.attributes['role'];
      return;
    }
    if (heading && isLinkedText(node)) {
      // The words of a link inside a text are the text's, as Photon announces the paragraph whole and then its
      // links: the text names the heading and is not hidden, since hiding it would hide the link with it.
      if (saysSomething(node)) ids.push(idOf(node, `${prefix}-${next++}`));
      return;
    }
    if (!readsAsOne(node)) {
      // A container its author named says its name and is then read into, unless a part inside it names it: then its name
      // is among the words it holds.
      const named = namedByAuthor(node) && !namedByItsParts(node);
      if (named) ids.push(idOf(node, `${prefix}-${next++}`));
      for (const inner of node.children) collect(inner);
      // One that holds no control is hidden with its words, or a reader would land on it and hear its name again. One that
      // holds a control keeps its role: hiding it would hide the control with it.
      if (groups(node) && !firstMergeControl(node)) hideMerged(node, named ? 'named' : 'into');
      return;
    }
    if (heading && namedByAuthor(node) && mergeHolds(node, control, true)) {
      // A part named over a control says its name alone, and is not hidden, for the same reason.
      ids.push(idOf(node, `${prefix}-${next++}`));
      return;
    }
    if (mergeHolds(node, control, namedByAuthor(node))) {
      for (const inner of node.children) collect(inner);
      return;
    }
    if (saysSomething(node)) ids.push(idOf(node, `${prefix}-${next++}`));
    // A picture named with spaces gives no name, and a reader would still land on it.
    else if (!node.attributes['aria-label'] && !node.attributes['alt']) return;
    hideMerged(node);
  };
  collect(child);
  // What a part inside named is named by the words this hid from it.
  for (const node of walked) partMerged(node);
  if (control) {
    // Only its own name: nothing to join, so the control is read as it was.
    if (ids.length > 1) control.attributes['aria-labelledby'] = ids.join(' ');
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

/** Whether an element is named by its author, an `aria-label` or an `alt`, rather than by what it holds (C# twin:
 *  NamedByAuthor). A name of spaces names nothing. */
function namedByAuthor(node: HtmlNode): boolean {
  return !!node.attributes['aria-label']?.trim() || !!node.attributes['alt']?.trim();
}

/** The roles that group what they hold, walked into like a layout element (C# twin: ContainerRoles). */
const MERGE_CONTAINER_ROLES = new Set([
  'group', 'status', 'log', 'alert', 'list', 'listbox', 'table', 'grid', 'row', 'rowgroup', 'tablist',
  'radiogroup', 'dialog', 'alertdialog', 'tree', 'region', 'none', 'presentation',
]);

/** Whether what an element holds names it, a part a nameable's `aria-labelledby` lists, and says something: that name is
 *  over the one its author gave it (C# twin: NamedByItsParts). */
function namedByItsParts(node: HtmlNode): boolean {
  const listed = (node.attributes['aria-labelledby'] ?? '').split(' ').filter((id) => id);
  const speaks = (inner: HtmlNode): boolean =>
    (listed.includes(inner.attributes['id'] ?? '') && (hiddenByMerge(inner) || saysSomething(inner))) ||
    inner.children.some(speaks);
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
