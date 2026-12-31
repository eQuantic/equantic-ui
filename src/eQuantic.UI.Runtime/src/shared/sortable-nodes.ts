/**
 * The node classes of sortable and sortableItem, and the owner of their lowering: importing this module loads the lowering
 * that registers under the kind, so a page whose code never builds such a node never loads it, and one that
 * does has it registered before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 * The classes are moved unchanged from `vocabulary.ts`, which imports none of them.
 */
import type { DragAxisValue } from './enums.generated';
import type { SortAnnouncementsValue, SpaceLike } from './nodes';
import { SortDrop, Space } from './value-types';
import type { SortableTheme } from './theme-slots';
import { type SingleChildNodeConfig, type VisualChild, VisualNode } from './vocabulary';
import './lowering/sortable';

/** Mirror of the C# `Sortable` (#1535): a list whose items a pointer puts in order, taking the items of
 * the lists of its group. */
export class Sortable extends VisualNode {
  readonly nodeKind = 'sortable';
  child: VisualChild;
  id: string;
  onDropped: (drop: SortDrop) => void;
  announcements: SortAnnouncementsValue | null;
  /** The look of an item carried from this list, over the theme's (C# `Sortable.Style`, #1602). */
  style: SortableTheme | null;
  group: string;
  axis: DragAxisValue;
  nests: boolean;
  /** How far across the axis one depth of the items is indented; above 0 the items have depths (C# `Sortable.Indent`, #1594). */
  indent: Space;
  label: string;
  onHovered: ((drop: SortDrop | null) => void) | null;
  accepts: ((drop: SortDrop) => boolean) | null;
  enabled: boolean;

  constructor(
    child: VisualChild,
    id: string,
    onDropped: (drop: SortDrop) => void,
    announcements: SortAnnouncementsValue | null = null,
    style: SortableTheme | null = null,
    group = '',
    axis: DragAxisValue = 'vertical',
    nests = false,
    onHovered: ((drop: SortDrop | null) => void) | null = null,
    accepts: ((drop: SortDrop) => boolean) | null = null,
    enabled = true,
    label = '',
    indent: SpaceLike = 0,
    config?: SingleChildNodeConfig,
  ) {
    super();
    this.child = child;
    this.id = id;
    this.onDropped = onDropped;
    this.announcements = announcements;
    this.style = style;
    this.group = group;
    this.axis = axis;
    this.nests = nests;
    this.onHovered = onHovered;
    this.accepts = accepts;
    this.enabled = enabled;
    this.label = label;
    this.indent = Space.from(indent);
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `SortableItem` (#1535): one item a pointer picks up, named by its id. */
export class SortableItem extends VisualNode {
  readonly nodeKind = 'sortableItem';
  child: VisualChild;
  id: string;
  enabled: boolean;
  /** The name the keyboard's steps say. C# twin: `SortableItem.Name`. */
  name: string;
  /** The item's depth in a list whose items have depths. C# twin: `SortableItem.Depth` (#1594). */
  depth: number;

  constructor(
    child: VisualChild,
    id: string,
    enabled = true,
    name = '',
    depth = 0,
    config?: SingleChildNodeConfig,
  ) {
    super();
    this.child = child;
    this.id = id;
    this.enabled = enabled;
    this.name = name;
    this.depth = depth;
    if (config) Object.assign(this, config);
  }
}
