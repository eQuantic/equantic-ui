/**
 * The lowering of a drop zone and its drag items (C# twin: `WebLoweringVisitor.Zones.cs`).
 */

import type { EventHandler, HtmlNode } from '../../core/types';
import { num } from '../css-values';
import { installDropZoneController } from '../../dom/drop-zone';
import { replaceAtomicDeclaration } from '../style-atomizer';
import type { DragItemNode, DropZoneNode, ZoneDropValue } from '../nodes';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { lowerNode } from './walk';
import { FOCUSABLE_TAGS } from './interaction';

/**
 * An area items are carried over (#2117, C# twin: LowerDropZone): no element of its own, its CHILD marked as the zone
 * the zone controller finds, and the controller's custom events turned into the C# callbacks.
 */
export function lowerDropZone(
  node: DropZoneNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  child.attributes['data-eq-zone'] = node.group ?? '';
  child.attributes['data-eq-zone-id'] = node.id;
  // The app's steps, which the controller snaps a place to and the keyboard moves by. An axis without one writes
  // nothing. C# twin: LowerDropZone.
  const across = node.step?.width ?? 0;
  const down = node.step?.height ?? 0;
  if (across > 0) child.attributes['data-eq-zone-step-x'] = num(across);
  if (down > 0) child.attributes['data-eq-zone-step-y'] = num(down);
  if (node.label) {
    child.attributes['data-eq-zone-label'] = node.label;
    // A named zone is a labelled group to a reader, unless what it marks already says what it is. C# twin:
    // LowerDropZone.
    if (child.attributes['role'] === undefined) {
      child.attributes['role'] = 'group';
      if (child.attributes['aria-label'] === undefined) child.attributes['aria-label'] = node.label;
    }
  }
  if (node.enabled === false) child.attributes['data-eq-zone-off'] = '1';
  // The words a reader hears while the keyboard carries an item, which the controller reads from the zone the item was
  // picked up from. A zone with none says nothing. C# twin: LowerDropZone.
  const words = node.announcements;
  if (words) {
    child.attributes['data-eq-zone-say-instructions'] = words.instructions;
    child.attributes['data-eq-zone-say-picked-up'] = words.pickedUp;
    child.attributes['data-eq-zone-say-moved'] = words.moved;
    child.attributes['data-eq-zone-say-refused'] = words.refused;
    child.attributes['data-eq-zone-say-dropped'] = words.dropped;
    child.attributes['data-eq-zone-say-put-back'] = words.putBack;
  }
  const dropped = node.onDropped;
  child.events['eq-zone-dropped'] = ((ev: Event) =>
    dropped((ev as CustomEvent<ZoneDropValue>).detail)) as unknown as EventHandler;
  if (node.onHovered) {
    const hovered = node.onHovered;
    child.events['eq-zone-hovered'] = ((ev: Event) =>
      hovered((ev as CustomEvent<ZoneDropValue | null>).detail ?? null)) as unknown as EventHandler;
  }
  if (node.accepts) {
    const accepts = node.accepts;
    child.events['eq-zone-accepts'] = ((ev: Event) => {
      const question = (ev as CustomEvent<{ drop: ZoneDropValue; accepted: boolean }>).detail;
      question.accepted = accepts(question.drop);
    }) as unknown as EventHandler;
  }
  if (node.describes) {
    const describes = node.describes;
    child.events['eq-zone-describes'] = ((ev: Event) => {
      const question = (ev as CustomEvent<{ drop: ZoneDropValue; said: string }>).detail;
      question.said = describes(question.drop);
    }) as unknown as EventHandler;
  }
  installDropZoneController();
  return child;
}

/**
 * One item carried over a zone (#2117, C# twin: LowerDragItem): its child marked with the item's id, and a target for
 * the pointer, which `none` from a transparent layer above would otherwise take away.
 */
export function lowerDragItem(
  node: DragItemNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  replaceAtomicDeclaration(child, 'pointer-events', 'auto');
  child.attributes['data-eq-zone-item'] = node.id;
  if (node.name) child.attributes['data-eq-zone-name'] = node.name;
  if (node.enabled === false) child.attributes['data-eq-zone-item-off'] = '1';
  // The keyboard carries an item from its focus: one that takes none of its own becomes a Tab stop (the C# twin decides
  // by the same tags).
  else if (child.attributes['tabindex'] === undefined && !FOCUSABLE_TAGS.has(child.tag))
    child.attributes['tabindex'] = '0';
  installDropZoneController();
  return child;
}

/**
 * C# twin: `WebLoweringVisitor.Zones.cs`, `LowerDropZone`.
 */
const dropZoneStrategy: LoweringStrategy<'dropZone'> = { lower: (node, context, horizontalAxis, path) => lowerDropZone(node, context, horizontalAxis, path) };

/**
 * C# twin: `WebLoweringVisitor.Zones.cs`, `LowerDragItem`.
 */
const dragItemStrategy: LoweringStrategy<'dragItem'> = { lower: (node, context, horizontalAxis, path) => lowerDragItem(node, context, horizontalAxis, path) };

registerLowering('dropZone', dropZoneStrategy);
registerLowering('dragItem', dragItemStrategy);
