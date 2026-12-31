/**
 * The node classes of tableViewport and tableViewCell, and the owner of their lowering: importing this module loads the lowering
 * that registers under the kind, so a page whose code never builds such a node never loads it, and one that
 * does has it registered before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 * The classes are moved unchanged from `vocabulary.ts`, which imports none of them.
 */
import type { TableCellRoleValue, TableRoleValue } from './enums.generated';
import { Size, SizeValue, TableOffset, TableScrollRequest } from './value-types';
import { type SingleChildNodeConfig, type VisualChild, VisualNode, type VisualNodeConfig } from './vocabulary';
import './lowering/table';

/**
 * Mirror of the C# `TableViewCell`: what its child draws, over the rows and columns it covers. Its key
 * is its position (`row:column`), so a cell that stays in view keeps its element while the window
 * moves; a mark carries none of its own, because two of them can start at one cell, and one that glides
 * (`glide`, C# `TableViewCell.Glide`) is given one.
 */
export class TableViewCell extends VisualNode {
  readonly nodeKind = 'tableViewCell';
  child: VisualChild;
  readonly row: number;
  readonly column: number;
  readonly mark: boolean;
  rows = 1;
  columns = 1;
  /** How a keyed mark moves to another range, or null to stand where it is at once. */
  glide: { durationMs: number; curve: { x1: number; y1: number; x2: number; y2: number } } | null = null;
  /** What the cell is in a table or a grid (C# `TableViewCell.Role`). */
  role: TableCellRoleValue = 'cell';
  /** In a grid, whether the cell is in the selection. */
  selected = false;
  /** In a grid, whether the cell is the current one. */
  current = false;

  // Every knob is a constructor parameter, in the C# order, as the factory mirrors it (#2145).
  constructor(
    row: number,
    column: number,
    child: VisualChild,
    mark = false,
    rows = 1,
    columns = 1,
    role: TableCellRoleValue = 'cell',
    selected = false,
    current = false,
    glide: TableViewCell['glide'] = null,
    config?: SingleChildNodeConfig,
  ) {
    super();
    this.row = row;
    this.column = column;
    this.child = child;
    this.mark = mark;
    this.rows = rows;
    this.columns = columns;
    this.role = role;
    this.selected = selected;
    this.current = current;
    this.glide = glide;
    if (!mark) this.key = row + ':' + column;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `TableViewport`: a window onto a grid larger than any screen, its leading rows and
 * columns pinned, the cells it is handed placed by the extents of its rows and columns and moved by the
 * scroll model it carries (the C# `ITableScrollModel`, a transpiled class the component above owns).
 */
export class TableViewport extends VisualNode {
  readonly nodeKind = 'tableViewport';
  readonly rows: unknown;
  readonly columns: unknown;
  readonly scroll: unknown;
  pinnedRows: number;
  pinnedColumns: number;
  width: SizeValue;
  height: SizeValue;
  request: TableScrollRequest | null;
  onScrolled: ((offset: TableOffset) => void) | null;
  onViewportChanged: ((viewport: Size) => void) | null;
  label: string | null;
  /** False: no Tab stop of its own and no keys, the composing component keeps the keyboard. */
  canRequestFocus: boolean;
  /** What the viewport is to a reader (C# `TableViewport.Role`). */
  role: TableRoleValue;
  readonly cells: TableViewCell[] = [];

  constructor(
    rows: unknown,
    columns: unknown,
    scroll: unknown,
    pinnedRows = 0,
    pinnedColumns = 0,
    width?: SizeValue | number,
    height?: SizeValue | number,
    request: TableScrollRequest | null = null,
    onScrolled: ((offset: TableOffset) => void) | null = null,
    onViewportChanged: ((viewport: Size) => void) | null = null,
    label: string | null = null,
    canRequestFocus = true,
    role: TableRoleValue = 'group',
    config?: VisualNodeConfig,
  ) {
    super();
    this.rows = rows;
    this.columns = columns;
    this.scroll = scroll;
    this.pinnedRows = pinnedRows;
    this.pinnedColumns = pinnedColumns;
    this.width = SizeValue.from(width);
    this.height = SizeValue.from(height);
    this.request = request;
    this.onScrolled = onScrolled;
    this.onViewportChanged = onViewportChanged;
    this.label = label;
    this.canRequestFocus = canRequestFocus;
    this.role = role;
    if (config) Object.assign(this, config);
  }

  add(cell: TableViewCell): void {
    this.cells.push(cell);
  }
}
