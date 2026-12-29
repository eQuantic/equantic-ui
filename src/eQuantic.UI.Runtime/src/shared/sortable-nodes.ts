/**
 * The node classes of sortable and sortableItem, and the owner of their lowering: importing this module loads the lowering
 * that registers under the kind, so a page whose code never builds such a node never loads it, and one that
 * does has it registered before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 * The classes are moved unchanged from `vocabulary.ts`, which imports none of them.
 */
import type { SortAnnouncementsValue } from './nodes';
import { SortDrop, Space } from './value-types';
import type { SortableTheme } from './theme-slots';
import { type EqConfig, type VisualChild, VisualNode, distances } from './vocabulary';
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
  group = '';
  axis = 'vertical';
  nests = false;
  /** How far across the axis one depth of the items is indented; above 0 the items have depths (C# `Sortable.Indent`, #1594). */
  indent: Space = Space.from(0);
  label = '';
  onHovered: ((drop: SortDrop | null) => void) | null = null;
  accepts: ((drop: SortDrop) => boolean) | null = null;
  enabled = true;

  constructor(
    child: VisualChild,
    id: string,
    onDropped: (drop: SortDrop) => void,
    announcements: SortAnnouncementsValue | null = null,
    style: SortableTheme | null = null,
    config?: EqConfig,
  ) {
    super();
    this.child = child;
    this.id = id;
    this.onDropped = onDropped;
    this.announcements = announcements;
    this.style = style;
    if (config) Object.assign(this, config);
    distances<Sortable>(this, ['indent']);
  }
}

/** Mirror of the C# `SortableItem` (#1535): one item a pointer picks up, named by its id. */
export class SortableItem extends VisualNode {
  readonly nodeKind = 'sortableItem';
  child: VisualChild;
  id: string;
  enabled = true;
  /** The name the keyboard's steps say. C# twin: `SortableItem.Name`. */
  name = '';
  /** The item's depth in a list whose items have depths. C# twin: `SortableItem.Depth` (#1594). */
  depth = 0;

  constructor(child: VisualChild, id: string, config?: EqConfig) {
    super();
    this.child = child;
    this.id = id;
    if (config) Object.assign(this, config);
  }
}
