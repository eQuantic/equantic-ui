import { $TextAlignmentValue, Adjustable, Border, Box, BoxStyle, Brush, BuildContext, Column, ContentStyle, Draggable, EdgeInsets, Grid, GridTrack, Icon, IconGlyph, Motion, Positioned, Pressable, RangeValue, Row, ScrollView, SizeValue, SortDrop, Space, Stack, StatefulComponent, StyleDiff, TableTheme, Text, TransitionSpec, UiComponent, VisualNode } from "../runtime-exports";
import { Checkbox } from "./Checkbox";
import { DataColumn } from "./DataColumn";
import { DataRow } from "./DataRow";
import { SdkStrings } from "./SdkStrings";
import { Skeleton } from "./Skeleton";
import { arraySet as $eq$collections$arraySet } from "../../utils/array-element";
import { toUpper as $eq$text$toUpper } from "../../utils/casing";
import { contains as $eq$collections$contains, count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { boundDelegate as $eq$delegates$bound } from "../../utils/delegates";
import { insert as $eq$collections$listInsert } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { plain as $eq$text$plain } from "../../utils/plain-text";
import { Sortable } from "../sortable-nodes";
import { SortableItem } from "../sortable-nodes";

export class DataTable extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.DataTable';
    static resizeStep: number = 16;
    static handleWidth: number = 8;
    static edgeLineWidth: number = 2;
    static headerListId: string = 'columns';
    _config: DataTable;
    _carried: number = -1;
    _landing: number = -1;
    declare columns: DataColumn[];
    declare rows: DataRow[];
    declare headerBuilder: ((value: number) => VisualNode) | null;
    declare style: any;
    declare sortColumn: number;
    declare sortDirection: string;
    declare onSort: ((int: number) => void) | null;
    declare selection: any;
    declare onToggleRow: ((dataRow: DataRow) => void) | null;
    declare onToggleAll: (() => void) | null;
    declare onRowPressed: ((dataRow: DataRow) => void) | null;
    declare pendingRows: number;
    declare empty: any;
    declare columnOrder: any;
    declare onColumnsReordered: ((value: number[]) => void) | null;
    declare onColumnResized: ((arg1: number, arg2: number) => void) | null;

    get selectable() {
        return !(this._config.selection == null);
    }

    get reorders() {
        return !(this._config.onColumnsReordered == null);
    }

    constructor(columns?: any, rows?: any, headerBuilder: any = null, style: any = null, props?: any) {
        super();
        if (this.sortColumn === undefined) this.sortColumn = -1;
        if (this.sortDirection === undefined) this.sortDirection = 'none';
        if (this.pendingRows === undefined) this.pendingRows = 0;
        this.columns = columns;
        this.rows = rows;
        this.headerBuilder = headerBuilder;
        this.style = style;
        this._config = this;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = this.slot(theme);
        let order = this.drawnOrder();
        let tracks = this.tracks(slot, order);
        let rows = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        rows.add(this.header(theme, tracks, order));
        for (let i = 0; i < $eq$collections$count(this._config.rows); i = i + 1 | 0) rows.add(this.body(theme, tracks, order, $eq$collections$item(this._config.rows, i), i));
        for (let i = 0; i < this._config.pendingRows; i = i + 1 | 0) rows.add(this.pending(theme, tracks, order, i));
        let table = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        table.add(DataTable.scrolled(rows, this.leastWidth(slot, order)));
        let empty: any; 
        if ($eq$collections$count(this._config.rows) === 0 && this._config.pendingRows === 0 && (empty = this._config.empty) != null) table.add(empty);
        return table;
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if ((next instanceof DataTable && (fresh = next, true))) this._config = fresh;
    }

    slot(theme: any) {
        return TableTheme.merge(theme.table, this._config.style);
    }

    static scrolled(rows: VisualNode, least: number) {
        return new Box(new BoxStyle({ width: SizeValue.fill }), new ScrollView(new Box(new BoxStyle({ width: SizeValue.fill, minWidth: least }), rows), 'horizontal', { width: SizeValue.fill, fillViewport: true }));
    }

    leastWidth(slot: any, order: number[]) {
        let least = Math.fround(2 * (slot?.borderWidth ?? 1));
        if (this.selectable) least = Math.fround(least + (slot?.selectionColumnWidth ?? 44));
        for (const index of $eq$collections$listWalk(order)) {
            let column = $eq$collections$item(this._config.columns, index);
            least = Math.fround(least + (column.track.kind === 'fixed' ? column.track.value : DataTable.least(column)));
        }
        return least;
    }

    static least(column: DataColumn) {
        return Math.max(column.track.min, column.minWidth);
    }

    drawnOrder() {
        let order: number[] = [];
        let given: any; 
        if ((given = this._config.columnOrder) != null) {
            for (const position of $eq$collections$sequenceWalk(given)) {
                if (position >= 0 && position < $eq$collections$count(this._config.columns) && !order.includes(position)) $eq$collections$listAdd(order, position);
            }
        }
        for (let i = 0; i < $eq$collections$count(this._config.columns); i = i + 1 | 0) {
            if (!order.includes(i)) $eq$collections$listAdd(order, i);
        }
        return order;
    }

    tracks(slot: any, order: number[]) {
        let tracks = new Array(order.length + (this.selectable ? 1 : 0) | 0).fill(undefined);
        let offset = 0;
        if (this.selectable) $eq$collections$arraySet(tracks, (($old) => (offset = $old + 1 | 0, $old))(offset), GridTrack.fixed(slot?.selectionColumnWidth ?? 44));
        for (let i = 0; i < order.length; i = i + 1 | 0) $eq$collections$arraySet(tracks, offset + i | 0, DataTable.track($eq$collections$item(this._config.columns, order[i])));
        return tracks;
    }

    static track(column: DataColumn) {
        return column.track.kind === 'fill' && !column.track.repeats ? GridTrack.flex(column.track.value, DataTable.least(column)) : column.track;
    }

    header(theme: any, tracks: GridTrack[], order: number[]) {
        let slot = this.slot(theme);
        let grid = new Grid(tracks, 0, null, { width: SizeValue.fill });
        if (this.selectable) {
            let anySelected = $eq$collections$count(this._config.selection!) > 0;
            let $n0: any; let $n1: any; let $n2: any; let $n3: any; 
            grid.add(DataTable.cell(new Box(new BoxStyle(), new Checkbox(($n0 = anySelected, $n1 = this._config.onToggleAll, $n2 = anySelected && $eq$collections$count(this._config.selection) < $eq$collections$count(this._config.rows), $n3 = SdkStrings.selectAllRows, $n0), $n1, null, null, false, $n3, false, $n2)), 'center', slot, false));
        }
        let others = this._carried >= 0 ? DataTable.without(order, this._carried) : order;
        for (let i = 0; i < order.length; i = i + 1 | 0) {
            let index = order[i];
            let heading = this.heading(theme, slot, index);
            let lineAtStart = this._landing >= 0 && this._landing < others.length && others[this._landing] === index;
            let lineAtEnd = this._landing >= 0 && this._landing === others.length && others.length > 0 && others[others.length - 1 | 0] === index;
            let resizes = this.resizes($eq$collections$item(this._config.columns, index));
            if (!lineAtStart && !lineAtEnd && !resizes) {
                grid.add(heading);
                continue;
            }
            let cell = new Stack('topStart', { width: SizeValue.fill, height: SizeValue.fill });
            cell.add(heading);
            if (lineAtStart) cell.add(new Positioned(DataTable.dropLine(theme, slot), 0, null, 0, 0));
            if (lineAtEnd) {
                let $n4: any; let $n5: any; let $n6: any; let $n7: any; 
                cell.add(new Positioned(($n4 = DataTable.dropLine(theme, slot), $n5 = 0, $n6 = 0, $n7 = 0, $n4), $n5, $n7, $n6));
            }
            if (resizes) {
                let $n8: any; let $n9: any; let $n10: any; let $n11: any; 
                cell.add(new Positioned(($n8 = this.resizeHandle(theme, slot, index), $n9 = 0, $n10 = 0, $n11 = 0, $n8), $n9, $n11, $n10));
            }
            grid.add(cell);
        }
        let row = !this.reorders ? grid : new Sortable(grid, DataTable.headerListId, $eq$delegates$bound(this, this.dropped), SdkStrings.sorting, null, { axis: 'horizontal', label: SdkStrings.tableColumns, onHovered: $eq$delegates$bound(this, this.hovered) });
        return new Box(new BoxStyle({ width: SizeValue.fill, background: slot?.headerFill ?? theme.surfaceSubtle, border: new Border(slot?.borderWidth ?? 1, slot?.borderColor ?? theme.border) }), row);
    }

    heading(theme: any, slot: any, index: number) {
        let column = $eq$collections$item(this._config.columns, index);
        let sorted = index === this._config.sortColumn && this._config.sortDirection !== 'none';
        let label = new Row(slot?.headerIconGap ?? 4, 'start', 'center', false, null, null, { width: SizeValue.fill, cross: 'center', main: column.align === 'start' ? 'start' : 'end' });
        let sortedColor = slot?.sortedHeaderColor ?? theme.textPrimary;
        let headerColor = sorted ? sortedColor : slot?.dataHeaderColor ?? theme.textMuted;
        let build: any; 
        label.add((build = this._config.headerBuilder) != null ? new Box(new BoxStyle({ foreground: headerColor, content: new ContentStyle({ role: 'caption', maxLines: 1 }) }), build(index)) : new Text(slot?.headerUppercase ?? true ? $eq$text$toUpper(column.header, true) : column.header, 'caption', headerColor, 1));
        if (sorted) {
            label.add(new Icon(IconGlyph.fromIcons(this._config.sortDirection === 'ascending' ? 'chevronUp' : 'chevronDown'), slot?.sortIconSize ?? 16, sortedColor));
        }
        let onSort = this._config.onSort;
        let heading = column.sortable && !(onSort == null) ? new Pressable(DataTable.cell(label, column.align, slot), () => onSort(index), SdkStrings.sortByColumn(column.header)) : DataTable.cell(label, column.align, slot);
        return this.reorders ? new SortableItem(heading, DataTable.columnId(index), { name: column.header }) : heading;
    }

    resizes(column: DataColumn) {
        return !(this._config.onColumnResized == null) && column.track.kind === 'fixed' && !column.track.repeats;
    }

    resizeHandle(theme: any, slot: any, index: number) {
        let column = $eq$collections$item(this._config.columns, index);
        let min = column.minWidth;
        let max = Math.max(min, column.maxWidth);
        let width = Math.min(max, Math.max(min, column.track.value));
        let color = slot?.resizeHandleColor ?? theme.focusRing;
        let resize = this._config.onColumnResized!;
        let edge = new Box(new BoxStyle({ width: SizeValue.fixed(DataTable.handleWidth), height: SizeValue.fill, cursor: 'colResize', hover: new StyleDiff({ border: Border.only(2, DataTable.edgeLineWidth, color) }) }));
        let surface = new Draggable(edge, null, 'horizontal', min, max, width, (next: number) => resize(index, next), false, false);
        return new Adjustable(surface, (direction: number) => {
            let next = Math.min(max, Math.max(min, Math.fround(width + Math.fround(Math.fround(direction) * DataTable.resizeStep))));
            if (next !== width) resize(index, next);
        }, new RangeValue(width, min, max), 'separator', null, 'horizontal', SdkStrings.resizeColumn(column.header));
    }

    static dropLine(theme: any, slot: any) {
        return new Box(new BoxStyle({ width: SizeValue.fixed(DataTable.edgeLineWidth), height: SizeValue.fill, background: slot?.columnDropColor ?? theme.focusRing }));
    }

    static columnId(index: number) {
        return `${$eq$text$plain(index, 'int32')}`;
    }

    columnOf(id: string) {
        for (let i = 0; i < $eq$collections$count(this._config.columns); i = i + 1 | 0) {
            if (DataTable.columnId(i) === id) return i;
        }
        return -1;
    }

    static without(order: number[], column: number) {
        let others: number[] = [];
        for (const index of $eq$collections$listWalk(order)) {
            if (index !== column) $eq$collections$listAdd(others, index);
        }
        return others;
    }

    static reordered(order: number[], column: number, at: number) {
        let next = DataTable.without(order, column);
        $eq$collections$listInsert(next, Math.min(next.length, Math.max(0, at)), column);
        return next;
    }

    static sameOrder(a: number[], b: number[]) {
        if (a.length !== b.length) return false;
        for (let i = 0; i < a.length; i = i + 1 | 0) {
            if (a[i] !== b[i]) return false;
        }
        return true;
    }

    hovered(drop: any) {
        let carried = drop == null ? -1 : this.columnOf(drop.item);
        let landing = -1;
        if (!(drop == null) && carried >= 0) {
            let order = this.drawnOrder();
            if (!DataTable.sameOrder(DataTable.reordered(order, carried, drop.index), order)) landing = Math.min(order.length - 1 | 0, Math.max(0, drop.index));
        }
        if (carried === this._carried && landing === this._landing) return;
        this.setState(() => {
            this._carried = carried;
            this._landing = landing;
        });
    }

    dropped(drop: SortDrop) {
        let column = this.columnOf(drop.item);
        if (column < 0) return;
        let order = this.drawnOrder();
        let next = DataTable.reordered(order, column, drop.index);
        if (!DataTable.sameOrder(next, order)) this._config.onColumnsReordered?.(next);
    }

    body(theme: any, tracks: GridTrack[], order: number[], row: DataRow, rowIndex: number) {
        let $n13: any; 
        let selected = (($n13 = this._config.selection) == null ? null : $eq$collections$contains($n13, row.key)) === true;
        let slot = this.slot(theme);
        let height = DataTable.cellHeight(slot);
        let grid = new Grid(tracks, 0, null, { width: SizeValue.fill });
        if (this.selectable) {
            let toggle = this._config.onToggleRow;
            grid.add(DataTable.cell(new Box(new BoxStyle(), new Checkbox(selected, () => toggle?.(row), null, null, toggle == null, SdkStrings.selectRow(rowIndex + 1 | 0))), 'center', slot, false, height));
        }
        for (const index of $eq$collections$listWalk(order)) {
            grid.add(DataTable.cell(index < $eq$collections$count(row.cells) ? $eq$collections$item(row.cells, index) : new Box(new BoxStyle()), $eq$collections$item(this._config.columns, index).align, slot, true, height));
        }
        let box = new Box(new BoxStyle({ width: SizeValue.fill, minHeight: DataTable.rowHeight(slot), background: selected ? Brush.fromColorToken(theme.colors('primary').subtle) : null, border: new Border(slot?.borderWidth ?? 1, slot?.borderColor ?? theme.border), hover: new StyleDiff({ background: slot?.hoverFill ?? theme.surfaceSubtle }), transition: TransitionSpec.of(1, Motion.press) }), grid, { key: row.key });
        let onRowPressed = this._config.onRowPressed;
        return onRowPressed == null ? box : new Pressable(box, () => onRowPressed(row));
    }

    pending(theme: any, tracks: GridTrack[], order: number[], index: number) {
        let slot = this.slot(theme);
        let height = DataTable.cellHeight(slot);
        let grid = new Grid(tracks, 0, null, { width: SizeValue.fill });
        if (this.selectable) grid.add(DataTable.cell(new Box(new BoxStyle(), new Skeleton('block', 16, 16)), 'center', slot, false, height));
        for (let i = 0; i < order.length; i = i + 1 | 0) {
            grid.add(DataTable.cell(new Box(new BoxStyle(), new Skeleton('line', i % 2 === 0 ? 96 : 64)), $eq$collections$item(this._config.columns, order[i]).align, slot, true, height));
        }
        return new Box(new BoxStyle({ width: SizeValue.fill, minHeight: DataTable.rowHeight(slot), border: new Border(slot?.borderWidth ?? 1, slot?.borderColor ?? theme.border) }), grid, { key: `pending-${$eq$text$plain(index, 'int32')}` });
    }

    static rowHeight(slot: any) {
        return slot?.dataRowHeight ?? 52;
    }

    static cellHeight(slot: any) {
        return Math.max(0, Math.fround(DataTable.rowHeight(slot) - Math.fround(2 * (slot?.borderWidth ?? 1))));
    }

    static cell(child: VisualNode, align: $TextAlignmentValue, slot: any, cut: boolean = true, height: number = 0) {
        let row = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: SizeValue.fill, padding: EdgeInsets.symmetric(Space.fromFloat(slot?.cellPaddingX ?? 12), Space.fromFloat(slot?.cellPaddingY ?? 8)), cross: 'center', main: (() => { const $s = align; if ($s === 'center') return 'center'; if ($s === 'end') return 'end'; return 'start'; })() });
        row.add(child);
        return new Box(new BoxStyle({ width: SizeValue.fill, minHeight: height, clip: cut }), row);
    }
}

