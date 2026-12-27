import { $TableRoleValue, Size, SizeValue, TableOffset, TableScrollRequest, TableSpans, VisualNode } from "../runtime-exports";
import { create as $eq$exceptions$create, raise as $eq$exceptions$raise } from "../../utils/exceptions";
import { TableViewCell } from "../table-nodes";
import { TableViewport } from "../table-nodes";

export function UI$tableViewport(rows: TableSpans, columns: TableSpans, scroll: any, pinnedRows: number = 0, pinnedColumns: number = 0, width?: SizeValue, height?: SizeValue, request: TableScrollRequest | null = null, onScrolled: ((tableOffset: TableOffset) => void) | null = null, onViewportChanged: ((size: Size) => void) | null = null, label: string | null = null, canRequestFocus: boolean = true, role: $TableRoleValue = 'group', key: string | null = null, children: VisualNode[] | null = null) {
    let node = new TableViewport(rows, columns, scroll, { pinnedRows: pinnedRows, pinnedColumns: pinnedColumns, width: width, height: height, request: request, onScrolled: onScrolled, onViewportChanged: onViewportChanged, label: label, canRequestFocus: canRequestFocus, role: role, key: key });
    if (children != null) for (const child of children) node.add((($as: any) => $as instanceof TableViewCell ? $as : null)(child) ?? $eq$exceptions$raise($eq$exceptions$create(['System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A table viewport places TableViewCells, and nothing else.', { paramName: 'children' })));
    return node;
}

