import { $eq, $TableCellRoleValue, VisualNode } from "../runtime-exports";
import { TableViewCell } from "../table-nodes";

export function UI$tableViewCell(row: number, column: number, child: VisualNode, mark: boolean = false, rows: number = 1, columns: number = 1, role: $TableCellRoleValue = 'cell', selected: boolean = false, current: boolean = false, key: string | null = null) {
    return new TableViewCell(row, column, child, mark, { rows: rows, columns: columns, role: role, selected: selected, current: current, key: key ?? (mark ? null : $eq.text.format(row, null, undefined, undefined, 'int32') + ':' + $eq.text.format(column, null, undefined, undefined, 'int32')) });
}

