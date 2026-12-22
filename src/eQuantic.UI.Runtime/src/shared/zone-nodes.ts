/**
 * The node classes of dropZone and dragItem, and the owner of their lowering: importing this module loads the lowering
 * that registers under the kind, so a page whose code never builds such a node never loads it, and one that
 * does has it registered before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 * The classes are moved unchanged from `vocabulary.ts`, which imports none of them.
 */
import type { ZoneAnnouncementsValue } from './nodes';
import { Size, ZoneDrop } from './value-types';
import { type EqConfig, type VisualChild, VisualNode } from './vocabulary';
import './lowering/zones';

/** Mirror of the C# `DropZone` (#2117): an area items are carried over and dropped on wherever in it, taking the items
 * of the zones of its group. */
export class DropZone extends VisualNode {
  readonly nodeKind = 'dropZone';
  child: VisualChild;
  id: string;
  onDropped: (drop: ZoneDrop) => void;
  announcements: ZoneAnnouncementsValue | null;
  group = '';
  /** The app's steps, across and down. C# twin: `DropZone.Step`. */
  step: Size = new Size(0, 0);
  onHovered: ((drop: ZoneDrop | null) => void) | null = null;
  accepts: ((drop: ZoneDrop) => boolean) | null = null;
  describes: ((drop: ZoneDrop) => string) | null = null;
  label = '';
  enabled = true;

  constructor(
    child: VisualChild,
    id: string,
    onDropped: (drop: ZoneDrop) => void,
    announcements: ZoneAnnouncementsValue | null = null,
    config?: EqConfig,
  ) {
    super();
    this.child = child;
    this.id = id;
    this.onDropped = onDropped;
    this.announcements = announcements;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `DragItem` (#2117): one item carried over a zone, named by its id. */
export class DragItem extends VisualNode {
  readonly nodeKind = 'dragItem';
  child: VisualChild;
  id: string;
  enabled = true;
  /** The name the keyboard's steps say. C# twin: `DragItem.Name`. */
  name = '';

  constructor(child: VisualChild, id: string, config?: EqConfig) {
    super();
    this.child = child;
    this.id = id;
    if (config) Object.assign(this, config);
  }
}
