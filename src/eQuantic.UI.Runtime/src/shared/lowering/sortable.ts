/**
 * The lowering of a sortable list and its items (C# twin: `WebLoweringVisitor.Interaction.cs`).
 */

import type { EventHandler, HtmlNode } from '../../core/types';
import { num } from '../css-values';
import { installSortableController } from '../../dom/sortable';
import { replaceAtomicDeclaration } from '../style-atomizer';
import type { SortDropValue, SortableItemNode, SortableNode } from '../nodes';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { lowerNode } from './walk';
import { FOCUSABLE_TAGS } from './interaction';
import { getPhotonTheme, spaceScaleOf } from '../photon-context';

/**
 * A list a pointer sorts (#1535, C# twin: LowerSortable): no element of its own, its CHILD marked as the
 * list the sortable controller finds, and the controller's custom events turned into the C# callbacks.
 */
export function lowerSortable(
  node: SortableNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  child.attributes['data-eq-sort'] = node.group ?? '';
  child.attributes['data-eq-sort-id'] = node.id;
  child.attributes['data-eq-sort-axis'] = node.axis === 'horizontal' ? 'x' : 'y';
  if (node.label) {
    child.attributes['data-eq-sort-label'] = node.label;
    // A named list is a labelled group to a reader, unless what it marks already says what it is (a
    // tree's host). C# twin: LowerSortable.
    if (child.attributes['role'] === undefined) {
      child.attributes['role'] = 'group';
      if (child.attributes['aria-label'] === undefined) child.attributes['aria-label'] = node.label;
    }
  }
  if (node.nests) child.attributes['data-eq-sort-nests'] = '1';
  // A list whose items have depths (#1594): how far across the axis one depth is indented. C# twin: LowerSortable.
  // A finite indent above 0, the rule SortPlacement.HasDepths states (the lowering cannot import the twin), in the dp the
  // scale in effect here gives it, since the controller divides the pointer's travel by it.
  const indent = spaceScaleOf(context.faces ?? getPhotonTheme()).resolve(node.indent ?? 0);
  if (Number.isFinite(indent) && indent > 0) child.attributes['data-eq-sort-indent'] = num(indent);
  if (node.enabled === false) child.attributes['data-eq-sort-off'] = '1';
  // The words a reader hears while the keyboard sorts (#1564), which the controller reads from the list the item
  // was picked up from. A list with none says nothing. C# twin: LowerSortable.
  const words = node.announcements;
  if (words) {
    child.attributes['data-eq-sort-say-instructions'] = words.instructions;
    child.attributes['data-eq-sort-say-picked-up'] = words.pickedUp;
    child.attributes['data-eq-sort-say-moved'] = words.moved;
    child.attributes['data-eq-sort-say-moved-into'] = words.movedInto;
    child.attributes['data-eq-sort-say-refused'] = words.refused;
    child.attributes['data-eq-sort-say-dropped'] = words.dropped;
    child.attributes['data-eq-sort-say-dropped-into'] = words.droppedInto;
    child.attributes['data-eq-sort-say-put-back'] = words.putBack;
  }
  // The list's own look of a carried item (#1602), each member it sets, which the controller lays over the browser's
  // theme when it lifts an item from this list. A list with no style of its own writes none. C# twin: LowerSortable.
  const own = node.style;
  if (own) {
    if (own.liftedOpacity != null) child.attributes['data-eq-sort-look-lifted'] = num(own.liftedOpacity);
    if (own.copyOpacity != null) child.attributes['data-eq-sort-look-copy-opacity'] = num(own.copyOpacity);
    if (own.copyElevation != null) child.attributes['data-eq-sort-look-copy-elevation'] = String(own.copyElevation);
    if (own.maxLean != null) child.attributes['data-eq-sort-look-lean'] = num(own.maxLean);
  }
  const dropped = node.onDropped;
  child.events['eq-sort-dropped'] = ((ev: Event) =>
    dropped((ev as CustomEvent<SortDropValue>).detail)) as unknown as EventHandler;
  if (node.onHovered) {
    const hovered = node.onHovered;
    child.events['eq-sort-hovered'] = ((ev: Event) =>
      hovered((ev as CustomEvent<SortDropValue | null>).detail ?? null)) as unknown as EventHandler;
  }
  if (node.accepts) {
    const accepts = node.accepts;
    child.events['eq-sort-accepts'] = ((ev: Event) => {
      const question = (ev as CustomEvent<{ drop: SortDropValue; accepted: boolean }>).detail;
      question.accepted = accepts(question.drop);
    }) as unknown as EventHandler;
  }
  installSortableController();
  return child;
}

/**
 * One item a pointer picks up (#1535, C# twin: LowerSortableItem): its child marked with the item's id,
 * and a target for the pointer, which `none` from a transparent row above would otherwise take away.
 */
export function lowerSortableItem(
  node: SortableItemNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  replaceAtomicDeclaration(child, 'pointer-events', 'auto');
  child.attributes['data-eq-sort-item'] = node.id;
  // The name the keyboard's steps say, when the item has one of its own (#1538; C# twin: LowerSortableItem).
  if (node.name) child.attributes['data-eq-sort-name'] = node.name;
  // The item's depth in a list whose items have depths (#1594); 0, the top, is written as nothing.
  if (node.depth !== undefined && node.depth > 0) child.attributes['data-eq-sort-depth'] = String(node.depth);
  if (node.enabled === false) child.attributes['data-eq-sort-off'] = '1';
  // The keyboard sorts an item from its focus (#1536): one that takes none of its own becomes a Tab stop
  // (the C# twin decides by the same tags).
  else if (child.attributes['tabindex'] === undefined && !FOCUSABLE_TAGS.has(child.tag))
    child.attributes['tabindex'] = '0';
  installSortableController();
  return child;
}

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerSortable`.
 */
const sortableStrategy: LoweringStrategy<'sortable'> = { lower: (node, context, horizontalAxis, path) => lowerSortable(node, context, horizontalAxis, path) };

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerSortableItem`.
 */
const sortableItemStrategy: LoweringStrategy<'sortableItem'> = { lower: (node, context, horizontalAxis, path) => lowerSortableItem(node, context, horizontalAxis, path) };

registerLowering('sortable', sortableStrategy);
registerLowering('sortableItem', sortableItemStrategy);
