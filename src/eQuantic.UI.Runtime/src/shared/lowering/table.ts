/**
 * The lowering of a table viewport and its cells (C# twin: `WebLoweringVisitor.Table.cs`).
 */

import type { HtmlNode } from '../../core/types';
import type { TableViewCellNode, TableViewportNode, VisualNodeValue } from '../nodes';
import { declareTableViewport, tableCellPlace } from '../table-viewports';
import { positionOf } from '../node-states';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { element, px, rigid, sizeValue } from './styles';
import { decorate, lowerNode, pathScope } from './walk';

/**
 * The table viewport on the web, at the offset its model holds as the pass runs (C# twin:
 * `WebLoweringVisitor.LowerTableViewport`, which writes the same boxes at offset zero). A box that
 * clips, holding four bands of cells (the ones that scroll on both axes, the pinned columns, the pinned
 * rows, the corner), each with a layer the after-pass half moves by transform; the same four bands for
 * the marks, which take no pointer; a scrollbar on each axis, hidden until the window is measured. The
 * browser scrolls nothing here: the model owns the offset (see table-viewports.ts).
 */
export function lowerTableViewport(
  node: TableViewportNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode {
  const pinnedRows = Math.min(Math.max(node.pinnedRows ?? 0, 0), node.rows.count);
  const pinnedColumns = Math.min(Math.max(node.pinnedColumns ?? 0, 0), node.columns.count);
  // The C# twin casts these to float before it spells them, so the spelling rounds the same here.
  const pinnedAcross = Math.fround(node.columns.offsetOf(pinnedColumns));
  const pinnedDown = Math.fround(node.rows.offsetOf(pinnedRows));
  const offset = node.scroll.offset;
  const role = node.role ?? 'group';
  // A table or a grid reads as rows of cells (C# twin: LowerTableViewport, #1081). A group has no rows,
  // and is still read row by row, as Photon reads it, whichever band draws a cell (#1331).
  const semantics: TableSemantics = {
    grid: role === 'grid',
    rows: role !== 'group',
    scope: pathScope(path),
  };
  const children: HtmlNode[] = [];
  for (let marks = 0; marks < 2; marks++) {
    for (let band = 0; band < 4; band++) {
      children.push(
        lowerTableBand(node, context, path, band, marks === 1, pinnedRows, pinnedColumns, pinnedAcross, pinnedDown, semantics),
      );
    }
  }
  children.push(lowerTableScrollbar(semantics.rows), lowerTableScrollbar(semantics.rows));
  children.push(semantics.rows ? lowerTableRows(node, semantics) : lowerGroupOrder(node, semantics));
  const view = element(
    'div',
    {
      position: 'relative',
      overflow: 'hidden',
      width: sizeValue(node.width) ?? '100%',
      height: sizeValue(node.height, true) ?? '100%',
      'min-width': '0',
      'min-height': '0',
      'max-width': '100%',
      // A size the app stated on the line's axis is not squeezed, as a scroller's is not (C# twin).
      'flex-shrink': horizontalAxis === null ? undefined : rigid(node.width, node.height, horizontalAxis),
      // It takes the wheel, a press and a finger itself, so it declares itself a target, and the
      // browser pans and zooms nothing under it.
      'pointer-events': 'auto',
      'touch-action': 'none',
    },
    children,
  );
  view.attributes['role'] = role;
  // Its cells and bands stand at physical x and it scrolls by scrollLeft, whose origin moves under rtl:
  // it lays out left to right in every language until a table mirrors (C# twin, #1568).
  view.attributes['dir'] = 'ltr';
  if (semantics.rows) {
    // The whole grid's count, not the cells built: a reader is told where it is in a million rows.
    view.attributes['aria-rowcount'] = String(node.rows.count);
    view.attributes['aria-colcount'] = String(node.columns.count);
    if (semantics.grid) view.attributes['aria-multiselectable'] = 'true';
  }
  // A stop of the Tab order itself, before its cells': the keys it takes scroll it (table-viewports.ts),
  // and a scroller a keyboard cannot reach scrolls for nobody who only has a keyboard. Unless it
  // declines, for a component that composes it and keeps the keyboard.
  if (node.canRequestFocus !== false) view.attributes['tabindex'] = '0';
  if (node.label) view.attributes['aria-label'] = node.label;
  view.attributes['data-eq-table'] = declareTableViewport(positionOf(context.frame, node), {
    node,
    base: { across: offset.across, down: offset.down },
    pinnedAcross,
    pinnedDown,
  });
  return view;
}

/** One band: a clipping box at its edges, and the layer its cells sit on. */
function lowerTableBand(
  node: TableViewportNode,
  context: LoweringContext,
  path: string,
  band: number,
  marks: boolean,
  pinnedRows: number,
  pinnedColumns: number,
  pinnedAcross: number,
  pinnedDown: number,
  semantics: TableSemantics | null,
): HtmlNode {
  const holdsAcross = band === 1 || band === 3;
  const holdsDown = band === 2 || band === 3;
  const offset = node.scroll.offset;
  const cells: HtmlNode[] = [];
  const all = node.cells ?? [];
  for (let i = 0; i < all.length; i++) {
    const cell = all[i];
    if (Boolean(cell.mark) !== marks) continue;
    const inPinnedRow = cell.row < pinnedRows;
    const inPinnedColumn = cell.column < pinnedColumns;
    if ((inPinnedColumn ? 1 : 0) + (inPinnedRow ? 2 : 0) !== band) continue;
    // A cell's path segment is its key, its position, rather than its index: the window moves and
    // the index with it, and what is kept by path (a component's instance) must stay with the cell.
    const segment = (cell as { key?: string | null }).key ?? 'm' + i;
    const placed = lowerTableCell(node, cell, context, path + '/' + segment, inPinnedRow, inPinnedColumn, pinnedAcross, pinnedDown, offset, marks ? null : semantics);
    if (placed) cells.push(placed);
  }
  const layer = element('div', { position: 'absolute', left: '0', top: '0' }, cells);
  const box = element(
    'div',
    {
      position: 'absolute',
      overflow: 'hidden',
      left: holdsAcross ? '0' : px(pinnedAcross),
      top: holdsDown ? '0' : px(pinnedDown),
      width: holdsAcross ? px(pinnedAcross) : undefined,
      height: holdsDown ? px(pinnedDown) : undefined,
      right: holdsAcross ? undefined : '0',
      bottom: holdsDown ? undefined : '0',
      'pointer-events': marks ? 'none' : undefined,
    },
    [layer],
  );
  // A mark is drawn over the cells and is nothing to reach: no press, no Tab stop, nothing a reader
  // lands on, whatever it holds.
  if (marks) box.attributes['inert'] = '';
  // In a table or a grid the bands are boxes and nothing else: the rows own the cells they hold.
  if (semantics?.rows) {
    box.attributes['role'] = 'none';
    layer.attributes['role'] = 'none';
  }
  return box;
}

/** What a table view adds for a reader (#1081): whether it is a grid, whether it reads as rows (a table
 * and a grid do, a group reads as its cells in the same order), and the scope its cells' ids are unique
 * in, its place in the tree (`pathScope`), as a `Navigable` grid's are. */
interface TableSemantics {
  readonly grid: boolean;
  readonly rows: boolean;
  readonly scope: string;
}

/** The id a table's cell answers to, which its row's `aria-owns` names (C# twin: TableCellId). */
function tableCellId(scope: string, row: number, column: number): string {
  return `eq-tcell-${scope}-${row}-${column}`;
}

/** A cell of a table or a grid as a reader meets it (C# twin: DescribeTableCell): its id, its role, its
 * column and what it spans, and in a grid whether it is selected and whether it is current. */
function describeTableCell(wrapper: HtmlNode, cell: TableViewCellNode, semantics: TableSemantics): void {
  const role = cell.role ?? 'cell';
  wrapper.attributes['id'] = tableCellId(semantics.scope, cell.row, cell.column);
  // A group's cell is only owned, in reading order (lowerGroupOrder): it has no row to stand in.
  if (!semantics.rows) return;
  wrapper.attributes['role'] =
    role === 'columnHeader' ? 'columnheader' : role === 'rowHeader' ? 'rowheader' : semantics.grid ? 'gridcell' : 'cell';
  wrapper.attributes['aria-colindex'] = String(cell.column + 1);
  if (cell.rows > 1) wrapper.attributes['aria-rowspan'] = String(cell.rows);
  if (cell.columns > 1) wrapper.attributes['aria-colspan'] = String(cell.columns);
  if (!semantics.grid) return;
  // A cell says whether it is selected, and a header only when it is, as Photon's does.
  if (role === 'cell') wrapper.attributes['aria-selected'] = cell.selected ? 'true' : 'false';
  else if (cell.selected) wrapper.attributes['aria-selected'] = 'true';
  if (cell.current) wrapper.attributes['aria-current'] = 'true';
}

/** The reading order of a group (C# twin: LowerGroupOrder, #1331): one box of no size that owns every built
 * cell row by row, then column by column, whichever band draws it, which is the order Photon reads a group's
 * cells in. Last among the viewport's children, where the after-pass never looks. */
function lowerGroupOrder(node: TableViewportNode, semantics: TableSemantics): HtmlNode {
  const cells = (node.cells ?? [])
    .filter((cell) => !cell.mark)
    .slice()
    .sort((a, b) => a.row - b.row || a.column - b.column);
  const owner = element('div', { position: 'absolute', width: '0', height: '0', overflow: 'hidden' }, []);
  if (cells.length > 0) {
    owner.attributes['aria-owns'] = cells.map((cell) => tableCellId(semantics.scope, cell.row, cell.column)).join(' ');
  }
  return owner;
}

/** The rows of a table or a grid (C# twin: LowerTableRows): one per row that holds built cells, owning
 * them in column order whichever band draws them, since a row's cells live in the pinned column's band
 * and the body's. A browser places a cell by its order among the cells its row owns, not by its
 * `aria-colindex`, so a header stands over its column only while every row owns the same columns
 * (TableCellRole says what Safari read when the corner was left out). A box of no size, last among the viewport's children, where the after-pass, which
 * finds the bands and the scrollbars by their place, never looks. */
function lowerTableRows(node: TableViewportNode, semantics: TableSemantics): HtmlNode {
  const owned = new Map<number, TableViewCellNode[]>();
  for (const cell of node.cells ?? []) {
    if (cell.mark) continue;
    const row = owned.get(cell.row);
    if (row) row.push(cell);
    else owned.set(cell.row, [cell]);
  }
  const rows = [...owned.keys()]
    .sort((a, b) => a - b)
    .map((index) => {
      const cells = owned.get(index)!.slice().sort((a, b) => a.column - b.column);
      const row = element('div', {}, []);
      row.attributes['role'] = 'row';
      row.attributes['aria-rowindex'] = String(index + 1);
      row.attributes['aria-owns'] = cells.map((cell) => tableCellId(semantics.scope, cell.row, cell.column)).join(' ');
      return row;
    });
  const group = element('div', { position: 'absolute', width: '0', height: '0', overflow: 'hidden' }, rows);
  group.attributes['role'] = 'rowgroup';
  return group;
}

/** A cell, or a mark, placed in its band's layer over the rows and columns it covers, from the band's
 * corner less the scroll on each axis the band moves along, in double until it is written: the grid's far
 * rows are past what a float holds, their distance from the window's corner never is, so a mark and its
 * cell round alike. */
function lowerTableCell(
  node: TableViewportNode,
  cell: TableViewCellNode,
  context: LoweringContext,
  path: string,
  inPinnedRow: boolean,
  inPinnedColumn: boolean,
  pinnedAcross: number,
  pinnedDown: number,
  offset: { across: number; down: number },
  semantics: TableSemantics | null,
): HtmlNode | null {
  const place = tableCellPlace(node, cell);
  const x = inPinnedColumn ? place.x : place.x - pinnedAcross - offset.across;
  const y = inPinnedRow ? place.y : place.y - pinnedDown - offset.down;
  const child = lowerNode(cell.child, context, null, path + '/0');
  const wrapper = element('div', {
    display: 'grid',
    position: 'absolute',
    left: px(Math.fround(x)),
    top: px(Math.fround(y)),
    width: px(Math.fround(place.width)),
    height: px(Math.fround(place.height)),
  }, child ? [child] : []);
  // Where the cell is, for the after-pass that walks the Tab order row by row across the bands it is
  // painted in. Client-only, as the table's own key is.
  wrapper.attributes['data-eq-cell'] = `${cell.row}:${cell.column}`;
  // A keyed mark that glides names its key for the after-pass, which glides it in the grid
  // (table-viewports.ts): a transition on its left and top would glide it each time a scroll rebuilt
  // the cells. Client-only too: the server's first pass has nothing to glide from.
  const key = (cell as { key?: string | null }).key;
  if (cell.mark && cell.glide && key) wrapper.attributes['data-eq-glide'] = key;
  if (semantics) describeTableCell(wrapper, cell, semantics);
  return decorate(cell as unknown as VisualNodeValue, wrapper);
}

/** A scrollbar's track and thumb, hidden until the window is measured (C# twin). */
function lowerTableScrollbar(inTable: boolean): HtmlNode {
  const thumb = element('div', {
    position: 'absolute',
    background: 'var(--eq-color-scrollbar-thumb)',
    'border-radius': '999px',
  });
  const track = element(
    'div',
    { display: 'none', position: 'absolute', background: 'var(--eq-color-scrollbar-track)' },
    [thumb],
  );
  // A table's or a grid's children are its rows: a scrollbar is a box among them, and nothing else.
  if (inTable) track.attributes['role'] = 'none';
  return track;
}

/**
 * C# twin: `WebLoweringVisitor.Table.cs`, `LowerTableViewport`.
 */
const tableViewportStrategy: LoweringStrategy<'tableViewport'> = { lower: (node, context, horizontalAxis, path) => lowerTableViewport(node, context, horizontalAxis, path) };

/**
 * Outside a viewport a cell has nothing to be placed against: it is its child (C# twin).
 * C# twin: `WebLoweringVisitor.Table.cs`, `Visit(TableViewCell)`.
 */
const tableViewCellStrategy: LoweringStrategy<'tableViewCell'> = { lower: (node, context, horizontalAxis, path) => lowerNode(node.child, context, horizontalAxis, path + '/0') };

registerLowering('tableViewport', tableViewportStrategy);
registerLowering('tableViewCell', tableViewCellStrategy);
