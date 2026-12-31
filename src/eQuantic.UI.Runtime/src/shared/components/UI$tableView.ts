import { $TableCellRoleValue, $TableRoleValue, Size, SizeValue, TableOffset, TableRange, TableScrollRequest, TableSpans, VisualNode } from "../runtime-exports";
import { TableScroll } from "./TableScroll";
import { TableView } from "./TableView";
import { TableViewCell } from "../table-nodes";

export function UI$tableView(rows: TableSpans, columns: TableSpans, cellBuilder: (arg1: number, arg2: number) => VisualNode | null, pinnedRows: number = 0, pinnedColumns: number = 0, overscan: number = 3, width?: SizeValue, height?: SizeValue, marks: TableViewCell[] | null = null, request: TableScrollRequest | null = null, onScrolled: ((tableOffset: TableOffset) => void) | null = null, onViewportChanged: ((size: Size) => void) | null = null, label: string | null = null, canRequestFocus: boolean = true, scroll: TableScroll | null = null, role: $TableRoleValue = 'group', cellRole: ((arg1: number, arg2: number) => $TableCellRoleValue) | null = null, selected: ((arg1: number, arg2: number) => boolean) | null = null, current: TableRange | null = null, key: string | null = null) {
    return new TableView(rows, columns, cellBuilder, pinnedRows, pinnedColumns, overscan, width, height, marks, request, onScrolled, onViewportChanged, label, canRequestFocus, scroll, role, cellRole, selected, current, { key: key });
}

